param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'),[switch]$WriteRom,[switch]$VerifyRom,[switch]$ManualOnly,[switch]$OnlyMinotaur,[switch]$OnlyNext,[int[]]$OnlyMaps=@(),[switch]$Production,[string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/native-trio-additional'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('NativeTrioAdditionalChecks.cs','NativeRoofDragonPrototype.cs','DirectDiagnosticProfile.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@($stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}


function TrioGenerate($pins,[bool]$pilot){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[NativeTrioAdditionalGenerator]::new();$g.Pilot=$pilot;$r=[byte[]]$padded.Clone();if(-not $g.generate($padded,$r,'Native-Trio-Additional-20261203',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Generation failed '+$detail)};return @{Rom=$r;Generator=$g}}
$cases=@(@(204,'dragonWorm'),@(213,'axeBeak'),@(226,'thunderGigas'),@(230,'snowDragon'),@(231,'redDragon'),@(232,'blueDragon'),@(488,'dreadSlime'),@(489,'limeSlime'));$results=@()
foreach($case in $cases){if($OnlyMaps.Count -and $case[0] -notin $OnlyMaps){continue};$p=Native-Pins;$p.tripleTonpole='Mantis-Ant';$p.doppelgangers='Mantis-Ant';$p[$case[1]]='Mantis-Ant';$control=TrioGenerate $p $false;$p[$case[1]]='Triple-Tonpole';$a=TrioGenerate $p (-not $Production);[NativeTrioAdditionalChecks]::Run($padded,$a.Rom,$a.Generator,$control.Rom,$control.Generator,$case[0]);$again=TrioGenerate $p (-not $Production);if(-not(Same $a.Rom $again.Rom)){throw 'Non-deterministic trio construction'};$results+=@{Map=$case[0];Status='passed';ManualAcceptance='not-performed'}}
$results|ConvertTo-Json|Set-Content (Join-Path $root 'results.json');'PASS '+$results.Count+' focused native trio cases; real native rewards, transformation/counter, save, collision and deterministic construction.'
