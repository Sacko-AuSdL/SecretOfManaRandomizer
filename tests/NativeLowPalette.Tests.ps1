param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'),[switch]$WriteRom,[switch]$VerifyRom,[switch]$ManualOnly,[switch]$OnlyMinotaur,[switch]$OnlyNext,[int[]]$OnlyMaps=@(),[string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/native-decor-placements'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('NativeDecorPlacementChecks.cs','NativeJehkBg2Checks.cs','NativeLowPaletteChecks.cs','NativeBg2AdmissionChecks.cs','NativeFrostWatermelonReference.cs','NativeRoofDragonPrototype.cs','DirectDiagnosticProfile.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@((Join-Path $PSScriptRoot 'support/NativeBg2FortressPrototype.cs'),$stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}


function Generate($pins){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join '')+'p_Doppel:Gold-Key;');$g=[SpellShuffleTestGenerator]::new();$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Native-Roof-Dragon-20261130',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Production generation failed: '+$detail)};return @{Rom=$rom;Generator=$g}}

function GenerateRoof($pins,[bool]$manual=$false){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[NativeRoofDragonGenerator]::new();$g.Manual=$manual;$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Native-Roof-Dragon-20261130',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Gated roof generation failed: '+$detail)};return @{Rom=$rom;Generator=$g}}



foreach($spec in @(@(100,'mechRider2'),@(237,'mechRider3'),@(244,'buffy'),@(347,'minotaur'),@(277,'tonpole'))){$p=Native-Pins;$p.darkLich='Mantis-Ant';$p[$spec[1]]='Mantis-Ant';$control=Generate $p;$p[$spec[1]]='Dark-Lich';$s.set('plandoSettings',(($p.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$p[$_]+';'})-join '')+'p_Doppel:Gold-Key;');$g=[NativeBg2FortressGenerator]::new();$g.Mask=0;$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Native-Roof-Dragon-20261130',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Lich generation failed '+$detail)};[NativeLowPaletteChecks]::Run($padded,$rom,$g,$control.Rom,$control.Generator,$spec[0]);$again=[NativeBg2FortressGenerator]::new();$r2=[byte[]]$padded.Clone();if(-not $again.generate($padded,$r2,'Native-Roof-Dragon-20261130',$s)-or -not(Same $rom $r2)){throw 'Non-deterministic Lich palette allocation'}}

$p=Native-Pins;$p.darkLich='Mantis-Ant';$p.mechRider2='Dark-Lich';$p.tonpole='Dark-Lich';$p.snapDragon='Triple-Tonpole';$p.limeSlime='Triple-Tonpole';$p.tripleTonpole='Doppelgangers';$p.doppelgangers='Mantis-Ant';$p.mantisAnt='Lime-Slime';$p.tropicallo='Lime-Slime';$mixed=Generate $p;$again=Generate $p;if(-not(Same $mixed.Rom $again.Rom)){throw 'Non-deterministic low-palette/multi-record/repeated crystal coexistence'}
if(([SoMRandomizer.processing.common.NativeTrioPlacements]::Maps($mixed.Generator.LastContext,0x80) -join ',') -ne '430,489'){throw 'Mixed native Triple ownership changed'}
'PASS deterministic low-palette Lich scenes, reviewed native Triple pair, Ice shadows and two independent reusable Lime encounters coexist.'
