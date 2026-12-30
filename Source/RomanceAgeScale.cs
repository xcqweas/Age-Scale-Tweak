using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LifeStageAgeScaling.Patches
{
    internal static class AdultProfileResolver
    {
        static readonly StatDef Lifespan = DefDatabase<StatDef>.GetNamedSilentFail("LifespanFactor");

        internal static bool TryGet(Pawn pawn, bool useLifespanFactor, out AdultProfile profile,
                                    bool forFutureDeadline = false)
        {
            profile = default;
            if (pawn?.ageTracker == null || pawn.RaceProps?.Humanlike != true ||
                !pawn.DevelopmentalStage.Adult()) return false;

            double age = pawn.ageTracker.AgeBiologicalYearsFloat;
            double adult = Math.Max(18, pawn.ageTracker.AdultMinAge);
            if (age < adult && !forFutureDeadline) return false;
            double life = pawn.RaceProps.lifeExpectancy;
            // Biological age already accounts for genes that slow or stop aging.
            if (useLifespanFactor && Lifespan != null) life *= pawn.GetStatValue(Lifespan);
            profile = new AdultProfile(Math.Max(age, adult), adult, life, pawn.def == ThingDefOf.Human);
            return profile.Valid;
        }

    }

    internal static class RomanceAdapter
    {
        internal const string Har = "rimworld.erdelf.alien_race.main";

        internal static bool TryEvaluate(Pawn a, Pawn b, bool social, out AgeFactors result)
        {
            result = default;
            var o = AgeScaleMod.Settings?.Options;
            if (o == null || !o.Enabled || (social && !o.Social) || a == b ||
                !AdultProfileResolver.TryGet(a, o.UseLifespanFactor, out var first) ||
                !AdultProfileResolver.TryGet(b, o.UseLifespanFactor, out var second) ||
                (o.PreserveHumans && first.Baseline && second.Baseline)) return false;

            bool mixed = a.def != b.def || first.Adult != second.Adult || first.Life != second.Life;
            result = RomanceCalculator.Evaluate(first, second, a.gender == Gender.Male, mixed, o);
            return true;
        }
    }

    [HarmonyPatch(typeof(Pawn_RelationsTracker), "LovinAgeFactor", typeof(Pawn))]
    static class LovinAgeFactorPatch
    {
        [HarmonyAfter(RomanceAdapter.Har)]
        [HarmonyPriority(Priority.Last)]
        static void Postfix(Pawn ___pawn, Pawn __0, ref float __result)
        {
            // Vanilla applies no directional age preference to a genderless observer.
            if (___pawn?.gender == Gender.None) return;
            // Neither enable a blocked match nor discard other mods' multipliers.
            if (__result <= 0 || !RomanceAdapter.TryEvaluate(___pawn, __0, false, out var age)) return;
            __result *= (float)(age.Adjusted / age.Original);
        }
    }

    [HarmonyPatch(typeof(Pawn_RelationsTracker), "CompatibilityWith", typeof(Pawn))]
    static class SocialAgePatch
    {
        [HarmonyAfter(RomanceAdapter.Har)]
        [HarmonyPriority(Priority.Last)]
        static void Postfix(Pawn ___pawn, Pawn __0, ref float __result)
        {
            if (__result == 0 && ___pawn?.def != __0?.def) return;
            if (!RomanceAdapter.TryEvaluate(___pawn, __0, true, out var age)) return;
            // Preserve the random per-pair social offset, including HAR's cross-race result.
            __result += (float)(age.AdjustedSocial - age.OriginalSocial);
        }
    }
}
