using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;

namespace TimeLocked;

public static class TimeLocked
{
    public const string TimeTotemId = "Bioth.TimeTotem";

    private static ModEntry _mod;
    private static IModHelper _helper;
    private static ModConfig _config;

    private static bool _shouldAdvanceToNextDay = false;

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
        _mod.Monitor.Log($"Mod Enabled: {_config.EnableMod}");
        if (_config.ShowMessage)
            Game1.addHUDMessage(new HUDMessage(
                string.Format(_helper.Translation.Get("mod-enabled-x"), _config.EnableMod),
                HUDMessage.achievement_type
            ));
    }

    public static void AddTimeTotemObject(AssetRequestedEventArgs e)
    {
        // NOTE: Stardew Valley requests Data/Objects only once, at the very beginning.
        //_mod.Monitor.Log($"OnAssetRequested {e.NameWithoutLocale}", LogLevel.Info);
        
        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Objects")) return;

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

    public static void AuthorizeAdvancingToNextDay()
    {
        _shouldAdvanceToNextDay = true;
    }

    public static void LoopDayPerhaps()
    {
        if (!_config.EnableMod) return;
        // TBD: do we even need to check the year and the season here ?
        if (Game1.dayOfMonth == 0 && Game1.year == 1 && Game1.currentSeason == "spring") return;
        if (_shouldAdvanceToNextDay)
        {
            _shouldAdvanceToNextDay = false;
            return;
        }
            
        _mod.Monitor.Log($"Repeating {Utility.getDateString()}");
        Game1.dayOfMonth--;
    }
}