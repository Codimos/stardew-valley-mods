using System;
using StardewModdingAPI;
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
        totem.SpriteIndex = 0;

        return totem;
    }

    protected override string GetTimeTotemIdentifier()
    {
        return "forward";
    }

    public override void ApplyEffect()
    {
        TimeLocked.WarpInTime(Math.Max(0, AmountOfUsesThisCycle));
    }
}