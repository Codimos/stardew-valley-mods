using System;
using StardewModdingAPI;
using StardewValley.GameData.Objects;
using TimeLocked.Utils;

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

    protected override string GetTimeTotemSlug()
    {
        return "forward";
    }

    public override void ApplyEffect()
    {
        Time.WarpInTime(Math.Max(0, AmountOfUsesThisCycle));
    }
}