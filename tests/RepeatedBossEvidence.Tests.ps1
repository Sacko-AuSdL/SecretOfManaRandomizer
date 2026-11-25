param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$ArtifactRoot=(Join-Path $PSScriptRoot '../.codex-build/repeat-finish-20261124'),
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$ErrorActionPreference='Stop'
$e=Get-Content (Join-Path $PSScriptRoot 'RepeatedBossEvidence.json') -Raw|ConvertFrom-Json
foreach($group in @($e.romSHA256,$e.artifactSHA256)){foreach($p in $group.PSObject.Properties){
 if((Get-FileHash -LiteralPath (Join-Path $ArtifactRoot $p.Name) -Algorithm SHA256).Hash -ne $p.Value){throw ('Changed repeated-encounter fixture: '+$p.Name)}
}}
$entry=Get-Content (Join-Path $ArtifactRoot 'RepeatShip-ship-shadows.json') -Raw|ConvertFrom-Json
if(-not $entry.OK -or $entry.HeldAI -ne 0 -or $entry.HeldMovement -ne 0 -or $entry.HeldDamage -ne 0 -or $entry.AI -lt $entry.Release -or $entry.FinalMap -ne 91 -or $entry.FinalD0 -ne 0){throw 'Repeated-shadow native entry/completion evidence failed.'}
if($e.manualAcceptance -ne 'NOT PERFORMED' -or $e.automatedMesenScope -notmatch 'Sandship only'){throw 'Recorded evidence overstates gameplay coverage.'}
# Five mutually incompatible glyph color sets prove four16-color banks cannot
# encode these scenes, independently of the production packer's greedy order.
# Only constraint files derived locally from the supplied ROM are read here.
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Linq;
public static class RepeatedBossPaletteWitness {
 static int nodes;
 public static bool Exists(int[][] values) {
  nodes=0;var sets=values.Select(v=>new HashSet<int>(v)).ToArray();
  return Search(sets,0,Enumerable.Range(0,sets.Length).ToArray());
 }
 static bool Search(HashSet<int>[] sets,int depth,int[] remaining) {
  if(depth==5)return true;
  if(++nodes>100000)throw new Exception("Palette witness search bound exceeded.");
  if(depth+remaining.Length<5)return false;
  for(int i=0;i<remaining.Length;i++) {
   int a=remaining[i];
   var next=remaining.Skip(i+1).Where(b=>sets[a].Union(sets[b]).Count()>16).ToArray();
   if(Search(sets,depth+1,next))return true;
  }
  return false;
 }
}
'@
foreach($fixture in @('palette-340-14.json','palette-226-4.json','palette-226-5.json')){
 $data=Get-Content (Join-Path $ArtifactRoot $fixture) -Raw|ConvertFrom-Json
 if(-not [RepeatedBossPaletteWitness]::Exists([int[][]]$data.Sets)){throw ('Four-bank obstruction not established: '+$fixture)}
}
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath));$registry=$a.GetType('SoMRandomizer.processing.common.BossEncounterRegistry')
$original=[IO.File]::ReadAllBytes((Resolve-Path $SourceRom));$describe=$registry.GetMethod('Describe',[Reflection.BindingFlags]'Static,NonPublic')
$slots=$registry.GetMethod('Destinations').Invoke($null,@());$ids=@($slots|ForEach-Object{$_.getOriginalBossId($original)})
$random=0;$direct=0;$identity=0;$redirect=0
foreach($slot in $slots){
 $pool=@($registry.GetMethod('GetRandomPool').Invoke($null,@($slot)))
 if(@($pool|Sort-Object -Unique).Count -ne $pool.Count){throw 'Duplicate production candidate weight.'}
 foreach($id in $ids){if($id -notin $pool){continue};$random++
  $b=$describe.Invoke($null,@($original,$slot,$id,$null))
  if($id -eq $slot.getOriginalBossId($original)){$identity++}
  elseif($b.Execution.ToString() -in @('Direct','DestinationCopy')){$direct++}
  else{$redirect++}
 }
}
if($slots.Count -ne 38 -or ($ids|Sort-Object -Unique).Count -ne 38 -or $random -ne 1120 -or $identity -ne 38 -or $direct -ne 1064 -or $redirect -ne 18){throw 'Unexpected production admissions/execution changes.'}
if($null -ne $registry.GetMethod('CanSwap')){throw 'Retired Open World Swap API reintroduced.'}
$context=[Activator]::CreateInstance($a.GetType('SoMRandomizer.processing.common.RandoContext'))
if($a.GetType('SoMRandomizer.processing.common.RepeatedDoppelgangerEncounters').GetMethod('Enabled').Invoke($null,@($context))){throw 'Repeated shadow runtime enabled without approved assignments.'}
'PASS retained diagnostic/replay hashes; recorded automated Mesen Sandship completion only, no new manual acceptance.'
'PASS five mutually incompatible glyph color groups in Sandship and both Thunder progression states; existing four-bank lossless adapter remains insufficient.'
'PASS38 identities;1120 Random/324 blocked;1064 direct substitutions/18 crystal redirects; no duplicate weights; accepted bounded shadow policy is verified separately.'
