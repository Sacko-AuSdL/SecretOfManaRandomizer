param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [switch]$OnlyNewOwners,[string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/native-triple-capacity'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$machine=Get-Content (Join-Path $PSScriptRoot 'support/SystematicBossStageBChecks.cs') -Raw;$machine=$machine.Substring(0,$machine.IndexOf('    static void Trigger('))+"}`npublic sealed class SystematicBossRecipe{public int Map;}";# Native reward attribute writes are recorded; positioning480 is an explicit
# unchanged visual boundary, also exercised in the natural-combat Mesen fixtures.
$machine=$machine.Replace('public int Map,Orbs,HPHeals,MPHeals,PrizeWrites;','public int Map,Orbs,HPHeals,MPHeals,PrizeWrites; public List<int> Attributes=new List<int>();')
$machine=$machine.Replace('id==0x41B) {','id==0x41B || id==0x480) {')
$machine=$machine.Replace('else if(op==0x36)pc+=2;','else if(op==0x39){Attributes.Add(b[pc]<<16|b[pc+1]<<8|b[pc+2]);pc+=3;}else if(op==0x36)pc+=2;')
$machine=$machine.Replace('loaded.Items.AddRange(Items);','loaded.Attributes.AddRange(Attributes);loaded.Items.AddRange(Items);')
$stub=Join-Path $root 'event-machine.cs';[IO.File]::WriteAllText($stub,$machine)
$files=@('NativeTrioAdditionalChecks.cs','RepeatedNativeTripleChecks.cs','NativeTripleCapacityChecks.cs','NativeRoofDragonPrototype.cs','DirectDiagnosticProfile.cs','SpellShuffleTestGenerator.cs','VampireArenaChecks.cs','SpellShuffleMachine.cs','ArenaSceneGraphics.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerManualProfile.cs','DoppelgangerEventMachine.cs')
Add-Type -Path (@($stub)+@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)})) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','off'))){$s.set($p[0],$p[1])}


function TrioGenerate($pins,[bool]$pilot){$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''));$g=[RepeatedNativeTripleGenerator]::new();$g.Pilot=$pilot;$r=[byte[]]$padded.Clone();if(-not $g.generate($padded,$r,'Native-Trio-Additional-20261203',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]}|ForEach-Object {$_.logMessages}|Where-Object {$_ -match 'Exception encountered'}|Select-Object -Last 1);throw ('Generation failed '+$detail)};return @{Rom=$r;Generator=$g}}

foreach($spec in $(if($OnlyNewOwners){@(@(430,'snapDragon'),@(408,'vampire'),@(418,'hexas'),@(46,'kettleKin'),@(246,'darkLich'),@(72,'doppelgangers'))}else{@(@(347,'minotaur'),@(310,'spikeyTiger'),@(377,'metalMantis'),@(325,'greatViper'),@(111,'blueSpike'),@(60,'springBeak'),@(119,'gorgonBull'))})){
 $p=Native-Pins;$p.tripleTonpole='Mantis-Ant';$p[$spec[1]]='Triple-Tonpole';$p.limeSlime='Triple-Tonpole'
 $one=TrioGenerate $p $false;[NativeTripleCapacityChecks]::Run($padded,$one.Rom,$one.Generator);$two=TrioGenerate $p $false;if(-not(Same $one.Rom $two.Rom)){throw 'Non-deterministic reviewed native pair'}
 $p.tripleTonpole='Doppelgangers';$p.mantisAnt='Lime-Slime';$p.tropicallo='Lime-Slime';$mixed=TrioGenerate $p $false;[NativeTripleCapacityChecks]::Run($padded,$mixed.Rom,$mixed.Generator)
 if(-not [SoMRandomizer.processing.common.ReusableSlimeArena]::Multiple($mixed.Generator.LastContext,0x6A)){throw 'Missing independent reusable slimes'}
 "PASS reviewed pair $($spec[0])/489; two prefix owners, native Jehk/Ice shadows, two foreign Lime owners, both completion orders, cleared save state."
 $p.tripleTonpole='Mantis-Ant';if($spec[0] -ne 72){$p.doppelgangers='Mantis-Ant'};$p.mechRider1='Doppelgangers'
 try{$unused=TrioGenerate $p $false;throw 'UNSAFE_EXTRA_PREFIX_ACCEPTED'}catch{if($_ -match 'UNSAFE_EXTRA_PREFIX_ACCEPTED'){throw};if($_ -notmatch 'incompatible|requires|capacity|accepted'){throw};'PASS unsafe additional native object-prefix owner rejected.'}
}
Add-Type -TypeDefinition 'public sealed class NativePairChoiceRandom:System.Random{readonly int[] choices;int index;public NativePairChoiceRandom(int first,int second){choices=new[]{first,second};}public override int Next(){return index<choices.Length?choices[index++]:0;}}'
$p=Native-Pins;$p.tripleTonpole='Mantis-Ant';$p.Remove($(if($OnlyNewOwners){'doppelgangers'}else{'minotaur'}));$p.Remove('limeSlime');$test=New-Case 'random' $p;$test.Settings.set('mode','open');$test.Context.workingData.set('openWorldGoalShortName','manabeast');$first=[Array]::IndexOf([SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool([SoMRandomizer.processing.common.VanillaBossMaps]::LIMESLIME),[byte]0x80);$choiceSlot=$(if($OnlyNewOwners){[SoMRandomizer.processing.common.VanillaBossMaps]::DOPPELGANGERS}else{[SoMRandomizer.processing.common.VanillaBossMaps]::MINOTAUR});$second=[Array]::IndexOf([SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($choiceSlot),[byte]0x80);$test.Context.randomFunctional=$(if($OnlyNewOwners){[NativePairChoiceRandom]::new($first,$second)}else{[NativePairChoiceRandom]::new($second,$first)});Apply 'processing.common.BossSwaps' $test
if(-not([SoMRandomizer.processing.common.NativeTrioPlacements]::Maps($test.Context,0x80) -join ',' -eq $(if($OnlyNewOwners){'72,489'}else{'347,489'}))){throw 'Actual Random selection did not preserve the reviewed second owner'}
'PASS actual Random selector uses reviewed repeated native pair; no public weights changed.'
foreach($bad in @(@{minotaur='Triple-Tonpole';spikeyTiger='Triple-Tonpole'},@{minotaur='Triple-Tonpole';limeSlime='Triple-Tonpole';springBeak='Triple-Tonpole'})){
 $p=Native-Pins;$p.tripleTonpole='Mantis-Ant';foreach($key in $bad.Keys){$p[$key]=$bad[$key]}
 try{$unused=TrioGenerate $p $false;throw 'UNREVIEWED_CAPACITY_ACCEPTED'}catch{if($_ -match 'UNREVIEWED_CAPACITY_ACCEPTED'){throw};if($_ -notmatch 'incompatible|requires|capacity|accepted'){throw};'PASS unreviewed two-owner or third-Triple configuration rejected.'}
}