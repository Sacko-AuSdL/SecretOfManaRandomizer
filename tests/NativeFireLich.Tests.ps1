param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/dread-fire-followup-20261208/lich-production'),
 [string]$RuntimeRom)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('NativeFireLichChecks.cs','FireSceneOwnershipChecks.cs','FullscreenSceneRestoreChecks.cs','NativeBg2FortressPrototype.cs','NativeDecorPlacementChecks.cs','NativeJehkBg2Checks.cs','NativeBg2AdmissionChecks.cs','NativeFrostWatermelonReference.cs','NativeRoofDragonPrototype.cs','DirectDiagnosticProfile.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@($stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}
function Generate($pins,[bool]$manual=$false){$plan=($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join '';if($manual){foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plan+='p_(Start-with):'+$item+';'}};$s.set('plandoSettings',$plan+'p_Doppel:Gold-Key;');$g=[NativeBg2FortressGenerator]::new();$g.Mask=0;$g.Manual=$manual;$g.Maps=@(495);$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Fire-Decor-Representative-20261208',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Production Lich/Fire generation failed '+$detail)};return @{Rom=$rom;Generator=$g}}
$p=Native-Pins;$p.darkLich='Mantis-Ant';$p.fireGigas='Mantis-Ant';$control=Generate $p;$p.fireGigas='Dark-Lich';$a=Generate $p
[NativeFireLichChecks]::Run($padded,$a.Rom,$a.Generator,$control.Rom,$control.Generator)
[FireSceneOwnershipChecks]::Run($padded,$a.Rom)
[FullscreenSceneRestoreChecks]::Run($a.Rom,495,$true)
[NativeBg2FortressGenerator]::FireStates($a.Rom)
$again=Generate $p;if(-not(Same $a.Rom $again.Rom)){throw 'Production Lich/Fire nondeterministic'}
if($RuntimeRom){[DirectDiagnosticProfile]::Configure($s);$s.set('opDifficulty','easy');$s.set('opMinLevel','yes');$s.set('opMaxLevel','no');$s.set('spellShuffle','off');$s.set('opAllWeaponOrbs','no');$p.snowDragon='Mantis-Ant';$runtime=Generate $p $true;if(-not(Same $runtime.Rom ([IO.File]::ReadAllBytes($RuntimeRom)))){throw 'Production differs from the runtime-tested Lich implementation'};'PASS byte-identical to runtime-tested Lich; no diagnostic ownership mask or reward patch.'}
$p=Native-Pins;$p.darkLich='Mantis-Ant';$p.fireGigas='Dark-Lich';$p.minotaur='Dark-Lich';$p.mechRider2='Dark-Lich';$p.hydra='Triple-Tonpole';$p.kilroy='Doppelgangers';$p.tripleTonpole='Mantis-Ant';$p.doppelgangers='Mantis-Ant'
$mixed=Generate $p
foreach($map in @(495,347,100)){[FullscreenSceneRestoreChecks]::Run($mixed.Rom,$map,$true)}
if($mixed.Generator.LastContext.bossEncounters.Bindings.Count -ne 38){throw 'Mixed resource ownership lost an encounter'}
'PASS shared Lich fade/scenery/fullscreen owners coexist with native Hydra Triple and Kilroy shadows; existing capacity guards retained.'
$s.set('plandoSettings','');$normal=[SpellShuffleTestGenerator]::new();$r=[byte[]]$padded.Clone();if(-not $normal.generate($padded,$r,'Fire-Lich-Ordinary-20261208',$s)){throw 'Ordinary Random generation failed'};[void][SpellShuffleTestGenerator]::Validate($s,$normal.LastContext)
'PASS ordinary Random generation and progression validation without diagnostic entry/equipment.'
