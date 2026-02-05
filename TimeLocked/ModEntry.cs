using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace TimeLocked;

// ReSharper disable once ClassNeverInstantiated.Global
/// <summary>The mod entry point.</summary>
// ReSharper disable once UnusedType.Global
public class ModEntry : Mod
{
    // ReSharper disable twice NotAccessedField.Local
    private static IMod _mod;
    private static ModConfig _config;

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
        );
    }

    private static void Input_ButtonPressed(object sender, ButtonPressedEventArgs e)
    {
        if (e.Button == _config.ToggleModKey) TimeLocked.ToggleEnabled();
        
        // FIXME: this should be false when the player is picking up mature crops (how?)
        if (
            e.Button.IsActionButton()
            && !e.IsSuppressed()
            && !Game1.isActionAtCurrentCursorTile
            && !Game1.isInspectionAtCurrentCursorTile
            && !Game1.isSpeechAtCurrentCursorTile
            && TimeLocked.CanUseTimeTotemRightNow()
        )
        {
            TimeLocked.DoUseTimeTotemRightNow();
        }

        // Just a debug tool to help us figure out things ; this is our first mod. 
        if (e.Button.IsActionButton())
        {
            _mod?.Monitor.Log(
                $"Grabbed Tile {_mod.Helper.Input.GetCursorPosition().GrabTile} in {Game1.player.currentLocation.Name}",
                LogLevel.Info
            );

            // Lists all available object ids (not the ones in the current game)
            //_mod?.Monitor.Log($"Object keys: {Game1.objectData.Keys.Join()}", LogLevel.Info);

            // Checks whether a time totem is in the world somewhere already
            //_mod?.Monitor.Log($"Today's Time Totem is in game: {TimeLocked.IsTodaysTimeTotemInWorldAlready()}", LogLevel.Info);
        }
    }

    private void GameLoop_GameLaunched(object sender, GameLaunchedEventArgs e)
    {
        RegisterWithGenericModConfigMenu();
        TimeLocked.RegisterWorldHasTimeTotemStateQuery();
    }

    private static void Content_AssetRequested(object sender, AssetRequestedEventArgs e)
    {
        TimeLocked.RegisterObjectSprites(e);
        TimeLocked.RegisterTimeTotemObject(e);
        TimeLocked.RegisterGroundhogShop(e);
        TimeLocked.RegisterGroundhogShopTile(e);
    }

    private void RegisterWithGenericModConfigMenu()
    {
        // Get the Generic Mod Config Menu's API (if available)
        // ReSharper disable once StringLiteralTypo
        var configMenu = Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");

        // If it's not available, we have nothing more to do here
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
            name: () => Helper.Translation.Get("config-mod-enabled"),
            tooltip: () => Helper.Translation.Get("config-mod-enabled-tooltip"),
            getValue: () => _config.EnableMod,
            setValue: value => _config.EnableMod = value
        );
        configMenu.AddBoolOption(
            ModManifest,
            name: () => Helper.Translation.Get("config-show-on-off-message"),
            tooltip: () =>
            {
                // ReSharper disable once ConvertIfStatementToReturnStatement
                if (_config.ShowOnOffMessage)
                    return Helper.Translation.Get("config-show-on-off-message-tooltip-on");
                else
                    return Helper.Translation.Get("config-show-on-off-message-tooltip-off");
            },
            getValue: () => _config.ShowOnOffMessage,
            setValue: value => _config.ShowOnOffMessage = value
        );
        configMenu.AddBoolOption(
            ModManifest,
            name: () => Helper.Translation.Get("config-chaotic-time"),
            tooltip: () =>
            {
                // ReSharper disable once ConvertIfStatementToReturnStatement
                if (_config.ChaoticTime)
                    return Helper.Translation.Get("config-chaotic-time-tooltip-on");
                else
                    return Helper.Translation.Get("config-chaotic-time-tooltip-off");
            },
            getValue: () => _config.ChaoticTime,
            setValue: value => _config.ChaoticTime = value
        );
        configMenu.AddKeybind(
            ModManifest,
            name: () => Helper.Translation.Get("config-toggle-mod-key"),
            tooltip: () => Helper.Translation.Get("config-toggle-mod-key-tooltip"),
            getValue: () => _config.ToggleModKey,
            setValue: value => _config.ToggleModKey = value
        );
    }
}