param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/dread-fire-followup-20261208/dread'),
 [string]$AcceptedRom=(Join-Path $PSScriptRoot '../.codex-build/repeat-finish-20261124/dread/Two-DreadSlimes-CrystalArena-Independent.sfc'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'ReusableSlimeArena.Tests.ps1') -AssemblyPath $AssemblyPath -SourceRom $SourceRom -Species Dread -Production -VerifyDeterminism -OutputRoot $OutputRoot
Add-Type -Path (Join-Path $PSScriptRoot 'support/RepeatedSlimeProductionChecks.cs') -ReferencedAssemblies $refs
[RepeatedSlimeProductionChecks]::Policy()
$pilot=[ReusableSlimeTestGenerator]::new();$pilot.Pilot=$true;$same=[byte[]]$padded.Clone()
if(-not $method.Invoke($pilot,[object[]]@($padded,$same,'Reusable-Crystal-Arenas-2026',$s)) -or -not(Same $rom $same)){throw 'Production differs from the accepted diagnostic implementation'}
'PASS production output exactly equals diagnostic ownership path (no new combat patch).'
$old=[IO.File]::ReadAllBytes($AcceptedRom)
function Long($r,$at){[int]$r[$at]+([int]$r[$at+1] -shl 8)+([int]$r[$at+2] -shl 16)}
function EventBytes($r,$id,$length){$table=(Long $r 0x1E7A3)-0xC00000;$at=(Long $r ($table+$id*3))-0xC00000;return ,[byte[]]$r[$at..($at+$length-1)]}
$instances=[SoMRandomizer.processing.common.ReusableSlimeArena]::Instances($g.Context)
$ids=@($instances|ForEach-Object {$_.EntryEvent;$_.DeathEvent;$_.Wrapper;$_.Dispatcher}|Sort-Object -Unique)
foreach($id in $ids){$expected=$g.Context.replacementEvents[$id].ToArray();if(-not(Same $expected (EventBytes $old $id $expected.Length))){throw ('Accepted diagnostic event differs: {0:X3}' -f $id)}}
foreach($i in $instances){$a=[SoMRandomizer.processing.common.VanillaDoorUtil]::getDoor($old,$i.EntryDoor);$b=[SoMRandomizer.processing.common.VanillaDoorUtil]::getDoor($rom,$i.EntryDoor);if($a.getTargetMap() -ne $b.getTargetMap() -or $a.getXpos() -ne $b.getXpos() -or $a.getYpos() -ne $b.getYpos() -or $a.getLayer2Collision() -ne $b.getLayer2Collision()){throw 'Accepted native entry contract changed'}}
'PASS all seven accepted Dread entry/reward/dispatcher scripts and native entry coordinates unchanged.'
$pins=Native-Pins;$pins.mantisAnt='Dread-Slime';$pins.tropicallo='Dread-Slime';$pins.wallFace='Lime-Slime'
$pins.mechRider1='Doppelgangers';$pins.tripleTonpole='Doppelgangers'
$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join '')+'p_Mantis-Ant:Gold-Key;p_Tropicallo-1:Midge-Mallet;p_Tropicallo-2:Sea-Hare-Tail;')
$mixed=[ReusableSlimeTestGenerator]::new();$mixed.Pilot=$false;$mr=[byte[]]$padded.Clone()
if(-not $method.Invoke($mixed,[object[]]@($padded,$mr,'Reusable-Crystal-Arenas-2026',$s))){throw ('Mixed production generation failed '+$mixed.Error)}
[ReusableSlimeArenaChecks]::Run($mixed,$mr)
$shadows=@($mixed.Context.bossEncounters.Bindings|Where-Object {$_.SelectedEncounter -eq 0x81}|ForEach-Object DestinationMap|Sort-Object)
if(($shadows -join ',') -ne '72,340,361' -or $mixed.Context.bossEncounters.Bindings.Count -ne 38){throw 'Mixed repeated-shadow roster ownership changed'}
'PASS two Dread owners coexist with native Jehk plus accepted ship/Ice shadows and an existing foreign Lime room; original native slimes retained.'
$s.set('plandoSettings','')
$normal=[ReusableSlimeTestGenerator]::new();$normal.Pilot=$false;$nr=[byte[]]$padded.Clone()
$again=[ReusableSlimeTestGenerator]::new();$again.Pilot=$false;$ar=[byte[]]$padded.Clone()
if(-not $method.Invoke($normal,[object[]]@($padded,$nr,'Repeated-Dread-Production-Random-20261208',$s)) -or -not $method.Invoke($again,[object[]]@($padded,$ar,'Repeated-Dread-Production-Random-20261208',$s)) -or -not(Same $nr $ar)){throw 'Ordinary production Random failed or nondeterministic'}
'PASS deterministic ordinary Random generation without Plando or diagnostic ownership overrides.'
