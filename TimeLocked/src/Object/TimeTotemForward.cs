using System;
using StardewModdingAPI;
using StardewValley;
using StardewValley.GameData.Objects;

namespace TimeLocked.Object;

public class TimeTotemForward : TimeTotem
{
    public TimeTotemForward(
        IMod mod,
        IModHelper helper,
        string id
    ) : base(mod, helper, id)
    {
    }

    protected override ObjectData ConfigureObjectData(ObjectData totem)
    {
        totem.DisplayName = helper.Translation.Get("time-totem-forward-name");
        totem.Description = helper.Translation.Get("time-totem-forward-description");
        totem.SpriteIndex = 1;
        
        return totem;
    }

    protected override string GetFeedbackMessage()
    {
        return helper.Translation.Get("feedback-time-totem-forward-usage");
    }

    public override void ApplyEffect()
    {
        TimeLocked.WarpInTime(Math.Max(0, amountOfUsesThisCycle));
    }
}