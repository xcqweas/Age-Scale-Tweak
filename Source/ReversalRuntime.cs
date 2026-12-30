using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LifeStageAgeScaling.Patches
{
    internal static class ReversalRuntime
    {
        const string LegacyOwner = "xcqweas.AgeReversalDemandTweak";
        internal static bool LegacyLoaded { get; private set; }
        static GeneDef ageless, diseaseFree, deathless;
        static string originalDescription;
        internal static ReversalOptions Options => AgeScaleMod.Settings?.Reversal;
        static bool initialized;
        internal static bool Enabled => initialized && Options?.Enabled == true;

        internal static void Initialize(Harmony harmony)
        {
            ageless = DefDatabase<GeneDef>.GetNamedSilentFail("Ageless");
            diseaseFree = DefDatabase<GeneDef>.GetNamedSilentFail("DiseaseFree");
            deathless = DefDatabase<GeneDef>.GetNamedSilentFail("Deathless");
            LegacyLoaded = ModsConfig.IsActive(LegacyOwner.ToLowerInvariant());
            if (LegacyLoaded)
            {
                // Only the standalone tweak's four overlapping postfixes, for this session.
                void Remove(Type type, string method)
                {
                    var target = AccessTools.Method(type, method);
                    if (target != null && Harmony.GetPatchInfo(target)?.Owners.Contains(LegacyOwner) == true)
                        harmony.Unpatch(target, HarmonyPatchType.Postfix, LegacyOwner);
                }
                Remove(typeof(ThoughtWorker_AgeReversalDemanded), "ShouldHaveThought");
                Remove(typeof(ThoughtWorker_AgeReversalDemanded), "CanHaveThought");
                Remove(typeof(Alert_AgeReversalDemandNear), "CalcPawnsNearDeadline");
                Remove(typeof(Alert_AgeReversalDemandNear), "GetReport");
            }
            originalDescription = PreceptDefOf.AgeReversal_Demanded?.description;
            initialized = true;
            UpdateDescription();
        }

        internal static void UpdateDescription()
        {
            if (!initialized || originalDescription == null || Options == null) return;
            var o = Options;
            string age = o.Threshold == DemandAge.Lifespan ? $"{o.Ratio * 100:0.##}% of life expectancy" :
                o.Threshold == DemandAge.AdultRelative ? "7/62 of the way through adulthood" :
                o.Threshold == DemandAge.Prime ? "the equivalent of human age 25 in the reproductive prime" : "age 25";
            string gap = o.Interval == ReversalScale.Vanilla ? "one biological year" :
                o.Interval == ReversalScale.Fixed ? $"{o.IntervalYears:0.##} biological years" :
                o.Interval == ReversalScale.SquareRoot ? "sqrt(lifespan / 80) years" :
                "lifespan divided by 80, in years";
            string floor = o.Threshold == DemandAge.Vanilla ? "" : $" (at least {o.AdultYears:0.#} years after adulthood)";
            PreceptDefOf.AgeReversal_Demanded.description = o.Enabled ?
                $"Eligible adults expect biosculpter age reversal starting at {age}{floor}. Treatment interval is {gap}." :
                LegacyLoaded ? "From age 25, a yearly age reversal treatment is expected in a biosculpter pod." : originalDescription;
        }

        internal static bool Exempt(Pawn pawn)
        {
            var genes = pawn?.genes;
            if (genes == null) return false;
            bool Has(GeneDef def) => def != null && genes.HasActiveGene(def);
            var o = Options;
            return (o.ExemptAgeless && Has(ageless)) || (o.ExemptStopped && genes.BiologicalAgeTickFactor <= 0) ||
                   (o.ExemptDiseaseFree && Has(diseaseFree)) || (o.ExemptDeathless && Has(deathless));
        }

        internal static bool TryPlan(Pawn pawn, out ReversalPlan plan)
        {
            plan = default;
            if (!Enabled || !AdultProfileResolver.TryGet(pawn, Options.UseLifespan, out var profile, true)) return false;
            plan = new ReversalPlan(profile, Options, AgeScaleMod.Settings.Fertility);
            return true;
        }
    }

    // Replace only the age comparison. Vanilla still handles ownership, slavery,
    // expectation level, mood stages and the near-deadline alert.
    [HarmonyPatch(typeof(ThoughtWorker_AgeReversalDemanded), "ShouldHaveThought")]
    static class ReversalThoughtPatch
    {
        static int RequiredAge(int original, Pawn pawn)
        {
            if (!ReversalRuntime.Enabled) return original;
            if (ReversalRuntime.Exempt(pawn)) return int.MaxValue;
            if (!ReversalRuntime.TryPlan(pawn, out var plan)) return original;
            return pawn.ageTracker.AgeBiologicalTicks >= plan.ThresholdTicks ? 0 : int.MaxValue;
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            bool found = false;
            foreach (var instruction in instructions)
            {
                yield return instruction;
                if (found || !instruction.LoadsConstant(25)) continue;
                found = true;
                yield return new CodeInstruction(OpCodes.Ldarg_1);
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ReversalThoughtPatch), nameof(RequiredAge)));
            }
            if (!found) Log.Warning("[Age Scaling] Could not locate the age reversal thought threshold.");
        }
    }

    // Keep vanilla's stored deadline intact. Remember when the random grace period
    // was rolled because vanilla's age-25 floor loses this information.
    internal sealed class ReversalReset
    {
        static readonly ConditionalWeakTable<Pawn_AgeTracker, ReversalReset> Dates =
            new ConditionalWeakTable<Pawn_AgeTracker, ReversalReset>();
        long age = -1;
        internal static long Read(Pawn_AgeTracker tracker) =>
            Dates.TryGetValue(tracker, out var value) ? value.age : -1;
        internal static void Record(Pawn_AgeTracker tracker, long ticks)
        {
            if (ticks < 0) Dates.Remove(tracker);
            else Dates.GetValue(tracker, _ => new ReversalReset()).age = ticks;
        }
    }

    [HarmonyPatch(typeof(Pawn_AgeTracker), "ResetAgeReversalDemand")]
    static class ReversalResetPatch
    {
        static void Prefix(long ___ageReversalDemandedAtAgeTicks, out long __state) =>
            __state = ___ageReversalDemandedAtAgeTicks;

        static void Postfix(Pawn_AgeTracker __instance, Pawn_AgeTracker.AgeReversalReason __0,
                            long ___ageReversalDemandedAtAgeTicks, long __state)
        {
            // Two treatments below age 25 can both write the same vanilla deadline.
            if (ModsConfig.IdeologyActive && (__0 == Pawn_AgeTracker.AgeReversalReason.ViaTreatment ||
                                             ___ageReversalDemandedAtAgeTicks != __state))
                ReversalReset.Record(__instance, __instance.AgeBiologicalTicks);
        }
    }

    [HarmonyPatch(typeof(Pawn_AgeTracker), "ExposeData")]
    static class ReversalSavePatch
    {
        static void Postfix(Pawn_AgeTracker __instance)
        {
            if (Scribe.mode != LoadSaveMode.Saving && Scribe.mode != LoadSaveMode.LoadingVars) return;
            long age = ReversalReset.Read(__instance);
            Scribe_Values.Look(ref age, "ageScalingReversalResetTicks", -1L);
            if (Scribe.mode == LoadSaveMode.LoadingVars) ReversalReset.Record(__instance, age);
        }
    }

    [HarmonyPatch(typeof(Pawn_AgeTracker), "AgeReversalDemandedDeadlineTicks", MethodType.Getter)]
    static class ReversalDeadlinePatch
    {
        static void Postfix(Pawn_AgeTracker __instance, Pawn ___pawn, long ___ageReversalDemandedAtAgeTicks, ref long __result)
        {
            if (___ageReversalDemandedAtAgeTicks == long.MaxValue ||
                !ReversalRuntime.TryPlan(___pawn, out var plan)) return;
            bool treated = __instance.LastAgeReversalReason == Pawn_AgeTracker.AgeReversalReason.ViaTreatment;
            long saved = ___ageReversalDemandedAtAgeTicks;
            __result += plan.Deadline(saved, treated, ReversalReset.Read(__instance)) - saved;
        }
    }

    [HarmonyPatch(typeof(JobGiver_GetAgeReversal), "GetBiosculpterPod")]
    static class ReversalAutoPatch
    {
        static bool Prefix(Pawn pawn) => !ReversalRuntime.Enabled || !ReversalRuntime.Exempt(pawn);
    }

    // Change only the number of ticks subtracted. Keep vanilla's adulthood clamp,
    // completion message, timer reset, job logic and manual pod access.
    [HarmonyPatch(typeof(CompBiosculpterPod_AgeReversalCycle), "CycleCompleted")]
    static class ReversalAmountPatch
    {
        internal static int Amount(int original, Pawn pawn)
        {
            if (!ReversalRuntime.Enabled || ReversalRuntime.Options.Amount == ReversalScale.Vanilla) return original;
            if (pawn == null) return ReversalPlan.UntunedTicks(ReversalRuntime.Options, original);
            if (!ReversalRuntime.TryPlan(pawn, out var plan)) return original;
            var tracker = pawn.ageTracker;
            long adult = (long)(Math.Max(18d, tracker.AdultMinAge) * ReversalPlan.Year);
            return plan.ReversalTicks(tracker.AdultAgingMultiplier, tracker.AgeBiologicalTicks - adult);
        }

        internal static IEnumerable<CodeInstruction> Adjust(IEnumerable<CodeInstruction> instructions, bool description)
        {
            // CycleCompleted stores the multiplied ticks in local 0. Description
            // reads that local a second time for formatting, after the rate adjustment.
            var list = new List<CodeInstruction>(instructions);
            int index = description ? list.FindLastIndex(c => c.opcode == OpCodes.Ldloc_0)
                : list.FindIndex(c => c.opcode == OpCodes.Stloc_0) - 1;
            if (index < 0 || (!description && list[index].opcode != OpCodes.Conv_I4))
            {
                Log.Warning("[Age Scaling] Could not locate age reversal cycle duration.");
                return list;
            }
            list.Insert(index + 1, new CodeInstruction(OpCodes.Ldarg_1));
            list.Insert(index + 2, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ReversalAmountPatch), nameof(Amount))));
            return list;
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) => Adjust(instructions, false);
    }

    [HarmonyPatch(typeof(CompBiosculpterPod_AgeReversalCycle), "Description")]
    static class ReversalDescriptionPatch
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
            ReversalAmountPatch.Adjust(instructions, true);
    }
}
