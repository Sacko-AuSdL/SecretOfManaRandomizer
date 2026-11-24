param(
 [string]$AssemblyPath=(Join-Path $PSScriptRoot '../.codex-build/vampire-six/bin/SoMRandomizer.exe'),
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [switch]$EmitDiagnostic,
 [switch]$DiagnosticOnly
)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @('VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','SpellShuffleTestGenerator.cs','DoppelgangerManualProfile.cs' | ForEach-Object {Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
[VampireArenaChecks]::Pools($original)
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
function Build-Case([string]$boss,[bool]$flammie,[bool]$manual=$false,[bool]$ordinary=$false){
 $common=[SoMRandomizer.config.settings.CommonSettings]::new();foreach($p in @(@('mode','open'),@('version','1.49'),@('testOnly','yes'))){$common.set($p[0],$p[1])}
 $s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
 foreach($p in @(@('opBosses','random'),@('opGoal','vlong'),@('opFlammieDrumInLogic',$(if($flammie){'yes'}else{'no'})),@('opStartChar','girl'),@('opCharacters','startboth'),@('opStartLevel','25'),@('opDifficulty','easy'),@('opStartGold','10000'),@('spellShuffle','off'),@('opDisableHints','yes'))){$s.set($p[0],$p[1])}
 if(-not $ordinary){
  $pins=Native-Pins;foreach($key in @('mechRider2','mechRider3','kilroy')){$pins[$key]=$boss}
  $plan=($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'}) -join ''
  foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plan+='p_(Start-with):'+$item+';'}
  $plan+='p_Kilroy:Gold-Key;p_NTC-Mech-Rider:Sea-Hare-Tail;p_Mech-Rider-3:Midge-Mallet;';$s.set('plandoSettings',$plan)
 }
 $g=[VampireArenaGenerator]::new();$g.Manual=$manual;$r=[byte[]]$padded.Clone()
 if(-not $g.generate($padded,$r,'Vampire-Native-Six-2026',$s)){throw 'Production generation failed'}
 [void][SpellShuffleTestGenerator]::Validate($s,$g.LastContext)
 return [pscustomobject]@{Rom=$r;Generator=$g;Settings=$s}
}
if(-not $DiagnosticOnly){foreach($flammie in @($false,$true)){
 $control=Build-Case 'Mantis-Ant' $flammie
 foreach($boss in @('Vampire','Buffy')){
  $id=if($boss -eq 'Vampire'){0x62}else{0x78};$case=Build-Case $boss $flammie
  foreach($map in @(100,237,317)){
   [VampireArenaChecks]::Binding($original,$case.Rom,$case.Generator,$control.Rom,$control.Generator,$map,$id)
   [VampireArenaChecks]::Completion($case.Rom,$map,$flammie)
   if($flammie){foreach($phase in $(if($map -eq 317){0..3}else{@(0)})){[VampireArenaChecks]::Resources($original,$case.Rom,$map,$id,$phase)}}
  }
 }
}
$again=Build-Case 'Buffy' $true
if(-not (Same $again.Rom $case.Rom)){throw 'Nondeterministic six-pair production construction'}
foreach($flammie in @($false,$true)){
 $normal=Build-Case '' $flammie $false $true
 foreach($b in $normal.Generator.LastContext.bossEncounters.Bindings){
  $slot=@([SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations()|Where-Object originalMapNum -eq $b.DestinationMap)[0]
  if($b.SelectedEncounter -notin [SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($slot)){throw 'Normal Random picked an unsupported boss'}
 }
}
Write-Output 'PASS six pairings, both Flammie policies, deterministic construction and two ordinary unplanned Random seeds. No manual acceptance inferred.'
}
if($EmitDiagnostic){
 $manual=Build-Case 'Vampire' $true $true
 $path=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../.codex-build/vampire-six/Vampire-Kilroy-Native-Compatibility.sfc'))
 if(Test-Path -LiteralPath $path){throw 'Refusing to overwrite an existing diagnostic'}
 [IO.File]::WriteAllBytes($path,$manual.Rom)
 $manual.Settings.ToString()|Set-Content ($path+'.settings.txt')
 Get-FileHash -LiteralPath $path -Algorithm SHA256
}
