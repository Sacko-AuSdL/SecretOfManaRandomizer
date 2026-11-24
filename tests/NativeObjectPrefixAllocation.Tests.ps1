param([string]$AssemblyPath=(Join-Path $PSScriptRoot '../.codex-build/doom-completion-fix2/bin/SoMRandomizer.exe'),[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$cp=[CodeDom.Compiler.CompilerParameters]::new();$cp.GenerateInMemory=$true;foreach($r in @($assembly.Location,'System.dll','System.Core.dll')){[void]$cp.ReferencedAssemblies.Add($r)}
$b=([Microsoft.CSharp.CSharpCodeProvider]::new()).CompileAssemblyFromFile($cp,(Join-Path $PSScriptRoot 'support/NativeObjectPrefixAllocationChecks.cs'));Assert-True (-not $b.Errors.HasErrors) ($b.Errors|Out-String)
$b.CompiledAssembly.GetType('NativeObjectPrefixAllocationChecks').GetMethod('Run').Invoke($null,@(,$original))|Write-Host
