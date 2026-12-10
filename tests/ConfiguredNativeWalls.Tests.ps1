param([Parameter(Mandatory=$true)][string]$AssemblyPath,[int[]]$TargetMaps=@(),[string]$ResultsPath,[switch]$Geometry)
$ErrorActionPreference='Stop';$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$files=@('ConfiguredWallChecks.cs','SpellShuffleTestGenerator.cs','DirectDiagnosticProfile.cs','DoppelgangerManualProfile.cs');if($Geometry){$files+=@('ConfiguredWallGeometryChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','AdditionalBg2Checks.cs')};Add-Type -Path @($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$orig=[byte[]]::new(0x400000);[Array]::Copy($original,$orig,$original.Length);$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opLogic','restrictive'),@('opFlammieDrumInLogic','yes'))){$s.set($p[0],$p[1])}
function Generate($pins){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$orig.Clone();if(-not$g.generate($orig,$r,'Configured-Walls-Production-20261210',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|ForEach-Object {$_.logMessages})-join [Environment]::NewLine;throw ('Production wall generation failed '+$detail)};[void][SpellShuffleTestGenerator]::Validate($s,$g.LastContext);@{Rom=$r;Generator=$g}}
$results=@();if($TargetMaps.Count-eq0){$TargetMaps=@([SoMRandomizer.processing.common.NativeWallArenaPlacements]::Layouts.Keys)}
foreach($map in $TargetMaps){$slot=@([SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations()|Where-Object originalMapNum -eq $map)[0];$pins=Native-Pins;$key=@($pins.Keys|Where-Object {($pins[$_]-replace '-',' ')-eq$slot.name})[0];$pins.wallFace='Mantis-Ant';$pins[$key]='Mantis-Ant';$control=Generate $pins;$first=$true
 foreach($boss in @(0x58,0x61)){if(-not[SoMRandomizer.processing.common.NativeWallArenaPlacements]::Supports($map,$boss)){continue};$pins[$key]=$(if($boss-eq0x58){'Wall-Face'}else{"Doom's-Wall"});$case=Generate $pins;[ConfiguredWallChecks]::Run($orig,$case.Rom,$case.Generator,$control.Rom,$map,$boss)
  if($first){$again=Generate $pins;if(-not(Same $case.Rom $again.Rom)){throw 'Non-deterministic production wall generation'};if($Geometry){[ConfiguredWallGeometryChecks]::Run($orig,$case.Rom,$control.Rom,$map);[ConfiguredWallGeometryChecks]::RenderedScenery($orig,$case.Rom,$map)};$first=$false}
  if($Geometry-and$boss-eq0x61){[ConfiguredWallGeometryChecks]::Descent($orig,$case.Rom,$map)}
  if(@([SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($slot)|Where-Object {$_-eq$boss}).Count-ne1){throw 'Missing/duplicate wall admission'}
  foreach($event in @(0x6AC,0x6AD,0x6AE)){if($case.Generator.LastContext.replacementEvents.ContainsKey($event)){throw 'Diagnostic travel event leaked'}}
  $results+=@{Map=$map;Boss=$boss;Passed=$true}
 }
}
if($Geometry){[ConfiguredWallGeometryChecks]::NativeGraphics($orig,340)};if($ResultsPath){$results|ConvertTo-Json|Set-Content -LiteralPath $ResultsPath};"PASS $($results.Count) production native wall cases, destination ownership and deterministic generation."
