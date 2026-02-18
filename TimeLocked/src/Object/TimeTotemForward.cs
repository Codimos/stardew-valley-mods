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

    protected override string GetTimeTotemSlug()
    {
        return "forward";
    }
    
    protected override ObjectData ConfigureObjectData(ObjectData totem)
    {
        totem.SpriteIndex = 0;

        return totem;
    }

    public override void ApplyEffect()
    {
        Time.WarpInTime(Math.Max(0, AmountOfUsesThisCycle));
    }

    protected override string GetCraftingRecipeIngredients()
    {
        // Rule: ingredients MUST be available at any day of any season of any year (soft locks!)
        return "388 1";
    }
}