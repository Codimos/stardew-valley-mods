using System;
using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Delegates;
using StardewValley.Triggers;
using TimeLocked.Character;
using TimeLocked.Object;
using TimeLocked.Shop;
using TimeLocked.Utils;
using xTile.ObjectModel;

namespace TimeLocked;

// Went with a static singleton 'cause everyone else was doing it.
// Still not sure why.  Perhaps easier mod interoperability ?
// It's pretty bad, since one could access it BEFORE it is Initialized(…) by our ModEntry.
// Other mods can use the WasInitialized() method, and call Initialize(…) themselves if needed. 
// https://stardewvalleywiki.com/Modding:Index
public static class TimeLocked
{
    private static string _worldHasAnyTimeTotemStateQueryId;

    private static IMod _mod;
    private static IModHelper _helper;
    private static ModConfig _config; // ReSharper disable thrice MemberCanBePrivate.Global because leave me alone

    public static string TimeTotemForwardId { get; private set; }
    public static string TimeTotemBackwardId { get; private set; }
    public static string TimeTotemRandomId { get; private set; }
    public static TimeTotem[] Totems { get; set; }
    public static string GroundhogShopId { get; private set; }

    public static Groundhog Groundhog { get; }
    public static GroundhogShop GroundhogShop { get; private set; }

    /// <summary>
    ///     We use our own RNG in order to leave the game's RNG unaffected.
    ///     We do use the same seed as the game's RNG.
    /// </summary>
    public static Random Random { get; private set; }

    public static void Initialize(IMod mod, IModHelper helper)
    {
        if (WasInitialized()) return;

        _helper = helper;
        _mod = mod;
        _config = _helper.ReadConfig<ModConfig>();

        Random = new Random((int)(Game1.startingGameSeed != null ? Game1.startingGameSeed : 42));

        TimeTotemForwardId = $"{_mod.ModManifest.UniqueID}_TimeTotemForward";
        TimeTotemBackwardId = $"{_mod.ModManifest.UniqueID}_TimeTotemBackward";
        TimeTotemRandomId = $"{_mod.ModManifest.UniqueID}_TimeTotemRandom";
        GroundhogShopId = $"{_mod.ModManifest.UniqueID}_GroundhogShop";
        _worldHasAnyTimeTotemStateQueryId = $"{_mod.ModManifest.UniqueID}_WORLD_HAS_ANY_TIME_TOTEM";

        // Those are not Object instances, more like mod addons, each adding a new Object type to the game.
        Totems = new TimeTotem[]
        {
            new TimeTotemRandom(_mod, _helper, TimeTotemRandomId),
            new TimeTotemForward(_mod, _helper, TimeTotemForwardId),
            new TimeTotemBackward(_mod, _helper, TimeTotemBackwardId)
        };

        // WiP:
        // - make the NPC open the Shop, like Krobus (we *could* hook ButtonPressed but OMG the waste)
        // - position the NPC safely in the backwoods (think SVE) → requires fastidious terrain analysis?
        // - add dialogue lines that are different on each cycle
        //Groundhog = new Groundhog(_mod, _helper, "Phil");

        // The shop in itself works, and its contents are connected to the CSV database.
        // We configure it in a spreadsheet, see extra/ for the LibreOffice file.
        GroundhogShop = new GroundhogShop(_mod, _helper, GroundhogShopId);

        _helper.Events.GameLoop.GameLaunched += GameLoop_GameLaunched;
        _helper.Events.Content.AssetRequested += Content_AssetRequested;
        _helper.Events.Input.ButtonPressed += Input_ButtonPressed;

        // Game1._newDayAfterFade() starts by raising "DayEnding", let's use that to loop.
        TriggerActionManager.RegisterAction(
            $"{_mod.ModManifest.UniqueID}_DayEnding",
            (string[] _, TriggerActionContext context, out string error) =>
            {
                error = "";
                if (context.Trigger != TriggerActionManager.trigger_dayEnding) return true;
                LoopDayPerhaps();
                return true;
            }
        );

        // LEGACY ; might still be useful to revert to this if the above action fails on some edge cases.
        // Harmony is pretty clever and useful, but I'd rather rely on exposed events if we can.
        // var harmony = new Harmony(_mod.ModManifest.UniqueID);
        // harmony.Patch(
        //     AccessTools.Method(typeof(Game1), "_newDayAfterFade"),
        //     new HarmonyMethod(typeof(TimeLocked), nameof(LoopDayPerhaps))
        // );
    }

    private static bool WasInitialized()
    {
        return _config != null;
    }

    private static void Content_AssetRequested(object sender, AssetRequestedEventArgs e)
    {
        RegisterObjectSprites(e);
        RegisterGroundhogShopTile(e);

        // Dump everything that is in Strings/UI ; log is in ~/.config/StardewValley/ErrorLogs/
        // This was handy to figure out the format of string interpolation used by Stardew internally.
        // Short answer:  Hello {0} !   (this differs from SMAPI's {{amount}})
        // if (!e.Name.IsEquivalentTo("Strings/UI")) return;
        // e.Edit(asset =>
        // {
        //     var data = asset.AsDictionary<string, string>().Data;
        //     foreach (var dataKey in data.Keys)
        //         _mod.Monitor.Log($"Strings/UI:{dataKey} = {data[dataKey]}");
        // });
    }

    private static void GameLoop_GameLaunched(object sender, GameLaunchedEventArgs e)
    {
        RegisterWorldHasTimeTotemStateQuery();
    }

    private static void Input_ButtonPressed(object sender, ButtonPressedEventArgs e)
    {
        HandleModToggleInput(e);
    }

    public static bool IsEnabled()
    {
        return _config.ModEnabled;
    }

