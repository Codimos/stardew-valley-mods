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
        totem.DisplayName = helper.Translation.Get("time-totem-random-name");
        totem.Description = helper.Translation.Get("time-totem-random-description");
        totem.SpriteIndex = 2;

        return totem;
    }

    protected override string GetFeedbackMessage()
    {
        return helper.Translation.Get("feedback-time-totem-random-usage");
    }

    public override void ApplyEffect()
    {
        //_mod.Monitor.Log($"Advancing to random day after {Utility.getDateString()}.", LogLevel.Debug);

        var todayHash = ComputeTodayHash();

        for (var i = 0; i < amountOfUsesThisCycle; i++)
        {
            // Rule: avoid as best as we can having the next random day being today
            var amountOfLoops = 0;
            while (ComputeTodayHash() == todayHash)
            {
                Game1.dayOfMonth = TimeLocked.Random.Next() % 28 + 1;
                Game1.season = (Season)(TimeLocked.Random.Next() % 4);

                if (++amountOfLoops > 100) break; // infinite loops prevention
            }
        }

        Game1.setGraphicsForSeason();
    }

    private static string ComputeTodayHash()
    {
        return Utility.getDateString();
    }
}