using StardewModdingAPI;

namespace TimeLocked;

public class ModConfig
{
    public bool ModEnabled { get; set; } = true;
    
    public bool ShowOnOffMessage { get; set; } = true;
    
    // TODO: remove
    //public bool ChaoticTime { get; set; } = true;
    
    public SButton ToggleModKey { get; set; } = SButton.Pause;
}