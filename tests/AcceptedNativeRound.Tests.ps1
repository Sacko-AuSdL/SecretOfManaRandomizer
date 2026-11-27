param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'),[string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/native-round-accepted-20261127'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('AcceptedNativeRoundChecks.cs','AcceptedHydraProductionChecks.cs','AcceptedNativeAdmissionChecks.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@($stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}
$pins=Native-Pins
function Plan($p){return ($p.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$p[$_]+';'})-join ''}
function Generate([string]$plan,[string]$seed='Accepted-Next-Native-2026'){$s.set('plandoSettings',$plan);$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$padded.Clone();if(-not $g.generate($padded,$r,$seed,$s)){throw 'Normal generation failed.'};return @{Rom=$r;Generator=$g}}
[AcceptedHydraProductionChecks]::Pools();[AcceptedNativeAdmissionChecks]::Pools()
$controlPins=$pins.Clone();$controlPins.doppelgangers='Dragon-Worm';$control=Generate (Plan $controlPins);$all=$pins.Clone();foreach($k in @('wallFace','blueDragon','darkLich')){$all[$k]='Hydra'};$all.doppelgangers='Dragon-Worm'
$a=Generate (Plan $all)
foreach($c in @(@(166,'Hydra-WallFace-BlueDragon-Direct-Level20-Final.sfc'),@(232,'Hydra-WallFace-BlueDragon-Direct-Level20-Final.sfc'),@(246,'Hydra-DarkLich-DragonWorm-Jehk-Direct-Level20-Final.sfc'))){[AcceptedNativeAdmissionChecks]::Hydra($padded,$a.Rom,$a.Generator,$control.Rom,$c[0],[IO.File]::ReadAllBytes((Join-Path $FixtureRoot ('direct-native-next-20261127/'+$c[1]))))}
$accepted=[IO.File]::ReadAllBytes((Join-Path $FixtureRoot 'direct-native-next-20261127/Hydra-DarkLich-DragonWorm-Jehk-Direct-Level20-Final.sfc'));[AcceptedNativeRoundChecks]::Worm($padded,$a.Rom,$a.Generator,$accepted)
$b=Generate (Plan $all);if(-not(Same $a.Rom $b.Rom)){throw 'Nondeterministic accepted generation.'}
foreach($k in @('mechRider1','snowDragon','watermelon','doomsWall','limeSlime','dreadSlime','mechRider2','kilroy','mechRider3','redDragon')){$all[$k]='Hydra'}
$a=Generate (Plan $all);$frame=[IO.File]::ReadAllBytes((Join-Path $FixtureRoot 'sandship-promote-shadow/hydra/Hydra-Sandship-Direct-Frame-Fix2.sfc'));[AcceptedHydraProductionChecks]::Frames($a.Rom,$a.Generator.LastContext,$frame,[int[]]@(166,232,246,100,317,237,231,340,230,238,407,488,489));[AcceptedNativeRoundChecks]::Worm($padded,$a.Rom,$a.Generator,$accepted)
$all.limeSlime='Lime-Slime';$all.dreadSlime='Mantis-Ant';$all.mantisAnt='Lime-Slime';$all.tropicallo='Lime-Slime';$all.frostGigas='Dread-Slime';$all.tonpole='Tropicallo';$co=Generate (Plan $all);[AcceptedNativeRoundChecks]::Worm($padded,$co.Rom,$co.Generator,$accepted)
$r=Generate '' 'Native-Round-Unplanned-2026';$again=Generate '' 'Native-Round-Unplanned-2026';if(-not(Same $r.Rom $again.Rom)){throw 'Unplanned Random nondeterministic.'}
'PASS all four new admissions, thirteen coexisting native Hydra renderers, Worm/Jehk, repeated slime resources, native progression and deterministic Random; no pilot/overlay installers.'
