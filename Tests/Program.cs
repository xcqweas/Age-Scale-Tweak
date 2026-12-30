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
var birth = new ChildbirthOptions();
fertility = new FertilityOptions();
Check(birth.Mode == BirthMode.Linked && birth.Minimum == 0, "Childbirth defaults");
double Quality(ChildbirthCurve c, double age) => c.Contribution(age, ChildbirthCurve.StandardAge);
ChildbirthCurve Birth(AdultProfile p, bool ageless = false) => new ChildbirthCurve(p, birth, fertility, ageless);
var elfBirth = Birth(elf);
Near(Quality(elfBirth, 20), .42);
Near(Quality(elfBirth, 200), .50);
Near(Quality(elfBirth, 300), .3847737);
Near(Quality(elfBirth, 400), .1523);
Near(Quality(elfBirth, 480), 0);
Near(elfBirth.End, 476.6808);
Near(elfBirth.Contribution(200, age => .37), .37);
Near(ChildbirthCurve.Care(20, .6, 5, true, true), .5);
Near(ChildbirthCurve.Care(12, .6, 5, true, true), .4);
Near(ChildbirthCurve.Care(0, 0, 0, false, false), 0);
Near(ChildbirthCurve.Care(10, .3, 2.5, false, false), .2);
birth.Minimum = .2f;
birth.Maximum = .4f;
Near(Quality(Birth(elf), 200), .4);
Near(Quality(Birth(elf), 480), .2);
Near(Quality(Birth(human), 25), .5);
Near(Quality(Birth(human), 80), 0);
birth.PreserveHumans = false;
Near(Quality(Birth(human), 80), .2);
birth.Mode = BirthMode.Vanilla;
Near(Quality(Birth(elf), 200), 0);
birth = new ChildbirthOptions { Tail = 2 };
Near(Birth(elf).End, f.Zero + 2 * (f.Zero - f.Half));
birth.Tail = 1;
fertility.Shape = FertilityShape.Fantasy;
Near(Quality(Birth(elf), 300), .5);
birth.Mode = BirthMode.Independent;
Near(Quality(Birth(elf), 300), .3847737);
birth.Mode = BirthMode.Linked;
fertility.Enabled = false;
Near(Quality(Birth(elf), 200), 0);
fertility = new FertilityOptions { AgelessPrime = true };
Near(Quality(Birth(human, true), 80), .5);
birth.Ageless = AgelessBirth.BiologicalAge;
Near(Quality(Birth(elf, true), 480), 0);
birth.Ageless = AgelessBirth.PermanentPrime;
Near(Quality(Birth(elf, true), 480), .5);
Near(Quality(Birth(elf, false), 480), 0);
var custom = new FertilityCurve(true, FertilityShape.VanillaLike, 23, 40, 80, 140, 20);
Near(Quality(new ChildbirthCurve(elf, birth, fertility, false, custom), 80), .4);
birth = new ChildbirthOptions { Minimum = .7f, Maximum = .2f, Tail = float.NaN, Mode = (BirthMode)999 };
birth.Validate();
Near(birth.Minimum, .2);
Near(birth.Tail, 1);
Check(birth.Mode == BirthMode.Linked, "Restore invalid birth mode");

