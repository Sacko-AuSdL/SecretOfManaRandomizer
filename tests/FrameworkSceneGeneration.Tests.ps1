param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$OutputRoot='.codex-build/alpha-update4-20261215/framework-regression')
$ErrorActionPreference='Stop'
# Run the application on Desktop CLR, not inside PowerShell 7's CoreCLR.
# This exact seed failed with a live Dictionary.Keys enumeration in InstallSlimes.
$exe=(Resolve-Path $AssemblyPath).Path;$native=(Resolve-Path $SourceRom).Path
$dir=[IO.Path]::GetFullPath($OutputRoot)
if(Test-Path $dir){throw 'Use a fresh regression directory'}
[void][IO.Directory]::CreateDirectory($dir)
$options='version=1.49 mode=open opGoal=vlong opBosses=random opLogic=restrictive opFlammieDrumInLogic=yes opStartingLocation=southtown cannonTravelRandomization=chaos freeCannonTravel=on opBoyRole=random opGirlRole=random opSpriteRole=random spellShuffle=party spellRemoval=percentage spellRemovalPercent=25 spellRemovalDistribution=balanced weaponCrafting=yes crystalOrbWeaponBreaking=on opGPEleRando=yes'
$rom=Join-Path $dir 'Verification.sfc';$seed='Alpha04-20261215-combined'
$psi=[Diagnostics.ProcessStartInfo]::new($exe);$psi.UseShellExecute=$false;$psi.CreateNoWindow=$true;$psi.WorkingDirectory=$dir
$psi.RedirectStandardOutput=$true;$psi.RedirectStandardError=$true
$psi.Arguments='srcRom="'+$native+'" dstRom="'+$rom+'" seed="'+$seed+'" options="'+$options+'"'
$p=[Diagnostics.Process]::Start($psi);$stdout=$p.StandardOutput.ReadToEndAsync();$stderr=$p.StandardError.ReadToEndAsync()
$finished=$false;foreach($n in 1..6){if($p.WaitForExit(60000)){$finished=$true;break}}
if(-not$finished){$p.Kill();throw 'CLI regression timed out'}
[IO.File]::WriteAllText((Join-Path $dir 'stdout.txt'),$stdout.Result);[IO.File]::WriteAllText((Join-Path $dir 'stderr.txt'),$stderr.Result)
$log=Get-Content (Join-Path $dir ('log_'+$seed+'.txt')) -Raw
if($p.ExitCode-ne0-or-not(Test-Path $rom)-or-not$log.Contains('Done!')-or-not$log.Contains('Open world generation finished!')-or$log.Contains('EXCEPTION')){throw 'Desktop CLR scene-generation regression failed'}
@{Seed=$seed;Options=$options;SHA256=(Get-FileHash $rom).Hash;Logic='passed';Runtime='Desktop .NET Framework application'}|ConvertTo-Json|Set-Content (Join-Path $dir 'results.json')
'PASS exact formerly failing Desktop CLR scene seed; production solver completed'
