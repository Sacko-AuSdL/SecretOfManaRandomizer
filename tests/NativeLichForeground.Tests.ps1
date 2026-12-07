param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/native-lich-foreground'))
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'));$ErrorActionPreference='Stop'
. (Join-Path (Join-Path $repo 'tests') 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path (Join-Path $repo 'tests') 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('NativeDecorPlacementChecks.cs','NativeJehkBg2Checks.cs','NativeLowPaletteChecks.cs','NativeLichForegroundChecks.cs','NativeBg2AdmissionChecks.cs','NativeFrostWatermelonReference.cs','NativeRoofDragonPrototype.cs','DirectDiagnosticProfile.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@((Join-Path (Join-Path $repo 'tests') 'support/NativeBg2FortressPrototype.cs'),$stub)+@($files|ForEach-Object{Join-Path (Join-Path $repo 'tests') ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}


function Generate($pins){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join '')+'p_Doppel:Gold-Key;');$g=[SpellShuffleTestGenerator]::new();$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Native-Roof-Dragon-20261130',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Production generation failed: '+$detail)};return @{Rom=$rom;Generator=$g}}







$badPath=Join-Path $repo '.codex-build/native-multi-record-20261206/lich-runtime/LichBuffyMinotaur.sfc';$regression=if(Test-Path -LiteralPath $badPath){[IO.File]::ReadAllBytes($badPath)}else{$null}
$p=Native-Pins;$p.darkLich='Mantis-Ant';$p.minotaur='Mantis-Ant';$control=Generate $p;$p.minotaur='Dark-Lich';$s.set('plandoSettings',(($p.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$p[$_]+';'})-join '')+'p_Doppel:Gold-Key;');$g=[NativeBg2FortressGenerator]::new();$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Native-Roof-Dragon-20261130',$s)){throw 'Minotaur production generation failed'};[NativeLichForegroundChecks]::Run($padded,$rom,$g,$control.Rom,$control.Generator,$regression);$again=[NativeBg2FortressGenerator]::new();$r2=[byte[]]$padded.Clone();if(-not $again.generate($padded,$r2,'Native-Roof-Dragon-20261130',$s)-or -not(Same $rom $r2)){throw 'Non-deterministic foreground ownership'};'PASS production Random/Plando admission and deterministic native generation.'
