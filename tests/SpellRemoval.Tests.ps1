param([string]$AssemblyPath,[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',[switch]$PercentageOnly,[switch]$AmountsOnly)
$ErrorActionPreference='Stop'
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @('SpellRemovalTests.cs','SpellShuffleMachine.cs'|ForEach-Object{Join-Path $PSScriptRoot "support/$_"}) -ReferencedAssemblies $refs
if($AmountsOnly){[SpellRemovalTests]::Amounts([IO.File]::ReadAllBytes((Resolve-Path $SourceRom).Path))}elseif($PercentageOnly){[SpellRemovalTests]::Percentage([IO.File]::ReadAllBytes((Resolve-Path $SourceRom).Path))}else{[SpellRemovalTests]::Run([IO.File]::ReadAllBytes((Resolve-Path $SourceRom).Path))}
