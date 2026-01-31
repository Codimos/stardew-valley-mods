using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace TimeLocked;

/// <summary>The mod entry point.</summary>
// ReSharper disable once ClassNeverInstantiated.Global
public class ModEntry : Mod
{
    //public static IMonitor SMonitor;
    //public static IModHelper SHelper;
    //public static ModEntry context;

    public static ModConfig Config;

    /// <summary>The mod entry point, called after the mod is first loaded.</summary>
    /// <param name="helper">Provides simplified APIs for writing mods.</param>
    public override void Entry(IModHelper helper)
    {
        Config = Helper.ReadConfig<ModConfig>();

        //SMonitor = Monitor;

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
        if (e.Button == Config.ToggleModKey) TimeLocked.ToggleEnabled();
        
        if (
            e.Button.IsActionButton()
            && Context.CanPlayerMove
            && Game1.player.CurrentItem != null
            && Game1.player.CurrentItem.ItemId == TimeLocked.TimeTotemId
        )
        {
            Game1.addHUDMessage(new HUDMessage(
                "Tomorrow will be another day.",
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
    private static void Content_AssetRequested(object sender, AssetRequestedEventArgs e)
    {
        TimeLocked.AddTimeTotemObject(e);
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