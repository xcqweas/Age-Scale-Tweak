using System;
using LifeStageAgeScaling.Patches;
using UnityEngine;
using Verse;

namespace LifeStageAgeScaling
{
    internal sealed partial class AgeScalingWindow
    {
        static readonly string[] ThresholdNames = { "Lifespan ratio", "Adult-relative", "Prime years", "Vanilla (25)" };
        static readonly string[] IntervalNames = { "Vanilla", "Fixed", "Square root", "Proportional" };
        static readonly string[] AmountNames = { "Vanilla", "Fixed", "Square root", "Proportional", "Match interval" };
        readonly Sample reversalPawn = new Sample(3, false);
        Vector2 reversalScroll;
        bool reversalExpanded = true, agelessExample, stoppedExample, diseaseFreeExample, deathlessExample;
        string intervalText, amountText;
        float exampleRate = 1;

        void ReversalControls(float w, RomanceSettings settings)
        {
            var o = settings.Reversal;
            Check(w, 0, "Enable age reversal scaling", ref o.Enabled,
                "Requires Ideology. Disable for vanilla behavior, including treatment intervals and amounts.");
            Widgets.Label(new Rect(0, 34, 105, 30), "Demand age");
            if (Widgets.ButtonText(new Rect(110, 34, w - 110, 30), ThresholdNames[(int)o.Threshold] + "  ▾"))
                Menu(ThresholdNames, i => o.Threshold = (DemandAge)i);

            if (o.Threshold == DemandAge.Lifespan)
            {
                Widgets.Label(new Rect(0, 70, w, 25), "Share of life expectancy");
                Right(new Rect(0, 70, w, 25), (o.Ratio * 100).ToString("0.##") + "%");
                o.Ratio = Widgets.HorizontalSlider(new Rect(0, 96, w, 20), o.Ratio, 0, 1, roundTo: .0025f);
            }
            else
            {
                string note = o.Threshold == DemandAge.AdultRelative ? "Begins 7/62 of the way through adult life." :
                    o.Threshold == DemandAge.Prime ? "Begins 5/8 through the female fertility plateau for all adults." :
                    "Uses age 25 regardless of the minimum below.";
                Widgets.Label(new Rect(0, 69, w, 50), note);
            }
            Slider(w, 122, "Minimum years after adulthood", ref o.AdultYears, 0, 20,
                "Applies to scaled demand ages only. Manual treatments stay available.", step: .5f);
            Check(w, 174, "Use lifespan stat", ref o.UseLifespan,
                "Multiply racial life expectancy by LifespanFactor. No additional adjustment for slowed aging.");
            Widgets.DrawLineHorizontal(0, 207, w);
            ScheduleRow(w, 216, o, false);
            ScheduleRow(w, 255, o, true);
            Widgets.Label(new Rect(0, 293, w, 49), "Fixed values are in years. Matching the interval reverses one interval per treatment at normal aging speed.");
            Widgets.DrawLineHorizontal(0, 348, w);
            Widgets.Label(new Rect(0, 354, w, 26), "Exempt from demands and auto visits");
            Check(w, 381, "Ageless", ref o.ExemptAgeless, "Active Biotech Ageless gene.");
            Check(w, 409, "Stopped biological aging", ref o.ExemptStopped,
                "Active genes reducing aging to zero. If both exemptions apply, disable both to allow demands.");
            Check(w, 437, "Non-senescent", ref o.ExemptDiseaseFree, "Active Biotech Non-senescent gene.");
            Check(w, 465, "Deathless", ref o.ExemptDeathless, "Active Biotech Deathless gene.");
            if (Widgets.ButtonText(new Rect(0, 501, w, 31), "Restore age reversal defaults"))
            {
                settings.Reversal = new ReversalOptions();
                intervalText = amountText = null;
                reversalPawn.Load(3);
                agelessExample = stoppedExample = diseaseFreeExample = deathlessExample = false;
                exampleRate = 1;
            }
        }

