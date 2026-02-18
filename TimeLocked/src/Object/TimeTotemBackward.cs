using StardewModdingAPI;
using StardewValley.GameData.Objects;
using TimeLocked.Utils;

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

    protected override string GetTimeTotemSlug()
    {
        return "backward";
    }

    public override void ApplyEffect()
    {
        Time.WarpInTime(-AmountOfUsesThisCycle);
    }

    protected override string GetCraftingRecipeIngredients()
    {
        return "709 1 171 1 769 1";
    }
}