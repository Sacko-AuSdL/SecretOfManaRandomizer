param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'))
$ErrorActionPreference='Stop'
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath))
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @((Join-Path $PSScriptRoot 'support/WallFix5Checks.cs'),(Join-Path $PSScriptRoot 'support/ShadeEmptyPrizeChecks.cs'),(Join-Path $PSScriptRoot 'support/SpellShuffleMachine.cs')) -ReferencedAssemblies $refs
$before=[IO.File]::ReadAllBytes((Join-Path $FixtureRoot 'wall-visual-fix4/roms/DoomsWall-NativeLime-Direct-Visual-Fix4.sfc'))
$accepted=[IO.File]::ReadAllBytes((Join-Path $FixtureRoot 'wall-fix5/roms/DoomsWall-NativeLime-Direct-Fix5b.sfc'))
$candidate=[WallFix5Checks]::Diagnostic($before)
if(-not [Linq.Enumerable]::SequenceEqual([byte[]]$candidate,[byte[]]$accepted)){throw 'Accepted Fix5b bytes changed'}
[WallFix5Checks]::Oam($before,$candidate)
[WallFix5Checks]::Targets($before,$candidate)
[WallFix5Checks]::FrostTargets([IO.File]::ReadAllBytes((Join-Path $FixtureRoot 'wall-feedback-fix2/roms/WallFace-FrostGigas-Direct-Fix2.sfc')))
'PASS accepted wall hook reconstruction, bounded OAM/eye/ABI checks; no ROMs written, no captured-state or full-animation campaign repeated.'
