param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$OutputRom,[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$ErrorActionPreference='Stop'

. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @('NativeLimeWallFaceGenerator.cs','SpellShuffleTestGenerator.cs','DirectDiagnosticProfile.cs','DoppelgangerManualProfile.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','NativeHydraBg2SceneChecks.cs'|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$orig=[byte[]]::new(0x400000);[Array]::Copy($original,$orig,$original.Length);$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$settings=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common);[DirectDiagnosticProfile]::Configure($settings)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('spellShuffle','off'),@('opDifficulty','easy'))){$settings.set($p[0],$p[1])}

function Generate($pins){$settings.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[NativeLimeWallFaceGenerator]::new();$g.Pilot=$false;$rom=[byte[]]$orig.Clone();if(-not $g.generate($orig,$rom,'Native-Lime-Wall-Production-20261209',$settings)){throw 'Production Wall Face/Lime generation failed'};return @{Rom=$rom;Context=$g.LastContext}}
$pins=Native-Pins;$pins.wallFace='Mantis-Ant';$pins.limeSlime="Doom's-Wall";$pins.metalMantis="Doom's-Wall";$pins.hydra='Dark-Lich';$pins.fireGigas='Snow-Dragon';$control=Generate $pins;$pins.limeSlime='Wall-Face';$case=Generate $pins;$again=Generate $pins
if(-not(Same $case.Rom $again.Rom)){throw 'Nondeterministic wall generation'}
$binding=@($case.Context.bossEncounters.Bindings|Where-Object DestinationMap -eq 489)[0];if($binding.PhysicalMap-ne489 -or $binding.Execution-ne[SoMRandomizer.processing.common.BossExecutionKind]::Direct -or $binding.DestinationCompletionEvent-ne0x544 -or $case.Context.generatedMaps.ContainsKey(489)){throw 'Not native destination-owned execution'}
foreach($event in @(0x543,0x544,0x542,0x547,0x586)){if($case.Context.replacementEvents.ContainsKey($event)-ne$control.Context.replacementEvents.ContainsKey($event)){throw 'Event ownership differs'};if($case.Context.replacementEvents.ContainsKey($event)-and -not(Same ([byte[]]$case.Context.replacementEvents[$event]) ([byte[]]$control.Context.replacementEvents[$event]))){throw 'Lime reward/progression event changed'}}
foreach($table in @(0x83000,0x84000,0x85000,0x87000)){if(-not(Same ($case.Rom[$table..($table+0x3ff)]) ($control.Rom[$table..($table+0x3ff)]))){throw 'Native doors/pointers changed'}}
$a=[SoMRandomizer.processing.common.VanillaMapUtil]::getObjects($case.Rom,489);if($a.Count-ne1 -or $a[0].getSpecies()-ne0x58 -or $a[0].getEvent()-ne0x544 -or $a[0].getXpos()-ne12 -or $a[0].getYpos()-ne8){throw 'Native actor contract changed'}
if($case.Rom[0x27df5]-ne0x70 -or $case.Rom[0x27df6]-ne1){throw 'Accepted stationary Wall Face threshold missing'}
[NativeLimeWallFaceGenerator]::VerifyStates($case.Rom,$control.Rom)
if($case.Context.workingData.hasSetting('AcceptedLimeWallDescent')){throw 'Stationary Wall Face acquired Doom-only descent/contact leaves'}
$settings.set('plandoSettings','');$ordinary=Generate @{};[void][SpellShuffleTestGenerator]::Validate($settings,$ordinary.Context)
$total=0;foreach($slot in [SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations()){$pool=@([SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($slot));if($pool.Count-ne @($pool|Sort-Object -Unique).Count){throw 'Duplicate candidate weight'};$total+=$pool.Count};if($total-ne1267){throw "Unexpected compatibility count $total"}
'PASS native Wall Face/Lime: placement,544/543/586 reward recipe, doors/pointers, accepted threshold, native states, deterministic coexistence with Metal Doom/Hydra Lich/Fire Snow, normal Random/Plando;1267 allowed /177 blocked; production direct placement accepted.'

if($OutputRom){
 $settings.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''))
 $plan=$settings.get('plandoSettings');foreach($item in @('Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plan+='p_(Start-with):'+$item+';'};$settings.set('plandoSettings',$plan)
 $g=[NativeLimeWallFaceGenerator]::new();$g.Manual=$true;$rom=[byte[]]$orig.Clone();if(-not $g.generate($orig,$rom,'Native-Lime-Wall-Manual-20261209',$settings)){throw 'Manual fixture generation failed'}
 $g2=[NativeLimeWallFaceGenerator]::new();$g2.Manual=$true;$rom2=[byte[]]$orig.Clone();if(-not $g2.generate($orig,$rom2,'Native-Lime-Wall-Manual-20261209',$settings)-or-not(Same $rom $rom2)){throw 'Nondeterministic manual fixture'}
 $guide=[SoMRandomizer.processing.common.VanillaMapUtil]::getObjects($rom,92)[0];if($guide.getXpos()-ne21-or$guide.getYpos()-ne38-or$guide.getEvent()-ne0x6ac){throw 'Northern travel NPC missing'}
 $entry=[byte[]]$g.LastContext.replacementEvents[0x6ac];$expected=[SoMRandomizer.processing.common.structure.EventScript]::new();$expected.Jump(0x547);$expected.End();if(-not(Same $entry ([byte[]]$expected))){throw 'Guide bypasses native clear-state gate'}
 if(Test-Path -LiteralPath $OutputRom){throw 'Preserving existing diagnostic ROM'}
 [IO.File]::WriteAllBytes([IO.Path]::GetFullPath($OutputRom),$rom);Get-FileHash -LiteralPath $OutputRom -Algorithm SHA256
 'PASS deterministic level20/all-party/magic8/99MP/four-Walnuts native Lime manual fixture; north guide uses native547 clear-state gate.'
}
