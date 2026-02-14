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
    private IMod _mod;
    private ModConfig _config;

    /// <summary>The mod entry point, called after the mod is first loaded.</summary>
    /// <param name="helper">Provides simplified APIs for writing mods.</param>
    public override void Entry(IModHelper helper)
    {
        _mod = this;
        _config = helper.ReadConfig<ModConfig>();

        TimeLocked.Initialize(this, helper);

        helper.Events.Input.ButtonPressed += Input_ButtonPressed;
        helper.Events.GameLoop.GameLaunched += GameLoop_GameLaunched;

        // TODO: look into TriggerActionManager.Raise("DayEnding"); (maybe it'll suit us?)
        // Harmony is pretty clever and useful, but I'd rather rely on exposed events if we can.
        var harmony = new Harmony(ModManifest.UniqueID);
        harmony.Patch(
            AccessTools.Method(typeof(Game1), "_newDayAfterFade"),
            new HarmonyMethod(typeof(TimeLocked), nameof(TimeLocked.LoopDayPerhaps))
        );
    }

    private void Input_ButtonPressed(object sender, ButtonPressedEventArgs e)
    {
        if (e.Button == _config.ToggleModKey) TimeLocked.ToggleEnabled();

        // Just a debug tool to help us figure out things ; this is our first mod. 
        if (e.Button.IsActionButton() && Game1.player != null && Game1.player.currentLocation != null)
            _mod?.Monitor.Log(
                $"Grabbed Tile {Helper.Input.GetCursorPosition().GrabTile} in {Game1.player.currentLocation.Name}",
                LogLevel.Info
            );
            // Lists all available object ids (not the ones in the current game)
            //_mod?.Monitor.Log($"Object keys: {Game1.objectData.Keys.Join()}", LogLevel.Info);
            // Checks whether a time totem is in the world somewhere already
            //_mod?.Monitor.Log($"Today's Time Totem is in game: {TimeLocked.IsTodaysTimeTotemInWorldAlready()}", LogLevel.Info);
    }

    private void GameLoop_GameLaunched(object sender, GameLaunchedEventArgs e)
    {
        RegisterWithGenericModConfigMenu();
    }

    /// <summary>
    ///     Be compatible with the mod spacechase0.GenericModConfigMenu that adds an UI to edit the config.
    ///     Users can still edit the config.json file that will be created in this mod's directory.
    ///     See also ModConfig for the data structure of our configuration.
    /// </summary>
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
            save: () => Helper.WriteConfig(_config),
            reset: () => _config = new ModConfig()
        );

        // Register our metadata for each of our configuration entries
        configMenu.AddBoolOption(
            ModManifest,
            name: () => Helper.Translation.Get("config-mod-enabled"),
            tooltip: () => Helper.Translation.Get("config-mod-enabled-tooltip"),
            getValue: () => _config.ModEnabled,
            setValue: value => _config.ModEnabled = value
        );
        configMenu.AddBoolOption(
            ModManifest,
            name: () => Helper.Translation.Get("config-show-on-off-message"),
            tooltip: () =>
            {
                // This is more legible like this I believe.
                // ReSharper disable once ConvertIfStatementToReturnStatement
                // ReSharper disable once RedundantIfElseBlock
                if (_config.ShowOnOffMessage)
                    return Helper.Translation.Get("config-show-on-off-message-tooltip-on");
                else
                    return Helper.Translation.Get("config-show-on-off-message-tooltip-off");
            },
            getValue: () => _config.ShowOnOffMessage,
            setValue: value => _config.ShowOnOffMessage = value
        );
        // configMenu.AddBoolOption(
        //     ModManifest,
        //     name: () => Helper.Translation.Get("config-chaotic-time"),
        //     tooltip: () =>
        //     {
        //         // ReSharper disable once ConvertIfStatementToReturnStatement
        //         // ReSharper disable once RedundantIfElseBlock
        //         if (_config.ChaoticTime)
        //             return Helper.Translation.Get("config-chaotic-time-tooltip-on");
        //         else
        //             return Helper.Translation.Get("config-chaotic-time-tooltip-off");
        //     },
        //     getValue: () => _config.ChaoticTime,
        //     setValue: value => _config.ChaoticTime = value
        // );
        configMenu.AddKeybind(
            ModManifest,
            name: () => Helper.Translation.Get("config-toggle-mod-key"),
            tooltip: () => Helper.Translation.Get("config-toggle-mod-key-tooltip"),
            getValue: () => _config.ToggleModKey,
            setValue: value => _config.ToggleModKey = value
        );
    }
}