param([Parameter(Mandatory=$true)][string]$AssemblyPath)
$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @('SpellShuffleTestGenerator.cs','NativeBlackSlimeRuntimeChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','ConfiguredWallChecks.cs','ConfiguredWallGeometryChecks.cs','AdditionalBg2Checks.cs','DirectDiagnosticProfile.cs','DoppelgangerManualProfile.cs'|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$o=[byte[]]::new(0x400000);[Array]::Copy($original,$o,$original.Length);$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common);$s.set('opBosses','random');$s.set('opGoal','vshort');$s.set('opFlammieDrumInLogic','yes');$pins=Native-Pins
function Gen($pins){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$o.Clone();if(-not$g.generate($o,$r,'Black-Slime-Collision-Review',$s)){throw 'Generation failed'};@{Rom=$r;Generator=$g}}
$pins.spikeyTiger='Mantis-Ant';$control=Gen $pins;$pins.spikeyTiger='Lime-Slime';$case=Gen $pins
[NativeBlackSlimeRuntimeChecks]::Finish($o,$case.Rom,310)
[NativeBlackSlimeRuntimeChecks]::Geometry($o,$case.Rom,$control.Rom,310)
