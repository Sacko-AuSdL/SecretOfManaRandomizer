param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'))
$ErrorActionPreference='Stop'
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath))
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @((Join-Path $PSScriptRoot 'support/ShadeEmptyPrizeChecks.cs'),(Join-Path $PSScriptRoot 'support/SpellShuffleMachine.cs')) -ReferencedAssemblies $refs
[ShadeEmptyPrizeChecks]::Prizes([IO.File]::ReadAllBytes((Join-Path $FixtureRoot 'wall-visual-fix4/roms/DoomsWall-NativeLime-Direct-Visual-Fix4.sfc')),[IO.File]::ReadAllBytes((Join-Path $FixtureRoot 'wall-fix5/roms/DoomsWall-NativeLime-Direct-Fix5b.sfc')))
