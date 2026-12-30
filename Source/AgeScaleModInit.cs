using HarmonyLib;
using Verse;

namespace LifeStageAgeScaling
{
    [StaticConstructorOnStartup]
    public static class AgeScaleModInit
    {
        static AgeScaleModInit()
        {
            var harmony = new Harmony("xcqweas.AgeScaling");
            harmony.PatchAll(typeof(AgeScaleModInit).Assembly);
            if (ModsConfig.IdeologyActive)
                LongEventHandler.ExecuteWhenFinished(() => Patches.ReversalRuntime.Initialize(harmony));
        }
    }
}
