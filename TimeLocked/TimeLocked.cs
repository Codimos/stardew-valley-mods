using System.Collections.Generic;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;
using xTile;
using xTile.Dimensions;
using xTile.ObjectModel;
using xTile.Tiles;

namespace TimeLocked;

internal class TimeTotemShopDailyConfig
{
    public int Day { get; set; }
    public string Season { get; set; } = "spring";
    public string RequestedItemId { get; set; } = "(O)771"; // fiber
    public int RequestedItemQuantity { get; set; } = 12;
}

// https://stardewvalleywiki.com/Modding:Index
public static class TimeLocked
{
    // ReSharper disable twice MemberCanBePrivate.Global
    public const string TimeTotemId = "Bioth.TimeLocked_TimeTotem";
    public const string GroundhogShopId = "Bioth.TimeLocked_GroundhogShop";
    public const string WorldHasTimeTotemStateQueryId = "Bioth.TimeLocked_WorldHasTimeTotem";

    private static Mod _mod;
    private static IModHelper _helper;
    private static ModConfig _config;

    // FIXME: remove this, use Host mail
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

    public static void RegisterObjectSprites(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Mods/Bioth.TimeLocked/Objects")) return;
        e.LoadFromModFile<Texture2D>("assets/Objects.png", AssetLoadPriority.Medium);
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
                // Category = 0,
                // Price = 0,
                Texture = "Mods/" + "Bioth.TimeLocked" + "/" + "Objects",
                SpriteIndex = 0,
                // ColorOverlayFromNextIndex = false,
                // Edibility = -300,
                // IsDrink = false,
                // Buffs = null,
                // GeodeDropsDefaultItems = false,
                // GeodeDrops = null,
                // ArtifactSpotChances = null,
                CanBeGivenAsGift = false,
                CanBeTrashed = true,
                ExcludeFromFishingCollection = true,
                ExcludeFromShippingCollection = true,
                ExcludeFromRandomSale = true
                // ContextTags = null,
                // CustomFields = null,
            };

