param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'),[string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/native-next-20261130'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('AcceptedBlueSpikeChecks.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@($stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}

function Generate($pins){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[SpellShuffleTestGenerator]::new();$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Accepted-BlueSpike-20261130',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Production generation failed: '+$detail)};return @{Rom=$rom;Generator=$g}}
$acceptedRoot=Join-Path $PSScriptRoot '../.codex-build/native-family-round-20261129'
foreach($map in @(277,72)){
 $p=Native-Pins;$p.blueSpike='Mantis-Ant';$p.spikeyTiger='Mantis-Ant';$key=if($map -eq 277){'tonpole'}else{'doppelgangers'};$p[$key]='Spikey-Tiger';$control=Generate $p;$p[$key]='Blue-Spike';$a=Generate $p
 $name=if($map -eq 277){'BlueSpike-Undine-Tropicallo-IcePalace-Level20-NativeEntry.sfc'}else{'BorealFace-Undine-BlueSpike-Jehk-Level20.sfc'}
 [AcceptedBlueSpikeChecks]::Run($padded,$a.Rom,$a.Generator,$control.Rom,$control.Generator,$map,[IO.File]::ReadAllBytes((Join-Path $acceptedRoot $name)))
 $b=Generate $p;if(-not(Same $a.Rom $b.Rom)){throw 'Nondeterministic Blue Spike production.'}
 $p.tripleTonpole='Mantis-Ant';$p.mechRider1='Triple-Tonpole';$p.doomsWall='Doppelgangers';if($map -eq 277){$p.doppelgangers='Dragon-Worm';$p.dragonWorm='Mantis-Ant'};$p.spikeyTiger='Spikey-Tiger';$p.limeSlime='Mantis-Ant';$p.mantisAnt='Lime-Slime';$mixed=Generate $p
 if([SoMRandomizer.processing.common.VanillaMapUtil]::getObjects($mixed.Rom,$map)[0].getSpecies() -ne 0x6B){throw 'Mixed allocation lost Blue Spike.'}
}
$count=0;foreach($slot in [SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations()){$pool=[SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($slot);if($pool.Length -ne @($pool|Sort-Object -Unique).Count){throw 'Duplicate weight.'};$count+=$pool.Length};if($count -ne 1171){throw "Count $count"}
'PASS 1171 allowed / 273 blocked; planned deterministic production, two object-prefix owners, native Spikey and repeated-slime coexistence.'
$s.set('plandoSettings','');$g=[SpellShuffleTestGenerator]::new();$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'BlueSpike-Unplanned-20261130',$s)){throw 'Ordinary Random failed.'};'PASS ordinary unplanned Random.'


$diag=[IO.File]::ReadAllBytes((Join-Path $acceptedRoot 'BlueSpike-Undine-Tropicallo-IcePalace-Level20-NativeEntry.sfc'))
$door=[SoMRandomizer.processing.common.VanillaDoorUtil]::getDoor($diag,0x2C3)
'Ice return door: '+$door.ToString()
foreach($label in @('original','diagnostic')){$bytes=if($label -eq 'original'){$padded}else{$diag};$objs=[SoMRandomizer.processing.common.VanillaMapUtil]::getObjects($bytes,360);foreach($a in $objs){$label+' map360 actor: '+$a.ToString()+' event='+$a.getEvent()+' layer2='+$a.getLayer2Collision()+' xy='+$a.getXpos()+','+$a.getYpos()}}
