param([Parameter(Mandatory=$true)][string]$AssemblyPath,[switch]$VerifyRom,[switch]$WriteRom,[switch]$ProbeFloor,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/native-continue-20261208/hydra-checks'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('HydraTrioChecks.cs','NativeMultiRecordChecks.cs','NativeRoofDragonPrototype.cs','DirectDiagnosticProfile.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@($stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}
function Generate($pins,[bool]$manual=$false){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join '')+'p_Hydra:Gold-Key;');$g=[HydraTrioGenerator]::new();$g.Manual=$manual;$r=[byte[]]$padded.Clone();if(-not $g.generate($padded,$r,'Hydra-Native-Trios-20261208',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Hydra trio generation failed '+$detail)};return @{Rom=$r;Generator=$g}}
foreach($boss in @(0x80,0x81)){
 $pins=Native-Pins;$pins.tripleTonpole='Mantis-Ant';$pins.doppelgangers='Mantis-Ant';$pins.hydra='Mantis-Ant';$control=Generate $pins $false;$pins.hydra=$(if($boss -eq 0x80){'Triple-Tonpole'}else{'Doppelgangers'})
 if($ProbeFloor){'CONTROL '+[HydraTrioChecks]::Floor($control.Rom);$probe=Generate $pins $false;'TRIO '+[HydraTrioChecks]::Floor($probe.Rom);return}
 $a=Generate $pins $false;[HydraTrioChecks]::Run($padded,$a.Rom,$a.Generator,$control.Rom,$control.Generator,$boss)
 $again=Generate $pins $false;if(-not(Same $a.Rom $again.Rom)){throw 'Non-deterministic Hydra trio generation'}
 if($VerifyRom){[DirectDiagnosticProfile]::Configure($s);$s.set('opDifficulty','easy');$s.set('opMinLevel','yes');$s.set('opMaxLevel','no');$manual=Generate $pins $true;$reference=Join-Path $root ('HydraArena-'+$boss.ToString('X2')+'-Runtime-LayerFix2.sfc');if(-not(Same $manual.Rom ([IO.File]::ReadAllBytes($reference)))){throw 'Production differs from the runtime-tested diagnostic'};'PASS production byte-identical to runtime-tested '+$boss.ToString('X2')+'; no diagnostic ownership patch.'}
 if($WriteRom){[DirectDiagnosticProfile]::Configure($s);$s.set('opDifficulty','easy');$s.set('opMinLevel','yes');$s.set('opMaxLevel','no');$manual=Generate $pins $true;$file=Join-Path $root ('HydraArena-'+$boss.ToString('X2')+'-Runtime-LayerFix2.sfc');if(Test-Path $file){throw 'Preserving prior runtime ROM'};[IO.File]::WriteAllBytes($file,$manual.Rom);Get-FileHash $file -Algorithm SHA256}
}
$s.set('plandoSettings','')
foreach($boss in @(0x80,0x81)){
 $pins=Native-Pins;$pins.tripleTonpole='Mantis-Ant';$pins.doppelgangers='Mantis-Ant';$pins.hydra='Mantis-Ant'
 $pins.kilroy=$(if($boss -eq 0x80){'Doppelgangers'}else{'Triple-Tonpole'});$pins.mantisAnt='Lime-Slime';$pins.tropicallo='Lime-Slime'
 $control=Generate $pins $false;$pins.hydra=$(if($boss -eq 0x80){'Triple-Tonpole'}else{'Doppelgangers'});$mixed=Generate $pins $false
 [HydraTrioChecks]::Run($padded,$mixed.Rom,$mixed.Generator,$control.Rom,$control.Generator,$boss)
 $unsafe=@{};foreach($k in $pins.Keys){$unsafe[$k]=$pins[$k]};if($boss -eq 0x80){$unsafe.limeSlime='Triple-Tonpole'}else{$unsafe.doppelgangers='Doppelgangers'}
 try{$unused=Generate $unsafe $false;throw 'UNSAFE_HYDRA_REPEAT_ACCEPTED'}catch{if($_ -match 'UNSAFE_HYDRA_REPEAT_ACCEPTED' -or $_ -notmatch 'reviewed|accepted|requires|singleton|incompatible'){throw}}
}
$review=[SoMRandomizer.processing.common.NativeTrioPlacements].GetMethod('ReviewedPair',[Reflection.BindingFlags]'Static,NonPublic')
$reviewed=@([SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations()|Where-Object {$review.Invoke($null,@(,[int[]]@($_.originalMapNum,489)))})
if($reviewed.Count -ne 14){throw 'Repeated-owner policy expanded without evidence'}
'PASS both Hydra trio kinds coexist with another native trio owner and two accepted crystal owners; unreviewed repeats rejected;14 reviewed repeated-Triple configurations retained.'
$normal=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('spellShuffle','party'),@('opBoyRole','random'),@('opGirlRole','random'),@('opSpriteRole','random'))){$normal.set($p[0],$p[1])}
$first=[SpellShuffleTestGenerator]::new();$one=[byte[]]$padded.Clone();$second=[SpellShuffleTestGenerator]::new();$two=[byte[]]$padded.Clone()
if(-not $first.generate($padded,$one,'Hydra-Trios-Unplanned-20261208',$normal) -or -not $second.generate($padded,$two,'Hydra-Trios-Unplanned-20261208',$normal) -or -not(Same $one $two)){throw 'Ordinary Random generation failed or nondeterministic'}
[void][SpellShuffleTestGenerator]::Validate($normal,$first.LastContext)
'PASS deterministic ordinary Random without diagnostic overlays or Plando, including Party Spell Shuffle and randomized roles.'
