using System.Diagnostics.CodeAnalysis;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace TimeLocked;

/// <summary>
///     The mod entry point.
///     This is light purposefully, albeit not confidently.
///     See <see cref="TimeLocked" /> where the hot stuff's at.
/// </summary>
[SuppressMessage("ReSharper", "UnusedType.Global")]
public class ModEntry : Mod
{
    private ModConfig _config;

    /// <summary>The mod entry point, called after the mod is first loaded.</summary>
    /// <param name="helper">Provides simplified APIs for writing mods.</param>
    public override void Entry(IModHelper helper)
    {
        _config = helper.ReadConfig<ModConfig>();

        TimeLocked.Initialize(this, helper);

        helper.Events.GameLoop.GameLaunched += GameLoop_GameLaunched;
        helper.Events.Input.ButtonPressed += Input_ButtonPressed;
    }

    private void GameLoop_GameLaunched(object sender, GameLaunchedEventArgs e)
    {
        RegisterWithGenericModConfigMenu();

        // Lists all available object ids (not the ones in the current game)
        //_mod?.Monitor.Log($"Object keys: {Game1.objectData.Keys.Join()}", LogLevel.Info);
    }

    private void Input_ButtonPressed(object sender, ButtonPressedEventArgs e)
    {
        // Just a debug scouting tool to help us figure out things ; this is our first mod. 
        if (e.Button.IsActionButton() && Game1.player != null && Game1.player.currentLocation != null)
            Monitor.Log(
                $"Grabbed Tile {Helper.Input.GetCursorPosition().GrabTile} in {Game1.player.currentLocation.Name}",
                LogLevel.Info
            );
    }

    /// <summary>
    ///     Be compatible with the mod spacechase0.GenericModConfigMenu that adds an UI to edit the config.
    ///     Users can still edit the config.json file that will be created in this mod's directory.
    ///     See also ModConfig for the data structure of our configuration.
    /// </summary>
    [SuppressMessage("ReSharper", "ConvertToLambdaExpression")]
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
                return Helper.Translation.Get(
                    "config-show-on-off-message-tooltip-" +
                    (_config.ShowOnOffMessage ? "on" : "off")
                );
            },
            getValue: () => _config.ShowOnOffMessage,
            setValue: value => _config.ShowOnOffMessage = value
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