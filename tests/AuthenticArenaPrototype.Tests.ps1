param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/authentic-arenas-20261126/roms'),
 [ValidateSet('WallFace-Sandship','RedDragon-ThunderGigas')][string]$Candidate='WallFace-Sandship',[switch]$WriteRom)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw
$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}"
# Compile the existing event-machine boundary alongside its native instruction helpers.
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$stub=Join-Path $root '../event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
Add-Type -Path @($stub,(Join-Path $PSScriptRoot 'support/AuthenticArenaPrototypeChecks.cs'),(Join-Path $PSScriptRoot 'support/SpellShuffleTestGenerator.cs'),(Join-Path $PSScriptRoot 'support/DoppelgangerManualProfile.cs'),(Join-Path $PSScriptRoot 'support/SpellShuffleMachine.cs'),(Join-Path $PSScriptRoot 'support/DoppelgangerAutosaveChecks.cs'),(Join-Path $PSScriptRoot 'support/DoppelgangerEventMachine.cs')) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes')
$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opStartChar','girl'),@('opCharacters','startboth'),@('opStartLevel','20'),@('opStartGold','65535'),@('opDifficulty','easy'),@('opGoal','vshort'),@('opDisableHints','yes'),@('opFlammieDrumInLogic','yes'),@('spellShuffle','off'),@('opAllWeaponOrbs','no'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}
$pins=Native-Pins;$plan=($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''
foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plan+='p_(Start-with):'+$item+';'}
$ship=$Candidate -eq 'WallFace-Sandship'
if(-not $ship){$s.set('opStartLevel','50')}
$plan+=$(if($ship){'p_Sandship-Captain:Gold-Key;'}else{'p_Thunder-Gigas:Gold-Key;'});$s.set('plandoSettings',$plan)
$seed=$(if($ship){'Authentic-WallFace-Sandship-2026'}else{'Authentic-RedDragon-ThunderGigas-2026'})
$g=[AuthenticArenaPrototypeGenerator]::new();$r=[byte[]]$padded.Clone()
if(-not $ship){$g.Destination=226;$g.Boss=0x75}
if(-not $g.generate($padded,$r,$seed,$s)){throw 'Authentic-arena prototype generation failed.'}
[AuthenticArenaPrototypeChecks]::Run($padded,$r,$g)
$owned=[byte[]]$r.Clone();$rejected=$false
try{[SoMRandomizer.processing.common.AuthenticArenaEncounterPrototype]::Install($r,$g.LastContext,$g.Destination,$g.Boss)}catch{$rejected=$true}
if(-not $rejected -or -not (Same $r $owned)){throw 'Duplicate prototype owner was not rejected before mutation.'}
$again=[AuthenticArenaPrototypeGenerator]::new();$rr=[byte[]]$padded.Clone()
if(-not $ship){$again.Destination=226;$again.Boss=0x75}
if(-not $again.generate($padded,$rr,$seed,$s) -or -not (Same $r $rr)){throw 'Authentic-arena generation nondeterministic.'}
$normal=[AuthenticArenaPrototypeGenerator]::new();$normal.Pilot=$false;$ordinary=[byte[]]$padded.Clone();$s.set('plandoSettings','')
if(-not $normal.generate($padded,$ordinary,'Authentic-Arena-Ordinary-Random-2026',$s) -or
 [SoMRandomizer.processing.common.AuthenticArenaEncounterPrototype]::HasAny($normal.LastContext)){throw 'Prototype unexpectedly activated in normal Random generation.'}
$s.set('plandoSettings',$plan)
$oldMin=$s.get('opMinLevel');$oldMax=$s.get('opMaxLevel');$s.set('opMinLevel','yes');$s.set('opMaxLevel','yes')
$bounded=[AuthenticArenaPrototypeGenerator]::new();if(-not $ship){$bounded.Destination=226;$bounded.Boss=0x75};$bounds=[byte[]]$padded.Clone()
if(-not $bounded.generate($padded,$bounds,$seed,$s)){throw 'Optional location level-bound construction failed.'}
foreach($key in @('enemyMinLevelOffset','enemyMaxLevelOffset')){
 $at=$bounded.LastContext.workingData.getInt($key)-0xC00000
 if($at -lt 0 -or $bounds[$at+[SoMRandomizer.processing.common.AuthenticArenaEncounterPrototype]::For($bounded.Destination).Map] -ne $bounds[$at+$bounded.Destination]){throw 'Imported arena lost destination level bound.'}
 foreach($map in 0..511){if($map -ne [SoMRandomizer.processing.common.AuthenticArenaEncounterPrototype]::For($bounded.Destination).Map -and $bounds[$at+$map] -ne $bounded.Before[$at+$map]){throw 'Unrelated location level bound changed.'}}
}
$s.set('opMinLevel',$oldMin);$s.set('opMaxLevel',$oldMax)
'PASS optional min/max level tables inherit destination bounds only for each private map; unrelated entries unchanged.'
if($WriteRom){
 $g=[AuthenticArenaPrototypeGenerator]::new();$g.QuickStart=$true;$r=[byte[]]$padded.Clone()
 if(-not $ship){$g.Destination=226;$g.Boss=0x75}
 if(-not $g.generate($padded,$r,$seed,$s)){throw 'Quick-start generation failed.'}
 $file=Join-Path $root $(if($ship){'WallFace-Sandship-AuthenticArena-Integration-Final.sfc'}else{'RedDragon-ThunderGigas-AuthenticArena-Integration-Final.sfc'})
 if(Test-Path -LiteralPath $file){throw 'Refusing to overwrite an existing diagnostic.'}
 [IO.File]::WriteAllBytes($file,$r);Get-FileHash -LiteralPath $file -Algorithm SHA256
}
'PASS deterministic authentic-arena diagnostic; no production admissions or selection rules changed.'