birth = new ChildbirthOptions { PreserveHumans = false };
foreach (var shape in Enum.GetValues<FertilityShape>())
foreach (double span in new[] { 1, 22, 45, 62, 132, 480, 1975, 10000 })
foreach (float tail in new[] { .25f, 1f, 3f })
{
    var profile = new AdultProfile(18, 18, 18 + span);
    fertility = new FertilityOptions { Shape = shape };
    birth.Tail = tail;
    var curve = Birth(profile);
    var timing = FertilityCurve.For(profile, true, fertility);
    Near(curve.EquivalentAge(timing.Start), 20);
    Near(curve.EquivalentAge(timing.Peak), 28);
    Near(curve.EquivalentAge(timing.Half), 35);
    Near(curve.EquivalentAge(timing.Zero), 50);
    Near(curve.EquivalentAge(curve.End), 65);
    Near(Quality(curve, timing.Half), .4);
    Near(Quality(curve, timing.Zero), .18);
    Near(Quality(curve, curve.End), 0);
    double last = .5;
    for (int i = 0; i <= 100; i++)
    {
        double age = timing.Start + (curve.End - timing.Start) * i / 100;
        double contribution = Quality(curve, age);
        Check(contribution >= 0 && contribution <= last + 1e-10, "Maternal age decline");
        last = contribution;
    }
}
var reversal = new ReversalOptions();
fertility = new FertilityOptions();
ReversalPlan Plan(AdultProfile p) => new ReversalPlan(p, reversal, fertility);
const long year = ReversalPlan.Year, day = ReversalPlan.Day;
var shortLived = new AdultProfile(24, 18, 40);
var ancient = new AdultProfile(900, 25, 2000);
Near(Plan(human).Threshold, 25);
Near(Plan(elf).Threshold, 156.25);
Near(Plan(shortLived).Threshold, 20);
Near(Plan(ancient).Threshold, 625);
Near(Plan(elf).Amount, 1);
Near(Plan(elf).Interval, 1);
Check(reversal.Exempt(true, false, false, false) && reversal.Exempt(false, true, false, false), "Ageless or stopped");
Check(!reversal.Exempt(false, false, true, true), "Deathless and non-senescent still age");
reversal.ExemptDeathless = reversal.ExemptDiseaseFree = true;
Check(reversal.Exempt(false, false, true, false) && reversal.Exempt(false, false, false, true), "Optional exemptions");
reversal.Threshold = DemandAge.AdultRelative;
Near(Plan(human).Threshold, 25);
Near(Plan(elf).Threshold, 20 + 480 * 7d / 62);
reversal.Threshold = DemandAge.Prime;
Near(Plan(human).Threshold, 25);
Near(Plan(elf).Threshold, 22 + (224.51856 - 22) * .625);
fertility.Shape = FertilityShape.Fantasy;
Near(Plan(human).Threshold, 25);
Near(Plan(elf).Threshold, 22 + (fantasy.Peak - 22) * .625);
fertility.PreserveHumans = false;
Near(Plan(human).Threshold, 31.875);
fertility.Enabled = false;
Near(Plan(human).Threshold, 25);
Near(Plan(elf).Threshold, 25);
fertility = new FertilityOptions();
reversal.Threshold = DemandAge.Vanilla;
Near(Plan(elf).Threshold, 25);
reversal = new ReversalOptions();
var initial = 25 * year + 34 * day;
Check(Plan(human).Deadline(initial, false) == initial, "Unchanged human deadline");
Check(Plan(elf).Deadline(initial, false) == Plan(elf).ThresholdTicks + 34 * day, "Old save grace");
Check(Plan(elf).Deadline(60 * year + 17 * day, false, 60 * year) == Plan(elf).ThresholdTicks + 17 * day, "Recruitment grace");
Check(Plan(elf).Deadline(long.MaxValue, false) == long.MaxValue, "Uninitialized deadline");
Check(Plan(shortLived).Deadline(initial, false) == 20 * year + 34 * day, "Earlier deadline");
Check(Plan(shortLived).Deadline(26 * year, true, 22 * year) == 23 * year, "Early treatment");
Check(Plan(elf).Deadline(201 * year, true) == 201 * year, "Vanilla treatment interval");
reversal.Interval = ReversalScale.SquareRoot;
Near(Plan(elf).Interval, 2.5);
Near(Plan(elf).Amount, 1);
Check(Plan(elf).Deadline(201 * year, true) == 202 * year + 30 * day, "Saved treatment deadline");
reversal.Amount = ReversalScale.MatchInterval;
Near(Plan(elf).Amount, 2.5);
Near(Plan(elf).ReversalTicks(.5), 1.25 * year);
Near(Plan(elf).ReversalTicks(1, 3 * day), 3 * day);
Near(Plan(elf).ReversalTicks(1, -day), 0);
Near(Plan(elf).ReversalTicks(0), 0);
Near(Plan(elf).ReversalTicks(1000), int.MaxValue);
reversal.Interval = ReversalScale.Proportional;
Near(Plan(elf).Amount, 6.25);
Near(Plan(ancient).Interval, 25);
reversal.Amount = reversal.Interval = ReversalScale.Fixed;
reversal.AmountYears = .5f;
reversal.IntervalYears = 3;
Near(Plan(human).ReversalTicks(2), year);
int Untuned() => ReversalPlan.UntunedTicks(reversal, (int)year);
Near(Untuned(), year / 2);
reversal.AmountYears = 4;
Near(Untuned(), 4 * year);
reversal.Amount = ReversalScale.MatchInterval;
Near(Untuned(), 3 * year);
reversal.Amount = ReversalScale.Vanilla;
Near(Untuned(), year);
reversal.Amount = ReversalScale.Fixed;
Check(Plan(elf).Deadline(201 * year, true, 200 * year) == 203 * year, "Fixed interval");
Check(Plan(elf).Deadline(initial, false) == Plan(elf).ThresholdTicks + 34 * day, "Interval preserves first grace");
reversal.Enabled = false;
Near(Untuned(), year);
Near(Plan(elf).Threshold, 25);
Near(Plan(elf).Amount, 1);
Near(Plan(elf).Interval, 1);
Check(!reversal.Exempt(true, true, true, true), "Vanilla exemptions");
reversal.Ratio = float.NaN;
reversal.Interval = ReversalScale.MatchInterval;
reversal.AmountYears = -10;
reversal.Validate();
Near(reversal.Ratio, .3125);
Near(reversal.AmountYears, .05);
Check(reversal.Interval == ReversalScale.Vanilla, "Invalid interval");
Console.WriteLine($"Passed {count} checks.");
