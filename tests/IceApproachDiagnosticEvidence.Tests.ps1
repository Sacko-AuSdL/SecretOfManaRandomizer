param([string]$ArtifactRoot=(Join-Path $PSScriptRoot '../.codex-build/manual-findings-20261125'))
$ErrorActionPreference='Stop'
$e=Get-Content (Join-Path $PSScriptRoot 'IceApproachDiagnosticEvidence.json') -Raw|ConvertFrom-Json
foreach($p in $e.hashes.PSObject.Properties){
 if((Get-FileHash -LiteralPath (Join-Path $ArtifactRoot $p.Name) -Algorithm SHA256).Hash -ne $p.Value){throw ('Changed Ice approach evidence: '+$p.Name)}
}
$m=$e.automatedMesen
if(-not $m.OK -or $m.FinalMap -ne 360 -or $m.FinalD0 -ne 0 -or $m.HeldAI -ne 0 -or $m.HeldMovement -ne 0 -or $m.HeldDamage -ne 0 -or $m.AI -lt $m.Release){throw 'Ice native approach/completion evidence failed.'}
$log=Get-Content (Join-Path $ArtifactRoot 'mesen-ice-reload.log') -Raw
foreach($pattern in @('flag56=2','flag56=3','flag56=4','RESET after native exit: savedDoor=705 flags=5/3 mallet=1','RELOADED native approach: savedDoor=705 flags=5/3 mallet=1','PASS native scripted approach,3 deaths,Midge dialogue,exit,autosave,reset/reload and cleared reentry')){
 if(-not $log.Contains($pattern)){throw ('Missing native flow evidence: '+$pattern)}
}
if($e.runtimeScope -notmatch 'HP set to1' -or $e.manualResults.fullRepeatedIceProgression -notmatch '^not accepted'){throw 'Debugger-assisted automated evidence mislabelled.'}
'PASS hash-bound restored native walking/switch, grace period, three deaths, Midge dialogue/return and native autosave/reset/reload/cleared reentry; manual integration remains pending.'
