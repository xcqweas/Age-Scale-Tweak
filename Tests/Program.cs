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
Console.WriteLine($"Passed {count} checks.");
