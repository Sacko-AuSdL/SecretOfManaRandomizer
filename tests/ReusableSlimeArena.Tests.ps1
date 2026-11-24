param(
 [string]$AssemblyPath=(Join-Path $PSScriptRoot '../.codex-build/reusable-slime-arena/bin/SoMRandomizer.exe'),
 [ValidateSet('Lime','Dread')][string]$Species='Lime', [switch]$WriteRom,
 [switch]$Control,[switch]$SingleForeign,[switch]$Unscaled,[switch]$Production,[switch]$AcceptedParity,[switch]$VerifyDeterminism,[ValidateSet('random','swap')][string]$BossMode='random',
 [string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/reusable-slime-arena'),
 [string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build/reusable-slime-arena'),
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc'
)
$ErrorActionPreference='Stop'
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath))
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$names=if($Control){@('BossArenaStage1TestGenerator.cs','DoppelgangerManualProfile.cs')}else{@('ReusableSlimeArenaChecks.cs','DoppelgangerManualProfile.cs','SpellShuffleMachine.cs','DoppelgangerAutosaveChecks.cs')}
$paths=$names|ForEach-Object {Join-Path $PSScriptRoot ('support/'+$_)}
Add-Type -Path $paths -ReferencedAssemblies $refs
$common=[SoMRandomizer.config.settings.CommonSettings]::new()
foreach($x in @(@('mode','open'),@('version','1.49'),@('testOnly','yes'),@('starterGear','yes'))){$common.set($x[0],$x[1])}
$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($x in @(@('opBosses','random'),@('opShop','no'),@('opDisableHints','yes'),@('opLogic','restrictive'),@('opGoal','vshort'),@('opDifficulty','easy'),@('opCharacters','startboth'),@('opStartChar','girl'),@('opStartLevel','20'),@('opStartGold','65535'),@('opAllWeaponOrbs','no'),@('opFlammieDrumInLogic','yes'),@('opStartingLocation','iceCountry'),@('crystalOrbWeaponBreaking','off'),@('spellShuffle','off'),@('opMinLevel','yes'),@('opMaxLevel','no'))){$s.set($x[0],$x[1])}
$s.set('opBosses',$BossMode);if($Unscaled){$s.set('opStatGrowth','vanilla')}
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$pins=Native-Pins
if(-not $Control){$pins.mantisAnt="$Species-Slime";$pins.tropicallo="$Species-Slime"}
elseif($SingleForeign){$pins.mantisAnt="$Species-Slime";if($Species -eq 'Lime'){$pins.limeSlime='Fire-Gigas'}else{$pins.dreadSlime='Fire-Gigas'}}
$plando=($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''
foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plando+='p_(Start-with):'+$item+';'}
$plando+='p_Mantis-Ant:Gold-Key;p_Tropicallo-1:Midge-Mallet;p_Tropicallo-2:Sea-Hare-Tail;'
$s.set('plandoSettings',$plando)
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length);$rom=[byte[]]$padded.Clone()
$g=if($Control){[BossArenaStage1TestGenerator]::new()}else{[ReusableSlimeTestGenerator]::new()}
$g.Manual=[bool]($WriteRom -or $AcceptedParity);if(-not $Control){$g.Pilot=-not $Production}
$method=$assembly.GetType('SoMRandomizer.processing.common.RomGenerator').GetMethod('generate',[type[]]@([byte[]],[byte[]],[string],$assembly.GetType('SoMRandomizer.config.settings.RandoSettings')))
$success=$method.Invoke($g,[object[]]@($padded,$rom,'Reusable-Crystal-Arenas-2026',$s))
if($Unscaled){
 if($success -or $g.Error -notmatch 'requires scaled enemy stats'){throw ('Unscaled instance safety gate failed: '+$g.Error)}
 Write-Output 'PASS unscaled repeated-slime generation rejected before publishing a ROM; shared fixed species stats remain gated.'
 return
}
if(-not $success){
 foreach($logger in [SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']){if($logger -is [SoMRandomizer.logging.DebugLogger]){$logger.logMessages|Select-Object -Last 12|Write-Output}}
 throw ('Crystal-arena generation failed: '+$g.Error)
}
$root=[IO.Path]::GetFullPath($OutputRoot)
[void][IO.Directory]::CreateDirectory($root)
if($Control){
 Write-Output ('Control SHA256='+([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($rom))))
 return
}
if($VerifyDeterminism){
 $again=[ReusableSlimeTestGenerator]::new();$again.Pilot=$g.Pilot;$again.Manual=$g.Manual;$repeat=[byte[]]$padded.Clone()
 if(-not $method.Invoke($again,[object[]]@($padded,$repeat,'Reusable-Crystal-Arenas-2026',$s)) -or -not (Same $rom $repeat)){throw 'Repeated crystal construction is nondeterministic.'}
 'PASS deterministic repeated '+$Species+' construction, including native source encounters.'
}
[ReusableSlimeArenaChecks]::Run($g,$rom)
if($AcceptedParity){
 $accepted=Join-Path $FixtureRoot 'Two-LimeSlimes-CrystalArena-Independent.sfc'
 if(-not [Linq.Enumerable]::SequenceEqual([byte[]]$rom,[byte[]][IO.File]::ReadAllBytes($accepted))){throw 'Production differs from the manually accepted two-Lime ROM.'}
 Write-Output 'PASS production opt-in (no diagnostic ownership gate) exactly matches accepted two-Lime ROM bytes.'
}
$data=@{
 Seed='Reusable-Crystal-Arenas-2026';Species=$Species;Manual=[bool]$WriteRom
 Instances=@([SoMRandomizer.processing.common.ReusableSlimeArena]::Instances($g.Context)|Select-Object SourceMap,EntryEvent,EntryDoor,DeathEvent,Context,Wrapper,Species,ClearFlag,Completed,PhysicalMap,Dispatcher)
 MinMapRoutine=$g.Context.workingData.getInt('ReusableSlimeLogicalMapRoutine')
 Hash=([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($rom)))
}
$data|ConvertTo-Json -Depth 5|Set-Content (Join-Path $root ("$Species-evidence.json"))
if($WriteRom){
 $path=[IO.Path]::GetFullPath((Join-Path $root ('Two-'+$Species+'Slimes-CrystalArena-Independent.sfc')))
 if(Test-Path -LiteralPath $path){throw 'Refusing to overwrite the diagnostic ROM.'}
 [IO.File]::WriteAllBytes($path,$rom)
 [IO.File]::WriteAllText((Join-Path $root ('diagnostic.'+$Species+'.settings.txt')),$s.ToString())
 Write-Output $path
 Write-Output $data.Hash
}
