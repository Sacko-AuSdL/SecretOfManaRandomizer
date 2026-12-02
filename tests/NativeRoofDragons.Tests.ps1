param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'),[switch]$WriteRom,[switch]$VerifyRom,[switch]$ManualOnly,[ValidateSet('Snow','Red','Blue')][string]$DiagnosticDragon='Snow',[string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/native-bg2-round-20261130'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('NativeRoofDragonPrototype.cs','DirectDiagnosticProfile.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@($stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}


function Generate($pins){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[SpellShuffleTestGenerator]::new();$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Native-Roof-Dragon-20261130',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Production generation failed: '+$detail)};return @{Rom=$rom;Generator=$g}}

function GenerateRoof($pins,[bool]$manual=$false){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[NativeRoofDragonGenerator]::new();$g.Manual=$manual;$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Native-Roof-Dragon-20261130',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Gated roof generation failed: '+$detail)};return @{Rom=$rom;Generator=$g}}
if(-not $ManualOnly){
$p=Native-Pins;foreach($key in @('snowDragon','redDragon','blueDragon')){$p[$key]='Mantis-Ant'};$p.mechRider2='Mech-Rider-2';$control=Generate $p
foreach($boss in @(@(0x73,'Snow-Dragon'),@(0x75,'Red-Dragon'),@(0x77,'Blue-Dragon'),@(0x6E,'Watermelon'))){$p.mechRider2=$boss[1];$a=GenerateRoof $p;[NativeRoofDragonGenerator]::Verify($padded,$a.Rom,$a.Generator,$control.Rom,$control.Generator,$boss[0]);$b=GenerateRoof $p;if(-not(Same $a.Rom $b.Rom)){throw 'Gated roof generation nondeterministic.'}}
$p.mechRider2='Snow-Dragon';$p.metalMantis='Red-Dragon';$p.mechRider1='Triple-Tonpole';$p.tripleTonpole='Mantis-Ant';$p.doomsWall='Doppelgangers';$p.doppelgangers='Dragon-Worm';$p.dragonWorm='Mantis-Ant';$p.mantisAnt='Lime-Slime';$p.tropicallo='Lime-Slime';$p.limeSlime='Mantis-Ant';$mixed=GenerateRoof $p;'PASS roof coexists with accepted Metal compositor, two trio allocations, segmented renderer and repeated crystal arenas.'
}
if($WriteRom -or $VerifyRom){
 [DirectDiagnosticProfile]::Configure($s);$s.set('opDifficulty','easy');$s.set('opMinLevel','yes');$s.set('opMaxLevel','no');$s.set('spellShuffle','off');$s.set('opAllWeaponOrbs','no')
 $p=Native-Pins;foreach($key in @('snowDragon','redDragon','blueDragon')){$p[$key]='Mantis-Ant'};$p.mechRider2=$DiagnosticDragon+'-Dragon';$plan=($p.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$p[$_]+';'})-join ''
 foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum','Water-Seed','Earth-Seed','Wind-Seed','Fire-Seed','Light-Seed','Dark-Seed','Moon-Seed','Dryad-Seed')){$plan+='p_(Start-with):'+$item+';'}
 $s.set('plandoSettings',$plan);$g=[NativeRoofDragonGenerator]::new();$g.Manual=$true;$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Native-Roof-Dragon-20261130',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Manual roof generation failed: '+$detail)}
 $g.FinalizeGuides($padded,$rom)
 $g2=[NativeRoofDragonGenerator]::new();$g2.Manual=$true;$r2=[byte[]]$padded.Clone();if(-not $g2.generate($padded,$r2,'Native-Roof-Dragon-20261130',$s)){throw 'Second roof construction failed.'};$g2.FinalizeGuides($padded,$r2);if(-not(Same $rom $r2)){throw 'Manual roof ROM nondeterministic.'}
 $path=Join-Path $root ($DiagnosticDragon+'Dragon-MechRiderII-NativeRoof-Compositor-Fix2-Level20.sfc');if($VerifyRom){if(-not(Same $rom ([IO.File]::ReadAllBytes($path)))){throw 'Existing roof ROM differs from source.'}}else{if(Test-Path $path){throw 'Preserving existing roof ROM.'};[IO.File]::WriteAllBytes($path,$rom)}
 Get-FileHash $path -Algorithm SHA256;'Native post-victory return: map '+$g.ReturnMap+'; original town NPCs retained.'
}
