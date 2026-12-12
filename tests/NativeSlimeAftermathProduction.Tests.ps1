param([string]$AssemblyPath,[string]$SourceRom)
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @('SpellShuffleTestGenerator.cs','NativeBlackSlimeExpansionChecks.cs','NativeSlimeAftermathProductionChecks.cs','IceWallPlaneChecks.cs','DirectDiagnosticProfile.cs','DoppelgangerManualProfile.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','ConfiguredWallChecks.cs','ConfiguredWallGeometryChecks.cs','AdditionalBg2Checks.cs'|ForEach-Object{Join-Path $PSScriptRoot "support/$_"}) -ReferencedAssemblies $refs
$o=[byte[]]::new(0x400000);[Array]::Copy($original,$o,$original.Length);$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common);$s.set('opBosses','random');$s.set('opGoal','vshort');$s.set('opFlammieDrumInLogic','yes');$s.set('opLogic','restrictive')
function Gen($pins){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$o.Clone();if(-not$g.generate($o,$r,'Native-Aftermath-Production-20261212',$s)){throw (([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|ForEach-Object {$_.logMessages}|Select-Object -Last 2)-join ' ')};@{Rom=$r;G=$g}}
foreach($map in @(60,277,347,230,213,231,232)){
 $slot=@([SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations()|Where-Object originalMapNum -eq $map)[0];$pins=Native-Pins;$key=@($pins.Keys|Where-Object {($pins[$_]-replace '-',' ')-eq$slot.name})[0];$control=Gen $pins
 foreach($boss in @(106,124)){$pins[$key]=if($boss-eq106){'Lime-Slime'}else{'Dread-Slime'};$a=Gen $pins;[NativeSlimeAftermathProductionChecks]::Run($o,$a.Rom,$a.G,$control.Rom,$control.G,$map,$boss)}
}
$pins=Native-Pins;$pins.springBeak='Lime-Slime';$pins.snowDragon='Dread-Slime';$pins.doomsWall='Triple-Tonpole';$pins.tripleTonpole='Doppelgangers';$pins.metalMantis='Dark-Lich';$s.set('spellShuffle','party');$a=Gen $pins;$b=Gen $pins;if(-not(Same $a.Rom $b.Rom)){throw 'Mixed seed nondeterministic'}
'PASS independent opposite-species in-place owners plus shadows/Triple/BG2/Party Spell Shuffle coexistence and deterministic generation'
