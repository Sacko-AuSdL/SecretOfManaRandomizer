param([string]$AssemblyPath='.codex-build/crafting-production-20261214/bin/SoMRandomizer.exe',[switch]$Baseline)
$ErrorActionPreference='Stop';New-Item -ItemType Directory -Path .codex-build/crafting-production-20261214 -Force|Out-Null;$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path);$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($a.Location)
Add-Type -Path tests/support/WeaponCraftingProductionGenerator.cs -ReferencedAssemblies $refs
$native=[IO.File]::ReadAllBytes('D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc');$o=[byte[]]::new(0x400000);[Array]::Copy($native,$o,$native.Length)
function Make-Settings([int]$Case,[bool]$Enabled){
 $common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
 foreach($pair in @(@('opBosses','random'),@('opGoal','vshort'),@('opLogic','restrictive'),@('opFlammieDrumInLogic','yes'),@('opStartingLocation','southtown'),@('cannonTravelRandomization','chaos'),@('freeCannonTravel','on'),@('crystalOrbWeaponBreaking','on'),@('opGPEleRando','yes'),@('opCharacters','startboth'))){$s.set($pair[0],$pair[1])}
 $s.set('spellShuffle',@('off','party','perCharacter')[$Case]);$s.set('spellRemoval','percentage');$s.set('spellRemovalPercent',@('0','50','100')[$Case]);$s.set('spellRemovalDistribution','balanced')
 if($Case-eq0){$s.set('spellRemovalDistribution','random')};if($Case-eq2){$s.set('crystalOrbWeaponBreaking','weaponOnly');$s.set('opWeapons','no')}
 $roles=@('OGboy','OGgirl','OGsprite');if($Case-eq1){$roles=@('random','random','random')};if($Case-eq2){$roles=@('OGgirl','OGgirl','OGsprite')}
 $s.set('opBoyRole',$roles[0]);$s.set('opGirlRole',$roles[1]);$s.set('opSpriteRole',$roles[2])
 if($s.hasSetting('weaponCrafting')){$s.set('weaponCrafting',$(if($Enabled){'yes'}else{'no'}))}elseif($Enabled){throw 'Production crafting setting missing'}
 return $s
}
function Generate([int]$Case,[bool]$Enabled){
 $s=Make-Settings $Case $Enabled;$g=[WeaponCraftingProductionGenerator]::new();$r=[byte[]]$o.Clone();$seed=if($Case-eq0){'Spell-Removal-Production-20261212-0'}else{'Weapon-Crafting-Production-20261214-'+$Case}
 if(-not$g.generate($o,$r,$seed,$s)){throw (([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general'].logMessages|Select-Object -Last 3)-join ' ')}
 $c=$g.Context;if($c.bossEncounters.Bindings.Count-ne38){throw 'Production encounter ownership changed'}
 if($c.workingData.keysStartingWith('craftingDiagnostic').Count-ne0){throw 'Diagnostic patches entered production'}
 if($s.getInt('opStartLevel')-ne1-or$s.getInt('opStartGold')-ne0){throw 'Diagnostic supplies entered settings'}
 $installed=$c.workingData.hasSetting('weaponCraftingInstalled');if($installed-ne$Enabled){throw 'Production crafting gate differs from effective setting'}
 if($Enabled){if($c.workingData.getIntArray('weaponCraftingEvents').Count-ne5){throw 'Native Watts events missing'};if($c.replacementEvents[0x1B7].Count-lt20){throw 'Workshop menu missing'}}
 [pscustomobject]@{Case=$Case;Enabled=$Enabled;Hash=([BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($r))).Replace('-','');Installed=$installed;Owners=$c.bossEncounters.Bindings.Count}
}
$off=@();foreach($case in 0..1){$off+=Generate $case $false}
if($Baseline){$off|ConvertTo-Json|Set-Content .codex-build/crafting-production-20261214/off-baseline.json;'PASS captured two actual production Off baselines';exit}
$baselineData=Get-Content (Join-Path $PSScriptRoot "WeaponCraftingProductionBaseline.json") -Raw|ConvertFrom-Json
for($i=0;$i-lt2;$i++){if($off[$i].Hash-ne$baselineData[$i].Hash){throw 'Crafting Off changed production ROM bytes'}}
$on=@();foreach($case in 0..2){$on+=Generate $case $true};$repeat=Generate 1 $true;if($repeat.Hash-ne$on[1].Hash){throw 'Crafting On generation not deterministic'}
$allowed=0;$dest=[SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations();foreach($d in $dest){$allowed+=[SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($d).Count};if($dest.Count-ne38-or$allowed-ne1444){throw 'Boss compatibility changed'}
@{Off=$off;On=$on;Repeat=$repeat;Allowed=$allowed}|ConvertTo-Json -Depth 5|Set-Content .codex-build/crafting-production-20261214/generation-results.json
'PASS production: 2 Off ROMs byte-identical to pre-integration baseline; 3 On Shuffle/Removal/normal-random-duplicate-role seeds; deterministic repeat; 38 native owners; no diagnostic supplies; 1444 allowed pairs'
