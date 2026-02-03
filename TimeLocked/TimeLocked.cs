using System;
using System.Collections.Generic;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Xna.Framework;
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

internal class TimeTotemShopItemsConfig
{
    // public int Day { get; set; } = 1;
    // public string Season { get; set; } = "spring";
    public string RequestedItemId { get; set; } = "(O)771"; // fiber
    public int RequestedItemQuantity { get; set; } = 11;
    
    /// <summary>
    /// Described in the SMAPI DSL of Conditions.
    /// </summary>
    /// <remarks>
    /// We DO NOT check this for correct syntax.
    /// You can probably break this mod with an improper condition.
    /// </remarks>
    /// <example>DAY_OF_MONTH 5, SEASON spring</example>
    public string Condition { get; set; } = "";
}

// https://stardewvalleywiki.com/Modding:Index
public static class TimeLocked
{
    // ReSharper disable thrice MemberCanBePrivate.Global
    public const string TimeTotemId = "Bioth.TimeLocked_TimeTotem";
    public const string GroundhogShopId = "Bioth.TimeLocked_GroundhogShop";
    public const string WorldHasTimeTotemStateQueryId = "TimeLocked.WORLD_HAS_TIME_TOTEM";

    private static IMod _mod;
    private static IModHelper _helper;
    private static ModConfig _config;

    // FIXME: remove this, use Host mail ? (for multiplayer)
    private static bool _shouldAdvanceToNextDay;

    public static void Initialize(IMod withMod, IModHelper withHelper)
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
                Texture = $"Mods/{_mod.ModManifest.UniqueID}/Objects",
                SpriteIndex = 0,
                // ColorOverlayFromNextIndex = false,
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

            var packOfShopItems = GetGroundhogShopDailyItems();

            var shopItemDatas = new List<ShopItemData>();

            // Daily time shop items
            var shopItemIndex = 1;
            foreach (var shopItem in packOfShopItems)
                shopItemDatas.Add(new ShopItemData
                {
                    Id = $"{GroundhogShopId}_{shopItemIndex++}_{shopItem.RequestedItemId}",
                    ItemId = "(O)" + TimeTotemId,
                    // RandomItemId = null,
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
                Condition = $"WEATHER Here GreenRain",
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

            data[GroundhogShopId] = new ShopData
            {
                Items = shopItemDatas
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

    private static List<TimeTotemShopItemsConfig> GetGroundhogShopDailyItems()
    {
        // TODO: path join, what's the API again?  (apparently this works anyway)
        var path = _mod.Helper.DirectoryPath + "/" + "assets" + "/" + "groundhog_shop_items.csv";

        var shopItems = new List<TimeTotemShopItemsConfig>();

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
                    continue; // skip the first row, it's headers

                var datum = new TimeTotemShopItemsConfig();
                var fieldIndex = 0;
                foreach (var field in fields)
                {
                    switch (fieldIndex)
                    {
                        case 0:
                            var quantity = 13;
                            var quantityOk = int.TryParse(field, out quantity);
                            datum.RequestedItemQuantity = quantity;
                            // datum.Season = field;
                            break;
                        case 1:
                            datum.RequestedItemId = field;
                            // var day = 0;
                            // var dayOk = int.TryParse(field, out day);
                            // datum.Day = day;
                            break;
                        case 2:
                            datum.Condition = field;
                            break;
                        case 3:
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
        var actor = Game1.player;
        
        AuthorizeAdvancingToNextDay();

        actor.reduceActiveItemByOne();
        
        // Animate the totem use
        Game1.screenGlow = false;
        actor.currentLocation.playSound("thunder");
        actor.canMove = false;
        Game1.screenGlowOnce(Color.Chartreuse, hold: false);
        actor.faceDirection(2);
        actor.FarmerSprite.animateOnce(new FarmerSprite.AnimationFrame[1]
        {
            new FarmerSprite.AnimationFrame(
                57,
                2000,
                secondaryArm: false,
                flip: false,
                Farmer.canMoveNow,
                behaviorAtEndOfFrame: true
            )
        });

        var initialSeasonIndex = Game1.seasonIndex;
        for (var seasonIncr = 1; seasonIncr <= 4; seasonIncr++)
        {
            var delayedAction = new DelayedAction(400 * seasonIncr);
            var scopedSeasonIncr = seasonIncr;
            delayedAction.behavior = new Action(() =>
            {
                Game1.season = (Season) ((initialSeasonIndex + scopedSeasonIncr) % 4);
                Game1.setGraphicsForSeason();
                Game1.screenGlowOnce(glowColor: Color.Chartreuse, hold: false, maxAlpha: 0.1f);
                _mod.Monitor.Log($"Season changed: {Game1.season}", LogLevel.Info);
            });
            // delayedAction.location = location;
            Game1.delayedActions.Add(delayedAction);
        }
        
        DelayedAction.playSoundAfterDelay("rainsound", 2000);
        
        // Nope: this uses translation keys from Stardew's Translation Domain ?
        // Game1.Multiplayer.broadcastGlobalMessage(
        //     translationKey: "feedback-time-totem-usage",
        //     onlyShowIfEmpty: false,
        //     location: null
        // );
        
        Game1.addHUDMessage(new HUDMessage(
            _helper.Translation.Get("feedback-time-totem-usage"),
            HUDMessage.achievement_type
        ));
        //Game1.pauseThenMessage(2000, message);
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

        _mod.Monitor.Log($"Day was {Game1.dayOfMonth}th of {Game1.currentSeason}, year {Game1.year}", LogLevel.Info);
        
        // TBD: do we even need to check the year and the season here ?
        //if (Game1.dayOfMonth == 0 && Game1.year == 1 && Game1.currentSeason == "spring") return;
        if (Game1.dayOfMonth == 0) return;

        if (_shouldAdvanceToNextDay)
        {
            _mod.Monitor.Log($"Advancing to day after {Utility.getDateString()}", LogLevel.Debug);
            _shouldAdvanceToNextDay = false;
            return;
        }

        _mod.Monitor.Log($"Repeating {Utility.getDateString()}", LogLevel.Debug);
        Game1.dayOfMonth--;
    }
}