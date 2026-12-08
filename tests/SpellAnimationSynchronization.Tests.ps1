param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$ErrorActionPreference='Stop'
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath))
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @((Join-Path $PSScriptRoot 'support/SpellShuffleMachine.cs'),(Join-Path $PSScriptRoot 'support/SpellAnimationSynchronizationChecks.cs')) -ReferencedAssemblies $refs
[SpellAnimationSynchronizationChecks]::Run([IO.File]::ReadAllBytes($SourceRom))
