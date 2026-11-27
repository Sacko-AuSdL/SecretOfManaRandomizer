param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'),[switch]$JabberOnly)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$files=@('AcceptedNativeAdmissionChecks.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs')
Add-Type -Path @($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes')
$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opStartChar','girl'),@('opCharacters','startboth'),@('opStartLevel','50'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}
$pins=Native-Pins
function Plan($values){return ($values.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$values[$_]+';'})-join ''}
function Generate([string]$plan,[string]$seed='Accepted-Native-2026'){
 $s.set('plandoSettings',$plan);$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$padded.Clone();if(-not $g.generate($padded,$r,$seed,$s)){throw 'Normal production generation failed.'};return @{Rom=$r;Generator=$g}
}
[AcceptedNativeAdmissionChecks]::Pools()
$control=Generate (Plan $pins)
$cases=@(@(317,'kilroy','destination-expansion-20261127/Jabberwocky-Kilroy-MechRiderIII-Direct-Access-Fix1.sfc'),@(237,'mechRider3','destination-expansion-20261127/Jabberwocky-Kilroy-MechRiderIII-Direct-Access-Fix1.sfc'),@(100,'mechRider2','multipart-capacity-20261127/Jabberwocky-MechRiderII-RedDragon-Direct.sfc'),@(231,'redDragon','multipart-capacity-20261127/Jabberwocky-MechRiderII-RedDragon-Direct.sfc'),@(238,'watermelon','multipart-capacity-20261127/Jabberwocky-Watermelon-SnowDragon-Direct.sfc'),@(230,'snowDragon','multipart-capacity-20261127/Jabberwocky-Watermelon-SnowDragon-Direct.sfc'))
$all=$pins.Clone();foreach($case in $cases){$all[$case[1]]='Jabberwocky'}
$a=Generate (Plan $all);$b=Generate (Plan $all);if(-not(Same $a.Rom $b.Rom)){throw 'Nondeterministic six-Jabber production generation.'}
foreach($case in $cases){[AcceptedNativeAdmissionChecks]::Jabber($padded,$a.Rom,$a.Generator,$control.Rom,[int]$case[0],[IO.File]::ReadAllBytes((Join-Path $FixtureRoot $case[2])))}
if(-not $JabberOnly){
 $all.tropicallo='Mantis-Ant';$all.tonpole='Tropicallo';$a=Generate (Plan $all)
 [AcceptedNativeAdmissionChecks]::Undine($padded,$a.Rom,$a.Generator,[IO.File]::ReadAllBytes((Join-Path $FixtureRoot 'prototype-finish-20261124/Tropicallo-Undine-Native-Scoped-Brambler-Fix2.sfc')))
 # Preserve established singleton ownership; three copies of Lime include its native owner.
 $all.mantisAnt='Lime-Slime';$all.tropicallo='Lime-Slime';$all.frostGigas='Dread-Slime';$all.dreadSlime='Mantis-Ant'
 $co=Generate (Plan $all);[AcceptedNativeAdmissionChecks]::Undine($padded,$co.Rom,$co.Generator,[IO.File]::ReadAllBytes((Join-Path $FixtureRoot 'prototype-finish-20261124/Tropicallo-Undine-Native-Scoped-Brambler-Fix2.sfc')))
 foreach($case in $cases){$actor=[SoMRandomizer.processing.common.VanillaMapUtil]::getObjects($co.Rom,$case[0])[0];if($actor.getSpecies() -ne 0x5C){throw 'Coexisting Jabber overwritten.'}}
 'PASS all seven native additions coexist with two foreign Lime owners, native Lime/Dread resources and native Boreal/Jehk/Triple encounters.'
}
$random=Generate '' 'Accepted-Native-Unplanned-2026';$repeat=Generate '' 'Accepted-Native-Unplanned-2026'
if(-not(Same $random.Rom $repeat.Rom)){throw 'Ordinary Random nondeterministic.'}
'PASS normal unplanned Random construction and deterministic replay; no prototype flags or overlay installers.'
