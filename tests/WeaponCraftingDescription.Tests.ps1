param([string]$AssemblyPath='.codex-build/crafting-20261213/bin/SoMRandomizer.exe',[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$ErrorActionPreference='Stop';$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path);$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($a.Location)
Add-Type -Path (Join-Path $PSScriptRoot 'support/WeaponCraftingDescriptionChecks.cs') -ReferencedAssemblies $refs
[WeaponCraftingDescriptionChecks]::Run([IO.File]::ReadAllBytes($SourceRom))
