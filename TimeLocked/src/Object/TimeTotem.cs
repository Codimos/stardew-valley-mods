using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;

namespace TimeLocked.Object;

/// <summary>
///     Clients can send this network message to the host, which will handle applying the totems later on.
/// </summary>
internal class MarkAsUsedNetworkMessage
{
    public const string Type = "MarkAsUsed";

    public string TotemId { get; init; } = "";
    public int ThatManyTimes { get; init; } = 1;
}

[SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
[SuppressMessage("ReSharper", "MemberCanBeMadeStatic.Global")]
[SuppressMessage("Performance", "CA1822:Mark members as static")]
public abstract class TimeTotem
{
    protected readonly IModHelper Helper;

    /// <summary>
    ///     Unique id without the (O) qualifier, eg: "Bioth.TimeLocked_TimeTotem_Forward"
    ///     Not sure this property is meant to stay, it's redundant. 
    /// </summary>
    public readonly string Id;

    protected readonly IMod Mod;

    protected int AmountOfUsesThisCycle;

    /// <summary>
    ///     Has to be a class property, since it is set in TryToUseTimeTotem and used in AfterUsageDialogueChoice.
    /// </summary>
    protected List<Response> UsageChoices;

    protected TimeTotem(
        IMod mod,
        IModHelper helper,
        string id
    )
    {
        Mod = mod;
        Helper = helper;
        Id = id;

        helper.Events.Content.AssetRequested += Content_AssetRequested;
        helper.Events.Input.ButtonPressed += Input_ButtonPressed;
        helper.Events.Multiplayer.ModMessageReceived += Multiplayer_ModMessageReceived;
    }

    /// <summary>
    ///     Override this to provide a short slug identifier that identifies this totem amongst others of this mod.
    ///     A single word, lowercase.  Without the mod's unique prefix.
    ///     This is mostly used in translation keys and such, where using the unique Id is too verbose. 
    /// </summary>
    /// <example>forward</example>
    protected abstract string GetTimeTotemSlug();

    public string GetUniqueId()
    {
        return Id;
    }
    
    /// <summary>
    ///     Customize the totem's object data in here, and return it.
    /// </summary>
    protected abstract ObjectData ConfigureObjectData(ObjectData totem);

    /// <summary>
    ///     Override to apply the effects of the totem.
    ///     This is applied during the night, right before a new day.
    /// </summary>
    public abstract void ApplyEffect();

    protected void Content_AssetRequested(object sender, AssetRequestedEventArgs e)
    {
        RegisterAsObject(e);
        RegisterStrings(e);
        RegisterCraftingRecipe(e);
    }

    protected void Input_ButtonPressed(object sender, ButtonPressedEventArgs e)
    {
        HandleTotemUsageInput(e);
    }

    protected void Multiplayer_ModMessageReceived(object sender, ModMessageReceivedEventArgs e)
    {
        HandleInternalModMessageReceived(e);
    }

    protected void RegisterAsObject(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Objects")) return;

        e.Edit(asset =>
        {
            // Note: editing this Dictionary's Data also edits the original `asset` object.
            var data = asset.AsDictionary<string, ObjectData>().Data;

            var timeTotem = MakeObjectDataForTotem();
            timeTotem = ConfigureObjectData(timeTotem);

            data[timeTotem.Name] = timeTotem;
        });
    }

    protected void RegisterStrings(AssetRequestedEventArgs e)
    {
        // See StardewValley.Game1:1050 that determines usage of Strings/UI:Chat_XXXXX
        if (!e.NameWithoutLocale.IsEquivalentTo("Strings/UI")) return;

        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, string>().Data;
            data[$"Chat_{GetSingleUsageFeedbackMessageKey()}"] = GetSingleUsageFeedbackMessageValue();
            data[$"Chat_{GetMultipleUsageFeedbackMessageKey()}"] = GetMultipleUsageFeedbackMessageValue();
        });
    }

    /// <summary>
    ///     See https://wiki.stardewvalley.net/Modding:Recipe_data
    /// </summary>
    protected void RegisterCraftingRecipe(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Data/CraftingRecipes")) return;

        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, string>().Data;
            data[$"{GetUniqueId()}"] = $"{GetCraftingRecipeIngredients()}/Field/{GetUniqueId()}/false/default/";
        });
    }

    /// <summary>
    ///     The crafting recipe ingredients, in the string format described at
    ///     https://wiki.stardewvalley.net/Modding:Recipe_data 
    /// </summary>
    /// <example>"388 5 390 1"  (5 wood and 1 stone)</example>
    protected abstract string GetCraftingRecipeIngredients();

    protected void HandleTotemUsageInput(ButtonPressedEventArgs e)
    {
        // FIXME: this should also be true when the player is picking up mature crops (how?)
        if (
            !e.Button.IsActionButton()
            || e.IsSuppressed()
            || Game1.isActionAtCurrentCursorTile
            || Game1.isInspectionAtCurrentCursorTile
            || Game1.isSpeechAtCurrentCursorTile
            || !CanUseTimeTotemRightNow()
        ) return;

        Helper.Input.Suppress(e.Button);
        TryToUseTimeTotem();
    }

    protected void HandleInternalModMessageReceived(ModMessageReceivedEventArgs e)
    {
        if (e.FromModID != Mod.ModManifest.UniqueID) return;

        switch (e.Type)
        {
            case MarkAsUsedNetworkMessage.Type:
                var message = e.ReadAs<MarkAsUsedNetworkMessage>();
                HandleMarkAsUsedNetworkMessage(message);
                break;
            default:
                Mod.Monitor.Log($"Unknown mod message type `{e.Type}`. Skipping…", LogLevel.Warn);
                break;
        }
    }

    protected ObjectData MakeObjectDataForTotem()
    {
        return new ObjectData
        {
            Name = Id,
            DisplayName = Helper.Translation.Get($"time-totem-{GetTimeTotemSlug()}-name"),
            Description = Helper.Translation.Get($"time-totem-{GetTimeTotemSlug()}-description"),
            Type = "Basic",
            CanBeGivenAsGift = false,
            CanBeTrashed = true,
            ExcludeFromRandomSale = true,
            ExcludeFromFishingCollection = true,
            ExcludeFromShippingCollection = true,
            Texture = $"Mods/{Mod.ModManifest.UniqueID}/Objects/Texture",
            SpriteIndex = 0
        };
    }

    public bool WasUsed()
    {
        return AmountOfUsesThisCycle > 0;
    }

    public void ResetUsageCount()
    {
        AmountOfUsesThisCycle = 0;
    }

    protected void MarkAsUsed(int thatManyTimes = 1)
    {
        AmountOfUsesThisCycle += thatManyTimes;
    }

    protected void SendMarkAsUsedToHost(int thatManyTimes = 1)
    {
        var message = new MarkAsUsedNetworkMessage
        {
            TotemId = Id,
            ThatManyTimes = thatManyTimes
        };

        Helper.Multiplayer.SendMessage(
            message,
            MarkAsUsedNetworkMessage.Type,
            new[] { Mod.ModManifest.UniqueID },
            new[] { Game1.MasterPlayer.UniqueMultiplayerID }
        );
    }

    private void HandleMarkAsUsedNetworkMessage(MarkAsUsedNetworkMessage message)
    {
        if (message.TotemId != Id) return;

        // Mod.Monitor.Log(
        //     $"Received a MarkAsUsedNetworkMessage ({message.ThatManyTimes}) for {message.TotemId}",
        //     LogLevel.Debug
        // );

        MarkAsUsed(message.ThatManyTimes);
    }

    /// <remarks>
    ///     See Game1.player.reduceActiveItemByOne()
    /// </remarks>
    protected void Consume(int amount = 1)
    {
        if (Game1.player.CurrentItem == null) return;

        Game1.player.CurrentItem.Stack = Math.Max(0, Game1.player.CurrentItem.Stack - amount);

        if (Game1.player.CurrentItem.Stack > 0) return;

        Game1.player.removeItemFromInventory(Game1.player.CurrentItem);
        Game1.player.showNotCarrying();
    }

    protected void TryToUseTimeTotem()
    {
        if (Game1.player.CurrentItem == null) return;

        var stackSize = Game1.player.CurrentItem.Stack;

        UsageChoices = new List<Response>();

        // Depending on how many you currently hold you get different choices
        if (stackSize > 1)
        {
            UsageChoices.Add(new Response(
                UsageChoice.Yes.ToString(),
                Helper.Translation.Get("time-totem-usage-choice-one")
            ));
            UsageChoices.Add(new Response(
                UsageChoice.All.ToString(),
                Helper.Translation.Get("time-totem-usage-choice-all", new { amount = stackSize })
            ));
        }
        else
        {
            UsageChoices.Add(new Response(
                UsageChoice.Yes.ToString(),
                Helper.Translation.Get("time-totem-usage-choice-yes")
            ));
        }

        // But you always get the choice to cancel
        UsageChoices.Add(new Response(
            UsageChoice.Cancel.ToString(),
            Helper.Translation.Get("time-totem-usage-choice-cancel")
        ));

        // Pop the question on the farmer's screen.
        // When the farmer has picked a choice, it sends that information to the callback in the third parameter.
        Game1.currentLocation.createQuestionDialogue(
            Helper.Translation.Get("time-totem-usage-question"),
            UsageChoices.ToArray(),
            AfterUsageDialogueChoice
        );
    }

    /// <summary>
    ///     Since this is a GameLocation.afterQuestionBehavior (a callback),
    ///     it has to be public and we don't get to choose its signature.
    ///     Hence the use of the property UsageChoices.
    /// </summary>
    public void AfterUsageDialogueChoice(Farmer who, string dialogueResponseKey)
    {
        //Mod.Monitor.Log($"Farmer {who} chose option {dialogueResponseKey}.", LogLevel.Info);

        var parsed = Enum.TryParse(dialogueResponseKey, out UsageChoice dialogueChoice);
        if (!parsed)
        {
            Mod.Monitor.Log("Cannot parse usage choice for totem.", LogLevel.Error);
            return;
        }

        switch (dialogueChoice)
        {
            case UsageChoice.Yes:
                DoUseTimeTotemRightNow();
                break;
            case UsageChoice.All:
                DoUseTimeTotemRightNow(Game1.player.CurrentItem.Stack);
                break;
            case UsageChoice.Cancel:
                // Nothing is cool.
                break;
            default:
                Mod.Monitor.Log("Unrecognized totem usage dialogue choice.", LogLevel.Error);
                break;
        }
    }

    protected void DoUseTimeTotemRightNow(int amount = 1)
    {
        if (Game1.IsMasterGame)
            MarkAsUsed(amount);
        else
            SendMarkAsUsedToHost(amount);
        Consume(amount);
        AnimateUsage();
        SendUsageChatMessage(amount);
    }

    protected bool CanUseTimeTotemRightNow()
    {
        return Context.IsPlayerFree
               && Context.CanPlayerMove
               && Game1.player.CurrentItem != null
               && Game1.player.CurrentItem.ItemId == Id;
    }

    protected void AnimateUsage()
    {
        var animationDuration = 3000;
        var actor = Game1.player;

        Game1.screenGlow = false;
        Game1.screenGlowOnce(Color.Chartreuse, false);

        actor.currentLocation.playSound("thunder");
        actor.CanMove = false;
        actor.faceDirection(2); // DOWN  (where is the constant for this?)
        actor.FarmerSprite.animateOnce(new FarmerSprite.AnimationFrame[]
        {
            new(
                57,
                animationDuration,
                false,
                false,
                Farmer.canMoveNow,
                true
            )
        });

        var amountOfSeasonLoops = 3;

        var initialSeasonIndex = Game1.seasonIndex;
        for (var seasonIncr = 1; seasonIncr <= 4 * amountOfSeasonLoops; seasonIncr++)
        {
            var scopedSeasonIncr = seasonIncr;

            DelayedAction.functionAfterDelay(() =>
            {
                Game1.season = (Season)((initialSeasonIndex + scopedSeasonIncr) % 4);
                Game1.setGraphicsForSeason();
            }, (int)Math.Floor(animationDuration * (1.0f / (4.0f * amountOfSeasonLoops + 2.0f)) * seasonIncr));
        }

        // This looks wrong , twas copied from weather totems mod
        var animatedSprite = new TemporaryAnimatedSprite(
            0,
            9999f,
            1,
            999,
            Game1.player.Position + new Vector2(0f, -96f),
            false,
            false,
            false,
            0f)
        {
            motion = new Vector2(-0.5f, -7f),
            acceleration = new Vector2(0f, 0.1f),
            scale = 1f,
            scaleChange = 0.0618f,
            alpha = 1f,
            alphaFade = 0.0075f,
            shakeIntensity = 1f,
            initialPosition = Game1.player.Position + new Vector2(0f, -96f),
            // xPeriodic = true,
            // xPeriodicLoopTime = 1000f,
            // xPeriodicRange = 4f,
            layerDepth = 1f
        };
        animatedSprite.CopyAppearanceFromItemId(Id);

        Game1.Multiplayer.broadcastSprites(actor.currentLocation, animatedSprite);

        // ?
        // Utility.sparkleWithinArea(
        //     Utility.getRectangleCenteredAt(Game1.player.Position, 800), 256, Color.Magenta,
        //     100, 0, "");

        DelayedAction.playSoundAfterDelay("rainsound", animationDuration);
        DelayedAction.functionAfterDelay(
            () => { Game1.screenGlowOnce(Color.Chartreuse, false, maxAlpha: 0.7f); },
            animationDuration
        );
    }

    protected void SendUsageChatMessage(int amount = 1)
    {
        if (amount > 1)
            Game1.Multiplayer.globalChatInfoMessageEvenInSinglePlayer(
                GetMultipleUsageFeedbackMessageKey(),
                GetMultipleUsageFeedbackMessageArgs(amount)
            );
        else
            Game1.Multiplayer.globalChatInfoMessageEvenInSinglePlayer(
                GetSingleUsageFeedbackMessageKey(),
                GetSingleUsageFeedbackMessageArgs()
            );
    }

    /// <summary>
    ///     Must be present as String/UI:Chat_XXXXX
    ///     This class will handle adding it to that asset automatically.
    /// </summary>
    protected string GetSingleUsageFeedbackMessageKey()
    {
        return $"{Mod.ModManifest.UniqueID}" +
               $"_TimeTotem" +
               $"_{Utility.capitalizeFirstLetter(GetTimeTotemSlug())}" +
               $"_Single" +
               $"_Usage" +
               $"_Feedback";
    }

    /// <summary>
    ///     Must be present as String/UI:Chat_XXXXX
    ///     This class will handle adding it to that asset automatically.
    /// </summary>
    protected string GetMultipleUsageFeedbackMessageKey()
    {
        return $"{Mod.ModManifest.UniqueID}" +
               $"_TimeTotem" +
               $"_{Utility.capitalizeFirstLetter(GetTimeTotemSlug())}" +
               $"_Multiple" +
               $"_Usage" +
               $"_Feedback";
    }

    /// <summary>
    ///     The actual value of the feedback message.
    ///     Do use the i18n utility inside if you override this.
    /// </summary>
    protected string GetSingleUsageFeedbackMessageValue()
    {
        return Helper.Translation.Get($"feedback-time-totem-{GetTimeTotemSlug()}-single-usage");
    }

    /// <summary>
    ///     The actual value of the feedback message.
    ///     Do use the i18n utility inside if you override this.
    /// </summary>
    protected string GetMultipleUsageFeedbackMessageValue()
    {
        return Helper.Translation.Get($"feedback-time-totem-{GetTimeTotemSlug()}-multiple-usage");
    }

    /// <summary>
    ///     Interpolation arguments for the message value associated with the key above.
    /// </summary>
    protected string[] GetSingleUsageFeedbackMessageArgs()
    {
        return Array.Empty<string>();
    }

    /// <summary>
    ///     Interpolation arguments for the message value associated with the key above.
    /// </summary>
    protected string[] GetMultipleUsageFeedbackMessageArgs(int amount = 1)
    {
        return new[]
        {
            amount.ToString()
        };
    }

    /// <summary>
    ///     Enumerate the various choices a farmer is prompted with when using a totem,
    ///     if the farmer currently holds a stack of totems in their hand.
    /// </summary>
    /// <remarks>
    ///     Using enums with string values is way too complicated in C#, so we just use ToString().
    ///     It's not the best performance-wise, but this is used only once every time a farmer tries to use a totem.
    /// </remarks>
    protected enum UsageChoice
    {
        // The word "Yes" here is important, it will allow support for keyboard shortcut Y.
        Yes,
        All,

        // The word 'Cancel" here is important, it will allow support for keyboard shortcut N.
        Cancel
    }
}