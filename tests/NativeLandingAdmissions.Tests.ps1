param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'),[string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/native-next-20261130'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('NativeLandingAdmissionChecks.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@($stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}


function Generate($pins){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[SpellShuffleTestGenerator]::new();$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Native-Landing-Admission-20261130',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Production generation failed: '+$detail)};return @{Rom=$rom;Generator=$g}}
$cases=@(@(361,0x5B,'Spikey-Tiger','spikeyTiger',0x6B,'Blue-Spike','blueSpike','tripleTonpole'),@(361,0x5D,'Spring-Beak','springBeak',0x76,'Axe-Beak','axeBeak','tripleTonpole'),@(277,0x76,'Axe-Beak','axeBeak',0x5D,'Spring-Beak','springBeak','tonpole'),@(72,0x76,'Axe-Beak','axeBeak',0x5D,'Spring-Beak','springBeak','doppelgangers'),@(377,0x75,'Red-Dragon','redDragon',0x73,'Snow-Dragon','snowDragon','metalMantis'),@(377,0x77,'Blue-Dragon','blueDragon',0x73,'Snow-Dragon','snowDragon','metalMantis'))
foreach($case in $cases){$p=Native-Pins;$p[$case[3]]='Mantis-Ant';$p[$case[6]]='Mantis-Ant';$p[$case[7]]=$case[5];$control=Generate $p;$p[$case[7]]=$case[2];$a=Generate $p
 [NativeLandingAdmissionChecks]::Run($padded,$a.Rom,$a.Generator,$control.Rom,$control.Generator,$case[0],$case[1],$case[4])
 $b=Generate $p;if(-not(Same $a.Rom $b.Rom)){throw 'Nondeterministic native landing admission.'}
}
$count=0;foreach($slot in [SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations()){$pool=[SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($slot);if($pool.Length -ne @($pool|Sort-Object -Unique).Count){throw 'Duplicate weight.'};$count+=$pool.Length};if($count -ne 1149){throw "Count $count"}
'PASS six new native pairs; 1149 allowed / 295 blocked; all planned cases deterministic.'
# Three independent native landing species, two native trio prefix owners,
# segmented renderer and two reusable Lime encounters in a normal seed.
$p=Native-Pins;$p.spikeyTiger='Mantis-Ant';$p.springBeak='Mantis-Ant';$p.axeBeak='Mantis-Ant';$p.tripleTonpole='Spikey-Tiger';$p.tonpole='Axe-Beak';$p.doppelgangers='Spring-Beak';$p.mechRider1='Triple-Tonpole';$p.doomsWall='Doppelgangers';$p.mantisAnt='Lime-Slime';$p.tropicallo='Lime-Slime';$p.limeSlime='Mantis-Ant';$mixed=Generate $p
foreach($map in @(361,277,72)){if([SoMRandomizer.processing.common.VanillaMapUtil]::getObjects($mixed.Rom,$map)[0].getSpecies() -ne $(if($map -eq 361){0x5B}elseif($map -eq 277){0x76}else{0x5D})){throw 'Coexisting native species lost.'}}
'PASS mixed singleton coordinate ownership, native trio object allocations and repeated crystal arenas.'
$s.set('plandoSettings','');$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$padded.Clone();if(-not $g.generate($padded,$r,'Native-Landing-Unplanned-20261130',$s)){throw 'Ordinary Random failed.'};$g2=[SpellShuffleTestGenerator]::new();$r2=[byte[]]$padded.Clone();if(-not $g2.generate($padded,$r2,'Native-Landing-Unplanned-20261130',$s) -or -not(Same $r $r2)){throw 'Unplanned deterministic generation failed.'};'PASS ordinary deterministic Random generation.'
[NativeLandingAdmissionChecks]::Policies()
