param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'));$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$files=@('SpellShuffleTestGenerator.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','VampireArenaChecks.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','FullscreenSceneRestoreChecks.cs')
Add-Type -Path @($files|ForEach-Object {Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes')
$settings=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$settings.set($p[0],$p[1])}
foreach($spec in @(@('borealFace','Snow-Dragon',79,$true),@('borealFace','Red-Dragon',79,$true),@('borealFace','Blue-Dragon',79,$true),@('borealFace','Boreal-Face',79,$false),@('mechRider2','Snow-Dragon',100,$true),@('minotaur','Dark-Lich',347,$true),@('limeSlime','Mantis-Ant',489,$true),@('mechRider3','Snow-Dragon',237,$true),@('buffy','Snow-Dragon',244,$true),@('kettleKin','Watermelon',46,$true))){
 $pins=Native-Pins;$pins.snowDragon='Mantis-Ant';$pins.redDragon='Mantis-Ant';$pins.blueDragon='Mantis-Ant';$pins.darkLich='Mantis-Ant';$pins.mantisAnt='Mantis-Ant';$pins[$spec[0]]=$spec[1]
 if(-not $spec[3]){$pins.limeSlime='Mantis-Ant'} # Exercise non-owner return while the shared hook is installed.
 $settings.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object {'P_'+$_+':'+$pins[$_]+';'})-join '')+'p_Doppel:Gold-Key;')
 $g=[SpellShuffleTestGenerator]::new();$rom=[byte[]]$padded.Clone();if(-not $g.generate($padded,$rom,'Fullscreen-Scene-Restore-20261207',$settings)){throw 'Production generation failed'}
 [FullscreenSceneRestoreChecks]::Run($rom,$spec[2],$spec[3])
}
