# Run in a fresh PowerShell process. Harmony patches only the assemblies in this process.
param(
    [string]$GameRoot = "$PSScriptRoot\..\..\..",
    [string]$HarmonyRoot = "$GameRoot\..\..\workshop\content\294100\2009463077"
)
$ErrorActionPreference = 'Stop'
foreach ($file in "$GameRoot\UnityStubs.dll", "$GameRoot\Waylith.UnityCompat.dll",
                  "$GameRoot\Assembly-CSharp.dll", "$HarmonyRoot\1.7\Assemblies\0Harmony.dll",
                  "$PSScriptRoot\..\1.7\Assemblies\AgeScale.dll") {
    $mod = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $file).Path)
}

function New-TestObject([type]$type) {
    [Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($type)
}

# Avoid game initialization, save files and the player's settings.
$fields = [Reflection.BindingFlags]'Instance, Static, Public, NonPublic'
$settings = [LifeStageAgeScaling.RomanceSettings]::new()
[LifeStageAgeScaling.AgeScaleMod].GetField('Settings', $fields).SetValue($null, $settings)
$harmony = [HarmonyLib.Harmony]::new('AgeScaling.RuntimeChecks')
$harmony.PatchAll($mod)

$def = New-TestObject ([Verse.ThingDef])
$race = New-TestObject ([Verse.RaceProperties])
[Verse.ThingDef].GetField('race', $fields).SetValue($def, $race)
$race.intelligence = [Verse.Intelligence]::Humanlike
$race.lifeExpectancy = 500
$stage = New-TestObject ([Verse.LifeStageAge])
$stage.def = New-TestObject ([RimWorld.LifeStageDef])
$stage.minAge = 20
$stage.def.developmentalStage = [Verse.DevelopmentalStage]::Adult
$race.lifeStageAges = [Collections.Generic.List[Verse.LifeStageAge]]::new()
$race.lifeStageAges.Add($stage)

function New-TestPawn([int]$years) {
    $pawn = New-TestObject ([Verse.Pawn])
    $tracker = New-TestObject ([Verse.Pawn_AgeTracker])
    [Verse.Pawn].GetField('def', $fields).SetValue($pawn, $def)
    [Verse.Pawn].GetField('ageTracker', $fields).SetValue($pawn, $tracker)
    [Verse.Pawn_AgeTracker].GetField('pawn', $fields).SetValue($tracker, $pawn)
    [Verse.Pawn_AgeTracker].GetField('ageBiologicalTicksInt', $fields).SetValue($tracker, [long]$years * 3600000)
    [Verse.Pawn_AgeTracker].GetField('cachedLifeStageIndex', $fields).SetValue($tracker, 0)
    return $pawn
}

$observer = New-TestPawn 200
$target = New-TestPawn 180
$relations = New-TestObject ([RimWorld.Pawn_RelationsTracker])
[RimWorld.Pawn_RelationsTracker].GetField('pawn', $fields).SetValue($relations, $observer)
$factor = [RimWorld.Pawn_RelationsTracker].GetMethod('LovinAgeFactor', $fields)
$expected = @{ None = 1; Male = 0.6; Female = 0.2 }
foreach ($gender in [Verse.Gender]::None, [Verse.Gender]::Male, [Verse.Gender]::Female) {
    [Verse.Pawn].GetField('gender', $fields).SetValue($observer, $gender)
    $settings.Options.Enabled = $false
    $vanilla = $factor.Invoke($relations, @($target))
    $settings.Options.Enabled = $true
    $scaled = $factor.Invoke($relations, @($target))
    if ($scaled -ne 1 -or [Math]::Abs($vanilla - $expected[$gender.ToString()]) -gt 0.0001) {
        throw "Unexpected age factor for $gender ($vanilla to $scaled)"
    }
}
Write-Output 'RimWorld 1.7 age factor checks passed.'
