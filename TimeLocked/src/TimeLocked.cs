using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.GameData.Shops;
using TimeLocked.Object;
using xTile;
using xTile.Dimensions;
using xTile.ObjectModel;
using xTile.Tiles;

namespace TimeLocked;

internal class TimeTotemShopItemsConfig
{
    public string SoldItemId { get; set; } = "(O)771"; // fiber
    public int SoldItemQuantity { get; set; } = 1;

    public string RequestedItemId { get; set; } = "(O)771"; // fiber
    public int RequestedItemQuantity { get; set; } = 10;

    /// <summary>
    ///     Described in the SMAPI DSL of Conditions.
    /// </summary>
    /// <remarks>
    ///     We DO NOT check this field for valid syntax.
    ///     You can probably break this mod with an improper condition.
    /// </remarks>
    /// <example>DAY_OF_MONTH 5, SEASON spring</example>
    public string Condition { get; set; } = "";
}

// Went with a static singleton pattern 'cause everyone else was doing it.
// Still not sure why.  Perhaps easier mod interoperability ?
// It's pretty bad, since one can access it BEFORE it is Initialized(…) by our ModEntry.
// Other mods can use the WasInitialized() method, and call Initialize(…) themselves if needed. 
// https://stardewvalleywiki.com/Modding:Index
public static class TimeLocked
{
    private static TimeTotem[] _totems;

    private static string _groundhogShopId;
    private static string _worldHasAnyTimeTotemStateQueryId;

    private static IMod _mod;
    private static IModHelper _helper;
    private static ModConfig _config;

    // ReSharper disable thrice MemberCanBePrivate.Global because leave me alone
    public static string TimeTotemForwardId { get; private set; }
    public static string TimeTotemBackwardId { get; private set; }
    public static string TimeTotemRandomId { get; private set; }

    /// <summary>
    ///     We use our own RNG in order to leave the game's RNG unaffected.
    ///     We do use the same seed as the game's RNG.
    /// </summary>
    public static Random Random { get; private set; }

    public static void Initialize(IMod forMod, IModHelper helper)
    {
        if (WasInitialized()) return;
        
        _helper = helper;
        _mod = forMod;
        _config = _helper.ReadConfig<ModConfig>();
        Random = new Random((int)(Game1.startingGameSeed != null ? Game1.startingGameSeed : 42));

        _groundhogShopId = $"{_mod.ModManifest.UniqueID}_GroundhogShop";
        _worldHasAnyTimeTotemStateQueryId = $"{_mod.ModManifest.UniqueID}_WORLD_HAS_ANY_TIME_TOTEM";
        
        TimeTotemForwardId = $"{_mod.ModManifest.UniqueID}_TimeTotemForward";
        TimeTotemBackwardId = $"{_mod.ModManifest.UniqueID}_TimeTotemBackward";
        TimeTotemRandomId = $"{_mod.ModManifest.UniqueID}_TimeTotemRandom";

        _totems = new TimeTotem[]
        {
            new TimeTotemBackward(_mod, _helper, TimeTotemBackwardId),
            new TimeTotemForward(_mod, _helper, TimeTotemForwardId),
            new TimeTotemRandom(_mod, _helper, TimeTotemRandomId)
        };

        _helper.Events.Content.AssetRequested += Content_AssetRequested;
        _helper.Events.GameLoop.GameLaunched += GameLoop_GameLaunched;
    }

    private static bool WasInitialized()
    {
        return _config != null;
    }
    
    private static void Content_AssetRequested(object sender, AssetRequestedEventArgs e)
    {
        RegisterObjectSprites(e);
        RegisterGroundhogShop(e);
        RegisterGroundhogShopTile(e);
    }

