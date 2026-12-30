# Age Scaling

Enable Harmony before Age Scaling. Open **Options → Mod settings → Age Scaling** to compare adult age preferences. The default Balanced preset preserves ordinary human pairs. Race mods such as Humanoid Alien Races still decide whether different races can form relationships.

## Romance preview

Select two examples and edit their biological ages, adulthood thresholds, life expectancies or lifespan factors. The sample names describe hypothetical profiles. The preview uses the same calculator as gameplay and never edits pawns.

The two directional percentages show the age multiplier on attraction. Final success also depends on eligibility, opinion, other traits and partner relationships. The social offset excludes the game's random per-pair value. The Vanilla preset disables both adjustments. Restore balanced settings resets the controls.

The calculation uses years since adulthood divided by expected adult lifespan. Long-lived adults incur a smaller penalty for moderate differences. An extreme proportional age gap gradually cancels this benefit. The cross-species slider applies to distinct race definitions or different adult age or effective lifespan values. Gene-driven aging speed already changes biological age. The optional lifespan stat multiplies racial life expectancy separately.

## Fertility preview

Open **Fertility** and select an example. Switch sex, edit the adult age, life expectancy and lifespan factor, or drag the age slider. The graph compares vanilla and adjusted age multipliers. Examples do not load a particular race mod's custom curves or estimate the total probability of pregnancy.

- **Gradual** is the default for scaled adults. Fertility falls smoothly through the halfway point.
- **Vanilla-like** uses linear segments, including the steep late decline for female pawns.
- **Fantasy** extends the plateau through half the usual decline and compresses the remaining decline to keep the same cutoff.

Ordinary humans and custom race curves are preserved by default. Humans with modified effective lifespans can use the scaled curves. Short-lived adults retain a useful peak. The full longevity bonus applies after four doublings of the standard 62 adult years by default. Peak and cutoff sliders describe the fraction of adult life at full bonus.

The optional permanent prime applies only to adults with the active Biotech Ageless gene. It takes precedence over preserving vanilla humans, while custom curve protection still applies. Biological age is used otherwise.

The mod changes only the age component of fertility. RimWorld handles pregnancy chance, sterility, difficulty and other fertility modifiers.

## Childbirth preview

The **Childbirth** tab adjusts the mother's age contribution for both organized and unattended births. The game still calculates medical assistance, room conditions, support and outcomes. The preview estimates total quality using the standard care bonuses. Its sliders and checkboxes for medical skill, cleanliness, bed, indoor location and a loved one affect only the example.

- **Linked** follows the female fertility milestones by default. Gradual and Vanilla-like use the same milestones. Fantasy extends the peak. Turning off fertility scaling restores vanilla timing.
- **Independent** uses the default lifespan milestones regardless of fertility slider values.
- **Vanilla (off)** leaves childbirth unchanged.

The calculation maps adulthood, peak start, peak end, half fertility and zero fertility to human ages 18, 20, 28, 35 and 50. The last stretch from half to zero fertility sets the duration of the remaining decline to equivalent age 65. Adjust its multiplier separately. The age contribution defaults to a minimum of 0 and a maximum of 50 percentage points. The limits apply to scaled mothers only. Turn off **Keep vanilla human quality** to include ordinary humans.

Ageless mothers follow the fertility setting by default. Biological age and permanent prime are also available. Linked mode respects custom HAR fertility curves with recognizable milestones when custom curve protection is on. Unreadable or irregular custom curves retain vanilla maternal age quality. The example profiles do not load race-specific overrides.

## Build and test

Build from the mod directory with .NET SDK 10 or later.

```powershell
dotnet build Source/AgeScale.csproj -c Release
dotnet run --project Tests/RomanceTests.csproj
```

Release builds install one AgeScale.dll into each version's Assemblies folder. Debug builds stay under Source/bin. The 1.5 and 1.6 builds use pinned RimRef packages from NuGet. The 1.7 build references the local RimWorld installation. Harmony is read from each corresponding version folder in Workshop item 2009463077. For other paths, set the MSBuild properties RimWorldInstall and HarmonyInstall to the game directory and Harmony mod root.

The calculator tests run without a game installation. In a running game, check preset switching, saved settings after restart, both preview directions and the effect of disabling social scaling. A human aged 30 with male preferences evaluating an elf aged 200 (adult at 20, lifespan 500) should see the age multiplier rise from 20% to 69.6% with Balanced defaults.
