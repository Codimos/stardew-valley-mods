using StardewModdingAPI;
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
        totem.SpriteIndex = 1;

        return totem;
    }

    protected override string GetTimeTotemIdentifier()
    {
        return "backward";
    }

    public override void ApplyEffect()
    {
        TimeLocked.WarpInTime(-amountOfUsesThisCycle);
    }
}