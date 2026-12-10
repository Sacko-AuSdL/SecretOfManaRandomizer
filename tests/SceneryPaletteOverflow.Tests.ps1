param([Parameter(Mandatory=$true)][string]$AssemblyPath)
$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location);Add-Type -Path (Join-Path $PSScriptRoot 'support/SceneryPaletteOverflowChecks.cs') -ReferencedAssemblies $refs
[SceneryPaletteOverflowChecks]::Run($original)
