using StardewModdingAPI;
using StardewValley;
using StardewValley.GameData.Objects;

namespace TimeLocked.Object;

public class TimeTotemBackward : TimeTotem
{
    public TimeTotemBackward(
        IMod mod,
        IModHelper helper,
        string id
    ) : base(mod, helper, id)
    {
    }

    protected override ObjectData ConfigureObjectData(ObjectData totem)
    {
        totem.DisplayName = helper.Translation.Get("time-totem-backward-name");
        totem.Description = helper.Translation.Get("time-totem-backward-description");
        totem.SpriteIndex = 0; // TODO: set to 1

        return totem;
    }

    protected override string GetFeedbackMessage()
    {
        return helper.Translation.Get("feedback-time-totem-backward-usage");
    }

    public override void ApplyEffect()
    {
        TimeLocked.WarpInTime(-amountOfUsesThisCycle);
    }
}