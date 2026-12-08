param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/dread-fire-followup-20261208/thunder-checks'),
 [string]$RuntimeRom,[switch]$OnlyRuntime,[switch]$WriteRom,[switch]$VerifyRuntime,[ValidateSet('Snow','Watermelon','Lich','Native')][string]$RuntimeSpecies='Snow')
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('NativeThunderBg2Checks.cs','NativeFireLichChecks.cs','FireSceneOwnershipChecks.cs','FullscreenSceneRestoreChecks.cs','NativeBg2FortressPrototype.cs','NativeDecorPlacementChecks.cs','NativeJehkBg2Checks.cs','NativeBg2AdmissionChecks.cs','NativeFrostWatermelonReference.cs','NativeRoofDragonPrototype.cs','DirectDiagnosticProfile.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@($stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}
function Generate($pins,[bool]$manual=$false){$plan=($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join '';if($manual){foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plan+='p_(Start-with):'+$item+';'}};$s.set('plandoSettings',$plan+'p_Doppel:Gold-Key;');$g=[NativeBg2FortressGenerator]::new();$g.Mask=0;$g.Manual=$manual;$g.Maps=@(495);$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Fire-Decor-Representative-20261208',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Production Lich/Fire generation failed '+$detail)};return @{Rom=$rom;Generator=$g}}

if(-not $OnlyRuntime){foreach($spec in @(@(0x73,'Snow-Dragon','snowDragon'),@(0x75,'Red-Dragon','redDragon'),@(0x77,'Blue-Dragon','blueDragon'),@(0x6E,'Watermelon','watermelon'),@(0x79,'Dark-Lich','darkLich'))){
 $p=Native-Pins;$p[$spec[2]]='Mantis-Ant';$p.thunderGigas='Mantis-Ant';$control=Generate $p;$p.thunderGigas=$spec[1]
 $s.set('plandoSettings',(($p.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$p[$_]+';'})-join '')+'p_Doppel:Gold-Key;');$g=[NativeBg2FortressGenerator]::new();$g.Mask=32768;$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Fire-Decor-Representative-20261208',$s)){throw 'Thunder prototype generation failed'}
 [NativeThunderBg2Checks]::Run($padded,$rom,$g,$control.Rom,$control.Generator,$spec[0])
 [FullscreenSceneRestoreChecks]::Run($rom,226,$true)
 $again=[NativeBg2FortressGenerator]::new();$again.Mask=0;$second=[byte[]]$padded.Clone();if(-not $again.generate($padded,$second,'Fire-Decor-Representative-20261208',$s) -or -not(Same $rom $second)){throw 'Production Thunder generation is nondeterministic or requires a diagnostic mask'}
}

 $p=Native-Pins;$p.thunderGigas='Dark-Lich';$p.fireGigas='Dark-Lich';$p.minotaur='Dark-Lich';$p.darkLich='Mantis-Ant';$p.hydra='Triple-Tonpole';$p.kilroy='Doppelgangers';$p.tripleTonpole='Mantis-Ant';$p.doppelgangers='Mantis-Ant'
 $mixed=Generate $p
 foreach($map in @(226,495,347)){[FullscreenSceneRestoreChecks]::Run($mixed.Rom,$map,$true)}
 if($mixed.Generator.LastContext.bossEncounters.Bindings.Count -ne 38){throw 'Mixed Thunder ownership lost a room'}
 'PASS shared conditional Thunder, Fire and Minotaur Lich owners coexist with two native multi-actor owners; capacity guards retained.'
 $s.set('plandoSettings','');$a=[SpellShuffleTestGenerator]::new();$b=[SpellShuffleTestGenerator]::new();$ra=[byte[]]$padded.Clone();$rb=[byte[]]$padded.Clone();if(-not $a.generate($padded,$ra,'Thunder-Ordinary-20261208',$s) -or -not $b.generate($padded,$rb,'Thunder-Ordinary-20261208',$s) -or -not(Same $ra $rb)){throw 'Ordinary Random generation failed or nondeterministic'};[void][SpellShuffleTestGenerator]::Validate($s,$a.LastContext)
 'PASS deterministic ordinary Random generation and progression validation, without diagnostic overlays.'

}
if($WriteRom -or $VerifyRuntime){
 [DirectDiagnosticProfile]::Configure($s);$s.set('opDifficulty','easy');$s.set('opMinLevel','yes');$s.set('opMaxLevel','no');$s.set('spellShuffle','off');$s.set('opAllWeaponOrbs','no')
 $kind=if($RuntimeSpecies -eq 'Native'){@('Thunder-Gigas','thunderGigas')}elseif($RuntimeSpecies -eq 'Snow'){@('Snow-Dragon','snowDragon')}elseif($RuntimeSpecies -eq 'Lich'){@('Dark-Lich','darkLich')}else{@('Watermelon','watermelon')}
 $p=Native-Pins;$p[$kind[1]]='Mantis-Ant';$p.thunderGigas=$kind[0]
 $plan=($p.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$p[$_]+';'})-join ''
 foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plan+='p_(Start-with):'+$item+';'};$plan+='p_Doppel:Gold-Key;';$s.set('plandoSettings',$plan)
 $g=[NativeBg2FortressGenerator]::new();$g.Mask=$(if($VerifyRuntime -or $RuntimeSpecies -eq 'Native'){0}else{32768});$g.Manual=$true;$g.Maps=@(226);$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Native-Thunder-BG2-20261208',$s)){throw 'Thunder runtime diagnostic failed'}
 $scene=[SoMRandomizer.processing.common.NativeSlimeArenaScene]::Create($padded,226,4,$true,1);$open=[SoMRandomizer.processing.common.NativeSlimeArenaScene]::Create($padded,226,5,$true,1);$scene.ShareAtlas($padded,@($open))
 foreach($pair in @(@('graphics',$scene.Graphics),@('palettes',$scene.Palettes))){$asset=Join-Path $root ('Thunder-'+$pair[0]+'.bin');if(Test-Path $asset){if(-not(Same ([IO.File]::ReadAllBytes($asset)) $pair[1])){throw 'Preserving prior assets'}}else{[IO.File]::WriteAllBytes($asset,$pair[1])}}
 $file=Join-Path $root ($RuntimeSpecies+'-ThunderGigas-StaticDecor-Level20.sfc');if($VerifyRuntime){$reference=if($RuntimeRom){$RuntimeRom}else{$file};if(-not(Same $rom ([IO.File]::ReadAllBytes($reference)))){throw 'Production differs from runtime-tested native Thunder ROM'};'PASS production runtime parity '+$RuntimeSpecies+' without diagnostic ownership mask; no ROM rewritten.'}else{if(Test-Path $file){throw 'Preserving prior diagnostic'};[IO.File]::WriteAllBytes($file,$rom);Get-FileHash $file -Algorithm SHA256}
 'Native ordinary-boss completion retains room226; original south225/north227 exits.'
}
