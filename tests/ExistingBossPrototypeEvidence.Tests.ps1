param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$ArtifactRoot=(Join-Path $PSScriptRoot '../.codex-build/prototype-finish-20261124'))
$ErrorActionPreference='Stop'
$e=Get-Content (Join-Path $PSScriptRoot 'ExistingBossPrototypeEvidence.json') -Raw|ConvertFrom-Json
foreach($group in @($e.romSHA256,$e.artifactSHA256)){foreach($p in $group.PSObject.Properties){
 if((Get-FileHash (Join-Path $ArtifactRoot $p.Name) -Algorithm SHA256).Hash -ne $p.Value){throw ('Changed fixture: '+$p.Name)}
}}
$entry=$e.automatedMesen.entryAndCompletion;$load=$e.automatedMesen.resetAndReload
if(-not $entry.OK -or $entry.HeldAI -ne 0 -or $entry.HeldDamage -ne 0 -or $entry.HeldMovement -ne 0 -or $entry.AI -lt $entry.Release -or $entry.FinalMap -ne 359){throw 'Native completion/entry evidence failed.'}
if(-not $load.Passed -or $load.Map -ne 360 -or $load.SavedDoor -ne 0x2C1 -or $load.GoldKey -ne 1 -or $load.IceClear -ne 3 -or $load.Timer -ne 0 -or $load.Control -lt 1){throw 'Native reset/autosave/reentry evidence failed.'}
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath));$registry=$a.GetType('SoMRandomizer.processing.common.BossEncounterRegistry')
$slots=$registry.GetMethod('Destinations').Invoke($null,@())
foreach($pair in @(@(277,0x59),@(226,0x75))){
 $slot=@($slots|Where-Object originalMapNum -eq $pair[0])[0]
 if($pair[1] -in $registry.GetMethod('GetRandomPool').Invoke($null,@($slot.PSObject.BaseObject))){throw 'Unaccepted prototype escaped public gate.'}
}
if($e.manualAcceptance -notmatch '^NOT PERFORMED'){throw 'Automated evidence mislabelled manual.'}
'PASS historical ROM/replay hashes and native completion/reset/reload evidence; remaining2 public gates retained. Ice acceptance is recorded separately; no new emulator run inferred.'
