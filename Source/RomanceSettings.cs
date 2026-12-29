using Verse;
using UnityEngine;

namespace LifeStageAgeScaling
{
    public sealed class AgeScaleMod : Mod
    {
        internal static RomanceSettings Settings;
        readonly RomanceWindow window = new RomanceWindow();

        public AgeScaleMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<RomanceSettings>();
        }

        public override string SettingsCategory() => "Age Scaling";
        public override void DoSettingsWindowContents(Rect rect) => window.Draw(rect, Settings);
    }

    public sealed class RomanceSettings : ModSettings
    {
        public RomanceOptions Options = new RomanceOptions();

        public override void ExposeData()
        {
            base.ExposeData();
            var o = Options;
            Scribe_Values.Look(ref o.Enabled, "romanceEnabled", true);
            Scribe_Values.Look(ref o.Social, "socialAge", true);
            Scribe_Values.Look(ref o.PreserveHumans, "preserveHumans", true);
            Scribe_Values.Look(ref o.UseLifespanFactor, "useLifespanFactor", true);
            Scribe_Values.Look(ref o.Model, "preferenceModel", Preference.Vanilla);
            Scribe_Values.Look(ref o.Tolerance, "longevityTolerance", 1f);
            Scribe_Values.Look(ref o.Exponent, "gapExponent", 2f);
            Scribe_Values.Look(ref o.Compression, "compressionLimit", 2f);
            Scribe_Values.Look(ref o.Floor, "minimumAgeFactor", .2f);
            Scribe_Values.Look(ref o.MixedPenalty, "mixedPenalty", 1f);
            if (Scribe.mode == LoadSaveMode.LoadingVars) o.Validate();
        }
    }
}