    public static void ToggleEnabled()
    {
        _config.ModEnabled = !_config.ModEnabled;
        _helper.WriteConfig(_config);

        _mod.Monitor.Log(
            _helper.Translation.Get("feedback-mod-" + (_config.ModEnabled ? "en" : "dis") + "abled"),
            LogLevel.Info
        );

        if (_config.ShowOnOffMessage)
            Game1.addHUDMessage(new HUDMessage(
                _helper.Translation.Get("feedback-mod-" + (_config.ModEnabled ? "en" : "dis") + "abled"),
                HUDMessage.achievement_type
            ));
    }

    private static void HandleModToggleInput(ButtonPressedEventArgs e)
    {
        if (e.Button == _config.ToggleModKey) ToggleEnabled();
    }

    public static void RegisterObjectSprites(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo($"Mods/{_mod.ModManifest.UniqueID}/Objects/Texture")) return;
        e.LoadFromModFile<Texture2D>("assets/Objects.png", AssetLoadPriority.Medium);
    }

    /// <summary>
    ///     Register our own game state query about whether at least one time totem was found in the world, or not.
    ///     This one helps the groundhog shop know whether to offer the sale of a time totem or not.
    ///     https://stardewvalleywiki.com/Modding:Game_state_queries#Extensibility
    /// </summary>
    public static void RegisterWorldHasTimeTotemStateQuery()
    {
        GameStateQuery.Register(
            _worldHasAnyTimeTotemStateQueryId,
            (_, _) => IsThereAnyTimeTotemInWorldAlready()
        );
    }

    public static void RegisterGroundhogShopTile(AssetRequestedEventArgs e)
    {
        // Handy dev dump of all maps
        //if (e.Name.StartsWith("Maps/"))
        //    _mod.Monitor.Log($"Map asset requested: {e.Name}", LogLevel.Info);

        // This does nothing, because:
        // The OpenShop action MUST be on a Building layer, apparently.
        if (e.Name.IsEquivalentTo("Maps/Backwoods"))
            e.Edit(asset =>
            {
                var editor = asset.AsMap();
                var map = editor.Data;

                //_mod.Monitor.Log($"Layers available in Backwoods: {map.Layers}", LogLevel.Info);

                // var tile = GetTile(map, "Buildings", 25, 8);
                var tile = Space.GetTile(map, "Back", 25, 8);
                if (tile == null)
                {
                    _mod.Monitor.Log("Cannot find backwoods shop tile!", LogLevel.Warn);
                    return;
                }

                var prop = new PropertyValue($"OpenShop {GroundhogShopId}");
                tile.Properties["Action"] = prop;
            });

        // Experiment with a tile at Robin's (the little wood stack inside)
        if (e.Name.IsEquivalentTo("Maps/ScienceHouse"))
            e.Edit(asset =>
            {
                var editor = asset.AsMap();
                var map = editor.Data;

                var tile = Space.GetTile(map, "Buildings", 1, 18);
                if (tile == null)
                {
                    _mod.Monitor.Log("Cannot find shop's building tile!", LogLevel.Warn);
                    return;
                }

                tile.Properties["Action"] = new PropertyValue($"OpenShop {GroundhogShopId}");
            });

        // Wall on the right of the entrance.
        // TODO: this is not very roleplay, but it works for testing
        // TODO: this disappears after the house is upgraded !!
        if (e.Name.IsEquivalentTo("Maps/FarmHouse"))
            e.Edit(asset =>
            {
                var editor = asset.AsMap();
                var map = editor.Data;

                var tile = Space.GetTile(map, "Buildings", 4, 11);
                if (tile == null)
                {
                    _mod.Monitor.Log("Cannot find shop's farmhouse tile!", LogLevel.Warn);
                    return;
                }

                var prop = new PropertyValue($"OpenShop {GroundhogShopId}");
                tile.Properties["Action"] = prop;

                //_mod.Monitor.Log($"Added farmhouse shop tile: {prop}", LogLevel.Info);
            });
    }

    // I want proper CSV loading.  Had to hack a CSV reader like it's 1999.
    // > "The DLL cannot be loaded" if we use another lib ; am I building wrong?
    // using (var reader = new StreamReader(path))
    // using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
    // {
    //     var records = csv.GetRecords<TimeTotemShopDailyConfig>();
    //     _mod.Monitor.Log($"HAS READ CSV ({records.Count()} records)", LogLevel.Alert);
    // }

    public static TimeTotem GetTotemModById(string id)
    {
        return Totems.FirstOrDefault(totem => totem.Id == id);
    }

    public static bool IsThereAnyTimeTotemInWorldAlready()
    {
        return !Utility.ForEachItem(item => item.ItemId != TimeTotemForwardId
                                            || item.ItemId != TimeTotemBackwardId
                                            || item.ItemId != TimeTotemRandomId);
    }

    public static void LoopDayPerhaps()
    {
        // Rule: Consent first, obviously.
        if (!IsEnabled()) return;

        // Rule: Only the host should perform shenanigans with Time.  (Unsure how net sync works in this game.)
        if (!Game1.IsMasterGame) return;

        //_mod.Monitor.Log($"Day was {Utility.getDateString()}.", LogLevel.Info);

        // Skip the very first night, when a brand new game launches, before the first day.
        if (Game1.dayOfMonth == 0) return;

        foreach (var totem in Totems)
        {
            if (!totem.WasUsed()) continue;
            totem.ApplyEffect();
            totem.ResetUsageCount();
        }

        Game1.setGraphicsForSeason();

        // Well, then, let's loop this day like it's Groundhog Day (almost).
        // Note: the parent/calling implementation (Game1._newDayAfterFade) will start by incrementing this value.
        //_mod.Monitor.Log($"Repeating {Utility.getDateString()}.", LogLevel.Debug);
        Game1.dayOfMonth--;
    }
}