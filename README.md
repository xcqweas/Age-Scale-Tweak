# Age Scaling

Enable Harmony before Age Scaling. Open **Options → Mod settings → Age Scaling** to compare adult age preferences. The default Balanced preset preserves ordinary human pairs. Race mods such as Humanoid Alien Races still decide whether different races can form relationships.

## Live preview

Select two examples and edit their biological ages, adulthood thresholds, life expectancies or lifespan factors. The sample names describe hypothetical profiles. The preview uses the same calculator as gameplay and never edits pawns.

The two directional percentages show the age multiplier on attraction. Final success also depends on eligibility, opinion, other traits and partner relationships. The social offset excludes the game's random per-pair value. The Vanilla preset disables both adjustments. Restore balanced settings resets the controls.

The calculation uses years since adulthood divided by expected adult lifespan. Long-lived adults incur a smaller penalty for moderate differences. An extreme proportional age gap gradually cancels this benefit. The cross-species slider applies to distinct race definitions or different adult age or effective lifespan values. Gene-driven aging speed already changes biological age. The optional lifespan stat multiplies racial life expectancy separately.

## Scope

The settings control romance and social age effects only. Age Scaling leaves pregnancy chance to the game, including its sterility checks, difficulty settings and fertility stat modifiers. The existing fertility age factor and childbirth quality adjustments remain active independently.

## Build and test

Build from the mod directory with .NET SDK 10 or later.

```powershell
dotnet build Source/AgeScale.csproj -c Release
dotnet run --project Tests/RomanceTests.csproj
```

Release builds install one AgeScale.dll into each version's Assemblies folder. Debug builds stay under Source/bin. The 1.5 and 1.6 builds use pinned RimRef packages from NuGet. The 1.7 build references the local RimWorld installation. Harmony is read from each corresponding version folder in Workshop item 2009463077. For other paths, set the MSBuild properties RimWorldInstall and HarmonyInstall to the game directory and Harmony mod root.

The calculator tests run without a game installation. In a running game, check preset switching, saved settings after restart, both preview directions and the effect of disabling social scaling. A human aged 30 with male preferences evaluating an elf aged 200 (adult at 20, lifespan 500) should see the age multiplier rise from 20% to 69.6% with Balanced defaults.
