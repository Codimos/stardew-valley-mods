using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;

namespace TimeLocked;

/// <summary>The mod entry point.</summary>
public partial class ModEntry : Mod
{
    public static IMonitor SMonitor;

    //public static IModHelper SHelper;
    public static ModConfig Config;

    //public static ModEntry context;

    /// <summary>The mod entry point, called after the mod is first loaded.</summary>
    /// <param name="helper">Provides simplified APIs for writing mods.</param>
    public override void Entry(IModHelper helper)
    {
        Config = Helper.ReadConfig<ModConfig>();

        //context = this;
        //SHelper = helper;

        SMonitor = Monitor;

        helper.Events.Input.ButtonPressed += Input_ButtonPressed;
        helper.Events.GameLoop.GameLaunched += GameLoop_GameLaunched;
        helper.Events.Content.AssetRequested += OnAssetRequested;

        var harmony = new Harmony(ModManifest.UniqueID);

        // Game1 Patches
        harmony.Patch(
            AccessTools.Method(typeof(Game1), "_newDayAfterFade"),
            new HarmonyMethod(typeof(ModEntry), nameof(Game1__newDayAfterFade_Prefix))
        );
    }

    private void Input_ButtonPressed(object sender, ButtonPressedEventArgs e)
    {
        if (e.Button == Config.ToggleModKey)
        {
            Config.EnableMod = !Config.EnableMod;
            Helper.WriteConfig(Config);
            Monitor.Log($"Mod Enabled: {Config.EnableMod}");
            if (Config.ShowMessage)
                Game1.addHUDMessage(new HUDMessage(
                    string.Format(Helper.Translation.Get("mod-enabled-x"), Config.EnableMod),
                    HUDMessage.achievement_type
                ));
        }
    }

    private void GameLoop_GameLaunched(object sender, GameLaunchedEventArgs e)
    {
        RegisterWithGenericModConfigMenu();
    }

    /// <inheritdoc cref="IContentEvents.AssetRequested" />
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event data.</param>
    private void OnAssetRequested(object sender, AssetRequestedEventArgs e)
    {
        // NOTE: Stardew Valley requests Data/Objects only once, at the very beginning.
        //Monitor.Log($"OnAssetRequested {e.NameWithoutLocale}", LogLevel.Info);
        
        AddTimeTotemObject(e);
    }

    private void AddTimeTotemObject(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Objects")) return;

        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, ObjectData>().Data;

            var timeTotem = new ObjectData
            {
                Name = "Bioth.TimeTotem",
                DisplayName = "Time Totem",
                Description = "Time is an illusion",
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

    private void RegisterWithGenericModConfigMenu()
    {
        // Get the Generic Mod Config Menu's API (if available)
        var configMenu = Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (configMenu is null)
            return;

        // Register our mod
        configMenu.Register(
            ModManifest,
            () => Config = new ModConfig(),
            () => Helper.WriteConfig(Config)
        );

        // Register our options
        configMenu.AddBoolOption(
            ModManifest,
            name: () => "Mod Enabled?",
            getValue: () => Config.EnableMod,
            setValue: value => Config.EnableMod = value
        );
        configMenu.AddBoolOption(
            ModManifest,
            name: () => "Show Message?",
            getValue: () => Config.ShowMessage,
            setValue: value => Config.ShowMessage = value
        );
        configMenu.AddKeybind(
            ModManifest,
            name: () => "Toggle Mod Key",
            getValue: () => Config.ToggleModKey,
            setValue: value => Config.ToggleModKey = value
        );
    }
}