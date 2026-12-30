using System;
using LifeStageAgeScaling;

int count = 0;
void Check(bool ok, string what)
{
    count++;
    if (!ok) throw new Exception(what);
}
void Near(double x, double y) => Check(Math.Abs(x - y) < .0001, $"Expected {y}, got {x}");

var human = new AdultProfile(30, 18, 80, true);
var elf = new AdultProfile(200, 20, 500);
var young = new AdultProfile(50, 20, 500);
var older = new AdultProfile(220, 20, 500);
var options = new RomanceOptions();
AgeFactors Eval(AdultProfile a, AdultProfile b, bool male = true, bool mixed = false)
    => RomanceCalculator.Evaluate(a, b, male, mixed, options);

Near(Eval(young, older).Adjusted, .8093);
Near(Eval(young, older, false).Adjusted, .886);
Near(Eval(human, elf, true, true).Adjusted, .6956);
Near(Eval(human, elf, true, true).AdjustedSocial, .2574);
Near(Eval(new AdultProfile(22, 18, 40), new AdultProfile(25, 18, 40)).Adjusted, .6571);
Near(Eval(new AdultProfile(150, 25, 2000), new AdultProfile(900, 25, 2000)).Adjusted, .8631);
Near(Eval(new AdultProfile(24, 18, 40), new AdultProfile(150, 20, 500), true, true).Adjusted, 1);
Near(Eval(human, new AdultProfile(52, 18, 80, true)).Adjusted, .2);
Near(Eval(human, new AdultProfile(52, 18, 80, true), false).Adjusted, .52);
Check(!new AdultProfile(17, 18, 80).Valid && !new AdultProfile(19, 20, 500).Valid &&
      !new AdultProfile(20, 20, 20).Valid && !new AdultProfile(double.NaN, 20, 500).Valid, "Invalid ages");

options = RomanceOptions.For(Preset.Vanilla);
Near(Eval(human, elf).Adjusted, .2);
Near(Eval(human, elf).AdjustedSocial, -.45);
options = RomanceOptions.For(Preset.Timeless);
Near(Eval(human, elf).Adjusted, 1);
Near(Eval(human, elf).AdjustedSocial, .45);
options = RomanceOptions.For(Preset.Fantasy);
Near(Eval(young, older).Adjusted, .9743);
options.Social = false;
options.MixedPenalty = 0;
Near(Eval(human, elf, true, true).Adjusted, 1);
Near(Eval(human, elf, true, true).AdjustedSocial, -.45);
options.Tolerance = float.NaN;
options.Model = (Preference)100;
options.Compression = -5;
options.Validate();
Check(options.Tolerance == 1 && options.Model == Preference.Vanilla && options.Compression == 1, "Settings bounds");

foreach (var model in Enum.GetValues<Preference>())
foreach (var life in new[] { 19, 40, 80, 150, 500, 2000 })
foreach (var age in new[] { 18, 23, 38, 70, 180, 1500, 4000 })
foreach (var tolerance in new[] { 0, 1, 3 })
foreach (var exponent in new[] { .5f, 2, 5 })
{
    var other = new AdultProfile(age, 18, life);
    options = new RomanceOptions { Model = model, Tolerance = tolerance, Exponent = exponent };
    var ab = Eval(human, other);
    var ba = Eval(other, human);
    Check(ab.Adjusted >= .2 - 1e-6 && ab.Adjusted <= 1, "Attraction bounds");
    Check(Math.Abs(ab.AdjustedSocial) <= .450001, "Social bounds");
    Near(ab.AdjustedSocial, ba.AdjustedSocial);
    if (model != Preference.Vanilla) Near(ab.Adjusted, ba.Adjusted);
    Near(Eval(human, new AdultProfile(age, 18, 80, true)).Adjusted,
         Eval(human, new AdultProfile(age, 18, 80, true)).Original);
}
var fertility = new FertilityOptions();
Check(fertility.Shape == FertilityShape.Gradual, "Default shape");
var f = FertilityCurve.For(elf, true, fertility);
Near(f.Start, 22);
Near(f.Peak, 224.51856);
Near(f.Half, 295.39959);
Near(f.Zero, 386.04020);
Near(f.At(200), 1);
var shortFemale = FertilityCurve.For(new AdultProfile(24, 18, 40), true, fertility);
Near(shortFemale.Start, 19);
Near(shortFemale.Peak, 26);
Near(shortFemale.Half, 30);
Near(shortFemale.Zero, 35);
var oldMale = FertilityCurve.For(new AdultProfile(900, 25, 2000), false, fertility);
Near(oldMale.Peak, 1447);
Near(oldMale.Half, 1723.5);
Near(oldMale.Zero, 2000);
fertility.Shape = FertilityShape.VanillaLike;
var vanillaLike = FertilityCurve.For(elf, true, fertility);
Near(vanillaLike.At(f.Half + (f.Zero - f.Half) / 3), .1);
Near(vanillaLike.At(f.Half + 2 * (f.Zero - f.Half) / 3), .02);
fertility.Shape = FertilityShape.Fantasy;
var fantasy = FertilityCurve.For(elf, true, fertility);
Near(fantasy.Peak, (f.Peak + f.Zero) / 2);
Near(fantasy.Zero, f.Zero);
Near(fantasy.At(300), 1);
Check(f.At(300) < .5 && f.At(300) > vanillaLike.At(300), "Three distinct curves");
Near(FertilityCurve.For(human, true, fertility).At(40), .1);
Near(FertilityCurve.For(human, false, fertility).At(70), .5);
Near(FertilityCurve.For(human, true, fertility, true).At(60), 0);
fertility.AgelessPrime = true;
Near(FertilityCurve.For(human, true, fertility, true).At(60), 1);
Near(FertilityCurve.For(elf, true, fertility).At(450), 0);
fertility.Enabled = false;
Near(FertilityCurve.For(elf, true, fertility, true).At(200), 0);
Check(!FertilityCurve.ShouldScale(new AdultProfile(23, 25, 800), new FertilityOptions(), false), "Maturity");

foreach (var shape in Enum.GetValues<FertilityShape>())
foreach (var female in new[] { true, false })
foreach (double span in new[] { 1, 15, 22, 45, 62, 132, 480, 1975, 10000 })
foreach (var saturation in new[] { 2, 4, 8 })
foreach (var extreme in new[] { false, true })
{
    fertility = new FertilityOptions { Shape = shape, Doublings = saturation };
    if (extreme)
    {
        fertility.FemalePeak = fertility.MalePeak = 2;
        fertility.FemaleEnd = fertility.MaleEnd = -1;
        fertility.Validate();
    }
    var curve = FertilityCurve.For(new AdultProfile(18, 18, 18 + span), female, fertility);
    Check(curve.Start >= 18 && curve.Start < curve.Peak && curve.Peak < curve.Half &&
          curve.Half < curve.Zero, "Ordered milestones");
    Near(curve.At(18), female ? 2d / 3 : 1);
    Near(curve.At(curve.Start), 1);
    Near(curve.At(curve.Peak), 1);
    Near(curve.At(curve.Half), .5);
    Near(curve.At(curve.Zero), 0);
    Near(curve.At(curve.Zero + 1), 0);
    double last = 1;
    for (int i = 1; i <= 100; i++)
    {
        double value = curve.At(curve.Peak + (curve.Zero - curve.Peak) * i / 100);
        Check(value >= 0 && value <= last, "Monotonic decline");
        last = value;
    }
}
Console.WriteLine($"Passed {count} checks.");
