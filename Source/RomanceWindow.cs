using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace LifeStageAgeScaling
{
    internal sealed partial class AgeScalingWindow
    {
        const float Height = 542;
        static readonly string[] Models = { "Vanilla preferences", "Symmetric", "Similar life stages", "Age indifferent" };
        static readonly string[] Presets = { "Vanilla", "Conservative", "Balanced", "Fantasy", "Timeless" };
        static readonly RomanceOptions[] Defaults = Array.ConvertAll(
            new[] { Preset.Vanilla, Preset.Conservative, Preset.Balanced, Preset.Fantasy, Preset.Timeless },
            RomanceOptions.For);
        static readonly string[] Rows = { "Example", "Gender", "Age", "Adult age", "Lifespan", "Life factor", "Progress" };
        static readonly string[] Examples = { "Human", "Short-lived", "Long-lived", "Elf", "Ancient" };
        static readonly int[,] Samples = { { 30, 18, 80 }, { 24, 18, 40 }, { 55, 18, 150 }, { 200, 20, 500 }, { 900, 25, 2000 } };
        static readonly Color Original = new Color(.62f, .68f, .74f);
        static readonly Color Adjusted = new Color(.34f, .82f, .74f);

        sealed class Sample
        {
            public int Age, Adult, Life;
            public float Factor;
            public bool Male;
            public string AgeText, AdultText, LifeText, FactorText;

            public Sample(int example, bool male) { Male = male; Load(example); }
            public void Load(int index)
            {
                Age = Samples[index, 0]; Adult = Samples[index, 1]; Life = Samples[index, 2];
                Factor = 1;
                AgeText = AdultText = LifeText = FactorText = null;
            }

            public int Index
            {
                get
                {
                    for (int i = 0; i < Examples.Length; i++)
                        if (Adult == Samples[i, 1] && Life == Samples[i, 2]) return i;
                    return -1;
                }
            }

            public AdultProfile Profile(bool useFactor) =>
                new AdultProfile(Age, Adult, Life * (useFactor ? (double)Factor : 1), Index == 0);
        }

        readonly Sample a = new Sample(0, true), b = new Sample(3, false);
        Vector2 scroll;
        bool expanded = true;
        enum Tab { Romance, Fertility, Childbirth, Reversal }
        Tab selected;
        static readonly string[] Tabs = { "Romance", "Fertility", "Childbirth", "Age reversal" };

        public void Draw(Rect area, RomanceSettings settings)
        {
            int columns = area.width < 500 ? 2 : Tabs.Length;
            float tabWidth = (area.width + 8) / columns - 8;
            for (int i = 0; i < Tabs.Length; i++)
                if (Widgets.ButtonText(new Rect(area.x + i % columns * (tabWidth + 8), area.y + i / columns * 36, tabWidth, 30), Tabs[i]))
                    selected = (Tab)i;
            Widgets.DrawBoxSolid(new Rect(area.x + (int)selected % columns * (tabWidth + 8),
                area.y + (int)selected / columns * 36 + 30, tabWidth, 3), Adjusted);
            area.yMin += 42 + (Tabs.Length / columns - 1) * 36;
            var font = Text.Font;
            var anchor = Text.Anchor;
            bool wide = area.width >= 720;
            float width = area.width - 20;
            float column = wide ? (width - 24) / 2 : width;
            bool open = selected == Tab.Reversal ? reversalExpanded :
                selected == Tab.Childbirth ? birthExpanded : selected == Tab.Fertility ? fertilityExpanded : expanded;
            var view = new Rect(0, 0, width, wide ? Height : Height + (open ? Height : 42));
            if (selected == Tab.Reversal) Widgets.BeginScrollView(area, ref reversalScroll, view);
            else if (selected == Tab.Childbirth) Widgets.BeginScrollView(area, ref birthScroll, view);
            else if (selected == Tab.Fertility) Widgets.BeginScrollView(area, ref fertilityScroll, view);
            else Widgets.BeginScrollView(area, ref scroll, view);
            try
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                float x = wide ? column + 24 : 0, y = wide ? 0 : Height;
                if (selected == Tab.Reversal)
                {
                    ReversalControls(column, settings);
                    ReversalPreview(x, y, column, settings);
                }
                else if (selected == Tab.Childbirth)
                {
                    BirthControls(column, settings);
                    BirthPreview(x, y, column, settings);
                }
                else if (selected == Tab.Fertility)
                {
                    FertilityControls(column, settings);
                    FertilityPreview(x, y, column, settings.Fertility);
                }
                else
                {
                    Controls(column, settings);
                    Preview(x, y, column, settings.Options);
                }
            }
            finally
            {
                Widgets.EndScrollView();
                Text.Anchor = anchor;
                Text.Font = font;
            }
        }

        static void Menu(string[] labels, Action<int> select)
        {
            var entries = new List<FloatMenuOption>();
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                entries.Add(new FloatMenuOption(labels[i], () => select(index)));
            }
            Find.WindowStack.Add(new FloatMenu(entries));
        }

        static void Right(Rect rect, string value)
        {
            var old = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(rect, value);
            Text.Anchor = old;
        }

        static void Check(float w, float y, string title, ref bool value, string tip)
        {
            var rect = new Rect(0, y, w, 26);
            Widgets.CheckboxLabeled(rect, title, ref value);
            TooltipHandler.TipRegion(rect, tip);
        }

        static void Slider(float w, float y, string title, ref float val, float min, float max, string tip,
                           bool percent = false, float step = .05f)
        {
            var row = new Rect(0, y, w, 25);
            Widgets.Label(row, title);
            Right(row, percent ? val.ToString("P0") : val.ToString("0.00"));
            TooltipHandler.TipRegion(row, tip);
            val = Widgets.HorizontalSlider(new Rect(0, y + 26, w, 20), val, min, max, roundTo: step);
        }

        static void Controls(float w, RomanceSettings settings)
        {
            var o = settings.Options;
            string preset = "Custom";
            for (int i = 0; i < Presets.Length; i++)
                if (o.Matches(Defaults[i])) { preset = Presets[i]; break; }
            Widgets.Label(new Rect(0, 0, 84, 34), "Preset");
            if (Widgets.ButtonText(new Rect(86, 0, w - 86, 34), preset + "  ▾"))
                Menu(Presets, i => settings.Options = RomanceOptions.For((Preset)i));

            Check(w, 44, "Enable romance scaling", ref o.Enabled,
                "Controls both age adjustments. Eligibility, other attraction factors and fertility are separate.");
            Check(w, 74, "Scale social compatibility", ref o.Social,
                "Adjust the age contribution to social compatibility. Keep the random pair offset.");
            Check(w, 104, "Keep vanilla human pairs", ref o.PreserveHumans,
                "Skip pairs of humans with standard adulthood and effective lifespan, including ordinary xenotypes.");
            Check(w, 134, "Use lifespan stat", ref o.UseLifespanFactor,
                "Multiply racial life expectancy by LifespanFactor. Slower biological aging already affects current age.");

            if (Widgets.ButtonText(new Rect(0, 173, w, 32), Models[(int)o.Model] + "  ▾"))
                Menu(Models, i => o.Model = (Preference)i);

            Slider(w, 217, "Longevity tolerance", ref o.Tolerance, 0, 3,
                "Higher values soften the penalty for long-lived adults. Zero disables this benefit.");
            Slider(w, 272, "Age gap exponent", ref o.Exponent, .5f, 5,
                "Higher values keep the longevity benefit until the partners are further apart in their life stages.");
            Slider(w, 327, "Short lifespan compression", ref o.Compression, 1, 4,
                "Caps how many equivalent human years each year of difference represents for a short-lived pair.");
            Slider(w, 382, "Minimum attraction factor", ref o.Floor, 0, 1,
                "The lowest age multiplier for eligible adults. Other factors can still block romance.", true);
            Slider(w, 437, "Cross-species penalty", ref o.MixedPenalty, 0, 2,
                "Scales the attraction penalty for different races or adult profiles. Zero removes it.", true);
            if (Widgets.ButtonText(new Rect(0, 498, w, 32), "Restore balanced settings"))
                settings.Options = RomanceOptions.For(Preset.Balanced);
        }

        static void Inputs(Sample p, float x, float y, float w)
        {
            int i = p.Index;
            if (Widgets.ButtonText(new Rect(x, y, w, 28), i < 0 ? "Custom" : Examples[i]))
                Menu(Examples, p.Load);
            if (Widgets.ButtonText(new Rect(x, y + 32, w, 26), p.Male ? "Male" : "Female")) p.Male = !p.Male;
            Widgets.TextFieldNumeric(new Rect(x, y + 64, w, 26), ref p.Age, ref p.AgeText, 18, 1000000);
            Widgets.TextFieldNumeric(new Rect(x, y + 96, w, 26), ref p.Adult, ref p.AdultText, 18, 1000000);
            Widgets.TextFieldNumeric(new Rect(x, y + 128, w, 26), ref p.Life, ref p.LifeText, 1, 1000000);
            Widgets.TextFieldNumeric(new Rect(x, y + 160, w, 26), ref p.Factor, ref p.FactorText, .01f, 1000);
        }

        static void Bar(float x, float y, float w, double fraction, Color fill)
        {
            Widgets.DrawBoxSolid(new Rect(x, y, w, 5), new Color(.5f, .5f, .5f, .25f));
            Widgets.DrawBoxSolid(new Rect(x, y, w * Mathf.Clamp01((float)fraction), 5), fill);
        }

        static void Result(float x, float y, float w, string label, double original, double adjusted, bool social = false)
        {
            float col = (w - 122) / 2;
            string format = social ? "+0.000;-0.000;0.000" : "P1";
            Widgets.Label(new Rect(x, y, 116, 26), label);
            Right(new Rect(x + 114, y, col, 26), original.ToString(format));
            Right(new Rect(x + w - col, y, col, 26), adjusted.ToString(format));
            if (social) return;
            Bar(x + 114, y + 28, col, original, Original);
            Bar(x + w - col, y + 28, col, adjusted, Adjusted);
        }

        void Preview(float x, float y, float w, RomanceOptions o)
        {
            if (Widgets.ButtonText(new Rect(x, y, w, 34), expanded ? "Live preview  −" : "Live preview  +"))
                expanded = !expanded;
            if (!expanded) return;
            float col = (w - 122) / 2, left = x + 114, right = x + w - col;
            Right(new Rect(left, y + 39, col, 24), "Pawn A");
            Right(new Rect(right, y + 39, col, 24), "Pawn B");
            for (int i = 0; i < Rows.Length; i++)
                Widgets.Label(new Rect(x, y + 67 + 32 * i, 112, 26), Rows[i]);
            TooltipHandler.TipRegion(new Rect(x, y + 227, 112, 26),
                "Use 1 for a normal lifespan. This multiplier applies only when Use lifespan stat is enabled.");
            TooltipHandler.TipRegion(new Rect(x, y + 259, 112, 26),
                "Fraction of expected adult life elapsed. A pawn can live past 100%.");
            Inputs(a, left, y + 67, col);
            Inputs(b, right, y + 67, col);

            var first = a.Profile(o.UseLifespanFactor);
            var second = b.Profile(o.UseLifespanFactor);
            if (!first.Valid || !second.Valid)
            {
                Widgets.Label(new Rect(x, y + 294, w, 88),
                    "Age must reach adulthood. Effective lifespan must exceed adult age.");
                return;
            }
            Right(new Rect(left, y + 259, col, 26), first.Progress.ToString("P1"));
            Right(new Rect(right, y + 259, col, 26), second.Progress.ToString("P1"));
            bool mixed = a.Index != b.Index || first.Adult != second.Adult || first.Life != second.Life;
            AgeFactors ab = RomanceCalculator.Evaluate(first, second, a.Male, mixed, o);
            AgeFactors ba = RomanceCalculator.Evaluate(second, first, b.Male, mixed, o);
            Widgets.Label(new Rect(x, y + 306, 112, 25), "Age factor");
            Right(new Rect(left, y + 306, col, 25), "Vanilla");
            Right(new Rect(right, y + 306, col, 25), "Adjusted");
            Result(x, y + 337, w, "A toward B", ab.Original, ab.Adjusted);
            Result(x, y + 382, w, "B toward A", ba.Original, ba.Adjusted);
            Result(x, y + 427, w, "Social offset", ab.OriginalSocial, ab.AdjustedSocial, true);
            string note = !o.Enabled ? "Scaling is off." :
                o.PreserveHumans && first.Baseline && second.Baseline ? "Vanilla human pair." :
                "Age factors only. Final romance chances also depend on eligibility and other traits.";
            Widgets.Label(new Rect(x, y + 459, w, 74), note);
        }
    }
}
