param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'),[string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/multipart-production-20261129'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('AcceptedMultipartProductionChecks.cs','AcceptedHydraProductionChecks.cs','AcceptedNativeAdmissionChecks.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@($stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}
$pins=Native-Pins;$pins.doppelgangers='Jabberwocky';$pins.borealFace='Mantis-Ant'
function Plan($p){return (($p.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$p[$_]+';'})-join '')+'p_NTC-Metal-Mantis:Gold-Key;p_Doppel:Midge-Mallet;'}
function Generate([string]$plan){$s.set('plandoSettings',$plan);$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$padded.Clone();if(-not $g.generate($padded,$r,'Accepted-Multipart-20261129',$s)){throw 'Normal generation failed.'};return @{Rom=$r;Generator=$g}}
[AcceptedHydraProductionChecks]::Pools();[AcceptedNativeAdmissionChecks]::Pools()
$control=Generate (Plan $pins)
foreach($pair in 0..1){
 $p=$pins.Clone();$p.metalMantis=if($pair -eq 0){'Hydra'}else{'Jabberwocky'};$p.doppelgangers=if($pair -eq 0){'Hydra'}else{'Boreal-Face'}
 $a=Generate (Plan $p);$name=if($pair -eq 0){'Hydra-MetalMantis-Jehk-Direct-Level20.sfc'}else{'Jabberwocky-MetalMantis-BorealFace-Jehk-Direct-Level20-ScopedHelpers.sfc'}
 [AcceptedMultipartProductionChecks]::Run($padded,$a.Rom,$a.Generator,$control.Rom,$control.Generator,[IO.File]::ReadAllBytes((Join-Path $FixtureRoot ('direct-multipart-next-20261127/'+$name))),$pair)
 if($pair -eq 0){$frame=[IO.File]::ReadAllBytes((Join-Path $FixtureRoot 'sandship-promote-shadow/hydra/Hydra-Sandship-Direct-Frame-Fix2.sfc'));[AcceptedHydraProductionChecks]::Frames($a.Rom,$a.Generator.LastContext,$frame,[int[]]@(377,72))}
 $b=Generate (Plan $p);if(-not(Same $a.Rom $b.Rom)){throw 'Production generation nondeterministic.'}
}
$p=$pins.Clone();$p.doppelgangers='Boreal-Face';$p.tropicallo='Mantis-Ant';$p.dreadSlime='Tropicallo';$p.metalMantis='Hydra';$a=Generate (Plan $p)
foreach($test in @(@(72,104,256,288),@(488,89,160,224))){$m=[SpellShuffleMachine]::new($a.Rom);$m.P=0;$m.DP=0x200;$m.DB=0x7E;$m.X=0xE600;$m.Write(0x7E00DC,$test[0],2);$m.Write(0x7E0287,0xE600,2);$m.Write(0x7EE780,$test[1],2);$m.Write(0x7EE642,1,2);$m.Run(0xC24628,$true);if($m.Read(0x7E0295,2) -ne $test[2] -or $m.Read(0x7E0297,2) -ne $test[3]){throw 'Coexisting scoped burrow resources conflict.'}}
$r=Generate ''; $repeat=Generate '';if(-not(Same $r.Rom $repeat.Rom)){throw 'Unplanned Random nondeterministic.'}
'PASS four production admissions, exact accepted actors/rendering/landings, native resources/rewards/return/reload, two-species burrow coexistence, planned/unplanned deterministic Random.'
