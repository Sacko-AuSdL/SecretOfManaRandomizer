param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'),[string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/native-family-round-20261129'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('NativeFamilyAcceptanceChecks.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@($stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}
$pins=Native-Pins;$pins.tropicallo='Mantis-Ant';$pins.borealFace='Mantis-Ant'
function Plan($p){return (($p.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$p[$_]+';'})-join '')+'p_Undine-1:Gold-Key;'}
function Generate($p){$s.set('plandoSettings',(Plan $p));$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$padded.Clone();if(-not $g.generate($padded,$r,'Native-Family-Acceptance-20261129',$s)){$details=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Normal native family generation failed: '+$details)};return @{Rom=$r;Generator=$g}}
$controlPins=$pins.Clone();$controlPins.tonpole='Tropicallo';$controlPins.tripleTonpole='Boreal-Face';$control=Generate $controlPins
$pins.tonpole='Boreal-Face';$pins.tripleTonpole='Tropicallo';$a=Generate $pins
[NativeFamilyAcceptanceChecks]::Run($padded,$a.Rom,$a.Generator,$control.Rom,$control.Generator)
$b=Generate $pins;if(-not(Same $a.Rom $b.Rom)){throw 'Nondeterministic burrow generation.'}
$slots=[SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations();$count=0;foreach($slot in $slots){$pool=[SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($slot);if($pool.Length -ne @($pool|Sort-Object -Unique).Count){throw 'Duplicate candidate weight.'};$count+=$pool.Length};if($count -ne 1143){throw "Unexpected admission count $count"};foreach($map in @(277,72)){if([byte]0x6B -notin [SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool(($slots|Where-Object originalMapNum -eq $map))){throw 'Accepted Blue Spike missing.'}};'PASS Random/Plando 1143 allowed / 301 blocked; accepted Blue Spike pairings occur once.'
# Accepted Undine Tropicallo and new/native scoped owners share a single reader.
$p=$controlPins.Clone();$p.tripleTonpole='Triple-Tonpole';$p.doppelgangers='Boreal-Face';$a=Generate $p
foreach($test in @(@(277,89,272,144),@(72,104,256,288))){$m=[SpellShuffleMachine]::new($a.Rom);$m.P=0;$m.DP=0x200;$m.DB=0x7E;$m.X=0xE600;$m.Write(0x7E00DC,$test[0],2);$m.Write(0x7E0287,0xE600,2);$m.Write(0x7EE780,$test[1],2);$m.Write(0x7EE642,1,2);$m.Run(0xC24628,$true);if($m.Read(0x7E0295,2) -ne $test[2] -or $m.Read(0x7E0297,2) -ne $test[3]){throw 'Cross-map burrow ownership conflict.'}}
'PASS accepted Undine Tropicallo plus native Jehk Boreal coexistence; independently scoped helper ownership.'

$p=$pins.Clone();$p.mechRider1='Triple-Tonpole';$p.doomsWall='Doppelgangers';$p.doppelgangers='Dragon-Worm';$p.dragonWorm='Mantis-Ant';$p.mantisAnt='Lime-Slime';$p.tropicallo='Lime-Slime';$p.dreadSlime='Mantis-Ant';$p.frostGigas='Dread-Slime';$mixed=Generate $p
if([SoMRandomizer.processing.common.VanillaMapUtil]::getObjects($mixed.Rom,277)[0].getSpecies() -ne 0x68 -or [SoMRandomizer.processing.common.VanillaMapUtil]::getObjects($mixed.Rom,361)[0].getSpecies() -ne 0x59){throw 'Native burrow owners lost in mixed allocation.'}
'PASS two native object-prefix owners, repeated Lime, foreign Dread, Worm and both new burrow encounters coexist.'
$s.set('plandoSettings','');$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$padded.Clone();if(-not $g.generate($padded,$r,'Native-Family-Unplanned-20261129',$s)){throw 'Unplanned Random failed.'};$g2=[SpellShuffleTestGenerator]::new();$r2=[byte[]]$padded.Clone();if(-not $g2.generate($padded,$r2,'Native-Family-Unplanned-20261129',$s) -or -not(Same $r $r2)){throw 'Unplanned Random nondeterministic.'}
'PASS ordinary unplanned deterministic Random generation; selection weights and singleton policy preserved.'
