param([string]$AssemblyPath='.codex-build/crafting-20261212/crafting-bin/SoMRandomizer.exe',[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$ErrorActionPreference='Stop'
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
$source=Join-Path $PSScriptRoot 'support/WeaponCraftingTests.cs'
if($PSVersionTable.PSEdition-eq'Core'){
 $refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($a.Location)
 Add-Type -Path $source -ReferencedAssemblies $refs
}else{
 $compiler=[Microsoft.CSharp.CSharpCodeProvider]::new();$parameters=[CodeDom.Compiler.CompilerParameters]::new();$parameters.GenerateInMemory=$true
 foreach($r in @($a.Location,'System.dll','System.Core.dll')){[void]$parameters.ReferencedAssemblies.Add($r)}
 $compiled=$compiler.CompileAssemblyFromFile($parameters,[string[]]@($source));if($compiled.Errors.HasErrors){throw ($compiled.Errors|Out-String)}
}
[WeaponCraftingTests]::Run([IO.File]::ReadAllBytes($SourceRom))
