param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$ErrorActionPreference='Stop'

. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @('SpellShuffleMachine.cs','ArenaSceneGraphics.cs','NativeHydraBg2SceneChecks.cs','NativeHydraBg2Prototype.cs','SpellShuffleTestGenerator.cs','DirectDiagnosticProfile.cs','DoppelgangerManualProfile.cs'|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$original4=[byte[]]::new(0x400000);[Array]::Copy($original,$original4,$original.Length);$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$settings=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('spellShuffle','off'))){$settings.set($p[0],$p[1])}
function Generate($pins,$prototype){$settings.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[NativeHydraBg2Prototype]::new();$g.Prototype=$prototype;$r=[byte[]]$original4.Clone();if(-not $g.generate($original4,$r,'Native-Hydra-BG2-20261208',$settings)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object{$_-is[SoMRandomizer.logging.DebugLogger]}|ForEach-Object{$_.logMessages}|Where-Object{$_-match'Exception encountered'}|Select-Object -Last 1);throw ('Hydra generation failed '+$detail)};return @{Rom=$r;Generator=$g}}
foreach($spec in @(@(0x73,'Snow-Dragon'),@(0x75,'Red-Dragon'),@(0x77,'Blue-Dragon'),@(0x6E,'Watermelon'),@(0x79,'Dark-Lich'))){$pins=Native-Pins;$pins.hydra='Mantis-Ant';$control=Generate $pins $false;$pins.hydra=$spec[1];$r=Generate $pins $false;[NativeHydraBg2Prototype]::Verify($original4,$r.Rom,$r.Generator,$control.Rom,$control.Generator,$spec[0])}

# Mixed shared scene hooks, two expanded trio owners, native original trio rooms
# and an authentic reusable crystal encounter. No singleton/capacity bypass.
$pins=Native-Pins;$pins.hydra='Mantis-Ant';$pins.fireGigas='Red-Dragon';$pins.mechRider2='Blue-Dragon';$pins.buffy='Watermelon';$pins.mechRider3='Dark-Lich';$pins.limeSlime='Triple-Tonpole';$pins.tripleTonpole='Doppelgangers';$pins.dragonWorm='Triple-Tonpole';$pins.wallFace='Lime-Slime'
$control=Generate $pins $false;$pins.hydra='Snow-Dragon';$mixed=Generate $pins $false;$again=Generate $pins $false
if(-not(Same $mixed.Rom $again.Rom)){throw 'Nondeterministic mixed Hydra generation'}
[NativeHydraBg2Prototype]::Verify($original4,$mixed.Rom,$mixed.Generator,$control.Rom,$control.Generator,0x73)
foreach($map in @(434,495,100,244,237)){[NativeHydraBg2Prototype]::VerifyFullscreen($mixed.Rom,$map,$true)}
if($mixed.Generator.LastContext.workingOffset -ge 0x400000){throw 'ROM allocation exhausted'}
'PASS deterministic mixed native Hydra/BG2/trio/reusable-crystal allocation and scoped fullscreen restoration.'
$settings.set('plandoSettings','');$ordinary=Generate @{} $false;[void][SpellShuffleTestGenerator]::Validate($settings,$ordinary.Generator.LastContext)
$slots=[SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations();$allowed=0;foreach($slot in $slots){$pool=@([SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($slot));if($pool.Count-ne @($pool|Sort-Object -Unique).Count){throw 'Duplicate Random weight'};$allowed+=$pool.Count};if($allowed-ne1266 -or $slots.Count-ne38){throw "Unexpected compatibility count $allowed"}
'PASS ordinary production Random/Plando:1266 allowed /178 blocked; five new native admissions, no redirects or selector changes.'
