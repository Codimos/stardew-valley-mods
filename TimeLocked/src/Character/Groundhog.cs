using StardewModdingAPI;

namespace TimeLocked.Character;

public class Groundhog : Character
{
    public Groundhog(IMod mod, IModHelper helper, string id) : base(mod, helper, id)
    {
    }

    protected override string GetShortName()
    {
        return "Groundhog";
    }
}