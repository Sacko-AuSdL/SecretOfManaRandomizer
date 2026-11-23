param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$ErrorActionPreference='Stop'
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath))
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($a.Location)
Add-Type -Path @((Join-Path $PSScriptRoot 'support/BossEntryDelayCoreChecks.cs'),(Join-Path $PSScriptRoot 'support/SpellShuffleMachine.cs')) -ReferencedAssemblies $refs
[BossEntryDelayCoreChecks]::Run([IO.File]::ReadAllBytes((Resolve-Path $SourceRom)))
