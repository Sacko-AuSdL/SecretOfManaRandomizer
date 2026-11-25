param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$DiagnosticRom=(Join-Path $PSScriptRoot '../.codex-build/repeat-finish-20261124/dread/Two-DreadSlimes-CrystalArena-Independent.sfc'),
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [switch]$VerifyEvidence,[string]$ArtifactRoot=(Join-Path $PSScriptRoot '../.codex-build/manual-findings-20261125'))
$ErrorActionPreference='Stop'
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath))
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($a.Location)
Add-Type -Path @((Join-Path $PSScriptRoot 'support/SlimeContactBoundaryChecks.cs'),(Join-Path $PSScriptRoot 'support/SpellShuffleMachine.cs')) -ReferencedAssemblies $refs
[SlimeContactBoundaryChecks]::Run([IO.File]::ReadAllBytes((Resolve-Path $SourceRom)),[IO.File]::ReadAllBytes((Resolve-Path $DiagnosticRom)))
if($VerifyEvidence){
 $e=Get-Content (Join-Path $PSScriptRoot 'SlimeContactBoundaryEvidence.json') -Raw|ConvertFrom-Json
 if((Get-FileHash -LiteralPath $DiagnosticRom -Algorithm SHA256).Hash -ne $e.reportedROMSHA256){throw 'Contact evidence belongs to a different diagnostic.'}
 foreach($p in $e.artifacts.PSObject.Properties){if((Get-FileHash -LiteralPath (Join-Path $ArtifactRoot $p.Name) -Algorithm SHA256).Hash -ne $p.Value){throw ('Changed contact trace: '+$p.Name)}}
 $contact=Get-Content (Join-Path $ArtifactRoot 'DreadContact-contact.log') -Raw
 foreach($tier in @(15,14,13)){if($contact -notmatch ('type='+$tier+' ')){throw 'Claimed live contact tier not observed.'}}
 $native=Get-Content (Join-Path $ArtifactRoot 'mesen-native-contact.log') -Raw
 if($native -notmatch 'pc=C28816' -or $native -notmatch 'type=15 '){throw 'Native-arena growth/contact reference missing.'}
 $both=Get-Content (Join-Path $ArtifactRoot 'mesen-dread-both.log') -Raw
 foreach($text in @('FIGHT 1 context=1','FIGHT 2 context=3','COMBAT encounter=2 context=3 age=120 HP=1450 type=15')){if(-not $both.Contains($text)){throw 'Consecutive shared-instance initialization evidence missing.'}}
 'PASS recorded Mesen contact evidence; native-arena reference and second-instance reset. No second-death/reload or full raw-vanilla playthrough claimed.'
}
