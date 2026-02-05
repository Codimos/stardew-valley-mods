using System;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;

namespace TimeLocked.Object;

public abstract class TimeTotem
{
    protected readonly IMod mod;
    protected readonly IModHelper helper;
    protected readonly string id;
    
    // protected bool wasUsed;
    protected int amountOfUsesThisCycle = 0;
    
    protected TimeTotem(
        IMod mod,
        IModHelper helper,
        string id // unique id without the (O) qualifier, eg: "Bioth.TimeLocked_TimeTotem"
    )
    {
        this.mod = mod;
        this.helper = helper;
        this.id = id;

        helper.Events.Content.AssetRequested += Content_AssetRequested;
        helper.Events.Input.ButtonPressed += Input_ButtonPressed;
        // helper.Events.GameLoop.GameLaunched += GameLoop_GameLaunched;
    }

    protected void Content_AssetRequested(object sender, AssetRequestedEventArgs e)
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
            DoUseTimeTotemRightNow();
            // TODO: suppress the button input
        }
    }

    protected ObjectData MakeObjectDataForTotem()
    {
        return new ObjectData
        {
            Name = id,
            Type = "Basic",
            CanBeGivenAsGift = false,
            CanBeTrashed = true,
            ExcludeFromRandomSale = true,
            ExcludeFromFishingCollection = true,
            ExcludeFromShippingCollection = true,
            Texture = $"Mods/{mod.ModManifest.UniqueID}/Objects/Texture",
            SpriteIndex = 0,
        };
    }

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
    }

    protected bool CanUseTimeTotemRightNow()
    {
        return Context.IsPlayerFree
               && Context.CanPlayerMove
               && Game1.player.CurrentItem != null
               && Game1.player.CurrentItem.ItemId == id;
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
            }, (int)Math.Floor(animationDuration * (1.0 / (4 * amountOfSeasonLoops + 1)) * seasonIncr));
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
        animatedSprite.CopyAppearanceFromItemId(id);

        Game1.Multiplayer.broadcastSprites(actor.currentLocation, animatedSprite);

        // ?
        // Utility.sparkleWithinArea(
        //     Utility.getRectangleCenteredAt(Game1.player.Position, 800), 256, Color.Magenta,
        //     100, 0, "");

        DelayedAction.playSoundAfterDelay("rainsound", animationDuration);
        DelayedAction.functionAfterDelay(() => { Game1.screenGlowOnce(Color.Chartreuse, false, maxAlpha: 0.7f); },
            animationDuration);

        // Nope: this uses translation keys from Stardew's Translation Domain ?
        // Game1.Multiplayer.broadcastGlobalMessage(
        //     translationKey: "feedback-time-totem-usage",
        //     onlyShowIfEmpty: false,
        //     location: null
        // );
        // Game1.Multiplayer.globalChatInfoMessage();
        // _mod.Helper.Multiplayer.SendMessage();

        //Utility.addSmokePuff();

        // TODO: fix for multi and for different totems
        Game1.chatBox.addInfoMessage(GetFeedbackMessage());

        // Game1.addHUDMessage(new HUDMessage(
        //     _helper.Translation.Get("feedback-time-totem-usage"),
        //     HUDMessage.achievement_type
        // ));

        //Game1.pauseThenMessage(2000, message);
    }

    protected abstract string GetFeedbackMessage();
}