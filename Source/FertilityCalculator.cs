using System;

namespace LifeStageAgeScaling
{
    public enum FertilityShape { Gradual, VanillaLike, Fantasy }

    public sealed class FertilityOptions
    {
        public bool Enabled = true, PreserveHumans = true, RespectCustom = true, UseLifespanFactor = true;
        public bool AgelessPrime;
        public FertilityShape Shape = FertilityShape.Gradual;
        public float Doublings = 4, FemalePeak = .52f, FemaleEnd = .85f, MalePeak = .72f, MaleEnd = 1;

        public void Validate()
        {
            if (!Enum.IsDefined(typeof(FertilityShape), Shape)) Shape = FertilityShape.Gradual;
            Doublings = Bound(Doublings, 2, 8, 4);
            FemalePeak = Bound(FemalePeak, .17f, .90f, .52f);
            MalePeak = Bound(MalePeak, .52f, .95f, .72f);
            FemaleEnd = Bound(FemaleEnd, Math.Max(.52f, FemalePeak + .05f), 1, .85f);
            MaleEnd = Bound(MaleEnd, Math.Max(.75f, MalePeak + .05f), 1.2f, 1);
        }

        static float Bound(float value, float min, float max, float fallback) =>
            Math.Max(min, Math.Min(max, float.IsNaN(value) || float.IsInfinity(value) ? fallback : value));
    }

    // Biological ages at the start of the plateau, its end, 50% and zero.
    // This value is reused for every sample in the settings graph.
    public readonly struct FertilityCurve
    {
        public readonly double Adult, Start, Peak, Half, Zero;
        public readonly bool Female, Permanent;
        public readonly FertilityShape Shape;

        internal FertilityCurve(bool female, FertilityShape shape, double start, double peak,
                       double half, double zero, double adult = 18, bool permanent = false)
        {
            Female = female; Shape = shape; Permanent = permanent;
            Adult = adult; Start = start; Peak = peak; Half = half; Zero = zero;
        }

        public static FertilityCurve Vanilla(bool female) => female
            ? new FertilityCurve(true, FertilityShape.VanillaLike, 20, 28, 35, 50)
            : new FertilityCurve(false, FertilityShape.VanillaLike, 18, 50, 70, 90);

        public static bool ShouldScale(AdultProfile profile, FertilityOptions options, bool ageless) =>
            options.Enabled && profile.Valid &&
            (!profile.Baseline || !options.PreserveHumans || (ageless && options.AgelessPrime));

        public static FertilityCurve For(AdultProfile profile, bool female, FertilityOptions options,
                                         bool ageless = false)
        {
            if (!ShouldScale(profile, options, ageless)) return Vanilla(female);
            return Milestones(profile, female, options, ageless && options.AgelessPrime);
        }

        internal static FertilityCurve Milestones(AdultProfile profile, bool female, FertilityOptions options,
                                                   bool permanent)
        {
            double adult = profile.Adult, span = profile.Span;
            if (permanent)
                return new FertilityCurve(female, options.Shape, adult, double.PositiveInfinity,
                    double.PositiveInfinity, double.PositiveInfinity, adult, true);

            // Interpolate years for short lives and fractions for long lives.
            double benefit = span <= 62 ? 0 : Math.Min(1, Math.Log(span / 62, 2) / options.Doublings);
            double Age(double shortYears, double humanYears, double maximum)
            {
                if (span <= 22) return adult + shortYears * span / 22;
                if (span < 62) return adult + shortYears + (humanYears - shortYears) * (span - 22) / 40;
                return adult + span * (humanYears / 62 * (1 - benefit) + maximum * benefit);
            }

            double start = !female ? adult : span >= 62 ? adult + 2 : Age(1, 2, 0);
            double peakLimit = female ? options.FemalePeak : options.MalePeak;
            double endLimit = female ? options.FemaleEnd : options.MaleEnd;
            // Preserve the relative position of the midpoint when either slider moves.
            double halfLimit = peakLimit + (endLimit - peakLimit) * (female ? 16d / 33 : .5);
            double peak = female ? Age(8, 10, peakLimit) : Age(12, 32, peakLimit);
            double half = female ? Age(12, 17, halfLimit) : Age(18, 52, halfLimit);
            double zero = female ? Age(17, 32, endLimit) : Age(24, 72, endLimit);
            if (options.Shape == FertilityShape.Fantasy)
            {
                // Keep the zero point, compress the decline into its second half.
                peak = (peak + zero) / 2;
                half = (half + zero) / 2;
            }
            return new FertilityCurve(female, options.Shape, start, peak, half, zero, adult);
        }

        // Called only for adults. The game retains all eligibility and non-age modifiers.
        public double At(double age)
        {
            if (Permanent) return 1;
            if (age < Start && Start > Adult)
                return 1 - Math.Min(1, (Start - age) / (Start - Adult)) / 3;
            if (age <= Peak) return 1;
            if (age >= Zero) return 0;
            if (Shape == FertilityShape.VanillaLike)
            {
                if (age <= Half) return 1 - .5 * (age - Peak) / (Half - Peak);
                double t = (age - Half) / (Zero - Half);
                if (!Female) return .5 * (1 - t);
                if (t < 1d / 3) return .5 - 1.2 * t;
                if (t < 2d / 3) return .1 - .24 * (t - 1d / 3);
                return .06 * (1 - t);
            }

            // A smooth fall with horizontal tangents at both ends and exactly 50% at Half.
            double left = (age - Peak) / (Half - Peak);
            double right = (Zero - age) / (Zero - Half);
            double u = left / (left + right);
            return 1 - u * u * (3 - 2 * u);
        }
    }
}
