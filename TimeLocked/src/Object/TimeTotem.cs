using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;

namespace TimeLocked.Object;

internal class MarkAsUsedNetworkMessage
{
    public const string Type = "MarkAsUsed";

    public int ThatManyTimes { get; init; } = 1;
    public string TotemId { get; init; } = "";
}

[SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
[SuppressMessage("ReSharper", "MemberCanBeMadeStatic.Global")]
[SuppressMessage("Performance", "CA1822:Mark members as static")]
public abstract class TimeTotem
{
    public readonly string Id;
    
    protected readonly IModHelper Helper;
    protected readonly IMod Mod;

    protected int AmountOfUsesThisCycle;

    protected TimeTotem(
        IMod mod,
        IModHelper helper,
        string id // unique id without the (O) qualifier, eg: "Bioth.TimeLocked_TimeTotem"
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
    ///     Override this to provide an identifier that identifies this totem amongst others of this mod.
    ///     A single word, lowercase.  Without the mod's unique prefix.
    /// </summary>
    /// <example>forward</example>
    protected abstract string GetTimeTotemIdentifier();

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
    }

    protected void Input_ButtonPressed(object sender, ButtonPressedEventArgs e)
    {
        // FIXME: this should also be false when the player is picking up mature crops (how?)
        if (
            e.Button.IsActionButton()
            && !e.IsSuppressed()
            && !Game1.isActionAtCurrentCursorTile
            && !Game1.isInspectionAtCurrentCursorTile
            && !Game1.isSpeechAtCurrentCursorTile
            && CanUseTimeTotemRightNow()
        )
        {
            Helper.Input.Suppress(e.Button);
            DoUseTimeTotemRightNow();
        }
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
            // Note: editing this Dictionary also edits the original `asset` object.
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
            data[$"Chat_{GetFeedbackMessageKey()}"] = GetFeedbackMessageValue();
        });
    }

    protected void HandleInternalModMessageReceived(ModMessageReceivedEventArgs e)
    {
        if (e.FromModID != Mod.ModManifest.UniqueID) return;
        
        switch (e.Type)
        {
            case MarkAsUsedNetworkMessage.Type:
                var message = e.ReadAs<MarkAsUsedNetworkMessage>();
                Mod.Monitor.Log($"Received a MarkAsUsedNetworkMessage ({message.ThatManyTimes})", LogLevel.Info);
                var totem = TimeLocked.GetTotemById(message.TotemId);
                if (totem != null)
                    totem.MarkAsUsed(message.ThatManyTimes);
                else
                    Mod.Monitor.Log($"Cannot find totem by id `{message.TotemId}`.", LogLevel.Warn);
                break;
            default:
                Mod.Monitor.Log($"Unknown mod message type `{e.Type}`. Skipping…", LogLevel.Error);
                break;
        }
    }

    protected ObjectData MakeObjectDataForTotem()
    {
        return new ObjectData
        {
            Name = Id,
            DisplayName = Helper.Translation.Get($"time-totem-{GetTimeTotemIdentifier()}-name"),
            Description = Helper.Translation.Get($"time-totem-{GetTimeTotemIdentifier()}-description"),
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
        MarkAsUsedNetworkMessage message = new MarkAsUsedNetworkMessage
        {
            ThatManyTimes = thatManyTimes,
            TotemId = Id,
        };
        
        Helper.Multiplayer.SendMessage(
            message,
            messageType: MarkAsUsedNetworkMessage.Type,
            modIDs: new[] { Mod.ModManifest.UniqueID },
            playerIDs: new []{ Game1.MasterPlayer.UniqueMultiplayerID }
        );
    }

    protected void Consume()
    {
        Game1.player.reduceActiveItemByOne();
    }

    protected void DoUseTimeTotemRightNow()
    {
        if (Game1.IsMasterGame)
            MarkAsUsed();
        else
            SendMarkAsUsedToHost();
        Consume();
        AnimateUsage();
        SendUsageChatMessage();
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
        var actor = Game1.player;

        var animationDuration = 3000;

        Game1.screenGlow = false;
        Game1.screenGlowOnce(Color.Chartreuse, false);

        actor.currentLocation.playSound("thunder");
        actor.canMove = false;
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
        //var amountOfSmokePuffs = 128; // per season change

        var initialSeasonIndex = Game1.seasonIndex;
        for (var seasonIncr = 1; seasonIncr <= 4 * amountOfSeasonLoops; seasonIncr++)
        {
            var scopedSeasonIncr = seasonIncr;
            DelayedAction.functionAfterDelay(() =>
            {
                Game1.season = (Season)((initialSeasonIndex + scopedSeasonIncr) % 4);
                Game1.setGraphicsForSeason();

                // for (var puffIndex = 0; puffIndex < amountOfSmokePuffs; puffIndex++)
                // {
                //     var puffPosition = GetRandom360degreeVector(scopedSeasonIncr * 96f);
                //     Utility.addSmokePuff(Game1.currentLocation, Game1.player.Position + puffPosition);
                // }
            }, (int)Math.Floor(animationDuration * (1.0f / (4.0f * amountOfSeasonLoops + 1.0f)) * seasonIncr));
        }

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
            xPeriodic = true,
            xPeriodicLoopTime = 1000f,
            xPeriodicRange = 4f,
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

    protected void SendUsageChatMessage()
    {
        Game1.Multiplayer.globalChatInfoMessageEvenInSinglePlayer(
            GetFeedbackMessageKey(),
            GetFeedbackMessageArgs()
        );
    }

    /// <summary>
    ///     Must be present as String/UI:Chat_XXXXX
    ///     This class will handle adding it to that asset automatically.
    /// </summary>
    protected string GetFeedbackMessageKey()
    {
        return $"{Mod.ModManifest.UniqueID}" +
               $"_TimeTotem" +
               $"_{Utility.capitalizeFirstLetter(GetTimeTotemIdentifier())}" +
               $"_Usage" +
               $"_Feedback";
    }

    /// <summary>
    ///     The actual value of the feedback message.
    ///     Do use the i18n utility inside if you override this.
    /// </summary>
    protected string GetFeedbackMessageValue()
    {
        return Helper.Translation.Get($"feedback-time-totem-{GetTimeTotemIdentifier()}-usage");
    }

    /// <summary>
    ///     Interpolation arguments for the message value associated with the key above.
    /// </summary>
    protected string[] GetFeedbackMessageArgs()
    {
        return Array.Empty<string>();
    }
}