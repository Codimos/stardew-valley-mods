using System;
using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using TimeLocked.Character;
using TimeLocked.Object;
using TimeLocked.Shop;
using xTile;
using xTile.Dimensions;
using xTile.ObjectModel;
using xTile.Tiles;

namespace TimeLocked;

// Went with a static singleton pattern 'cause everyone else was doing it.
// Still not sure why.  Perhaps easier mod interoperability ?
// It's pretty bad, since one can access it BEFORE it is Initialized(…) by our ModEntry.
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

    public static Groundhog Groundhog { get; private set; }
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

        // WiP: Cannot manage to make the NPC open the Shop, like Krobus
        //Groundhog = new Groundhog(_mod, _helper, "Phil");
        GroundhogShop = new GroundhogShop(_mod, _helper, GroundhogShopId);

        _helper.Events.GameLoop.GameLaunched += GameLoop_GameLaunched;
        _helper.Events.Content.AssetRequested += Content_AssetRequested;
        _helper.Events.Input.ButtonPressed += Input_ButtonPressed;
        
        // TODO: look into TriggerActionManager.Raise("DayEnding"); (maybe it'll suit us?)
        // Harmony is pretty clever and useful, but I'd rather rely on exposed events if we can.
        var harmony = new Harmony(_mod.ModManifest.UniqueID);
        harmony.Patch(
            AccessTools.Method(typeof(Game1), "_newDayAfterFade"),
            new HarmonyMethod(typeof(TimeLocked), nameof(LoopDayPerhaps))
        );
    }

    private static bool WasInitialized()
    {
        return _config != null;
    }

    private static void Content_AssetRequested(object sender, AssetRequestedEventArgs e)
    {
        RegisterObjectSprites(e);
        RegisterGroundhogShopTile(e);
        
        // Dump everything in Strings/UI ; log is in ~/.config/StardewValley/ErrorLogs/
        // Twas handy to figure out the format of string interpolation used by Stardew internally.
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
                var tile = GetTile(map, "Back", 25, 8);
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

                var tile = GetTile(map, "Buildings", 1, 18);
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

                var tile = GetTile(map, "Buildings", 4, 11);
                if (tile == null)
                {
                    _mod.Monitor.Log("Cannot find shop's farmhouse tile!", LogLevel.Warn);
                    return;
                }
        
                var prop = new PropertyValue($"OpenShop {GroundhogShopId}");
                tile.Properties["Action"] = prop;
        
                //_mod.Monitor.Log($"Added farmhouse shop tile: {prop}", LogLevel.Info);
            });
        
        // TEST HEDGEHOG
        // if (e.Name.IsEquivalentTo("Maps/FarmHouse"))
        //     e.Edit(asset =>
        //     {
        //         var map = asset.AsMap().Data;
        //
        //         var tile = GetTile(map, "Buildings", 7, 3);
        //         if (tile == null)
        //         {
        //             _mod.Monitor.Log("Cannot find shop's farmhouse 2 tile!", LogLevel.Warn);
        //             return;
        //         }
        //
        //         var prop = new PropertyValue($"OpenShop {GroundhogShopId}");
        //         tile.Properties["Action"] = prop;
        //
        //         //_mod.Monitor.Log($"Added farmhouse shop tile: {prop}", LogLevel.Info);
        //     });
    }

    // I want proper CSV loading.  Had to hack a CSV reader like it's 1999.
    // > "The DLL cannot be loaded" if we use another lib ; am I building wrong?
    // using (var reader = new StreamReader(path))
    // using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
    // {
    //     var records = csv.GetRecords<TimeTotemShopDailyConfig>();
    //     _mod.Monitor.Log($"HAS READ CSV ({records.Count()} records)", LogLevel.Alert);
    // }

    /// <summary>Get a tile from the map.</summary>
    /// <param name="map">The map instance.</param>
    /// <param name="layerName">The name of the layer from which to get a tile.</param>
    /// <param name="tileX">The X position measured in tiles.</param>
    /// <param name="tileY">The Y position measured in tiles.</param>
    /// <returns>Returns the tile if found, else <c>null</c>.</returns>
    private static Tile GetTile(Map map, string layerName, int tileX, int tileY)
    {
        var layer = map.GetLayer(layerName);
        var pixelPosition = new Location(tileX * Game1.tileSize, tileY * Game1.tileSize);

        return layer.PickTile(pixelPosition, Game1.viewport.Size);
    }

    public static TimeTotem GetTotemById(string id)
    {
        return Totems.FirstOrDefault(totem => totem.Id == id);
    }

    // private static Vector2 GetRandom360degreeVector(float scale = 1.0f)
    // {
    //     var vector2 = Vector2.Transform(
    //         new Vector2(0.0f, -1f),
    //         Matrix.CreateRotationZ((float)Utility.getRandomDouble(0.0, Math.Tau, _random))
    //     );
    //     vector2.Normalize();
    //     return vector2 * scale;
    // }

    public static bool IsThereAnyTimeTotemInWorldAlready()
    {
        return !Utility.ForEachItem(item => (
            item.ItemId != TimeTotemForwardId
            || item.ItemId != TimeTotemBackwardId
            || item.ItemId != TimeTotemRandomId
        ));
    }

    public static void LoopDayPerhaps()
    {
        if (!IsEnabled()) return;

        if (!Game1.IsMasterGame) return;

        //_mod.Monitor.Log($"Day was {Utility.getDateString()}.", LogLevel.Info);

        // Skip the very first night, when a brand new game launches, before the first day.
        if (Game1.dayOfMonth == 0) return;

        foreach (var totem in Totems)
        {
            if (!totem.WasUsed()) continue;
            totem.ApplyEffect();
        }

        foreach (var totem in Totems) totem.ResetUsageCount();
        
        Game1.setGraphicsForSeason();
        
        // Well, then, let's loop this day like it's Groundhog day (almost).
        // Note: the parent implementation of _newDay will start by incrementing this value.
        //_mod.Monitor.Log($"Repeating {Utility.getDateString()}.", LogLevel.Debug);
        Game1.dayOfMonth--;
    }

    /// <summary>
    /// Make sure the inout parameters are in their allowed/meaningful range.
    /// Note: Going back before the first day loops back to winter year 1.
    /// </summary>
    /// <param name="day">Negative and/or arbitrary large values are allowed.</param>
    /// <param name="season">Negative and/or arbitrary large values are allowed.</param>
    /// <param name="year">Negative and/or arbitrary large values are allowed.</param>
    public static void NormalizeDate(ref int day, ref int season, ref int year)
    {
        // In C#:  -7 % 4 == -3
        season += Math.DivRem(day - 1, 28, out day);
        // … so we patch DivRem to our needs (-7 % 4 == 1)
        if (day < 0)
        {
            day += 28;
            season--;
        }

        day++; // go back to 1-indexed days

        year += Math.DivRem(season, 4, out season);
        if (season < 0)
        {
            season += 4;
            year--;
        }

        // Feature: quickly go to year 2 by going backward the first day, then forward.
        if (year < 1) year = 1; // also, don't let stardew explode on negative years
    }

    /// <summary>
    ///     Relative warp in time, using offsets from current day.
    ///     Allows negative and arbitrary large values for each of its parameters.
    ///     Will not go back before the first day.  Instead, it will loop back from the winter of year 1.
    ///     It allows a quick 2-step warp to the second year, from day one, which is nice.
    /// </summary>
    /// <param name="days"></param>
    /// <param name="seasons"></param>
    /// <param name="years"></param>
    public static void WarpInTime(int days = 0, int seasons = 0, int years = 0)
    {
        var day = Game1.dayOfMonth + days;
        var season = Game1.seasonIndex + seasons;
        var year = Game1.year + years;

        NormalizeDate(ref day, ref season, ref year);

        Game1.dayOfMonth = day;
        Game1.season = (Season)season;
        Game1.year = year;
    }
}