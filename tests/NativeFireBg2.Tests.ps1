param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'),[switch]$WriteRom,[switch]$VerifyRom,[switch]$ManualOnly,[switch]$OnlyMinotaur,[switch]$OnlyNext,[int[]]$OnlyMaps=@(),[string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/native-decor-placements'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('FireSceneOwnershipChecks.cs','FullscreenSceneRestoreChecks.cs','NativeDecorPlacementChecks.cs','NativeJehkBg2Checks.cs','NativeBg2AdmissionChecks.cs','NativeFrostWatermelonReference.cs','NativeRoofDragonPrototype.cs','DirectDiagnosticProfile.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@((Join-Path $PSScriptRoot 'support/NativeBg2FortressPrototype.cs'),$stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}


function Generate($pins){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join '')+'p_Doppel:Gold-Key;');$g=[SpellShuffleTestGenerator]::new();$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Native-Roof-Dragon-20261130',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Production generation failed: '+$detail)};return @{Rom=$rom;Generator=$g}}

function GenerateRoof($pins,[bool]$manual=$false){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[NativeRoofDragonGenerator]::new();$g.Manual=$manual;$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Native-Roof-Dragon-20261130',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Gated roof generation failed: '+$detail)};return @{Rom=$rom;Generator=$g}}



if(-not $ManualOnly){
foreach($spec in @(@(0x73,'Snow-Dragon','snowDragon'),@(0x75,'Red-Dragon','redDragon'),@(0x77,'Blue-Dragon','blueDragon'),@(0x6E,'Watermelon','watermelon'),@(0x79,'Dark-Lich','darkLich'))){
 $p=Native-Pins;$p[$spec[2]]='Mantis-Ant';$p.fireGigas='Mantis-Ant';$control=Generate $p;$p.fireGigas=$spec[1]
 $s.set('plandoSettings',(($p.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$p[$_]+';'})-join '')+'p_Doppel:Gold-Key;');$g=[NativeBg2FortressGenerator]::new();$g.Mask=0;$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Native-Roof-Dragon-20261130',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Fire BG2 generation failed '+$detail)}
 [NativeBg2FortressGenerator]::Verify($padded,$rom,$g,$control.Rom,$control.Generator,495,$spec[0])
 [FullscreenSceneRestoreChecks]::Run($rom,495,$true)
 [NativeBg2FortressGenerator]::FireStates($rom)
 [FireSceneOwnershipChecks]::Run($padded,$rom)
 $again=[NativeBg2FortressGenerator]::new();$again.Mask=0;$r2=[byte[]]$padded.Clone();if(-not $again.generate($padded,$r2,'Native-Roof-Dragon-20261130',$s)-or -not(Same $rom $r2)){throw 'Non-deterministic Fire compositor'}
}

'PASS five production-native Fire Gigas placements; accepted renderer and native destination ownership retained.'
}

if($WriteRom -or $VerifyRom){
 [DirectDiagnosticProfile]::Configure($s);$s.set('opDifficulty','easy');$s.set('opMinLevel','yes');$s.set('opMaxLevel','no');$s.set('spellShuffle','off');$s.set('opAllWeaponOrbs','no')
 $p=Native-Pins;$p.snowDragon='Mantis-Ant';$p.fireGigas='Snow-Dragon';$plan=($p.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$p[$_]+';'})-join ''
 foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plan+='p_(Start-with):'+$item+';'};$plan+='p_Doppel:Gold-Key;';$s.set('plandoSettings',$plan)
 $g=[NativeBg2FortressGenerator]::new();$g.Mask=0;$g.Manual=$true;$g.Maps=@(495);$r=[byte[]]$padded.Clone();if(-not $g.generate($padded,$r,'Fire-Decor-Representative-20261208',$s)){throw 'Fire diagnostic generation failed'}
 $again=[NativeBg2FortressGenerator]::new();$again.Mask=0;$again.Manual=$true;$again.Maps=@(495);$r2=[byte[]]$padded.Clone();if(-not $again.generate($padded,$r2,'Fire-Decor-Representative-20261208',$s)-or -not(Same $r $r2)){throw 'Fire diagnostic is nondeterministic'}
 $path=Join-Path $root 'SnowDragon-FireGigas-DecorativePalette-Level20-Fix4.sfc';if($VerifyRom){$accepted=Join-Path $FixtureRoot 'SnowDragon-FireGigas-DecorativePalette-Level20-Fix4.sfc';if(-not(Same $r ([IO.File]::ReadAllBytes($accepted)))){throw 'Production differs from accepted Fix4'};'PASS production byte-identical to accepted Fix4 without diagnostic ownership mask; no ROM rewritten.'}else{if(Test-Path $path){throw 'Preserving prior diagnostic'};[IO.File]::WriteAllBytes($path,$r);Get-FileHash $path -Algorithm SHA256}
}
