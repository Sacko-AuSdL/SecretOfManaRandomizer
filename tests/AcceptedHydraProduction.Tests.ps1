param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$files=@('AcceptedHydraProductionChecks.cs','AcceptedNativeAdmissionChecks.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs')
Add-Type -Path @($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes')
$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opStartChar','girl'),@('opCharacters','startboth'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}
$pins=Native-Pins
function Plan($values){return ($values.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$values[$_]+';'})-join ''}
function Generate([string]$plan,[string]$seed='Accepted-Hydras-2026'){
 $s.set('plandoSettings',$plan);$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$padded.Clone();if(-not $g.generate($padded,$r,$seed,$s)){throw 'Production generation failed.'};return @{Rom=$r;Generator=$g}
}
[AcceptedHydraProductionChecks]::Pools();[AcceptedNativeAdmissionChecks]::Pools()
$control=Generate (Plan $pins)
$cases=@(@(100,'mechRider2','Hydra-MechRiderII-RedDragon-Direct-StageA.sfc'),@(231,'redDragon','Hydra-MechRiderII-RedDragon-Direct-StageA.sfc'),@(317,'kilroy','Hydra-Kilroy-MechRiderIII-Direct-StageA.sfc'),@(237,'mechRider3','Hydra-Kilroy-MechRiderIII-Direct-StageA.sfc'))
$all=$pins.Clone();foreach($case in $cases){$all[$case[1]]='Hydra'}
$a=Generate (Plan $all);$b=Generate (Plan $all);if(-not(Same $a.Rom $b.Rom)){throw 'Nondeterministic four-Hydra generation.'}
foreach($case in $cases){[AcceptedNativeAdmissionChecks]::Hydra($padded,$a.Rom,$a.Generator,$control.Rom,$case[0],[IO.File]::ReadAllBytes((Join-Path $FixtureRoot ('hydra-direct-next-20261127/'+$case[2]))))}
$frame=[IO.File]::ReadAllBytes((Join-Path $FixtureRoot 'sandship-promote-shadow/hydra/Hydra-Sandship-Direct-Frame-Fix2.sfc'))
[AcceptedHydraProductionChecks]::Frames($a.Rom,$a.Generator.LastContext,$frame,[int[]]@(100,231,317,237))
foreach($key in @('mechRider1','snowDragon','watermelon','doomsWall','limeSlime','dreadSlime')){$all[$key]='Hydra'}
$co=Generate (Plan $all);[AcceptedHydraProductionChecks]::Frames($co.Rom,$co.Generator.LastContext,$frame,[int[]]@(100,231,317,237,340,230,238,407,489,488))
$all.limeSlime='Lime-Slime';$all.dreadSlime='Mantis-Ant';$all.mantisAnt='Lime-Slime';$all.tropicallo='Lime-Slime';$all.frostGigas='Dread-Slime';$all.tonpole='Tropicallo'
$co=Generate (Plan $all);[AcceptedHydraProductionChecks]::Frames($co.Rom,$co.Generator.LastContext,$frame,[int[]]@(100,231,317,237,340,230,238,407))
'PASS new native Hydras coexist with existing accepted Hydra destinations, repeated Lime, foreign Dread and native Undine Tropicallo; singleton rules unchanged.'
$random=Generate '' 'Hydra-Unplanned-2026';$repeat=Generate '' 'Hydra-Unplanned-2026';if(-not(Same $random.Rom $repeat.Rom)){throw 'Unplanned Random nondeterministic.'}
'PASS ordinary unplanned Random, deterministic production construction and destination-owned events; no prototype installers or pilot flags.'
