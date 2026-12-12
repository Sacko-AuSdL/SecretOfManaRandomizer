param([string]$AssemblyPath,[string]$SourceRom)
$ErrorActionPreference='Stop';. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @('SpellShuffleTestGenerator.cs','SpellShuffleMachine.cs','IceWallPlaneChecks.cs'|ForEach-Object{Join-Path $PSScriptRoot "support/$_"}) -ReferencedAssemblies $refs
$o=[byte[]]::new(0x400000);[Array]::Copy($original,$o,$original.Length);$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common);$s.set('opBosses','random');$s.set('opGoal','vshort');$s.set('opFlammieDrumInLogic','yes')
function Gen($pins){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$o.Clone();if(-not$g.generate($o,$r,'Accepted-Ice-Wall-Production',$s)){throw 'Production generation failed'};@{Rom=$r;G=$g}}
$pins=Native-Pins;$control=Gen $pins;$pins.wallFace='Mantis-Ant';$pins.tripleTonpole='Wall-Face';$a=Gen $pins;[IceWallPlaneChecks]::Run($control.Rom,$a.Rom)
if(-not$a.G.LastContext.workingData.hasSetting('AcceptedIceWallPlane')){throw 'Production plane correction absent'}
$slots=@([SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations());$ids=@($slots|ForEach-Object {$_.getOriginalBossId($original)}|Sort-Object -Unique|Where-Object {$_-notin106,124});if($ids.Count-ne36){throw 'Non-slime species count'}
foreach($slot in $slots){$pool=[SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($slot);foreach($id in $ids){if($id-notin$pool){throw "Non-slime placement still blocked: $($slot.name) $id"}}}
'PASS production Random/Plando Wall Face integration; all1368 non-slime pairs admitted; singleton protections unchanged'
