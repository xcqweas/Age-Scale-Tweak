using Verse;
using UnityEngine;

namespace LifeStageAgeScaling
{
    public sealed class AgeScaleMod : Mod
    {
        internal static RomanceSettings Settings;
        readonly AgeScalingWindow window = new AgeScalingWindow();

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
        public FertilityOptions Fertility = new FertilityOptions();
        public ChildbirthOptions Childbirth = new ChildbirthOptions();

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

            var f = Fertility;
            Scribe_Values.Look(ref f.Enabled, "fertilityEnabled", true);
            Scribe_Values.Look(ref f.Shape, "fertilityShape", FertilityShape.Gradual);
            Scribe_Values.Look(ref f.PreserveHumans, "fertilityKeepHumans", true);
            Scribe_Values.Look(ref f.RespectCustom, "fertilityRespectCustom", true);
            Scribe_Values.Look(ref f.UseLifespanFactor, "fertilityUseLifespan", true);
            Scribe_Values.Look(ref f.AgelessPrime, "fertilityAgelessPrime", false);
            Scribe_Values.Look(ref f.Doublings, "fertilityDoublings", 4f);
            Scribe_Values.Look(ref f.FemalePeak, "fertilityFemalePeak", .52f);
            Scribe_Values.Look(ref f.FemaleEnd, "fertilityFemaleEnd", .85f);
            Scribe_Values.Look(ref f.MalePeak, "fertilityMalePeak", .72f);
            Scribe_Values.Look(ref f.MaleEnd, "fertilityMaleEnd", 1f);
            if (Scribe.mode == LoadSaveMode.LoadingVars) f.Validate();

            var c = Childbirth;
            Scribe_Values.Look(ref c.Mode, "birthMode", BirthMode.Linked);
            Scribe_Values.Look(ref c.Ageless, "birthAgeless", AgelessBirth.FollowFertility);
            Scribe_Values.Look(ref c.PreserveHumans, "birthKeepHumans", true);
            Scribe_Values.Look(ref c.Minimum, "birthMinimum", 0f);
            Scribe_Values.Look(ref c.Maximum, "birthMaximum", .5f);
            Scribe_Values.Look(ref c.Tail, "birthTail", 1f);
            if (Scribe.mode == LoadSaveMode.LoadingVars) c.Validate();
        }
    }
}
