using StardewModdingAPI;
using StardewValley;
using StardewValley.GameData.Objects;

namespace TimeLocked.Object;

public class TimeTotemRandom : TimeTotem
{
    public TimeTotemRandom(
        IMod mod,
        IModHelper helper,
        string id
    ) : base(mod, helper, id)
    {
    }

    protected override ObjectData ConfigureObjectData(ObjectData totem)
    {
        totem.SpriteIndex = 2;

        return totem;
    }

    protected override string GetTimeTotemSlug()
    {
        return "random";
    }

    public override void ApplyEffect()
    {
        //_mod.Monitor.Log($"Advancing to random day after {Utility.getDateString()}.", LogLevel.Debug);

        var todayHash = ComputeTodayHash();

        for (var i = 0; i < AmountOfUsesThisCycle; i++)
        {
            // Rule: avoid having the next random day being today again
            var amountOfLoops = 0;
            while (ComputeTodayHash() == todayHash)
            {
                Game1.dayOfMonth = TimeLocked.Random.Next() % 28 + 1;
                Game1.season = (Season)(TimeLocked.Random.Next() % 4);

                if (++amountOfLoops > 100) break; // infinite loops prevention
            }
        }
    }

    protected override string GetCraftingRecipeIngredients()
    {
        return "Bioth.TimeLocked_TimeTotemForward 1 Bioth.TimeLocked_TimeTotemBackward 1 286 1 726 1 66 1";
    }

    private static string ComputeTodayHash()
    {
        return Utility.getDateString();
    }
}