    private static void GameLoop_GameLaunched(object sender, GameLaunchedEventArgs e)
    {
        RegisterWorldHasTimeTotemStateQuery();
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
            (_, _) => IsThereTimeTotemInWorldAlready()
        );
    }

    // TODO: move the Shop to its own class, like Totems
    public static void RegisterGroundhogShop(AssetRequestedEventArgs e)
    {
        // NOTE: Stardew Valley requests Data/Objects only once, at the very beginning.
        //_mod.Monitor.Log($"OnAssetRequested {e.NameWithoutLocale}", LogLevel.Info);

        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Shops")) return;

        // Let's keep an eye on possible multiple registrations (Name != NameWithoutLocale)
        //_mod.Monitor.Log($"Injecting Groundhog Shop into {e.Name}", LogLevel.Debug);

        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, ShopData>().Data;

            var packOfShopItems = GetGroundhogShopItems();

            var groundhogShopItems = new List<ShopItemData>();

            // Configured shop items
            var shopItemIndex = 1;
            foreach (var shopItem in packOfShopItems)
                groundhogShopItems.Add(new ShopItemData
                {
                    Id = $"{_groundhogShopId}_{shopItemIndex++}_{shopItem.RequestedItemId}",
                    ItemId = "(O)" + TimeTotemForwardId,
                    // MaxItems = 1,
                    // MinStack = 0,
                    // MaxStack = 0,
                    // Quality = 0,
                    // ObjectInternalName = null,
                    // ObjectDisplayName = null,
                    // ObjectColor = null,
                    // ToolUpgradeLevel = 0,
                    // IsRecipe = false,
                    // StackModifiers = null,
                    // StackModifierMode = QuantityModifier.QuantityModifierMode.Stack,
                    // QualityModifiers = null,
                    // QualityModifierMode = QuantityModifier.QuantityModifierMode.Stack,
                    // ModData = null,
                    // PerItemCondition = null,
                    Condition = shopItem.Condition,
                    // $"DAY_OF_MONTH {shopItem.Day}, SEASON {shopItem.Season}, !{WorldHasTimeTotemStateQueryId}",
                    // ActionsOnPurchase = null,
                    // CustomFields = null,
                    TradeItemId = shopItem.RequestedItemId,
                    TradeItemAmount = shopItem.RequestedItemQuantity,
                    AvailableStock = 1,
                    AvailableStockLimit = LimitedStockMode.Global
                    // AvoidRepeat = false,
                    // IgnoreShopPriceModifiers = false,
                    // PriceModifiers = null,
                    // PriceModifierMode = QuantityModifier.QuantityModifierMode.Stack,
                });

            // Extra, custom time shop items with special conditions (TODO: remove from here, put into CSV)
            groundhogShopItems.Add(new ShopItemData
            {
                Id = $"{_groundhogShopId}_GreenRain",
                ItemId = "(O)" + TimeTotemForwardId,
                // RandomItemId = null,
                MaxItems = 1,
                // MinStack = 0,
                // MaxStack = 0,
                // Quality = 0,
                // ObjectInternalName = null,
                // ObjectDisplayName = null,
                // ObjectColor = null,
                // ToolUpgradeLevel = 0,
                // IsRecipe = false,
                // StackModifiers = null,
                // StackModifierMode = QuantityModifier.QuantityModifierMode.Stack,
                // QualityModifiers = null,
                // QualityModifierMode = QuantityModifier.QuantityModifierMode.Stack,
                // ModData = null,
                // PerItemCondition = null,
                Condition = "WEATHER Here GreenRain",
                // ActionsOnPurchase = null,
                // CustomFields = null,
                TradeItemId = "(O)MossySeed",
                TradeItemAmount = 12,
                // Price = 0,
                // ApplyProfitMargins = null,
                AvailableStock = 1,
                AvailableStockLimit = LimitedStockMode.Global
                // AvoidRepeat = false,
                // UseObjectDataPrice = false,
                // IgnoreShopPriceModifiers = false,
                // PriceModifiers = null,
                // PriceModifierMode = QuantityModifier.QuantityModifierMode.Stack,
                // AvailableStockModifiers = null,
                // AvailableStockModifierMode = QuantityModifier.QuantityModifierMode.Stack
            });

            data[_groundhogShopId] = new ShopData
            {
                Items = groundhogShopItems
                // StackSizeVisibility = null,
                // OpenSound = null,
                // PurchaseSound = null,
                // PurchaseRepeatSound = null,
                // PriceModifiers = null,
                // PriceModifierMode = QuantityModifier.QuantityModifierMode.Stack,
                // Owners = null,
                // VisualTheme = null,
                // SalableItemTags = null,
                // CustomFields = null,
            };
        });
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
                    _mod.Monitor.Log("Cannot find shop tile!", LogLevel.Warn);
                    return;
                }

                var prop = new PropertyValue($"OpenShop {_groundhogShopId}");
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

                tile.Properties["Action"] = new PropertyValue($"OpenShop {_groundhogShopId}");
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

                var prop = new PropertyValue($"OpenShop {_groundhogShopId}");
                tile.Properties["Action"] = prop;

                //_mod.Monitor.Log($"Added farmhouse shop tile: {prop}", LogLevel.Debug);
            });
    }

    private static List<TimeTotemShopItemsConfig> GetGroundhogShopItems()
    {
        // TODO: put this data into an Asset to let other mods edit it

        var csvPath = PathUtilities.NormalizePath(
            _mod.Helper.DirectoryPath + "/" + "assets" + "/" + "groundhog_shop_items.csv"
        );

        var shopItems = new List<TimeTotemShopItemsConfig>();
        var shopItem = new TimeTotemShopItemsConfig();

        var csvData = ReadCsvFile(csvPath);
        var csvLine = 2;

        foreach (var csvDatum in csvData)
        {
            shopItem.Condition = csvDatum["Condition"];
            shopItem.SoldItemId = csvDatum["SoldItemId"];
            shopItem.SoldItemQuantity = ParseInt("SoldItemQuantity", csvDatum, csvLine, 1);
            shopItem.RequestedItemId = csvDatum["RequestedItemId"];
            shopItem.RequestedItemQuantity = ParseInt("RequestedItemQuantity", csvDatum, csvLine, 1);

            csvLine++;
        }

        shopItems.Add(shopItem);

        // using (var parser = new TextFieldParser(path))
        // {
        //     parser.TextFieldType = FieldType.Delimited;
        //     parser.SetDelimiters(",");
        //     var rowIndex = -1;
        //     while (!parser.EndOfData)
        //     {
        //         rowIndex++;
        //
        //         var fields = parser.ReadFields();
        //
        //         if (rowIndex == 0)
        //             continue; // skip the first row, it's headers
        //
        //         if (fields == null)
        //             continue; // skip empty lines
        //
        //         var datum = new TimeTotemShopItemsConfig();
        //         var fieldIndex = 0;
        //         foreach (var field in fields)
        //         {
        //             // OH MY GOD WHY (I can't use a C# lib for CSV, and JSON is JuSt hOrrible Nonsense)
        //             switch (fieldIndex)
        //             {
        //                 case 0:
        //                     var quantity = 13;
        //                     var quantityOk = int.TryParse(field, out quantity);
        //                     datum.RequestedItemQuantity = quantity;
        //                     // datum.Season = field;
        //                     break;
        //                 case 1:
        //                     datum.RequestedItemId = field;
        //                     // var day = 0;
        //                     // var dayOk = int.TryParse(field, out day);
        //                     // datum.Day = day;
        //                     break;
        //                 case 2:
        //                     datum.Condition = field;
        //                     break;
        //                 case 3:
        //                     break;
        //             }
        //
        //             fieldIndex++;
        //         }
        //
        //         //_mod.Monitor.Log($"CSV Row #{rowIndex}: {datum.Season} {datum.Day}  {datum.RequestedItemQuantity}  {datum.RequestedItemId}", LogLevel.Info);
        //         shopItems.Add(datum);
        //     }
        // }

        return shopItems;

        int ParseInt(string key, Dictionary<string, string> datum, int line, int defaultValue)
        {
            var intOk = int.TryParse(datum[key], out var parsedInt);
            if (intOk) return parsedInt;

            _mod.Monitor.Log(
                $"Invalid {key} in the CSV at line {csvLine} in {csvPath}",
                LogLevel.Warn
            );
            return defaultValue;
        }
    }

    // I want proper CSV loading.
    // > "The DLL cannot be loaded" if we use another lib ; am I building wrong?
    // using (var reader = new StreamReader(path))
    // using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
    // {
    //     var records = csv.GetRecords<TimeTotemShopDailyConfig>();
    //     _mod.Monitor.Log($"HAS READ CSV ({records.Count()} records)", LogLevel.Alert);
    // }

    /// <summary>
    ///     Homemade CSV parser with a lot of drawbacks and issues.
    ///     But I could not manage to load a proper, external (nuget) CSV reader solution into this mod.
    ///     Also, JSON SUCKS HARD as a configuration format.  It was never meant to be read/written by humans.
    /// </summary>
    /// <param name="filePath"></param>
    /// <param name="delimiter"></param>
    /// <returns></returns>
    private static List<Dictionary<string, string>> ReadCsvFile(string filePath, string delimiter = ",")
    {
        var data = new List<Dictionary<string, string>>();

        if (!File.Exists(filePath)) return null;

        using (var parser = new TextFieldParser(filePath))
        {
            parser.SetDelimiters(delimiter);

            var wasHeadersParsed = false;
            var headers = new Dictionary<int, string>();

            while (!parser.EndOfData)
            {
                var rowFields = parser.ReadFields();
                if (rowFields == null) continue;

                if (!wasHeadersParsed)
                {
                    for (var i = 0; i < rowFields.Length; i++) headers[i] = rowFields[i];
                    wasHeadersParsed = true;
                    continue;
                }

                var datum = new Dictionary<string, string>();
                for (var i = 0; i < rowFields.Length; i++) datum[headers[i]] = rowFields[i];
                data.Add(datum);
            }
        }

        return data;
    }

    // public static IEnumerable<T> ReadCsvFile<T>(string fileFullPath, string delimiter = ",") where T : new()
    // {
    //     if (!File.Exists(fileFullPath))
    //     {
    //         return null;
    //     }
    //
    //     var list = new List<T>();
    //     var csvFields = GetAllFieldOfClass<T>();
    //     var fieldDict = new Dictionary<int, MemberInfo>();
    //
    //     using (TextFieldParser parser = new TextFieldParser(fileFullPath))
    //     {
    //         parser.SetDelimiters(delimiter);
    //
    //         bool headerParsed = false;
    //
    //         while (!parser.EndOfData)
    //         {
    //             string[] rowFields = parser.ReadFields();
    //             if (!headerParsed)
    //             {
    //                 for (int i = 0; i < rowFields.Length; i++)
    //                 {
    //                     // First row shall be the header!
    //                     var csvField = csvFields.Where(f => f.Name == rowFields[i]).FirstOrDefault();
    //                     if (csvField != null)
    //                     {
    //                         fieldDict.Add(i, csvField);
    //                     }
    //                 }
    //                 headerParsed = true;
    //             }
    //             else
    //             {
    //                 T newObj = new T();
    //                 for (int i = 0; i < rowFields.Length; i++)
    //                 {
    //                     var csvFied = fieldDict[i];
    //                     var record = rowFields[i];
    //
    //                     if (csvFied is FieldInfo)
    //                     {
    //                         ((FieldInfo)csvFied).SetValue(newObj, record);
    //                     }
    //                     else if (csvFied is PropertyInfo)
    //                     {
    //                         var pi = (PropertyInfo)csvFied;
    //                         pi.SetValue(newObj, Convert.ChangeType(record, pi.PropertyType), null);
    //                     }
    //                     else
    //                     {
    //                         throw new Exception("Unhandled case.");
    //                     }
    //                 }
    //                 if (newObj != null)
    //                 {
    //                     list.Add(newObj);
    //                 }
    //             }
    //         }
    //     }
    //     return list;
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

    // private static Vector2 GetRandom360degreeVector(float scale = 1.0f)
    // {
    //     var vector2 = Vector2.Transform(
    //         new Vector2(0.0f, -1f),
    //         Matrix.CreateRotationZ((float)Utility.getRandomDouble(0.0, Math.Tau, _random))
    //     );
    //     vector2.Normalize();
    //     return vector2 * scale;
    // }

    // public static bool CanInteractWithGroundhogRightNow()
    // {
    //     var clickedTile = _helper.Input.GetCursorPosition().GrabTile;
    //
    //     _mod.Monitor.Log($"Clicked on {clickedTile}", LogLevel.Info);
    //
    //     //check if there is a tile property on Buildings layer
    //     //IPropertyCollection tileProperty = TileUtility.GetTileProperty(Game1.currentLocation, "Buildings", clickedTile);
    //
    //     return true;
    // }

    // public static bool CanOpenGroundhogShopRightNow()
    // {
    //     return !IsAlreadyAdvancingToNextDay()
    //            && CanInteractWithGroundhogRightNow()
    //            && Context.IsPlayerFree
    //            && Context.CanPlayerMove
    //            && Game1.player.CurrentItem == null;
    // }

    // public static void DoOpenGroundhogShopRightNow()
    // {
    //     // if (ShopManager.ItemShops.ContainsKey(shopName))
    //     // {
    //     //     this.Helper.Input.Suppress(e.Button);
    //     //     ShopManager.ItemShops[shopName].DisplayShop();
    //     // }
    // }

    public static bool IsThereTimeTotemInWorldAlready()
    {
        // TODO: fix me
        return !Utility.ForEachItem(item => item.ItemId != TimeTotemForwardId);
    }

    // public static bool IsAlreadyAdvancingToNextDay()
    // {
    //     //return false;
    //     // return _shouldAdvanceToNextDay || !_config.EnableMod;
    // }

    // public static void AuthorizeAdvancingToNextDay()
    // {
    //     _shouldAdvanceToNextDay = true;
    // }

    // public static void DenyAdvancingToNextDay()
    // {
    //     _shouldAdvanceToNextDay = false;
    // }

    // public static bool ShouldAdvanceToNextDay()
    // {
    //     return _shouldAdvanceToNextDay;
    // }

    public static void LoopDayPerhaps()
    {
        if (!_config.ModEnabled) return;

        //_mod.Monitor.Log($"Day was {Utility.getDateString()}.", LogLevel.Info);

        // Skip the very first night, when a brand new game launches, before the first day.
        if (Game1.dayOfMonth == 0) return;

        foreach (var totem in _totems)
        {
            if (!totem.WasUsed()) continue;
            totem.ApplyEffect();
        }

        foreach (var totem in _totems) totem.ResetUsageCount();

        // Well, then, let's loop this day like it's Groundhog day (almost).
        //_mod.Monitor.Log($"Repeating {Utility.getDateString()}.", LogLevel.Debug);
        Game1.dayOfMonth--;
    }

    // ReSharper disable once MemberCanBePrivate.Global because we do want to expose it.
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
        if (year < 1) year = 1; // also doesn't let stardew explode on negative years
    }

    /// <summary>
    /// Relative warp in time, using offsets from current day.
    /// Allows negative and arbitrary large values for each of its parameters.
    /// Will not go back before the first day.  Instead, it will loop back from the winter of year 1.
    /// It allows a quick 2-step warp to the second year, from day one, which is nice.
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