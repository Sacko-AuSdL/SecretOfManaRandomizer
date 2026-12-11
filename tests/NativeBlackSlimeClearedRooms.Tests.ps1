param([string]$AssemblyPath,[string]$SourceRom)
$ErrorActionPreference='Stop'
if(-not$AssemblyPath-or-not$SourceRom){throw 'Supply isolated assembly and source ROM paths'}
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @('SpellShuffleTestGenerator.cs','NativeBlackSlimeExpansionChecks.cs','NativeBlackSlimeClearedRoomChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','ConfiguredWallChecks.cs','ConfiguredWallGeometryChecks.cs','AdditionalBg2Checks.cs','DirectDiagnosticProfile.cs','DoppelgangerManualProfile.cs'|ForEach-Object{Join-Path $PSScriptRoot "support/$_"}) -ReferencedAssemblies $refs
$o=[byte[]]::new(0x400000);[Array]::Copy($original,$o,$original.Length);$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common);$s.set('opBosses','random');$s.set('opGoal','vshort');$s.set('opFlammieDrumInLogic','yes');$s.set('opLogic','restrictive')
function Gen($pins){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$o.Clone();if(-not$g.generate($o,$r,'Black-Slime-Cleared-Production',$s)){throw (([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|ForEach-Object {$_.logMessages}|Select-Object -Last 2)-join ' ')};@{Rom=$r;G=$g}}
foreach($map in @(111,119)){
 $pins=Native-Pins;$key=if($map-eq111){'blueSpike'}else{'gorgonBull'};$control=Gen $pins
 foreach($boss in @(106,124)){$pins[$key]=if($boss-eq106){'Lime-Slime'}else{'Dread-Slime'};$a=Gen $pins;[NativeBlackSlimeClearedRoomChecks]::Run($o,$a.Rom,$a.G,$control.Rom,$control.G,$map,$boss)}
}
$pins=Native-Pins;$pins.blueSpike='Lime-Slime';$pins.gorgonBull='Dread-Slime';$pins.doomsWall='Triple-Tonpole';$pins.tripleTonpole='Doppelgangers';$pins.borealFace='Snow-Dragon';$pins.metalMantis='Dark-Lich'
$a=Gen $pins;$b=Gen $pins;if(-not(Same $a.Rom $b.Rom)){throw 'Mixed seed is nondeterministic'}
'PASS deterministic two new native slime owners, shadows, Triple Tonpole and BG2 renderers'
$pins.blueSpike='Blue-Spike';$pins.mantisAnt='Lime-Slime';$pins.tropicallo='Lime-Slime';$a=Gen $pins
'PASS new Dread owner coexists with the accepted two-owner reusable Lime configuration'
$pins.blueSpike='Lime-Slime';$pins.mantisAnt='Mantis-Ant';try{$a=Gen $pins;throw 'Unsafe foreign repeat unexpectedly admitted'}catch{if($_.Exception.Message-notlike'*Repeated slime plando requires*'){throw}}
'PASS existing unreviewed foreign-repeat guard retained'
