param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$BaselineAssemblyPath,[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',[string]$ArtifactDirectory)
$ErrorActionPreference='Stop'
if(-not $ArtifactDirectory){$ArtifactDirectory=Join-Path $pwd ('.codex-build/hotfix/swap-check-'+[Guid]::NewGuid().ToString('N'))}
New-Item -ItemType Directory -Force $ArtifactDirectory | Out-Null
$source=(Resolve-Path (Join-Path $PSScriptRoot 'support/Alpha4BossSwapChecks.cs')).Path
function Compile-Checks([string]$Path){
 $assembly=(Resolve-Path $Path).Path;$exe=Join-Path ([IO.Path]::GetDirectoryName($assembly)) 'Alpha4BossSwapChecks.exe'
 & "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /target:exe "/out:$exe" "/reference:$assembly" /reference:System.Windows.Forms.dll $source
 if($LASTEXITCODE){throw 'Boss mode test compilation failed'}
 Copy-Item ($assembly+'.config') ($exe+'.config');return $exe
}
if($BaselineAssemblyPath){$baseline=Compile-Checks $BaselineAssemblyPath;& $baseline $SourceRom (Join-Path $ArtifactDirectory 'baseline') baseline | Tee-Object (Join-Path $ArtifactDirectory 'baseline.log');if($LASTEXITCODE){throw 'Released control generation failed'}}
$current=Compile-Checks $AssemblyPath
& $current $SourceRom (Join-Path $ArtifactDirectory 'current') | Tee-Object (Join-Path $ArtifactDirectory 'current.log');if($LASTEXITCODE){throw 'Swap regressions failed'}
& $current $SourceRom (Join-Path $ArtifactDirectory 'current') inventory;if($LASTEXITCODE){throw '1444 pairing coverage changed'}
if($BaselineAssemblyPath){foreach($mode in @('random','vanilla')){if((Get-FileHash (Join-Path $ArtifactDirectory "baseline/$mode.sfc")).Hash-ne(Get-FileHash (Join-Path $ArtifactDirectory "current/$mode.sfc")).Hash){throw "$mode output changed"}};'PASS Random and Vanilla byte-identical to released controls'}
