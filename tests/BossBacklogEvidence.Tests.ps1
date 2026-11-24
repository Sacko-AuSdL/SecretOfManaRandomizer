param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$ArtifactRoot=(Join-Path $PSScriptRoot '../.codex-build/backlog-20261124'),
 [string]$RepositoryRoot=(Join-Path $PSScriptRoot '..'))
$ErrorActionPreference='Stop'
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath))
$registry=$assembly.GetType('SoMRandomizer.processing.common.BossEncounterRegistry')
$slots=@{}; foreach($slot in $registry.GetMethod('Destinations').Invoke($null,@())){$slots[[int]$slot.originalMapNum]=$slot}
$original=[IO.File]::ReadAllBytes((Resolve-Path $SourceRom))
$describe=$registry.GetMethod('Describe',[Reflection.BindingFlags]'Static,NonPublic')
$manual=@(Import-Csv (Join-Path $PSScriptRoot 'BossManualAcceptance.csv'))
$keys=@{};foreach($r in $manual){
 $key=$r.Map+'/'+$r.BossId+'/'+$r.Placement
 if($keys.ContainsKey($key)){throw "Duplicate manual placement record: $key"};$keys[$key]=$true
 $slot=$slots[[int]$r.Map];$boss=[Convert]::ToByte($r.BossId,16)
 if($boss -notin $registry.GetMethod('GetRandomPool').Invoke($null,@($slot))){throw "Accepted record lost production eligibility: $key"}
}
$a=@($manual|Where-Object StageA -eq 'passed');$b=@($manual|Where-Object StageB -eq 'passed')
$au=@($a|ForEach-Object {$_.Map+'/'+$_.BossId}|Sort-Object -Unique)
$bu=@($b|ForEach-Object {$_.Map+'/'+$_.BossId}|Sort-Object -Unique)
if($a.Count -ne 83 -or $au.Count -ne 82 -or $b.Count -ne 29 -or $bu.Count -ne 28){throw 'Manual acceptance counts changed unexpectedly.'}
foreach($r in Import-Csv (Join-Path $PSScriptRoot 'BossDirectTestQueue.csv')){
 if($r.Stage -ne 'production-native-verified'){continue}
 $slot=$slots[[int]$r.Map];$boss=[Convert]::ToByte($r.BossId,16)
 if($boss -notin $registry.GetMethod('GetRandomPool').Invoke($null,@($slot))){throw ('Stale production queue entry: '+$r.Key)}
 $binding=$describe.Invoke($null,@($original,$slot,$boss,$null))
 if($binding.Execution.ToString() -ne 'Direct' -or $binding.PhysicalMap -ne [int]$r.Map){throw ('Queue mislabels a redirect: '+$r.Key)}
}
$e=Get-Content (Join-Path $PSScriptRoot 'IcePalaceReloadEvidence.json') -Raw|ConvertFrom-Json
if((Get-FileHash (Join-Path $RepositoryRoot $e.rom) -Algorithm SHA256).Hash -ne $e.romSHA256){throw 'Ice Palace evidence belongs to a different ROM.'}
foreach($p in $e.artifacts.PSObject.Properties){
 if((Get-FileHash (Join-Path $ArtifactRoot $p.Name) -Algorithm SHA256).Hash -ne $p.Value){throw ('Replay artifact changed: '+$p.Name)}
}
$entry=Get-Content (Join-Path $ArtifactRoot 'ReloadWalk-ice-vampire.json') -Raw|ConvertFrom-Json
$load=Get-Content (Join-Path $ArtifactRoot 'NativeAutosaveReload.json') -Raw|ConvertFrom-Json
if(-not $entry.OK -or $entry.HeldAI -ne 0 -or $entry.HeldMovement -ne 0 -or $entry.HeldDamage -ne 0 -or $entry.Release-$entry.Ready -ne 60 -or $entry.FinalMap -ne 359){throw 'Native entry/return evidence failed.'}
if(-not $load.Passed -or $load.Map -ne 360 -or $load.SavedDoor -ne 0x2C1 -or $load.GoldKey -ne 1 -or $load.IceClear -ne 3 -or $load.Timer -ne 0 -or $load.Control -lt 1){throw 'Native save/reset/load/reentry evidence failed.'}
'PASS83 manual StageA records/82 pairs;29 full StageB records/28 pairs; no duplicate records or stale public-native queue entries.'
'PASS recorded automated Mesen evidence hashes, exact60-update release, native return/reset/autosave load and cleared reentry. This checks saved evidence; it does not run Mesen or claim manual acceptance.'
