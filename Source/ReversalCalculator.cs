using System;

namespace LifeStageAgeScaling
{
    public enum DemandAge { Lifespan, AdultRelative, Prime, Vanilla }
    public enum ReversalScale { Vanilla, Fixed, SquareRoot, Proportional, MatchInterval }

    public sealed class ReversalOptions
    {
        public bool Enabled = true, UseLifespan = true;
        public bool ExemptAgeless = true, ExemptStopped = true, ExemptDiseaseFree, ExemptDeathless;
        public DemandAge Threshold;
        public ReversalScale Interval, Amount;
        public float Ratio = .3125f, AdultYears = 2, IntervalYears = 1, AmountYears = 1;

        public void Validate()
        {
            if (!Enum.IsDefined(typeof(DemandAge), Threshold)) Threshold = DemandAge.Lifespan;
            if (!Enum.IsDefined(typeof(ReversalScale), Interval) || Interval == ReversalScale.MatchInterval)
                Interval = ReversalScale.Vanilla;
            if (!Enum.IsDefined(typeof(ReversalScale), Amount)) Amount = ReversalScale.Vanilla;
            Ratio = Bound(Ratio, 0, 1, .3125f);
            AdultYears = Bound(AdultYears, 0, 20, 2);
            IntervalYears = Bound(IntervalYears, .05f, 100, 1);
            AmountYears = Bound(AmountYears, .05f, 100, 1);
        }

        static float Bound(float value, float min, float max, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));

        public bool Exempt(bool ageless, bool stopped, bool diseaseFree, bool deathless) =>
            Enabled && ((ageless && ExemptAgeless) || (stopped && ExemptStopped) ||
                        (diseaseFree && ExemptDiseaseFree) || (deathless && ExemptDeathless));
    }

    public readonly struct ReversalPlan
    {
        public const long Year = 3600000, Day = 60000, VanillaThreshold = 25 * Year;
        public readonly double Threshold, Interval, Amount;

        public ReversalPlan(AdultProfile profile, ReversalOptions o, FertilityOptions fertility)
        {
            Threshold = 25;
            Interval = Amount = 1;
            if (!o.Enabled || !profile.Valid) return;

            switch (o.Threshold)
            {
                case DemandAge.Lifespan: Threshold = profile.Life * o.Ratio; break;
                case DemandAge.AdultRelative: Threshold = profile.Adult + profile.Span * (7d / 62); break;
                case DemandAge.Prime:
                    // A common reference for all pawns. Age 25 is 5/8 through the human 20–28 plateau.
                    var timing = FertilityCurve.For(profile, true, fertility);
                    Threshold = timing.Start + (timing.Peak - timing.Start) * .625;
                    break;
            }
            if (o.Threshold != DemandAge.Vanilla)
                Threshold = Math.Max(profile.Adult + o.AdultYears, Threshold);
            Interval = Scale(o.Interval, o.IntervalYears, profile.Life);
            Amount = o.Amount == ReversalScale.MatchInterval ? Interval : Scale(o.Amount, o.AmountYears, profile.Life);
        }

        static double Scale(ReversalScale mode, float fixedYears, double life)
        {
            switch (mode)
            {
                case ReversalScale.Fixed: return fixedYears;
                case ReversalScale.SquareRoot: return Math.Sqrt(life / 80);
                case ReversalScale.Proportional: return life / 80;
                default: return 1;
            }
        }

        public long ThresholdTicks => (long)Math.Round(Math.Min(Threshold, 1e10) * Year);
        public long IntervalTicks => Math.Max(1L, (long)Math.Round(Math.Min(Interval, 1e10) * Year));
        public int ReversalTicks(double agingSpeed, long ticksSinceAdulthood = long.MaxValue) =>
            (int)Math.Max(0, Math.Min(Math.Min(int.MaxValue, ticksSinceAdulthood), Year * Amount * agingSpeed));

        // Without a pawn the pod can show a fixed base amount, before the aging multiplier.
        public static int UntunedTicks(ReversalOptions options, int original)
        {
            if (!options.Enabled) return original;
            if (options.Amount == ReversalScale.Fixed) return (int)(Year * (double)options.AmountYears);
            if (options.Amount == ReversalScale.MatchInterval && options.Interval == ReversalScale.Fixed)
                return (int)(Year * (double)options.IntervalYears);
            return original;
        }

        // Vanilla saves max(reset age, 25 years) plus its grace period.
        // The additional reset age disambiguates early treatments in short-lived races.
        public long Deadline(long saved, bool treated, long resetAge = -1)
        {
            if (saved == long.MaxValue || saved < 0) return saved;
            long threshold = ThresholdTicks;
            if (resetAge >= 0)
            {
                long grace = saved - Math.Max(resetAge, VanillaThreshold);
                if (grace > 0 && (treated ? grace == Year : grace <= 40 * Day))
                    return Math.Max(resetAge, threshold) + (treated ? IntervalTicks : grace);
            }
            if (treated)
            {
                long basis = saved - Year;
                if (basis == VanillaThreshold) basis = threshold;
                return Math.Max(basis, threshold) + IntervalTicks;
            }
            if (threshold == VanillaThreshold) return saved;
            if (saved >= VanillaThreshold && saved <= VanillaThreshold + 40 * Day)
                return threshold + (saved - VanillaThreshold);
            // Old saves do not record the exact roll for older recruits.
            return saved < threshold ? threshold + 20 * Day : saved;
        }
    }
}