        void ScheduleRow(float w, float y, ReversalOptions o, bool amount)
        {
            var names = amount ? AmountNames : IntervalNames;
            var mode = amount ? o.Amount : o.Interval;
            bool fixedYears = mode == ReversalScale.Fixed;
            Widgets.Label(new Rect(0, y, 105, 32), amount ? "Years reversed" : "Interval");
            var rect = new Rect(110, y, w - 110 - (fixedYears ? 82 : 0), 32);
            if (Widgets.ButtonText(rect, names[(int)mode] + "  ▾"))
                Menu(names, i => { if (amount) o.Amount = (ReversalScale)i; else o.Interval = (ReversalScale)i; });
            TooltipHandler.TipRegion(rect,
                "Vanilla is one year. Proportional uses lifespan / 80. Square root uses the square root of that ratio. Fixed accepts 0.05 to 100 years.");
            if (!fixedYears) return;
            var box = new Rect(w - 76, y, 76, 32);
            if (amount) Widgets.TextFieldNumeric(box, ref o.AmountYears, ref amountText, .05f, 100);
            else Widgets.TextFieldNumeric(box, ref o.IntervalYears, ref intervalText, .05f, 100);
        }

        void ReversalPreview(float x, float y, float w, RomanceSettings settings)
        {
            if (Widgets.ButtonText(new Rect(x, y, w, 34), reversalExpanded ? "Live preview  −" : "Live preview  +"))
                reversalExpanded = !reversalExpanded;
            if (!reversalExpanded) return;
            var pawn = reversalPawn;
            float col = (w - 12) / 2, right = x + col + 12;
            if (Widgets.ButtonText(new Rect(x, y + 43, col, 28), (pawn.Index < 0 ? "Custom" : Examples[pawn.Index]) + "  ▾"))
                Menu(Examples, pawn.Load);
            Right(new Rect(right, y + 43, col, 28), "Example pawn");
            SampleInputs(pawn, x, y, col);
            Widgets.CheckboxLabeled(new Rect(x, y + 146, col, 26), "Ageless", ref agelessExample);
            Widgets.CheckboxLabeled(new Rect(right, y + 146, col, 26), "Aging stopped", ref stoppedExample);
            Widgets.CheckboxLabeled(new Rect(x, y + 175, col, 26), "Non-senescent", ref diseaseFreeExample);
            Widgets.CheckboxLabeled(new Rect(right, y + 175, col, 26), "Deathless", ref deathlessExample);
            Widgets.Label(new Rect(x, y + 206, w, 25), "Adult aging speed");
            Right(new Rect(x, y + 206, w, 25), exampleRate.ToString("P0"));
            exampleRate = Widgets.HorizontalSlider(new Rect(x, y + 232, w, 20), exampleRate, 0, 6, roundTo: .25f);
            var o = settings.Reversal;
            var profile = pawn.Profile(o.UseLifespan);
            if (!profile.Valid)
            {
                Widgets.Label(new Rect(x, y + 260, w, 65), "Age must reach adulthood. Effective lifespan must exceed adult age.");
                return;
            }
            var plan = new ReversalPlan(profile, o, settings.Fertility);
            bool exempt = o.Exempt(agelessExample, stoppedExample, diseaseFreeExample, deathlessExample);
            double remaining = Math.Max(0, plan.Threshold - pawn.Age);
            long sinceAdult = (pawn.Age - pawn.Adult) * ReversalPlan.Year;
            double years = plan.ReversalTicks(exampleRate, sinceAdult) / (double)ReversalPlan.Year;
            double after = pawn.Age - years;
            void Row(float top, string title, string result)
            {
                var row = new Rect(x, y + top, w, 26);
                Widgets.Label(row, title);
                Right(row, result);
            }
            Row(263, "Demand threshold", exempt ? "Exempt" : $"Age {plan.Threshold:0.##}");
            Bar(x, y + 292, w, exempt ? 0 : pawn.Age / plan.Threshold, Adjusted);
            Row(302, "Until threshold", exempt ? "—" : remaining <= 0 ? "Reached" : $"{remaining:0.##} years");
            Row(331, "Treatment interval", $"{plan.Interval:0.##} years");
            Row(360, "Reversal per cycle", $"{years:0.##} years");
            Row(389, "Age after treatment", $"{after:0.##}");
            Row(418, "Next due after treatment", exempt ? "—" : $"Age {Math.Max(after, plan.Threshold) + plan.Interval:0.##}");
            string notice = !ModsConfig.IdeologyActive ? "Preview only. Enable Ideology for gameplay." :
                ReversalRuntime.LegacyLoaded ? "Age Scaling manages age reversal while the standalone tweak is loaded." :
                "Initial and recruitment grace periods still apply. Manual pod use remains available.";
            Widgets.Label(new Rect(x, y + 456, w, 75), notice);
        }
    }
}
