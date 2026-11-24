param([string]$AssemblyPath=(Join-Path $PSScriptRoot '../.codex-build/playable-dev-20261123/bin-debug/SoMRandomizer.exe'),[switch]$WriteMenuRom,[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$ErrorActionPreference='Stop'
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath))
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @((Join-Path $PSScriptRoot 'support/PlayableBuildChecks.cs'),(Join-Path $PSScriptRoot 'support/SpellShuffleTestGenerator.cs'),(Join-Path $PSScriptRoot 'support/DoppelgangerManualProfile.cs')) -ReferencedAssemblies $refs
$native=[IO.File]::ReadAllBytes((Resolve-Path $SourceRom)); [PlayableBuildChecks]::Policy($native)
$padded=[byte[]]::new(0x400000); [Array]::Copy($native,$padded,$native.Length)
foreach($mode in @('random','vanilla')){
 $common=[SoMRandomizer.config.settings.CommonSettings]::new(); $common.set('mode','open');$common.set('testOnly','yes');$common.set('version','1.49')
 $s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
 foreach($p in @(@('opBosses',$mode),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opStartingLocation','default'),@('opLogic','restrictive'))){$s.set($p[0],$p[1])}
 if($mode -eq 'random'){foreach($p in @(@('opBoyRole','OGgirl'),@('opGirlRole','OGgirl'),@('opSpriteRole','OGsprite'),@('spellShuffle','party'))){$s.set($p[0],$p[1])}}
 $g=[PlayableMenuGenerator]::new();$rom=[byte[]]$padded.Clone()
 if(-not $g.generate($padded,$rom,('Playable-20261123-'+$mode),$s)){throw ('Normal generation failed: '+$mode)}
 [PlayableBuildChecks]::Generated($g,$s)
}
$s.set('opBosses','random');$s.set('plandoSettings','P_mantisAnt:Lime-Slime;P_tropicallo:Lime-Slime;P_jabberwocky:Dread-Slime;P_limeSlime:Lime-Slime;P_dreadSlime:Dread-Slime;')
$g=[PlayableMenuGenerator]::new();$rom=[byte[]]$padded.Clone()
if(-not $g.generate($padded,$rom,'Playable-Slime-Coexistence-2026',$s)){throw 'Repeated Lime plus independent Dread generation failed.'}
$ctx=$g.LastContext
if(-not [SoMRandomizer.processing.common.ReusableSlimeArena]::Multiple($ctx,0x6A) -or [SoMRandomizer.processing.common.ReusableSlimeArena]::Multiple($ctx,0x7C)){throw 'Wrong shared instance ownership in coexistence seed.'}
$u=[SoMRandomizer.processing.common.VanillaMapUtil]
foreach($pair in @(@(506,0x6A),@(502,0x7C),@(489,0x6A),@(488,0x7C))){
 $objects=$u::getObjects($rom,$pair[0]);if($objects.Count -ne 1 -or $objects[0].getSpecies() -ne $pair[1]){throw 'Coexistence overwrote a foreign/native slime actor.'}
}
if($u::getObjects($rom,506)[0].getEvent() -ne [SoMRandomizer.processing.common.ReusableSlimeArena]::LimeDispatcher -or $u::getObjects($rom,502)[0].getEvent() -eq [SoMRandomizer.processing.common.ReusableSlimeArena]::LimeDispatcher){throw 'Species callbacks share an owner.'}
Write-Output 'PASS production coexistence: two shared Lime locations + independent foreign Dread + both original slimes; actor counts, species, callbacks and allocations remain independent.'
if($WriteMenuRom){
 $s.set('opBosses','random');$s.set('opBoyRole','OGgirl');$s.set('opGirlRole','OGgirl');$s.set('opSpriteRole','OGsprite');$s.set('spellShuffle','off')
 foreach($p in @(@('opStartingLocation','iceCountry'),@('opStartChar','girl'),@('opCharacters','startboth'),@('opStartLevel','20'),@('opStartGold','10000'))){$s.set($p[0],$p[1])}
 $plando='';foreach($x in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plando+='p_(Start-with):'+$x+';'};$s.set('plandoSettings',$plando)
 $g=[PlayableMenuGenerator]::new();$g.Manual=$true;$rom=[byte[]]$padded.Clone()
 if(-not $g.generate($padded,$rom,'Menu-Slot-Independence-2026',$s)){throw 'Menu diagnostic generation failed.'}
 $path=Join-Path $PSScriptRoot '../.codex-build/playable-dev-20261123/DuplicateRoles-RingMenus.sfc'
 if(Test-Path $path){throw 'Menu diagnostic already exists.'};[IO.File]::WriteAllBytes([IO.Path]::GetFullPath($path),$rom)
 Get-FileHash $path -Algorithm SHA256
}
