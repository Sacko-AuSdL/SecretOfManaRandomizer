param(
 [Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc'
)
$ErrorActionPreference='Stop'
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
$cp=[CodeDom.Compiler.CompilerParameters]::new();$cp.GenerateInMemory=$true
foreach($r in @($assembly.Location,'System.dll','System.Core.dll')){[void]$cp.ReferencedAssemblies.Add($r)}
$c=([Microsoft.CSharp.CSharpCodeProvider]::new()).CompileAssemblyFromFile($cp,[string[]]@((Join-Path $PSScriptRoot 'support/BossArenaHelperChecks.cs')))
if($c.Errors.HasErrors){throw ($c.Errors|Out-String)}
$original=[IO.File]::ReadAllBytes((Resolve-Path $SourceRom).Path)
$c.CompiledAssembly.GetType('BossArenaHelperChecks').GetMethod('Run').Invoke($null,@(,$original))
