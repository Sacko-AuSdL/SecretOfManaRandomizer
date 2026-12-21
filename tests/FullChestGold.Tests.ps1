param(
    [string]$AssemblyPath = (Join-Path $PSScriptRoot '..\SoMRandomizerin\Debug
et462\SoMRandomizer.exe'),
    [Parameter(Mandatory = $true)][string]$SourceRom
)
$ErrorActionPreference = 'Stop'
$assembly = (Resolve-Path $AssemblyPath).Path
[void][Reflection.Assembly]::LoadFrom($assembly)
$compiler = [Microsoft.CSharp.CSharpCodeProvider]::new()
$parameters = [CodeDom.Compiler.CompilerParameters]::new()
$parameters.GenerateInMemory = $true
foreach ($reference in @($assembly, 'System.dll', 'System.Core.dll')) {
    [void]$parameters.ReferencedAssemblies.Add($reference)
}
$files = @(
    (Join-Path $PSScriptRoot 'support\FullChestGoldChecks.cs'),
    (Join-Path $PSScriptRoot 'support\SpellShuffleMachine.cs')
)
$compiled = $compiler.CompileAssemblyFromFile($parameters, [string[]]$files)
if ($compiled.Errors.HasErrors) { throw ($compiled.Errors | Out-String) }
$type = $compiled.CompiledAssembly.GetType('FullChestGoldChecks', $true)
$rom = [IO.File]::ReadAllBytes((Resolve-Path $SourceRom).Path)
$type.GetMethod('Run').Invoke($null, [object[]](,$rom)) | Out-Null
