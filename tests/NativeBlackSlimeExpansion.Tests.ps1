param([Parameter(Mandatory=$true)][string]$AssemblyPath)
$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @('SpellShuffleTestGenerator.cs','NativeBlackSlimeExpansionChecks.cs','DirectDiagnosticProfile.cs','DoppelgangerManualProfile.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','ConfiguredWallChecks.cs','ConfiguredWallGeometryChecks.cs','AdditionalBg2Checks.cs'|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$o=[byte[]]::new(0x400000);[Array]::Copy($original,$o,$original.Length);$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common);$s.set('opBosses','random');$s.set('opGoal','vshort');$s.set('opFlammieDrumInLogic','yes');$s.set('opLogic','restrictive')
function Gen($pins){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$o.Clone();if(-not$g.generate($o,$r,'Black-Slime-Production-Expansion',$s)){throw (([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|ForEach-Object {$_.logMessages}|Select-Object -Last 2)-join ' ')};@{Rom=$r;G=$g}}
$count=0
foreach($arena in @(488,489,310,79,317,340)){
 $slot=@([SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations()|Where-Object originalMapNum -eq $arena)[0];$pins=Native-Pins;$key=@($pins.Keys|Where-Object {($pins[$_]-replace '-',' ')-eq$slot.name})[0];$control=Gen $pins
 foreach($species in @(106,124)){
  $identity=[int]($slot.getOriginalBossId($original))
  if ($species -eq $identity) { continue }
  if (($arena -eq 310) -and ($species -eq 106)) { continue }
  $pins[$key]=if($species-eq106){'Lime-Slime'}else{'Dread-Slime'};$a=Gen $pins
  [NativeBlackSlimeExpansionChecks]::Run($o,$a.Rom,$a.G,$control.Rom,$control.G,$arena,$species)
  foreach($id in @(0x6AC,0x6AD,0x6AE)){if($a.G.LastContext.replacementEvents.ContainsKey($id)){throw 'Diagnostic travel script leaked'}}
  if(@([SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($slot)|Where-Object {$_-eq$species}).Count-ne1){throw 'Missing/duplicate candidate weight'}
  $count++
 }
}
if($count-ne9){throw "Unexpected new admission count $count"}
'PASS nine production Random/Plando admissions; no diagnostic travel or equipment patches'
