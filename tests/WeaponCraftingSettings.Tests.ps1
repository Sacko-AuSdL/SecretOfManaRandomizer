param([string]$AssemblyPath='.codex-build/crafting-production-20261214/bin/SoMRandomizer.exe')
$ErrorActionPreference='Stop';$assembly=(Resolve-Path $AssemblyPath).Path;$output=Join-Path ([IO.Path]::GetDirectoryName($assembly)) 'WeaponCraftingSettingsChecks.exe'
 $source=(Resolve-Path tests/support/WeaponCraftingSettingsChecks.cs).Path
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /target:exe /out:$output /reference:$assembly /reference:System.Windows.Forms.dll /reference:System.Core.dll $source
if($LASTEXITCODE-ne0){throw 'Settings check compile failed'};& $output;if($LASTEXITCODE-ne0){throw 'Settings UI check failed'}