            // Somehow, editing the Dictionary also edits the original `asset` object ?
            data[timeTotem.Name] = timeTotem;
        });
    }

    /// <summary>
    ///     Register our own game state query about whether at least one time totem was found in the world, or not.
    ///     This one helps the groundhog shop know whether to offer the sale of a time totem or not.
    ///     https://stardewvalleywiki.com/Modding:Game_state_queries#Extensibility
    /// </summary>
    public static void RegisterWorldHasTimeTotemStateQuery()
    {
        GameStateQuery.Register(
            WorldHasTimeTotemStateQueryId,
            (query, context) => IsTodaysTimeTotemInWorldAlready()
        );
    }

    public static void RegisterGroundhogShop(AssetRequestedEventArgs e)
    {
        // NOTE: Stardew Valley requests Data/Objects only once, at the very beginning.
        //_mod.Monitor.Log($"OnAssetRequested {e.NameWithoutLocale}", LogLevel.Info);

        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Shops")) return;

        // Let's keep an eye on possible multiple registrations (Name != NameWithoutLocale)
        _mod.Monitor.Log($"Injecting Groundhog Shop into {e.Name}", LogLevel.Debug);

        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, ShopData>().Data;

            var dailyShopItems = GetGroundhogShopDailyItems();

            var shopItemDatas = new List<ShopItemData>();

            // Daily time shop items
            foreach (var shopItem in dailyShopItems)
                shopItemDatas.Add(new ShopItemData
                {
                    Id = $"{GroundhogShopId}_{shopItem.Season}_{shopItem.Day}_{shopItem.RequestedItemId}",
                    ItemId = "(O)" + TimeTotemId,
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
                    Condition =
                        $"DAY_OF_MONTH {shopItem.Day}, SEASON {shopItem.Season}, !{WorldHasTimeTotemStateQueryId}",
                    // ActionsOnPurchase = null,
                    // CustomFields = null,
                    TradeItemId = shopItem.RequestedItemId,
                    TradeItemAmount = shopItem.RequestedItemQuantity,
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

            // Extra, custom time shop items with special conditions
            shopItemDatas.Add(new ShopItemData
            {
                Id = $"{GroundhogShopId}_GreenRain",
                ItemId = "(O)" + TimeTotemId,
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
                Condition = $"WEATHER Here GreenRain, !{WorldHasTimeTotemStateQueryId}",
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

            var groundhogShop = new ShopData
            {
                Items = shopItemDatas
                // Currency = 0,
                // StackSizeVisibility = null,
                // OpenSound = null,
                // PurchaseSound = null,
                // PurchaseRepeatSound = null,
                // ApplyProfitMargins = null,
                // PriceModifiers = null,
                // PriceModifierMode = QuantityModifier.QuantityModifierMode.Stack,
                // Owners = null,
                // VisualTheme = null,
                // SalableItemTags = null,
                // CustomFields = null,
            };

            data[GroundhogShopId] = groundhogShop;
        });
    }

    public static void RegisterGroundhogShopTile(AssetRequestedEventArgs e)
    {
        // if (e.Name.StartsWith("Maps/"))
        //     _mod.Monitor.Log($"Map asset requested: {e.Name}", LogLevel.Info);

        if (e.Name.IsEquivalentTo("Maps/Backwoods"))
            e.Edit(asset =>
            {
                var editor = asset.AsMap();
                var map = editor.Data;

                _mod.Monitor.Log($"Layers available in Backwoods: {map.Layers}", LogLevel.Info);


                // var tile = GetTile(map, "Buildings", 25, 8);
                var tile = GetTile(map, "Back", 25, 8);
                if (tile == null)
                {
                    _mod.Monitor.Log("Cannot find shop tile!", LogLevel.Warn);
                    return;
                }

                // // get a property value
                // string diggable = tile.TileIndexProperties.TryGetValue("Diggable", out PropertyValue rawDiggable) || tile.Properties.TryGetValue("Diggable", out rawDiggable)
                //     ? rawDiggable?.ToString()
                //     : null;

                var prop = new PropertyValue($"OpenShop {GroundhogShopId}");
                // tile.Properties["Action"] = $"OpenShop {TimeLocked.GroundhogShopId}";
                tile.Properties["Action"] = prop;
                _mod.Monitor.Log($"Added property: {prop}", LogLevel.Info);
            });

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

                var prop = new PropertyValue($"OpenShop {GroundhogShopId}");
                tile.Properties["Action"] = prop;
                _mod.Monitor.Log($"Added property: {prop}", LogLevel.Info);
            });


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

                _mod.Monitor.Log($"Added property: {prop}", LogLevel.Debug);
            });
    }

    private static List<TimeTotemShopDailyConfig> GetGroundhogShopDailyItems()
    {
        // FIXME: path join, what's the API again?
        var path = _mod.Helper.DirectoryPath + "/" + "assets" + "/" + "groundhog_shop_items.csv";

        var shopItems = new List<TimeTotemShopDailyConfig>();

        using (var parser = new TextFieldParser(path))
        {
            parser.TextFieldType = FieldType.Delimited;
            parser.SetDelimiters(",");
            var rowIndex = -1;
            while (!parser.EndOfData)
            {
                rowIndex++;

                var fields = parser.ReadFields();

                if (rowIndex == 0)
                    continue;

                var datum = new TimeTotemShopDailyConfig();
                var fieldIndex = 0;
                foreach (var field in fields)
                {
                    switch (fieldIndex)
                    {
                        case 0:
                            datum.Season = field;
                            break;
                        case 1:
                            var day = 0;
                            var dayOk = int.TryParse(field, out day);
                            datum.Day = day;
                            break;
                        case 2:
                            var quantity = 13;
                            var quantityOk = int.TryParse(field, out quantity);
                            datum.RequestedItemQuantity = quantity;
                            break;
                        case 3:
                            datum.RequestedItemId = field;
                            break;
                    }

                    fieldIndex++;
                }

                //_mod.Monitor.Log($"CSV Row #{rowIndex}: {datum.Season} {datum.Day}  {datum.RequestedItemQuantity}  {datum.RequestedItemId}", LogLevel.Info);
                shopItems.Add(datum);
            }
        }

        return shopItems;

        // > "The DLL cannot be loaded" if we use another lib ; am I building wrong?
        // using (var reader = new StreamReader(path))
        // using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
        // {
        //     var records = csv.GetRecords<TimeTotemShopDailyConfig>();
        //     _mod.Monitor.Log($"HAS READ CSV ({records.Count()} records)", LogLevel.Alert);
        // }

        // return new List<TimeTotemShopDailyConfig>
        // {
        //     new()
        //     {
        //         Day = 1,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 2,
        //         Season = "spring",
        //         RequestedItemId = "(O)399", // spring onion
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 3,
        //         Season = "spring",
        //         RequestedItemId = "(O)131", // sardine
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 4,
        //         Season = "spring",
        //         RequestedItemId = "(O)80", // quartz
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 5,
        //         Season = "spring",
        //         RequestedItemId = "(O)495", // spring seeds
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 6,
        //         Season = "summer", // FIXME
        //         RequestedItemId = "(O)80", // FIXME
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 7,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 8,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 9,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 10,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 11,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 12,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 13,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 14,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 15,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 16,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 17,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 18,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 19,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 20,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 21,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 22,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 23,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 24,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 25,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 26,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 27,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     },
        //     new()
        //     {
        //         Day = 28,
        //         Season = "spring",
        //         RequestedItemId = "(O)24", // parsnip
        //         RequestedItemQuantity = 12
        //     }
        // };
    }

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

    public static bool IsTodaysTimeTotemInWorldAlready()
    {
        return !Utility.ForEachItem(item => item.ItemId != TimeTotemId);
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