using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;

namespace TimeLocked.Object;

[SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
public abstract class TimeTotem
{
    protected readonly IModHelper Helper;
    protected readonly string Id;
    protected readonly IMod Mod;

    protected int amountOfUsesThisCycle;

    protected TimeTotem(
        IMod mod,
        IModHelper helper,
        string id // unique id without the (O) qualifier, eg: "Bioth.TimeLocked_TimeTotem"
    )
    {
        this.Mod = mod;
        this.Helper = helper;
        this.Id = id;

        helper.Events.Content.AssetRequested += Content_AssetRequested;
        helper.Events.Input.ButtonPressed += Input_ButtonPressed;
    }

    protected void Content_AssetRequested(object sender, AssetRequestedEventArgs e)
    {
        RegisterAsObject(e);
        RegisterMessages(e);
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

    protected void RegisterMessages(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Strings/UI")) return;

        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, string>().Data;
            // See StardewValley.Game1:1050 that determines usage of Strings/UI:Chat_XXXXX
            data[$"Chat_{GetFeedbackMessageKey()}"] = GetFeedbackMessageValue();
        });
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

    // protected ObjectData PreConfigureObjectData(ObjectData totem)
    // {
    //     totem.DisplayName = helper.Translation.Get($"time-totem-{GetTimeTotemIdentifier()}-name");
    //     totem.Description = helper.Translation.Get($"time-totem-{GetTimeTotemIdentifier()}-description");
    //     return totem;
    // }

    protected abstract ObjectData ConfigureObjectData(ObjectData totem);


    public abstract void ApplyEffect();

    public bool WasUsed()
    {
        return amountOfUsesThisCycle > 0;
    }

    public void ResetUsageCount()
    {
        amountOfUsesThisCycle = 0;
    }

    protected void MarkAsUsed()
    {
        amountOfUsesThisCycle++;
    }

    protected void Consume()
    {
        Game1.player.reduceActiveItemByOne();
    }

    protected void DoUseTimeTotemRightNow()
    {
        MarkAsUsed();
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

        //Game1.Multiplayer.globalChatInfoMessageEvenInSinglePlayer();

        // ?
        // Utility.sparkleWithinArea(
        //     Utility.getRectangleCenteredAt(Game1.player.Position, 800), 256, Color.Magenta,
        //     100, 0, "");

        DelayedAction.playSoundAfterDelay("rainsound", animationDuration);
        DelayedAction.functionAfterDelay(
            () => { Game1.screenGlowOnce(Color.Chartreuse, false, maxAlpha: 0.7f); },
            animationDuration
        );

        // Game1.addHUDMessage(new HUDMessage(
        //     _helper.Translation.Get("feedback-time-totem-usage"),
        //     HUDMessage.achievement_type
        // ));

        //Game1.pauseThenMessage(2000, message);
    }

    protected void SendUsageChatMessage()
    {
        Game1.Multiplayer.globalChatInfoMessageEvenInSinglePlayer(
            GetFeedbackMessageKey(),
            GetFeedbackMessageArgs()
        );
    }

    /// <summary>
    ///     Override this to provide an identifier that identifies this totem amongst others.
    ///     A single word, lowercase.
    /// </summary>
    protected abstract string GetTimeTotemIdentifier();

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