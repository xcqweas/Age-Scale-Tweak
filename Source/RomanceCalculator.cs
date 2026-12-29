using System;

namespace LifeStageAgeScaling
{
    public enum Preference { Vanilla, Symmetric, SimilarStages, Indifferent }
    public enum Preset { Vanilla, Conservative, Balanced, Fantasy, Timeless, Custom }

    // Kept independent of Verse so preview and game use identical arithmetic.
    public sealed class RomanceOptions
    {
        public bool Enabled = true, Social = true, PreserveHumans = true, UseLifespanFactor = true;
        public Preference Model;
        public float Tolerance = 1, Exponent = 2, Compression = 2, Floor = .2f, MixedPenalty = 1;

        public static RomanceOptions For(Preset preset)
        {
            var o = new RomanceOptions();
            switch (preset)
            {
                case Preset.Vanilla: o.Enabled = o.Social = false; break;
                case Preset.Conservative: o.Tolerance = .5f; o.Exponent = 1; break;
                case Preset.Fantasy: o.Tolerance = 2; o.Exponent = 4; break;
                case Preset.Timeless: o.Model = Preference.Indifferent; o.PreserveHumans = false; break;
            }
            return o;
        }

        public bool Matches(RomanceOptions o) =>
            Enabled == o.Enabled && Social == o.Social && PreserveHumans == o.PreserveHumans &&
            UseLifespanFactor == o.UseLifespanFactor && Model == o.Model &&
            Tolerance == o.Tolerance && Exponent == o.Exponent && Compression == o.Compression &&
            Floor == o.Floor && MixedPenalty == o.MixedPenalty;

        public void Validate()
        {
            if (!Enum.IsDefined(typeof(Preference), Model)) Model = Preference.Vanilla;
            Tolerance = Bound(Tolerance, 0, 3, 1);
            Exponent = Bound(Exponent, .5f, 5, 2);
            Compression = Bound(Compression, 1, 4, 2);
            Floor = Bound(Floor, 0, 1, .2f);
            MixedPenalty = Bound(MixedPenalty, 0, 2, 1);
        }

        static float Bound(float x, float min, float max, float fallback) =>
            float.IsNaN(x) || float.IsInfinity(x) ? fallback : Math.Max(min, Math.Min(x, max));
    }

    public readonly struct AdultProfile
    {
        public readonly double Age, Adult, Life;
        public readonly bool Human;
        public AdultProfile(double age, double adult, double life, bool human = false)
        {
            Age = age; Adult = adult; Life = life; Human = human;
        }
        public double Span => Life - Adult;
        public double Progress => (Age - Adult) / Span;
        public bool Valid => Adult >= 18 && Age >= Adult && Life > Adult &&
                             !double.IsInfinity(Age) && !double.IsInfinity(Life);
        public bool Baseline => Human && Adult == 18 && Life == 80;
    }

    public readonly struct AgeFactors
    {
        public readonly double Original, Adjusted, OriginalSocial, AdjustedSocial;
        public AgeFactors(double original, double adjusted, double originalSocial, double adjustedSocial)
        {
            Original = original; Adjusted = adjusted;
            OriginalSocial = originalSocial; AdjustedSocial = adjustedSocial;
        }
    }

    public static class RomanceCalculator
    {
        static double Unit(double n) => Math.Max(0, Math.Min(1, n));

        // Signed target age minus observer age. These ramps preserve vanilla's
        // asymmetric preferences for adults. Progress may exceed life expectancy.
        static double Ramp(double gap, bool male) =>
            (male ? gap : -gap) > 0 ? Unit((Math.Abs(gap) - 3) / 7) : Unit((Math.Abs(gap) - 10) / 20);

        public static AgeFactors Evaluate(AdultProfile a, AdultProfile b, bool male, bool mixed, RomanceOptions o)
        {
            if (!a.Valid || !b.Valid) throw new ArgumentException("Expected two valid adult profiles.");
            double years = b.Age - a.Age;
            double original = 1 - .8 * Ramp(years, male);
            double social = .45 - .9 * Unit(Math.Abs(years) / 20);
            if (!o.Enabled || (o.PreserveHumans && a.Baseline && b.Baseline))
                return new AgeFactors(original, original, social, social);

            double difference = b.Progress - a.Progress;
            double gap = difference * Math.Min(62, o.Compression * Math.Sqrt(a.Span * b.Span));
            double r = Math.Pow(Math.Min(1, 62 / a.Span) * Math.Min(1, 62 / b.Span), o.Tolerance / 2d);
            double weight = r + (1 - r) * Math.Pow(Unit(Math.Abs(difference)), o.Exponent);

            double ramp = Ramp(gap, male);
            switch (o.Model)
            {
                case Preference.Symmetric: ramp = (ramp + Ramp(gap, !male)) / 2; break;
                case Preference.SimilarStages: ramp = Unit(Math.Abs(gap) / 15); break;
                case Preference.Indifferent: weight = 0; break;
            }
            double adjusted = 1 - (1 - (double)o.Floor) * Unit(ramp * weight * (mixed ? o.MixedPenalty : 1));
            double adjustedSocial = o.Social ? .45 - .9 * Unit(Math.Abs(gap) / 20) * weight
                                             : social;
            return new AgeFactors(original, adjusted, social, adjustedSocial);
        }
    }
}
