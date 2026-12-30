using System;
using UnityEngine;
using Verse;

namespace LifeStageAgeScaling
{
    internal sealed partial class AgeScalingWindow
    {
        static readonly string[] Shapes = { "Gradual", "Vanilla-like", "Fantasy" };
        static readonly string[] Notes = {
            "Smooth decline through the 50% age.",
            "Linear segments with a steep late female decline.",
            "Longer peak, faster decline, same cutoff."
        };
        readonly Sample sample = new Sample(3, false);
        Vector2 fertilityScroll;
        bool fertilityExpanded = true, previewAgeless;

        static void FertilityControls(float w, RomanceSettings settings)
        {
            var o = settings.Fertility;
            Widgets.Label(new Rect(0, 0, 92, 32), "Curve");
            if (Widgets.ButtonText(new Rect(94, 0, w - 94, 32), Shapes[(int)o.Shape] + "  ▾"))
                Menu(Shapes, i => o.Shape = (FertilityShape)i);
            Widgets.Label(new Rect(0, 34, w, 44), Notes[(int)o.Shape]);
            Check(w, 81, "Enable fertility scaling", ref o.Enabled,
                "Change only the age component of the fertility stat. Pregnancy checks and other modifiers still apply.");
            Check(w, 109, "Keep vanilla human fertility", ref o.PreserveHumans,
                "Preserve standard human adulthood and lifespan. Permanent prime takes precedence if enabled.");
            Check(w, 137, "Respect custom race curves", ref o.RespectCustom,
                "Keep custom age curves from Humanoid Alien Races or other mods.");
            Check(w, 165, "Use lifespan stat", ref o.UseLifespanFactor,
                "Multiply racial lifespan by LifespanFactor. Aging speed already affects biological age.");
            Check(w, 193, "Permanent prime for Ageless", ref o.AgelessPrime,
                "Adults with the active Biotech Ageless gene retain a 100% age factor. Other restrictions still apply.");
            Slider(w, 228, "Doublings to full bonus", ref o.Doublings, 2, 8,
                "Smaller values extend peak fertility sooner as adult lifespan increases.", step: .5f);
            const string peak = "End of the plateau as a share of adult lifespan at full bonus. Fantasy extends it further.";
            const string cutoff = "When the age factor reaches zero, as a share of adult lifespan at full bonus.";
            Slider(w, 280, "Female peak ends", ref o.FemalePeak, .17f, Math.Min(.90f, o.FemaleEnd - .05f), peak, true, .01f);
            Slider(w, 332, "Female cutoff", ref o.FemaleEnd, Math.Max(.52f, o.FemalePeak + .05f), 1, cutoff, true, .01f);
            Slider(w, 384, "Male peak ends", ref o.MalePeak, .52f, Math.Min(.95f, o.MaleEnd - .05f), peak, true, .01f);
            Slider(w, 436, "Male cutoff", ref o.MaleEnd, Math.Max(.75f, o.MalePeak + .05f), 1.2f, cutoff, true, .01f);
            if (Widgets.ButtonText(new Rect(0, 498, w, 32), "Restore fertility defaults"))
                settings.Fertility = new FertilityOptions();
        }

        void FertilityPreview(float x, float y, float w, FertilityOptions options)
        {
            if (Widgets.ButtonText(new Rect(x, y, w, 34), fertilityExpanded ? "Live preview  −" : "Live preview  +"))
                fertilityExpanded = !fertilityExpanded;
            if (!fertilityExpanded) return;
            float col = (w - 12) / 2, right = x + col + 12;
            if (Widgets.ButtonText(new Rect(x, y + 43, col, 28), (sample.Index < 0 ? "Custom" : Examples[sample.Index]) + "  ▾"))
                Menu(Examples, sample.Load);
            if (Widgets.ButtonText(new Rect(right, y + 43, col, 28), sample.Male ? "Male" : "Female"))
                sample.Male = !sample.Male;
            SampleInputs(sample, x, y, col);
            Widgets.CheckboxLabeled(new Rect(x, y + 143, w, 26), "Preview active Ageless gene", ref previewAgeless);
            var p = sample.Profile(options.UseLifespanFactor);
            if (!p.Valid)
            {
                Widgets.Label(new Rect(x, y + 176, w, 65), "Age must reach adulthood. Effective lifespan must exceed adult age.");
                return;
            }
            var original = FertilityCurve.Vanilla(!sample.Male);
            var adjusted = FertilityCurve.For(p, !sample.Male, options, previewAgeless);
            string mode = !options.Enabled ? "Scaling off" : adjusted.Permanent ? "Permanent prime" :
                !FertilityCurve.ShouldScale(p, options, previewAgeless) ? "Human baseline" : Shapes[(int)options.Shape];
            Key(x, y + 177, col, Original, "Vanilla", original.At(p.Age));
            Key(right, y + 177, col, Adjusted, "Adjusted", adjusted.At(p.Age));
            double end = Math.Max(p.Life, p.Age);
            if (!adjusted.Permanent) end = Math.Max(end, adjusted.Zero);
            var graph = new Rect(x + 41, y + 221, w - 49, 134);
            Graph(graph, p, end, original, adjusted);
            int age = (int)Math.Round(Widgets.HorizontalSlider(new Rect(graph.x, y + 383, graph.width, 20),
                sample.Age, sample.Adult, (float)Math.Min(1000000, Math.Ceiling(end)), roundTo: 1));
            if (age != sample.Age) { sample.Age = age; sample.AgeText = null; }
            Widgets.Label(new Rect(x, y + 408, w, 26), mode + "  ·  Age " + sample.Age);
            string range = adjusted.Permanent ? "Permanent" : $"{adjusted.Start:0.#}–{adjusted.Peak:0.#}";
            Widgets.Label(new Rect(x, y + 436, w, 25), "Peak ages");
            Right(new Rect(x, y + 436, w, 25), range);
            Widgets.Label(new Rect(x, y + 461, w, 25), "50%  /  0% ages");
            Right(new Rect(x, y + 461, w, 25), adjusted.Permanent ? "—" : $"{adjusted.Half:0.#}  /  {adjusted.Zero:0.#}");
            Widgets.Label(new Rect(x, y + 489, w, 51), "Example age factor only. Custom race curves and other fertility modifiers are excluded.");
        }

