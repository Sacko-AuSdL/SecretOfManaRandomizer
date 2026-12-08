param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/authentic-multi-20261126'),[switch]$WriteRom,
 [byte]$ShipBoss=0x58,[byte]$ThunderBoss=0x75,
 [string]$RomName='WallFace-Sandship-RedDragon-Thunder-Combined.sfc',
 [string]$ReferenceRom='')
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw
$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}"
$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('AuthenticArenaCombinedChecks.cs','AuthenticArenaPrototypeChecks.cs','SpellShuffleTestGenerator.cs','DoppelgangerManualProfile.cs','SpellShuffleMachine.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerEventMachine.cs')
$compile=@($stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})
Add-Type -Path $compile -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes')
$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opStartChar','girl'),@('opCharacters','startboth'),@('opStartLevel','50'),@('opStartGold','65535'),@('opDifficulty','easy'),@('opGoal','vshort'),@('opDisableHints','yes'),@('opFlammieDrumInLogic','yes'),@('spellShuffle','off'),@('opAllWeaponOrbs','no'),@('opMinLevel','yes'),@('opMaxLevel','no'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}
$pins=Native-Pins;$plan=($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''
foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plan+='p_(Start-with):'+$item+';'}
$plan+='p_Sandship-Captain:Gold-Key;p_Thunder-Gigas:Midge-Mallet;';$s.set('plandoSettings',$plan)
$seed='Authentic-Arenas-Sandship-Thunder-2026'
function New-Generator { $g=[AuthenticArenaCombinedGenerator]::new();$g.ShipBoss=$ShipBoss;$g.ThunderBoss=$ThunderBoss;return $g }
$g=New-Generator;$r=[byte[]]$padded.Clone()
if(-not $g.generate($padded,$r,$seed,$s)){throw 'Combined generation failed.'}
[AuthenticArenaCombinedChecks]::Run($padded,$r,$g)
$again=New-Generator;$rr=[byte[]]$padded.Clone()
if(-not $again.generate($padded,$rr,$seed,$s) -or -not (Same $r $rr)){throw 'Combined generation nondeterministic.'}
$reverse=New-Generator;$reverse.ReverseInstall=$true;$rev=[byte[]]$padded.Clone()
if(-not $reverse.generate($padded,$rev,$seed,$s)){throw 'Reverse allocation construction failed.'}
[AuthenticArenaCombinedChecks]::Run($padded,$rev,$reverse)
foreach($destination in @(340,226)){
 $slot=[SoMRandomizer.processing.common.AuthenticArenaEncounterPrototype]::For($destination)
 if(-not (Same $r[$slot.Objects..($slot.Objects+15)] $rev[$slot.Objects..($slot.Objects+15)])){throw 'Installation order changed an arena actor/header allocation.'}
}
# Check actual competing map, piece, event and byte ownership. All rejections
# must happen before any ROM mutation, retaining the caller's conflicting work.
foreach($kind in @('map','piece','event','storage','duplicate')){
 $rom=[byte[]]$g.Before.Clone();$c=[SoMRandomizer.processing.common.RandoContext]::new();$c.originalRom=$padded;$c.outputRom=$rom
 foreach($e in $g.EventsBefore.GetEnumerator()){$c.replacementEvents[$e.Key]=[Collections.Generic.List[byte]]::new([byte[]]$e.Value)}
 $slot=[SoMRandomizer.processing.common.AuthenticArenaEncounterPrototype]::For(226)
 switch($kind){
  'map'{$c.generatedMaps[$slot.Map]=[SoMRandomizer.processing.common.structure.FullMap]::new()}
  'piece'{$c.replacementMapPieces[$slot.Bg]=[Collections.Generic.List[byte]]::new()}
  'event'{$c.replacementEvents[0x6AA]=[Collections.Generic.List[byte]]::new([byte[]]@(0))}
  'storage'{$rom[$slot.Objects]=0}
  'duplicate'{[SoMRandomizer.processing.common.AuthenticArenaEncounterPrototype]::Install($rom,$c,226,0x75)}
 }
 $before=[byte[]]$rom.Clone();$rejected=$false
 try{[SoMRandomizer.processing.common.AuthenticArenaEncounterPrototype]::Install($rom,$c,226,0x75)}catch{$rejected=$true}
 if(-not $rejected -or -not (Same $rom $before)){throw ('Conflict did not fail without mutation: '+$kind)}
}
'PASS deterministic seed replay, reverse installation and fail-before-write map/piece/event/storage/duplicate ownership guards.'
# Existing accepted foreign Lime and Dread resources remain independently owned.
$coexist=$plan.Replace('P_mantisAnt:Mantis-Ant;','P_mantisAnt:Lime-Slime;').Replace('P_limeSlime:Lime-Slime;','P_limeSlime:Minotaur;').Replace('P_tropicallo:Tropicallo;','P_tropicallo:Dread-Slime;').Replace('P_dreadSlime:Dread-Slime;','P_dreadSlime:Mantis-Ant;')
$s.set('plandoSettings',$coexist);$co=New-Generator;$coRom=[byte[]]$padded.Clone()
if(-not $co.generate($padded,$coRom,$seed,$s)){throw 'Existing slime-resource coexistence generation failed.'}
[AuthenticArenaCombinedChecks]::Run($padded,$coRom,$co)
$s.set('plandoSettings',$plan)
'PASS both authentic imports coexist with existing foreign Lime/Dread maps, reward stage and native replacements; no additional ROM emitted.'
if($WriteRom -or $ReferenceRom){
 $manual=New-Generator;$manual.QuickStart=$true;$out=[byte[]]$padded.Clone()
 if(-not $manual.generate($padded,$out,$seed,$s)){throw 'Combined quick access generation failed.'}
 [AuthenticArenaCombinedChecks]::ManualAccess($out,$manual)
 $repeat=New-Generator;$repeat.QuickStart=$true;$repeatRom=[byte[]]$padded.Clone()
 if(-not $repeat.generate($padded,$repeatRom,$seed,$s) -or -not (Same $out $repeatRom)){throw 'Quick-access ROM nondeterministic.'}
 if($ReferenceRom){
  if(-not (Same $out ([IO.File]::ReadAllBytes((Resolve-Path $ReferenceRom))))){throw 'Previously verified diagnostic bytes changed.'}
  'PASS original combined diagnostic is byte-for-byte unchanged; no replacement ROM written.'
 }
 if(-not $WriteRom){return}
 $file=Join-Path $root $RomName
 if(Test-Path -LiteralPath $file){throw 'Refusing to overwrite an existing diagnostic.'}
 [IO.File]::WriteAllBytes($file,$out);Get-FileHash -LiteralPath $file -Algorithm SHA256
}
