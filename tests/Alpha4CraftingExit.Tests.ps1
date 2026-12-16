param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',[string]$ArtifactDirectory)
$ErrorActionPreference='Stop'
if(-not $ArtifactDirectory){$ArtifactDirectory=Join-Path $pwd ('.codex-build/hotfix/crafting-check-'+[Guid]::NewGuid().ToString('N'))}
New-Item -ItemType Directory -Force $ArtifactDirectory | Out-Null
$assembly=(Resolve-Path $AssemblyPath).Path
$exe=Join-Path ([IO.Path]::GetDirectoryName($assembly)) 'CraftingExitDiagnostic.exe'
$sources=@('CraftingExitDiagnosticMain.cs','WeaponCraftingDiagnostic.cs','SpellShuffleTestGenerator.cs','DirectDiagnosticProfile.cs','DoppelgangerManualProfile.cs','WeaponCraftingNativeChecks.cs','WeaponCraftingUiChecks.cs','WeaponCraftingNativeMatrixChecks.cs','SpellShuffleMachine.cs')|ForEach-Object{(Resolve-Path (Join-Path $PSScriptRoot "support/$_")).Path}
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /target:exe "/out:$exe" "/reference:$assembly" @sources
if($LASTEXITCODE){throw 'Crafting hotfix test compilation failed'}
Copy-Item ($assembly+'.config') ($exe+'.config')
& $exe (Resolve-Path $SourceRom).Path $ArtifactDirectory native guide checks
if($LASTEXITCODE){throw 'Crafting hotfix regressions failed'}