        static void SampleInputs(Sample pawn, float x, float y, float col)
        {
            float right = x + col + 12;
            Rect Field(float left, float top, string text)
            {
                float label = Math.Min(80, col * .55f);
                Widgets.Label(new Rect(left, y + top, label, 26), text);
                return new Rect(left + label, y + top, col - label, 26);
            }
            Widgets.TextFieldNumeric(Field(x, 78, "Age"), ref pawn.Age, ref pawn.AgeText, 18, 1000000);
            Widgets.TextFieldNumeric(Field(right, 78, "Adult age"), ref pawn.Adult, ref pawn.AdultText, 18, 1000000);
            Widgets.TextFieldNumeric(Field(x, 111, "Lifespan"), ref pawn.Life, ref pawn.LifeText, 1, 1000000);
            Widgets.TextFieldNumeric(Field(right, 111, "Life factor"), ref pawn.Factor, ref pawn.FactorText, .01f, 1000);
        }

        static void Key(float x, float y, float w, Color color, string name, double value)
        {
            Widgets.DrawBoxSolid(new Rect(x, y + 11, 12, 4), color);
            Widgets.Label(new Rect(x + 17, y, w - 17, 26), name);
            Right(new Rect(x, y, w, 26), value.ToString("P1"));
        }

        static void GraphAxes(Rect rect, AdultProfile p, double end, int maximum)
        {
            for (int i = 0; i <= 2; i++)
            {
                float y = rect.yMax - i * rect.height / 2;
                Right(new Rect(rect.x - 45, y - 12, 41, 24), (maximum * i / 2) + "%");
                Widgets.DrawBoxSolid(new Rect(rect.x, y, rect.width, 1), new Color(.5f, .5f, .5f, .45f));
            }
            Widgets.Label(new Rect(rect.x, rect.yMax + 1, rect.width, 24), p.Adult.ToString("0"));
            Right(new Rect(rect.x, rect.yMax + 1, rect.width, 24), end.ToString("0.#"));
        }

        static void Graph(Rect rect, AdultProfile p, double end, FertilityCurve vanilla, FertilityCurve actual)
        {
            GraphAxes(rect, p, end, 100);
            double span = end - p.Adult;
            if (Event.current.type != EventType.Repaint) return;
            float marker = rect.x + rect.width * (float)((p.Age - p.Adult) / span);
            Widgets.DrawBoxSolid(new Rect(marker, rect.y, 1, rect.height), Color.white);
            Plot(rect, p.Adult, span, vanilla, Original);
            Plot(rect, p.Adult, span, actual, Adjusted);
            Widgets.DrawBoxSolid(new Rect(marker - 3, rect.yMax - (float)actual.At(p.Age) * rect.height - 3, 6, 6), Adjusted);
        }

        static void Plot(Rect rect, double start, double span, FertilityCurve curve, Color color)
        {
            Vector2 Point(double age) => new Vector2(rect.x + rect.width * (float)((age - start) / span),
                rect.yMax - rect.height * (float)curve.At(age));
            var previous = Point(start);
            void Segment(double age)
            {
                if (age <= start) return;
                var next = Point(Math.Min(start + span, age));
                if (next.x > previous.x) Widgets.DrawLine(previous, next, color, 2);
                previous = next;
            }
            Segment(curve.Start);
            Segment(curve.Peak);
            if (!curve.Permanent)
                for (int i = 1; i <= 48; i++) Segment(curve.Peak + (curve.Zero - curve.Peak) * i / 48);
            Segment(start + span);
        }
    }
}
