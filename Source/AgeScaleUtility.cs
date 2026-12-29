using UnityEngine;
using Verse;

namespace LifeStageAgeScaling
{
    public static class AgeScaleUtility
    {
        public const float HumanLifeExpectancy = 80f;

        public static float BiologicalAge(Pawn pawn)
        {
            return pawn.ageTracker.AgeBiologicalYearsFloat;
        }

        public static float LifeExpectancy(Pawn pawn)
        {
            return Mathf.Max(pawn?.RaceProps?.lifeExpectancy ?? HumanLifeExpectancy, 1f);
        }

        public static float FirstReproductiveAge(Pawn pawn)
        {
            if (pawn?.RaceProps?.lifeStageAges != null)
            {
                foreach (LifeStageAge stage in pawn.RaceProps.lifeStageAges)
                {
                    if (stage.def.reproductive)
                        return stage.minAge;
                }
            }

            return 13f;
        }

        public static float BiologicalMaturityAge(Pawn pawn)
        {
            float reproductive = FirstReproductiveAge(pawn);
            float life = LifeExpectancy(pawn);

            // Prevent long-lived races from becoming "full adults" at 13
            // just because the race mod reused human reproductive ages.
            return Mathf.Max(reproductive, life * 0.10f);
        }

        public static float AdultProgress(Pawn pawn)
        {
            float age = BiologicalAge(pawn);
            float maturity = BiologicalMaturityAge(pawn);
            float life = LifeExpectancy(pawn);

            return Mathf.Clamp01((age - maturity) / Mathf.Max(1f, life - maturity));
        }

        public static float SmoothStep(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public static float LongevityPrimeMultiplier(float lifeExpectancy)
        {
            float ratio = Mathf.Max(1f, lifeExpectancy / HumanLifeExpectancy);
            float bonus = Mathf.Log(ratio, 2f) * 0.2f;

            return Mathf.Clamp(1f + bonus, 1f, 1.8f);
        }

        public static float FertilityFactor(Pawn pawn)
        {
            if (pawn == null)
                return 0f;

            return pawn.gender == Gender.Male
                ? FertilityFactorMale(pawn)
                : FertilityFactorFemale(pawn);
        }

        public static float FertilityFactorFemale(Pawn pawn)
        {
            float age = BiologicalAge(pawn);
            float reproductive = FirstReproductiveAge(pawn);
            float maturity = BiologicalMaturityAge(pawn);
            float life = LifeExpectancy(pawn);

            if (age < reproductive)
            {
                return 0f;
            }

            if (age < maturity)
            {
                float t = SmoothStep((age - reproductive) / Mathf.Max(1f, maturity - reproductive));
                return Mathf.Lerp(0.15f, 0.7f, t);
            }

            float p = AdultProgress(pawn);
            float primeMult = LongevityPrimeMultiplier(life);

            float peakStart = 0.03f;
            float peakEnd = Mathf.Min(0.16f * primeMult, 0.32f);
            float declineStart = Mathf.Min(0.22f * primeMult, 0.40f);
            float infertile = Mathf.Min(0.85f, 0.55f * primeMult);

            if (p < peakStart)
            {
                float t = SmoothStep(p / peakStart);
                return Mathf.Lerp(0.7f, 1f, t);
            }

            if (p < peakEnd)
            {
                return 1f;
            }

            if (p < declineStart)
            {
                float t = SmoothStep((p - peakEnd) / Mathf.Max(0.001f, declineStart - peakEnd));
                return Mathf.Lerp(1f, 0.9f, t);
            }

            if (p < infertile)
            {
                float t = SmoothStep((p - declineStart) / Mathf.Max(0.001f, infertile - declineStart));
                return Mathf.Lerp(0.9f, 0f, t);
            }

            return 0f;
        }

        public static float FertilityFactorMale(Pawn pawn)
        {
            float age = BiologicalAge(pawn);
            float reproductive = FirstReproductiveAge(pawn);
            float maturity = BiologicalMaturityAge(pawn);
            float life = LifeExpectancy(pawn);

            if (age < reproductive)
                return 0f;

            if (age < maturity)
            {
                float t = SmoothStep((age - reproductive) / Mathf.Max(1f, maturity - reproductive));
                return Mathf.Lerp(0.2f, 0.8f, t);
            }

            float p = AdultProgress(pawn);
            float primeMult = Mathf.Lerp(1f, LongevityPrimeMultiplier(life), 0.5f);

            float peakStart = 0.03f;
            float peakEnd = Mathf.Min(0.35f * primeMult, 0.55f);
            float declineStart = Mathf.Min(0.45f * primeMult, 0.65f);
            float infertile = 0.95f;

            if (p < peakStart)
            {
                float t = SmoothStep(p / peakStart);
                return Mathf.Lerp(0.8f, 1f, t);
            }

            if (p < peakEnd)
                return 1f;

            if (p < declineStart)
            {
                float t = SmoothStep((p - peakEnd) / Mathf.Max(0.001f, declineStart - peakEnd));
                return Mathf.Lerp(1f, 0.9f, t);
            }

            if (p < infertile)
            {
                float t = SmoothStep((p - declineStart) / Mathf.Max(0.001f, infertile - declineStart));
                return Mathf.Lerp(0.9f, 0.15f, t);
            }

            return 0.15f;
        }

        public static float BirthQualityFactor(Pawn mother)
        {
            if (mother == null)
                return 1f;

            float age = BiologicalAge(mother);
            float reproductive = FirstReproductiveAge(mother);
            float maturity = BiologicalMaturityAge(mother);
            float life = LifeExpectancy(mother);

            if (age < reproductive)
                return 0.8f;

            if (age < maturity)
            {
                float t = SmoothStep((age - reproductive) / Mathf.Max(1f, maturity - reproductive));
                return Mathf.Lerp(0.85f, 0.96f, t);
            }

            float p = AdultProgress(mother);
            float primeMult = LongevityPrimeMultiplier(life);

            float primeStart = 0.03f;
            float primeEnd = Mathf.Min(0.14f * primeMult, 0.30f);
            float declineStart = Mathf.Min(0.24f * primeMult, 0.42f);
            float declineEnd = 0.55f;

            if (p < primeStart)
            {
                float t = SmoothStep(p / primeStart);
                return Mathf.Lerp(0.96f, 1f, t);
            }

            if (p < primeEnd)
                return 1f;

            if (p < declineStart)
            {
                float t = SmoothStep((p - primeEnd) / Mathf.Max(0.001f, declineStart - primeEnd));
                return Mathf.Lerp(1f, 0.94f, t);
            }

            if (p < declineEnd)
            {
                float t = SmoothStep((p - declineStart) / Mathf.Max(0.001f, declineEnd - declineStart));
                return Mathf.Lerp(0.94f, 0.7f, t);
            }

            return 0.7f;
        }
    }
}
