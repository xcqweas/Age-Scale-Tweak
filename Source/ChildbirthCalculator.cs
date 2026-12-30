using System;

namespace LifeStageAgeScaling
{
    public enum BirthMode { Linked, Independent, Vanilla }
    public enum AgelessBirth { FollowFertility, BiologicalAge, PermanentPrime }

    public sealed class ChildbirthOptions
    {
        public BirthMode Mode = BirthMode.Linked;
        public AgelessBirth Ageless = AgelessBirth.FollowFertility;
        public bool PreserveHumans = true;
        public float Minimum, Maximum = .5f, Tail = 1;

        public void Validate()
        {
            if (!Enum.IsDefined(typeof(BirthMode), Mode)) Mode = BirthMode.Linked;
            if (!Enum.IsDefined(typeof(AgelessBirth), Ageless)) Ageless = AgelessBirth.FollowFertility;
            Maximum = Bound(Maximum, 0, .5f, .5f);
            Minimum = Bound(Minimum, 0, Maximum, 0);
            Tail = Bound(Tail, .25f, 3, 1);
        }

        static float Bound(float x, float min, float max, float fallback) =>
            float.IsNaN(x) || float.IsInfinity(x) ? fallback : Math.Max(min, Math.Min(max, x));

        public bool UseLifespan(FertilityOptions f) => Mode == BirthMode.Independent || f.UseLifespanFactor;
    }

    // Only the mother's age contribution is remapped. Eligibility and the final
    // fertility stat have no bearing on quality once a pregnancy exists.
    public readonly struct ChildbirthCurve
    {
        static readonly FertilityOptions Independent = new FertilityOptions();
        readonly FertilityCurve timing;
        readonly double min, max;
        public readonly bool Scaled;
        public readonly double End;
        public bool Permanent => Scaled && timing.Permanent;

        public ChildbirthCurve(AdultProfile mother, ChildbirthOptions options, FertilityOptions fertility,
                               bool ageless, FertilityCurve? custom = null)
        {
            bool prime = ageless && (options.Ageless == AgelessBirth.PermanentPrime ||
                (options.Ageless == AgelessBirth.FollowFertility && fertility.Enabled && fertility.AgelessPrime));
            bool linked = options.Mode == BirthMode.Linked;
            Scaled = mother.Valid && options.Mode != BirthMode.Vanilla &&
                (!linked || fertility.Enabled || prime) &&
                (!mother.Baseline || !options.PreserveHumans || prime);
            min = options.Minimum;
            max = options.Maximum;
            if (!Scaled) timing = FertilityCurve.Vanilla(true);
            else if (linked && custom.HasValue && fertility.RespectCustom) timing = custom.Value;
            else if (linked && mother.Baseline && fertility.PreserveHumans && !prime)
                timing = FertilityCurve.Vanilla(true);
            else timing = FertilityCurve.Milestones(mother, true, linked ? fertility : Independent, prime);
            End = !Scaled ? 65 : timing.Permanent ? double.PositiveInfinity :
                timing.Zero + (timing.Zero - timing.Half) * options.Tail;
        }

        static double Map(double x, double lo, double hi, double from, double to) =>
            lo >= hi ? to : from + (to - from) * (x - lo) / (hi - lo);

        public double EquivalentAge(double age)
        {
            if (!Scaled) return age;
            if (Permanent) return 25;
            if (age < timing.Start) return Map(age, timing.Adult, timing.Start, 18, 20);
            if (age < timing.Peak) return Map(age, timing.Start, timing.Peak, 20, 28);
            if (age < timing.Half) return Map(age, timing.Peak, timing.Half, 28, 35);
            if (age < timing.Zero) return Map(age, timing.Half, timing.Zero, 35, 50);
            return Map(age, timing.Zero, End, 50, 65);
        }

        public double Contribution(double age, Func<double, double> evaluate)
        {
            double raw = evaluate(EquivalentAge(age));
            return Scaled ? Math.Max(min, Math.Min(max, raw)) : raw;
        }

        // Preview fallback for installations without Biotech's ChildBirth definition.
        public static double StandardAge(double age)
        {
            if (age <= 20) return Map(age, 18, 20, .42, .5);
            if (age <= 30) return .5;
            if (age <= 40) return Map(age, 30, 40, .5, .3);
            return Math.Max(0, Map(age, 40, 65, .3, 0));
        }

        public static double Care(double medicine, double cleanliness, double bed, bool indoors, bool lovedOne)
        {
            double Unit(double x) => Math.Max(0, Math.Min(1, x));
            return .25 * Unit(medicine / 20) + .1 * Unit(cleanliness / .6) +
                   .05 * Unit(bed / 5) + (indoors ? .05 : 0) + (lovedOne ? .05 : 0);
        }
    }
}
