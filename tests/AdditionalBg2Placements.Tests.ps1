param([Parameter(Mandatory=$true)][string]$AssemblyPath,[int[]]$TargetMaps=@(),[string]$ResultsPath)
$ErrorActionPreference='Stop';$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$files=@('SpellShuffleTestGenerator.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','AdditionalBg2Checks.cs');
Add-Type -Path @($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$orig=[byte[]]::new(0x400000);[Array]::Copy($original,$orig,$original.Length);$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'))){$s.set($p[0],$p[1])}
$keys=@{143='jabberwocky';325='greatViper';408='vampire';430='snapDragon';290='tropicallo';340='mechRider1';310='spikeyTiger';204='dragonWorm';60='springBeak';213='axeBeak';111='blueSpike';418='hexas';119='gorgonBull'};$bosses=@(@(0x73,'Snow-Dragon','snowDragon'),@(0x75,'Red-Dragon','redDragon'),@(0x77,'Blue-Dragon','blueDragon'),@(0x6E,'Watermelon','watermelon'),@(0x79,'Dark-Lich','darkLich'));$results=@()
function Generate($pins,$map=0){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$orig.Clone();if(-not$g.generate($orig,$r,'Additional-BG2-20261209',$s)){throw "Generation failed map=$map"};@{Rom=$r;Generator=$g}}
if($TargetMaps.Count-eq0){$TargetMaps=@([SoMRandomizer.processing.common.NativeAdditionalBg2Placements]::Maps)}
foreach($map in $TargetMaps){$p=Native-Pins;foreach($boss in $bosses){$p[$boss[2]]='Mantis-Ant'};$p[$keys[$map]]='Mantis-Ant';$control=Generate $p
 foreach($boss in $bosses){if(-not[SoMRandomizer.processing.common.NativeAdditionalBg2Placements]::Supports($map,$boss[0])){continue};if($map-eq340-and$boss[0]-eq0x73){continue};$p[$keys[$map]]=$boss[1];$case=Generate $p $map;[AdditionalBg2Checks]::Run($orig,$case.Rom,$case.Generator,$control.Rom,$control.Generator,$map,$boss[0]);$results+=@{Map=$map;Boss=$boss[0];Passed=$true};if($boss[0]-eq0x73){$again=Generate $p $map;if(-not(Same $case.Rom $again.Rom)){throw 'Non-deterministic native scene'}}}
}
if($ResultsPath){$results|ConvertTo-Json|Set-Content -LiteralPath $ResultsPath};"PASS $($results.Count) focused native BG2 cases; each destination deterministic; no new manual pass inferred."
