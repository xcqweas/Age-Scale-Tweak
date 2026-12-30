using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LifeStageAgeScaling.Patches
{
    [HarmonyPatch(typeof(StatPart_FertilityByGenderAge), "AgeFactor", typeof(Pawn))]
    static class FertilityAgeFactorPatch
    {
        static readonly GeneDef Ageless = DefDatabase<GeneDef>.GetNamedSilentFail("Ageless");
        internal static bool IsAgeless(Pawn pawn) => Ageless != null && pawn.genes?.HasActiveGene(Ageless) == true;

        [HarmonyAfter(RomanceAdapter.Har)]
        [HarmonyPriority(Priority.Last)]
        static void Postfix(Pawn pawn, SimpleCurve ___femaleFertilityAgeFactor,
                            SimpleCurve ___maleFertilityAgeFactor, ref float __result)
        {
            var o = AgeScaleMod.Settings?.Fertility;
            if (o == null || !o.Enabled || pawn == null || pawn.gender == Gender.None ||
                !AdultProfileResolver.TryGet(pawn, o.UseLifespanFactor, out var profile) ||
                !pawn.ageTracker.CurLifeStage.reproductive) return;

            bool ageless = o.AgelessPrime && IsAgeless(pawn);
            if (!FertilityCurve.ShouldScale(profile, o, ageless)) return;

            bool female = pawn.gender == Gender.Female;
            if (o.RespectCustom)
            {
                var curve = female ? ___femaleFertilityAgeFactor : ___maleFertilityAgeFactor;
                if (!RaceCurves.IsDefault(pawn, curve, female)) return;
                // Also preserve earlier patches that alter just this pawn's age result.
                if (Math.Abs(__result - FertilityCurve.Vanilla(female).At(profile.Age)) > .0001) return;
            }
            __result = (float)FertilityCurve.For(profile, female, o, ageless).At(profile.Age);
        }
    }

    internal static class RaceCurves
    {
        // HAR supplies copies of the vanilla curves even for races with no override.
        // Read the race definition once, without initializing HAR's patch classes.
        static readonly ConditionalWeakTable<ThingDef, RaceData> Cache = new ConditionalWeakTable<ThingDef, RaceData>();
        static readonly float[] Female = { 14, 0, 20, 1, 28, 1, 35, .5f, 40, .1f, 45, .02f, 50, 0 };
        static readonly float[] Male = { 14, 0, 18, 1, 50, 1, 90, 0 };

        sealed class RaceData
        {
            public readonly bool Alien;
            public readonly SimpleCurve FemaleCurve, MaleCurve;

            public RaceData(ThingDef def)
            {
                Alien = IsAlienRace(def.GetType());
                if (!Alien) return;
                var settings = Read(Read(Read(def, "alienRace"), "generalSettings"), "reproduction");
                FemaleCurve = Read(settings, "femaleFertilityAgeFactor") as SimpleCurve;
                MaleCurve = Read(settings, "maleFertilityAgeFactor") as SimpleCurve;
            }

            static object Read(object owner, string name) =>
                owner?.GetType().GetField(name)?.GetValue(owner);
        }

        internal static bool IsDefault(Pawn pawn, SimpleCurve curve, bool female)
        {
            var data = Cache.GetValue(pawn.def, def => new RaceData(def));
            if (data.Alien) curve = female ? data.FemaleCurve : data.MaleCurve;
            return MatchesDefault(curve, female);
        }

        static bool MatchesDefault(SimpleCurve curve, bool female)
        {
            var points = female ? Female : Male;
            if (curve == null || curve.PointsCount * 2 != points.Length) return false;
            for (int i = 0; i < curve.PointsCount; i++)
                if (curve[i].x != points[2 * i] || curve[i].y != points[2 * i + 1]) return false;
            return true;
        }

        // Link a custom HAR curve only when it has an identifiable adult plateau
        // and a single decline. Unusual shapes keep their original age contribution.
        internal static bool TryMaternalTiming(Pawn pawn, double adult, out FertilityCurve? timing)
        {
            timing = null;
            var data = Cache.GetValue(pawn.def, def => new RaceData(def));
            var curve = data.FemaleCurve;
            if (!data.Alien || MatchesDefault(curve, true)) return true;
            if (curve == null || curve.PointsCount < 2) return false;
            double top = curve.MaxY;
            if (top <= 0) return false;
            double start = -1, peak = -1, half = -1, zero = -1;
            for (int i = 0; i < curve.PointsCount; i++)
            {
                var p = curve[i];
                if (start < 0)
                {
                    if (p.y == top) start = peak = p.x;
                    continue;
                }
                var prev = curve[i - 1];
                if (p.y > prev.y || p.x <= prev.x || p.y < 0) return false;
                if (p.y == top) peak = p.x;
                if (half < 0 && p.y <= top / 2)
                    half = prev.x + (p.x - prev.x) * (prev.y - top / 2) / (prev.y - p.y);
                if (p.y == 0 && zero < 0) zero = p.x;
            }
            start = Math.Max(start, adult);
            if (!(start <= peak && peak < half && half < zero)) return false;
            timing = new FertilityCurve(true, FertilityShape.VanillaLike, start, peak, half, zero, adult);
            return true;
        }

        static bool IsAlienRace(Type type)
        {
            while (type != null && type != typeof(ThingDef))
            {
                if (type.FullName == "AlienRace.ThingDef_AlienRace") return true;
                type = type.BaseType;
            }
            return false;
        }
    }
}
