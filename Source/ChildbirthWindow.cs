using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace LifeStageAgeScaling
{
    internal sealed partial class AgeScalingWindow
    {
        static readonly string[] BirthModes = { "Linked", "Independent", "Vanilla (off)" };
        static readonly string[] BirthNotes = {
            "Follows fertility timing. Turning fertility scaling off restores vanilla timing.",
            "Uses default lifespan milestones regardless of fertility settings.",
            "Keeps the game's maternal age contribution unchanged."
        };
        static readonly string[] AgelessChoices = { "Follow fertility", "Biological age", "Permanent prime" };
        readonly Sample mother = new Sample(3, false);
        Vector2 birthScroll;
        bool birthExpanded = true, motherAgeless, lovedOne = true, indoors = true;
        float medicine = 12, cleanliness = .6f, bed = 5;

        void BirthControls(float w, RomanceSettings settings)
        {
            var o = settings.Childbirth;
            Widgets.Label(new Rect(0, 0, 87, 32), "Mode");
            if (Widgets.ButtonText(new Rect(88, 0, w - 88, 32), BirthModes[(int)o.Mode] + "  ▾"))
                Menu(BirthModes, i => o.Mode = (BirthMode)i);
            Widgets.Label(new Rect(0, 34, w, 44), BirthNotes[(int)o.Mode]);
            Check(w, 80, "Keep vanilla human quality", ref o.PreserveHumans,
                "Standard humans keep the original age curve without limits, except for permanent prime.");
            Widgets.Label(new Rect(0, 111, 87, 30), "Ageless");
            if (Widgets.ButtonText(new Rect(88, 111, w - 88, 30), AgelessChoices[(int)o.Ageless] + "  ▾"))
                Menu(AgelessChoices, i => o.Ageless = (AgelessBirth)i);

            Slider(w, 148, "Minimum age contribution", ref o.Minimum, 0, .50f,
                "Floor for scaled mothers. A minimum of 50% removes the standard age penalty.", true, .01f);
            if (o.Maximum < o.Minimum) o.Maximum = o.Minimum;
            Slider(w, 198, "Maximum age contribution", ref o.Maximum, 0, .50f,
                "Cap on the age contribution only. Other factors are unaffected.", true, .01f);
            if (o.Minimum > o.Maximum) o.Minimum = o.Maximum;
            Slider(w, 248, "Post-fertility duration", ref o.Tail, .25f, 3,
                "Multiplier for the time between loss of fertility and reaching the end of the age curve.");

            Widgets.DrawLineHorizontal(0, 301, w);
            Widgets.Label(new Rect(0, 304, w, 26), "Care conditions  ·  Preview only");
            Slider(w, 332, "Doctor's medical skill", ref medicine, 0, 20, "Up to 25 percentage points.", step: 1);
            Slider(w, 384, "Room cleanliness", ref cleanliness, 0, .6f, "Up to 10 points at 0.6 cleanliness.");
            Slider(w, 436, "Bed health effects", ref bed, 0, 5, "Up to 5 points at a bed quality offset of 5.", step: .5f);
            if (Widgets.ButtonText(new Rect(0, 498, w, 32), "Restore childbirth defaults"))
            {
                settings.Childbirth = new ChildbirthOptions();
                medicine = 12; cleanliness = .6f; bed = 5;
                indoors = lovedOne = true;
                motherAgeless = false;
                mother.Load(3);
            }
        }

        static SimpleCurve LoadedMaternalCurve()
        {
            var comps = DefDatabase<RitualOutcomeEffectDef>.GetNamedSilentFail("ChildBirth")?.comps;
            if (comps != null)
                foreach (var comp in comps)
                    if (comp is RitualOutcomeComp_PawnAge age && age.roleId == "mother") return age.curve;
            return null;
        }

        void BirthPreview(float x, float y, float w, RomanceSettings settings)
        {
            if (Widgets.ButtonText(new Rect(x, y, w, 34), birthExpanded ? "Live preview  −" : "Live preview  +"))
                birthExpanded = !birthExpanded;
            if (!birthExpanded) return;
            float col = (w - 12) / 2, right = x + col + 12;
            if (Widgets.ButtonText(new Rect(x, y + 43, col, 28), (mother.Index < 0 ? "Custom" : Examples[mother.Index]) + "  ▾"))
                Menu(Examples, mother.Load);
            Widgets.CheckboxLabeled(new Rect(right, y + 43, col, 28), "Ageless", ref motherAgeless);
            SampleInputs(mother, x, y, col);
            Widgets.CheckboxLabeled(new Rect(x, y + 144, col, 26), "Indoors", ref indoors);
            Widgets.CheckboxLabeled(new Rect(right, y + 144, col, 26), "Loved one", ref lovedOne);

            var p = mother.Profile(settings.Childbirth.UseLifespan(settings.Fertility));
            if (!p.Valid)
            {
                Widgets.Label(new Rect(x, y + 178, w, 65), "Age must reach adulthood. Effective lifespan must exceed adult age.");
                return;
            }

            var mapping = new ChildbirthCurve(p, settings.Childbirth, settings.Fertility, motherAgeless);
            SimpleCurve loaded = LoadedMaternalCurve();
            double Raw(double age) => loaded == null ? ChildbirthCurve.StandardAge(age) : loaded.Evaluate((float)age);
            Func<double, double> original = Raw;
            double Adjust(double age) => mapping.Contribution(age, original);
            double before = Raw(p.Age), after = Adjust(p.Age);
            Key(x, y + 177, col, Original, "Base", before);
            Key(right, y + 177, col, Adjusted, "Adjusted", after);
            double end = Math.Max(p.Age, p.Life);
            if (!mapping.Permanent) end = Math.Max(end, mapping.End);
            var graph = new Rect(x + 41, y + 218, w - 49, 117);
            GraphAxes(graph, p, end, 50);
            if (Event.current.type == EventType.Repaint)
            {
                DrawBirthCurve(graph, p, end, original, Original);
                DrawBirthCurve(graph, p, end, Adjust, Adjusted);
                float marker = graph.x + graph.width * (float)((p.Age - p.Adult) / (end - p.Adult));
                Widgets.DrawBoxSolid(new Rect(marker, graph.y, 1, graph.height), Color.white);
                Widgets.DrawBoxSolid(new Rect(marker - 3, graph.yMax - (float)after * 2 * graph.height - 3, 6, 6), Adjusted);
            }

            int newAge = (int)Math.Round(Widgets.HorizontalSlider(new Rect(graph.x, y + 363, graph.width, 20),
                mother.Age, mother.Adult, (float)Math.Min(1000000, Math.Ceiling(end)), roundTo: 1));
            if (newAge != mother.Age) { mother.Age = newAge; mother.AgeText = null; }

            var care = ChildbirthCurve.Care(medicine, cleanliness, bed, indoors, lovedOne);
            Widgets.Label(new Rect(x, y + 391, w, 26), $"Age {p.Age:0}  ·  Equivalent age {mapping.EquivalentAge(p.Age):0.#}");
            Widgets.Label(new Rect(x, y + 419, w, 25), "Care contribution");
            Right(new Rect(x, y + 419, w, 25), care.ToString("P1"));
            Widgets.Label(new Rect(x, y + 450, w, 25), "Estimated total quality");
            Key(x, y + 478, col, Original, "Base", Math.Min(1, before + care));
            Key(right, y + 478, col, Adjusted, "Adjusted", Math.Min(1, after + care));
            Widgets.Label(new Rect(x, y + 508, w, 29), mapping.Scaled ?
                "Example with standard care bonuses." : "Age scaling is off for this profile.");
        }

        static void DrawBirthCurve(Rect rect, AdultProfile p, double end, Func<double, double> curve, Color color)
        {
            // More samples near adulthood keep human-age changes visible on very long timelines.
            Vector2 previous = default;
            for (int i = 0; i <= 100; i++)
            {
                float t = i * i / 10000f;
                var next = new Vector2(rect.x + t * rect.width,
                    rect.yMax - rect.height * Mathf.Clamp01((float)curve(p.Adult + (end - p.Adult) * t) * 2));
                if (i > 0) Widgets.DrawLine(previous, next, color, 2);
                previous = next;
            }
        }
    }
}
