using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;

namespace TimeLocked;

public static class TimeLocked
{
    // ReSharper disable once MemberCanBePrivate.Global
    public const string TimeTotemId = "Bioth.TimeTotem";

    private static Mod _mod;
    private static IModHelper _helper;
    private static ModConfig _config;

    private static bool _shouldAdvanceToNextDay;

    public static void Initialize(ModEntry withMod, IModHelper withHelper)
    {
        _helper = withHelper;
        _mod = withMod;
        _config = _helper.ReadConfig<ModConfig>();
    }

    public static void ToggleEnabled()
    {
        _config.EnableMod = !_config.EnableMod;
        _helper.WriteConfig(_config);

        _mod.Monitor.Log($"Mod Enabled: {_config.EnableMod}", LogLevel.Debug);

        if (_config.ShowMessage)
            Game1.addHUDMessage(new HUDMessage(
                _helper.Translation.Get("feedback-mod-" + (_config.EnableMod ? "en" : "dis") + "abled"),
                HUDMessage.achievement_type
            ));
    }

    public static void RegisterTimeTotemObject(AssetRequestedEventArgs e)
    {
        // NOTE: Stardew Valley requests Data/Objects only once, at the very beginning.
        //_mod.Monitor.Log($"OnAssetRequested {e.NameWithoutLocale}", LogLevel.Info);

        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Objects")) return;
        
        // Let's keep an eye on possible multiple registrations (Name != NameWithoutLocale)
        _mod.Monitor.Log($"Injecting {TimeTotemId} object into {e.Name}", LogLevel.Debug);

        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, ObjectData>().Data;

            var timeTotem = new ObjectData
            {
                Name = TimeTotemId,
                DisplayName = _helper.Translation.Get("time-totem-name"),
                Description = _helper.Translation.Get("time-totem-description"),
                Type = "Basic",
                CanBeGivenAsGift = false,
                CanBeTrashed = true,
                ExcludeFromFishingCollection = true,
                ExcludeFromShippingCollection = true,
                // Why not let the traveling cart sell some time totems "from time to time" ?
                ExcludeFromRandomSale = false
            };

            // Somehow, editing the Dictionary also edits the original `asset` object ?
            data[timeTotem.Name] = timeTotem;
        });
    }

    public static bool CanUseTimeTotemRightNow()
    {
        //
        // Rule: Prevent wasteful consumption of time totems.
        // Why: It's too easy to double tap by accident.
        //
        // …
        // 
        return !IsAlreadyAdvancingToNextDay()
               && Context.IsPlayerFree
               && Context.CanPlayerMove
               && Game1.player.CurrentItem != null
               && Game1.player.CurrentItem.ItemId == TimeTotemId;
    }

    public static void DoUseTimeTotemRightNow()
    {
        AuthorizeAdvancingToNextDay();

        Game1.player.reduceActiveItemByOne(); // or
        //Game1.player.removeFirstOfThisItemFromInventory(Game1.player.CurrentItem.ItemId);

        Game1.addHUDMessage(new HUDMessage(
            _helper.Translation.Get("feedback-time-totem-usage"),
            HUDMessage.achievement_type
        ));
    }

    public static bool IsAlreadyAdvancingToNextDay()
    {
        return _shouldAdvanceToNextDay || !_config.EnableMod;
    }

    public static void AuthorizeAdvancingToNextDay()
    {
        _shouldAdvanceToNextDay = true;
    }

    public static void LoopDayPerhaps()
    {
        if (!_config.EnableMod) return;
        
        // TBD: do we even need to check the year and the season here ?
        _mod.Monitor.Log($"Day was {Game1.dayOfMonth}th of {Game1.currentSeason}, year {Game1.year}", LogLevel.Info);
        if (Game1.dayOfMonth == 0 && Game1.year == 1 && Game1.currentSeason == "spring") return;
        
        if (_shouldAdvanceToNextDay)
        {
            _mod.Monitor.Log($"Advancing after {Utility.getDateString()}", LogLevel.Debug);
            _shouldAdvanceToNextDay = false;
            return;
        }

        _mod.Monitor.Log($"Repeating {Utility.getDateString()}", LogLevel.Debug);
        Game1.dayOfMonth--;
    }
}