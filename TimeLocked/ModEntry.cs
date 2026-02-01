using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace TimeLocked;

/// <summary>The mod entry point.</summary>
// ReSharper disable once ClassNeverInstantiated.Global
public class ModEntry : Mod
{
    private static ModConfig _config;
    private static Mod _mod;

    /// <summary>The mod entry point, called after the mod is first loaded.</summary>
    /// <param name="helper">Provides simplified APIs for writing mods.</param>
    public override void Entry(IModHelper helper)
    {
        _mod = this;
        _config = helper.ReadConfig<ModConfig>();

        TimeLocked.Initialize(this, helper);

        helper.Events.Input.ButtonPressed += Input_ButtonPressed;
        helper.Events.GameLoop.GameLaunched += GameLoop_GameLaunched;
        helper.Events.Content.AssetRequested += Content_AssetRequested;

        var harmony = new Harmony(ModManifest.UniqueID);
        harmony.Patch(
            AccessTools.Method(typeof(Game1), "_newDayAfterFade"),
            new HarmonyMethod(typeof(TimeLocked), nameof(TimeLocked.LoopDayPerhaps))
            // new HarmonyMethod(typeof(ModEntry), nameof(Game1__newDayAfterFade_Prefix))
        );
    }

    private static void Input_ButtonPressed(object sender, ButtonPressedEventArgs e)
    {
        if (e.Button == _config.ToggleModKey) TimeLocked.ToggleEnabled();

        // FIXME: this should be false when the player is asking to open a chest or shop or whatever HELP NEEDED
        if (
            e.Button.IsActionButton()
            && TimeLocked.CanUseTimeTotemRightNow()
        )
            TimeLocked.DoUseTimeTotemRightNow();

        
        
        if (e.Button.IsActionButton())
            _mod?.Monitor.Log($"Grabbed Tile {_mod.Helper.Input.GetCursorPosition().GrabTile} in {Game1.player.currentLocation.Name}", LogLevel.Info);
    }

    private void GameLoop_GameLaunched(object sender, GameLaunchedEventArgs e)
    {
        RegisterWithGenericModConfigMenu();
    }

    /// <inheritdoc cref="IContentEvents.AssetRequested" />
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event data.</param>
    private static void Content_AssetRequested(object sender, AssetRequestedEventArgs e)
    {
        TimeLocked.RegisterTimeTotemObject(e);
        TimeLocked.RegisterGroundhogShop(e);
        TimeLocked.RegisterGroundhogShopTile(e);
    }

    // TODO: move this to a static method of ModConfig ?
    private void RegisterWithGenericModConfigMenu()
    {
        // Get the Generic Mod Config Menu's API (if available)
        var configMenu = Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (configMenu is null) return;

        // Register our mod
        configMenu.Register(
            ModManifest,
            () => _config = new ModConfig(),
            () => Helper.WriteConfig(_config)
        );

        // Register our options
        configMenu.AddBoolOption(
            ModManifest,
            name: () => "Mod Enabled?",
            getValue: () => _config.EnableMod,
            setValue: value => _config.EnableMod = value
        );
        configMenu.AddBoolOption(
            ModManifest,
            name: () => "Show Message?",
            getValue: () => _config.ShowMessage,
            setValue: value => _config.ShowMessage = value
        );
        configMenu.AddKeybind(
            ModManifest,
            name: () => "Toggle Mod Key",
            getValue: () => _config.ToggleModKey,
            setValue: value => _config.ToggleModKey = value
        );
    }
}