param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$ErrorActionPreference='Stop'
function Check($ok,$why){if(-not $ok){throw $why}}
$closure=Get-Content (Join-Path $PSScriptRoot 'ProjectClosure.json') -Raw|ConvertFrom-Json
$travel=Get-Content (Join-Path $PSScriptRoot 'TravelItemSoftlockReport.json') -Raw|ConvertFrom-Json
Check ($travel.doNotReinvestigateWithoutNewEvidence -and $travel.status -like 'awaiting new evidence*') 'Unreproduced travel issue reopened or marked fixed.'
$dread=Get-Content (Join-Path $PSScriptRoot 'DreadMovementComparisonEvidence.json') -Raw|ConvertFrom-Json
Check ($dread.manualAcceptance -eq 'not supplied for repeated Dread') 'Repeated Dread must not gain invented manual acceptance.'
foreach($stage in $dread.matchedStages){Check ($stage.NativeOWClosestFootY -eq $stage.ReusableClosestFootY) 'Stored matched-stage comparison changed.'}
$rows=@(Import-Csv (Join-Path $PSScriptRoot 'BossManualAcceptance.csv'))
Check (@($rows|Group-Object Map,BossId,Placement|Where-Object Count -ne 1).Count -eq 0) 'Duplicate manual acceptance record.'
$deferred=Get-Content (Join-Path $PSScriptRoot 'AuthenticArenaDeferredEvidence.json') -Raw|ConvertFrom-Json
Check ($deferred.encounters.Count -eq 8 -and -not $deferred.productionSelectorEnabled) 'Deferred authentic research status changed.'
foreach($e in $deferred.encounters){
 $match=@($rows|Where-Object {$_.Map -eq [string]$e.destinationMap -and $_.BossId -eq $e.bossId -and $_.Placement -eq 'redirect'})
 Check ($match.Count -eq 1 -and $match[0].StageA -eq 'passed' -and $match[0].StageB -eq 'not-tested') 'Accepted redirect history lost or Stage B invented.'
}
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath))
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($a.Location)
Add-Type -ReferencedAssemblies $refs -TypeDefinition @'
using System;using System.Linq;using System.Reflection;using System.Collections.Generic;
using SoMRandomizer.processing.common;
public static class ClosureProductionChecks {
 static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
 public static void Run(byte[] rom) {
  var slots=BossEncounterRegistry.Destinations().ToArray();int direct=0,redirect=0,native=0;
  var describe=typeof(BossEncounterRegistry).GetMethod("Describe",BindingFlags.Static|BindingFlags.NonPublic);
  foreach(var slot in slots){var pool=BossEncounterRegistry.GetRandomPool(slot);Check(pool.Length==pool.Distinct().Count(),"Duplicate weight");
   foreach(byte boss in pool){if(boss==slot.getOriginalBossId(rom)){native++;continue;}
    var binding=(BossEncounterBinding)describe.Invoke(null,new object[]{rom,slot,boss,null});
    Check(!new[]{472,474,478,480}.Contains(binding.PhysicalMap),"Deferred authentic map entered production");
    if(binding.Execution==BossExecutionKind.Direct||binding.Execution==BossExecutionKind.DestinationCopy)direct++;else redirect++;
   }
  }
  Check(slots.Length==38&&native==38&&direct==1193&&redirect==18,"Closed production baseline changed");
  var review=typeof(NativeTrioPlacements).GetMethod("ReviewedPair",BindingFlags.Static|BindingFlags.NonPublic);
  int pairs=slots.Count(s=>(bool)review.Invoke(null,new object[]{new[]{s.originalMapNum,489}}));
  Check(pairs==14,"Reviewed repeated-Triple configurations changed");
  Check(!(bool)review.Invoke(null,new object[]{new[]{204,489,347}}),"Third Triple owner admitted");
  var c=new RandoContext();
  typeof(RandoContext).GetField("reusableSlimeArenaProduction",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(c,true);
  var foreign=slots.Where(s=>s.originalMapNum==260||s.originalMapNum==290).ToArray();
  var bosses=foreign.ToDictionary(s=>s,s=>(byte)0x7C);
  var validate=typeof(ReusableSlimeArena).GetMethod("ValidatePlans",BindingFlags.Static|BindingFlags.NonPublic);
  bool rejected=false;try{validate.Invoke(null,new object[]{c,foreign,bosses});}
  catch(TargetInvocationException ex){rejected=ex.InnerException is InvalidOperationException&&ex.InnerException.Message.Contains("Dread repeats");}
  Check(rejected,"Repeated Dread production gate lost");
  Check(AuthenticArenaEncounterPrototype.Capacity==4,"Deferred importer capacity changed");
  Console.WriteLine("PASS 1249 allowed/195 blocked;1193 direct+38 identities+18 redirects;14 bounded Triple pairs;third owner and repeated Dread rejected;authentic execution gated.");
 }
}
'@
[ClosureProductionChecks]::Run([IO.File]::ReadAllBytes((Resolve-Path $SourceRom)))
Check ($closure.production.allowed -eq 1249 -and $closure.production.blocked -eq 195) 'Closure metadata differs from production.'
'PASS closure records: unique manual history, eight accepted deferred imports, completed Dread comparison and travel report awaiting new evidence.'
