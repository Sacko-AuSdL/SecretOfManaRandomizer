param(
 [Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$OutputRoot='.codex-build/alpha-update4-20261215/verification'
)
$ErrorActionPreference='Stop'
$exe=(Resolve-Path $AssemblyPath).Path
$source=(Resolve-Path $SourceRom).Path
$out=[IO.Path]::GetFullPath($OutputRoot)
[void][IO.Directory]::CreateDirectory($out)
$a=[Reflection.Assembly]::LoadFrom($exe)
Add-Type -AssemblyName System.Windows.Forms
function Check([bool]$v,[string]$m){if(-not $v){throw $m}}
$common=[SoMRandomizer.config.settings.CommonSettings]::new()
$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
Check ($s.get('weaponCrafting')-eq'no' -and $s.get('spellRemoval')-eq'off') 'Opt-in defaults changed'
Check ($s.get('opStartLevel')-eq'1' -and $s.get('opStartGold')-eq'0' -and $s.get('opAllWeaponOrbs')-eq'no') 'Diagnostic supplies in defaults'
Check ([SoMRandomizer.processing.common.RomGenerator]::VERSION_NUMBER-eq'1.49') 'Legacy schema changed'
Check ([SoMRandomizer.processing.common.RomGenerator]::RELEASE_NAME-eq'Alpha 0.1 Update 4') 'Release identity missing'
Check ($a.GetName().Version.ToString()-eq'1.0.0.4') 'Assembly version mismatch'
foreach($type in @('SoMRandomizer.processing.hacks.common.util.WeaponPowerCalculator','SoMRandomizer.processing.hacks.openworld.DoppelgangerDeathLink','SoMRandomizer.processing.common.NativeAffineSlimeScheduler')){
 Check ($null-eq$a.GetType($type)) ('Unreviewed research compiled: '+$type)
}
$dest=[SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations()
$allowed=0
foreach($d in $dest){$pool=[SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($d);Check ($pool.Count-eq38 -and @($pool|Sort-Object -Unique).Count-eq38) ('Incomplete/weighted pool: '+$d.name);$allowed+=$pool.Count}
Check ($dest.Count-eq38 -and $allowed-eq1444) 'Boss compatibility changed'
# Actual UI serializer/import, including the explicit retired-Swap error.
$roundTrips=0
foreach($key in @('opStartingLocation','opBosses','spellShuffle','spellRemoval','weaponCrafting','crystalOrbWeaponBreaking')){
 foreach($value in $s.getOptionsValues($key)){
  $c1=[SoMRandomizer.config.settings.CommonSettings]::new();$c2=[SoMRandomizer.config.settings.CommonSettings]::new()
  $s1=[SoMRandomizer.config.settings.OpenWorldSettings]::new($c1);$s2=[SoMRandomizer.config.settings.OpenWorldSettings]::new($c2)
  $m1=[SoMRandomizer.config.ui.UiOptionsManager]::new();$m2=[SoMRandomizer.config.ui.UiOptionsManager]::new()
  $b1=[Windows.Forms.ComboBox]::new();$b2=[Windows.Forms.ComboBox]::new()
  try{
   foreach($label in $s1.getDisplayValues($key)){[void]$b1.Items.Add($label);[void]$b2.Items.Add($label)}
   $m1.addComboBox($b1,$key,$s1);$m2.addComboBox($b2,$key,$s2)
   $b1.SelectedIndex=$s1.getIndex($key,$value)
   $text=$m1.getOptionsString();$m2.setOptions($text)
   Check ($s2.get($key)-eq$value) ('UI round trip: '+$key+'='+$value)
   $m2.setOptions('version=1.49 '+$key+'='+$value)
   Check ($s2.get($key)-eq$value) ('Legacy options import: '+$key)
   if($key-eq'opBosses'){
    $rejected=$false
    try{$m2.setOptions('version=1.49 opBosses=swap')}catch{$rejected=$_.Exception.InnerException.valueError.Contains('Pairwise Swap has been removed')}
    Check $rejected 'Retired Swap silently accepted'
   }
   $roundTrips++
  }finally{$b1.Dispose();$b2.Dispose()}
 }
}
"PASS release identity/defaults; $allowed unique Random/Plando pair eligibility; $roundTrips UI/legacy round trips; retired Swap explicitly rejected"
$cases=@(
 @{Name='default';Options='version=1.49 mode=open'},
 @{Name='legacy';Options='version=1.49 mode=open opGoal=vshort opBosses=vanilla opLogic=restrictive opFlammieDrumInLogic=yes weaponUpgradeCosts=reduced'},
 @{Name='combined';Options='version=1.49 mode=open opGoal=vlong opBosses=random opLogic=restrictive opFlammieDrumInLogic=yes opStartingLocation=southtown cannonTravelRandomization=chaos freeCannonTravel=on opBoyRole=random opGirlRole=random opSpriteRole=random spellShuffle=party spellRemoval=percentage spellRemovalPercent=25 spellRemovalDistribution=balanced weaponCrafting=yes crystalOrbWeaponBreaking=on opGPEleRando=yes'},
 @{Name='alternate';Options='version=1.49 mode=open opGoal=vshort opBosses=random opLogic=restrictive opFlammieDrumInLogic=yes opStartingLocation=random opBoyRole=OGgirl opGirlRole=OGgirl opSpriteRole=OGsprite opCharacters=startboth spellShuffle=perCharacter spellRemoval=fixed spellRemovalAmount=6 spellRemovalDistribution=balanced weaponCrafting=yes crystalOrbWeaponBreaking=weaponOnly'},
 @{Name='plando';Options='version=1.49 mode=open opGoal=vshort opBosses=random opLogic=restrictive opFlammieDrumInLogic=yes opStartingLocation=iceCountry spellShuffle=party spellRemoval=random spellRemovalAmount=6 weaponCrafting=yes crystalOrbWeaponBreaking=on plandoSettings=P_springBeak:Lime-Slime;P_snowDragon:Dread-Slime;P_doomsWall:Triple-Tonpole;P_tripleTonpole:Doppelgangers;P_metalMantis:Dark-Lich;'},
 @{Name='combined-repeat';Seed='combined';Options=$null}
)
$cases[5].Options=$cases[2].Options
$results=@()
foreach($case in $cases){
 $dir=Join-Path $out $case.Name
 Check (-not(Test-Path $dir)) ('Use fresh verification output: '+$dir)
 [void][IO.Directory]::CreateDirectory($dir)
 $seed='Alpha04-20261215-'+$(if($case.Seed){$case.Seed}else{$case.Name})
 $rom=Join-Path $dir 'Verification.sfc'
 $psi=[Diagnostics.ProcessStartInfo]::new($exe)
 $psi.UseShellExecute=$false;$psi.CreateNoWindow=$true;$psi.WorkingDirectory=$dir
 $psi.RedirectStandardOutput=$true;$psi.RedirectStandardError=$true
 $psi.Arguments='srcRom="'+$source+'" dstRom="'+$rom+'" seed="'+$seed+'" options="'+$case.Options+'"'
 $p=[Diagnostics.Process]::Start($psi)
 $stdout=$p.StandardOutput.ReadToEndAsync();$stderr=$p.StandardError.ReadToEndAsync()
 $finished=$false
 foreach($wait in 1..6){if($p.WaitForExit(60000)){$finished=$true;break}}
 if(-not$finished){$p.Kill();throw ('Generation timed out: '+$case.Name)}
 [IO.File]::WriteAllText((Join-Path $dir 'stdout.txt'),$stdout.Result)
 [IO.File]::WriteAllText((Join-Path $dir 'stderr.txt'),$stderr.Result)
 Check ($p.ExitCode-eq0 -and(Test-Path $rom)) ('CLI generation failed: '+$case.Name)
 $log=Get-Content (Join-Path $dir ('log_'+$seed+'.txt')) -Raw
 Check ($log.Contains('Open world generation finished!') -and $log.Contains('Done!')) ('Production logic failed: '+$case.Name)
 Check ($log-notmatch'Short-circuiting open world simulator|TEST_PROFILE|test bootstrap') 'Production solver bypassed'
 $hash=(Get-FileHash $rom -Algorithm SHA256).Hash
 $results+=@{Case=$case.Name;Seed=$seed;Options=$case.Options;SHA256=$hash;Logic='passed';CLIExit=$p.ExitCode}
 ('PASS real production CLI/logic: '+$case.Name)
}
Check ($results[2].SHA256-eq$results[5].SHA256) 'Deterministic production repeat differs'
@{Allowed=$allowed;Blocked=0;SettingsRoundTrips=$roundTrips;Cases=$results;Release='0.1.0-alpha.4'}|ConvertTo-Json -Depth 6|Set-Content (Join-Path $out 'results.json')
'PASS deterministic combined production seed; Random/Plando, crafting/shuffle/removal/Mixed Orbs; no debug-assisted progression'
