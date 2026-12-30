using HarmonyLib;
using RimWorld;
using Verse;

namespace LifeStageAgeScaling.Patches
{
    internal static class MaternalAge
    {
        internal static bool Applies(RitualOutcomeComp_PawnAge comp, Precept_Ritual ritual) =>
            comp.roleId == "mother" && comp.curve != null && ritual?.def?.defName == "ChildBirth";

        internal static bool TryQuality(RitualOutcomeComp_PawnAge comp, Pawn mother, out float value)
        {
            value = 0;
            var settings = AgeScaleMod.Settings;
            if (settings == null || settings.Childbirth.Mode == BirthMode.Vanilla) return false;
            var options = settings.Childbirth;
            var fertility = settings.Fertility;
            if (!AdultProfileResolver.TryGet(mother, options.UseLifespan(fertility), out var profile)) return false;

            FertilityCurve? custom = null;
            if (options.Mode == BirthMode.Linked && fertility.RespectCustom &&
                !RaceCurves.TryMaternalTiming(mother, profile.Adult, out custom)) return false;
            var mapping = new ChildbirthCurve(profile, options, fertility,
                FertilityAgeFactorPatch.IsAgeless(mother), custom);
            if (!mapping.Scaled) return false;
            value = (float)mapping.Contribution(profile.Age, age => comp.curve.Evaluate((float)age));
            return true;
        }
    }

    // Abstract quality is used by the preview and births without a running ritual.
    [HarmonyPatch(typeof(RitualOutcomeComp_PawnAge), "GetQualityFactor")]
    static class BirthAgePreviewPatch
    {
        static void Postfix(RitualOutcomeComp_PawnAge __instance, Precept_Ritual ritual,
                            RitualRoleAssignments assignments, QualityFactor __result)
        {
            if (__result == null || assignments == null || !MaternalAge.Applies(__instance, ritual)) return;
            if (!MaternalAge.TryQuality(__instance, assignments.FirstAssignedPawn("mother"), out var value)) return;
            __result.quality = value;
            __result.positive = value > 0;
            __result.qualityChange = value.ToString("+0.#%;-0.#%;0%");
        }
    }

    // Active childbirth rituals sum the offsets directly. Never multiply total quality.
    [HarmonyPatch(typeof(RitualOutcomeComp_PawnAge), "QualityOffset")]
    static class BirthAgeRitualPatch
    {
        static void Postfix(RitualOutcomeComp_PawnAge __instance, LordJob_Ritual ritual, ref float __result)
        {
            if (!MaternalAge.Applies(__instance, ritual?.Ritual)) return;
            if (MaternalAge.TryQuality(__instance, ritual.PawnWithRole("mother"), out var value))
                __result = value;
        }
    }
}
