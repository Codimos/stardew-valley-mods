using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.FileIO;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley.GameData.Shops;

namespace TimeLocked.Shop;

internal class GroundhogShopItemsConfig
{
    public string SoldItemId { get; init; } = "(O)771"; // fiber
    public int SoldItemQuantity { get; init; } = 1;

    public string RequestedItemId { get; init; } = "(O)771"; // fiber
    public int RequestedItemQuantity { get; init; } = 10;

    /// <summary>
    ///     Described in the SMAPI DSL of Conditions.
    /// </summary>
    /// <remarks>
    ///     We DO NOT check this field for valid syntax.
    ///     You can probably break this mod with an improper condition.
    /// </remarks>
    /// <example>DAY_OF_MONTH 5, SEASON spring</example>
    public string Condition { get; init; } = "";
}

public class GroundhogShop
{
    // ReSharper disable thrice MemberCanBePrivate.Global (will be moved to parent abstract Shop)
    protected readonly IModHelper Helper;
    protected readonly string Id;
    protected readonly IMod Mod;

    public GroundhogShop(
        IMod mod,
        IModHelper helper,
        string id
    )
    {
        Mod = mod;
        Helper = helper;
        Id = id;

        Helper.Events.Content.AssetRequested += Content_AssetRequested;
    }

    private void Content_AssetRequested(object sender, AssetRequestedEventArgs e)
    {
        RegisterGroundhogShop(e);
    }

    private void RegisterGroundhogShop(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Shops")) return;

        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, ShopData>().Data;

            var shopItemsData = new List<ShopItemData>();
            var shopItemIndex = 1;
            // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator
            foreach (var shopItem in GetGroundhogShopItems())
                shopItemsData.Add(new ShopItemData
                {
                    Id = $"{Id}_Item_{shopItemIndex++:%03d}",
                    ItemId = shopItem.SoldItemId,
                    // Quality = 0,
                    // ObjectInternalName = null,
                    // ObjectDisplayName = null,
                    // ObjectColor = null,
                    // ModData = null,
                    // PerItemCondition = null,
                    Condition = shopItem.Condition,
                    // $"DAY_OF_MONTH {shopItem.Day}, SEASON {shopItem.Season}, !{WorldHasTimeTotemStateQueryId}",
                    // ActionsOnPurchase = null,
                    // CustomFields = null,
                    TradeItemId = shopItem.RequestedItemId,
                    TradeItemAmount = shopItem.RequestedItemQuantity,
                    AvailableStock = shopItem.SoldItemQuantity,
                    AvailableStockLimit = LimitedStockMode.Global
                    // AvoidRepeat = false,
                    // IgnoreShopPriceModifiers = false,
                    // PriceModifiers = null,
                    // PriceModifierMode = QuantityModifier.QuantityModifierMode.Stack,
                });

            data[Id] = new ShopData
            {
                Items = shopItemsData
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

    private List<GroundhogShopItemsConfig> GetGroundhogShopItems()
    {
        // Idea: put this data into an Asset to let other mods edit it
        // Idea: nuke this all and make a proper CSV data importer

        var csvPath = PathUtilities.NormalizePath(
            Path.Combine(
                new[]
                {
                    Mod.Helper.DirectoryPath,
                    "assets",
                    "GroundhogShop",
                    "DefaultShopItems.csv"
                }
            )
        );

        var shopItems = new List<GroundhogShopItemsConfig>();

        var csvData = ReadCsvFile(csvPath);
        var csvLine = 2;

        // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
        foreach (var csvDatum in csvData)
        {
            var shopItem = new GroundhogShopItemsConfig
            {
                Condition = csvDatum["Condition"],
                SoldItemId = csvDatum["SoldItemId"],
                SoldItemQuantity = ParseInt("SoldItemQuantity", csvDatum, csvLine, 1),
                RequestedItemId = csvDatum["RequestedItemId"],
                RequestedItemQuantity = ParseInt("RequestedItemQuantity", csvDatum, csvLine, 1)
            };

            shopItems.Add(shopItem);
            csvLine++;
        }

        return shopItems;

        int ParseInt(string key, in Dictionary<string, string> datum, int line, int defaultValue)
        {
            var intOk = int.TryParse(datum[key], out var parsedInt);
            if (intOk) return parsedInt;

            Mod.Monitor.Log(
                $"Invalid key {key} in the CSV at line {line} in {csvPath}",
                LogLevel.Warn
            );
            return defaultValue;
        }
    }

    /// <summary>
    ///     Homemade CSV parser with a lot of drawbacks and issues.
    ///     But I could not manage to load a proper, external (nuget) CSV reader solution into this mod.
    ///     Also, JSON SUCKS HARD as a configuration format.  It was never meant to be read/written by humans.
    ///     Finally, using spreadsheet software has actually been pretty nice in hindsight.
    /// </summary>
    private static List<Dictionary<string, string>> ReadCsvFile(string filePath, string delimiter = ",")
    {
        var data = new List<Dictionary<string, string>>();

        if (!File.Exists(filePath)) return null;

        using var parser = new TextFieldParser(filePath);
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

        return data;
    }
}