param([string]$AssemblyPath,[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',[int[]]$OnlyCases=@(0,1,2,3,4,5))
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path (Join-Path $PSScriptRoot 'support/SpellShuffleTestGenerator.cs') -ReferencedAssemblies $refs
$o=[byte[]]::new(0x400000);[Array]::Copy($original,$o,$original.Length)
$cases=@(
 @{Shuffle='off';Mode='fixed';Amount=42;Dist='random';Orbs='on';Characters='startboth';Roles=@('OGboy','OGgirl','OGsprite');Grand='yes'},
 @{Shuffle='off';Mode='fixed';Amount=42;Dist='balanced';Orbs='off';Characters='startboth';Roles=@('OGboy','OGgirl','OGsprite');Grand='no'},
 @{Shuffle='party';Mode='fixed';Amount=24;Dist='balanced';Orbs='on';Characters='findbothCL';Roles=@('OGgirl','OGgirl','OGsprite');Grand='yes'},
 @{Shuffle='perCharacter';Mode='random';Amount=18;Dist='random';Orbs='off';Characters='none';Roles=@('OGsprite','OGgirl','OGsprite');Grand='yes'},
 @{Shuffle='party';Mode='fixed';Amount=40;Dist='random';Orbs='on';Characters='startboth';Roles=@('OGboy','OGgirl','OGsprite');Grand='yes';Protect=$true},
 @{Shuffle='party';Mode='random';Amount=6;Dist='balanced';Orbs='on';Characters='findbothCL';Roles=@('random','random','random');Grand='yes'},
 @{Shuffle='party';Mode='fixed';Amount=63;Dist='balanced';Orbs='on';Characters='startboth';Roles=@('OGboy','OGgirl','OGsprite');Grand='yes';Protect=$true},
 @{Shuffle='perCharacter';Mode='random';Amount=63;Dist='random';Orbs='on';Characters='startboth';Roles=@('OGsprite','OGboy','OGboy');Grand='yes';Protect=$true},
 @{Shuffle='party';Mode='fixed';Amount=63;Dist='balanced';Orbs='on';Characters='startboth';Roles=@('OGboy','OGboy','OGboy');Grand='yes'},
 @{Shuffle='off';Mode='random';Amount=63;Dist='random';Orbs='on';Characters='startboth';Roles=@('OGboy','OGboy','OGboy');Grand='yes'}
)
$n=0
foreach($case in $cases){
 if($n-notin$OnlyCases){$n++;continue}
 $common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
 foreach($pair in @(@('opBosses','random'),@('opGoal','vshort'),@('opLogic','restrictive'),@('opFlammieDrumInLogic','yes'),@('opStartingLocation','southtown'),@('cannonTravelRandomization','chaos'),@('freeCannonTravel','on'),@('spellShuffle',$case.Shuffle),@('spellRemoval',$case.Mode),@('spellRemovalAmount',[string]$case.Amount),@('spellRemovalDistribution',$case.Dist),@('crystalOrbWeaponBreaking',$case.Orbs),@('opGPEleRando',$case.Grand),@('opCharacters',$case.Characters))){$s.set($pair[0],$pair[1])}
 if($case.Protect){$s.set('spellRemovalManaMagic','no')}
 if($n-eq5){$s.set('opStartChar','random')}
 $s.set('opBoyRole',$case.Roles[0]);$s.set('opGirlRole',$case.Roles[1]);$s.set('opSpriteRole',$case.Roles[2]);$r=[byte[]]$o.Clone();$g=[SpellShuffleTestGenerator]::new();$seed='Spell-Removal-Production-20261212-'+$n
 if(-not$g.generate($o,$r,$seed,$s)){throw (([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general']|ForEach-Object {$_.logMessages}|Select-Object -Last 3)-join ' ')}
 $c=$g.LastContext;$actual=$c.workingData.getInt([SoMRandomizer.processing.openworld.SpellAvailability]::Count)
 $eligible=@([SoMRandomizer.processing.openworld.SpellAvailability]::Entries($c,$true)|Where-Object {$s.getBool('spellRemovalManaMagic')-or-not$_.RequiresManaMagicUnlock}).Count
 $limit=[Math]::Min($case.Amount,$eligible)
 if($case.Mode-eq'fixed'-and$actual-ne$limit){throw 'Fixed count differs from capped eligible amount'}
 if($case.Mode-eq'random'-and(($limit-eq0-and$actual-ne0)-or($limit-gt0-and($actual-lt1-or$actual-gt$limit)))){throw 'Random count outside capped range'}
 $valid=[SoMRandomizer.processing.openworld.SpellShuffleAssignments]::getValidOrbElements($c);$requirements=[SoMRandomizer.processing.hacks.openworld.CrystalOrbRequirements]::getResolvedRequirements($c)
 foreach($entry in [SoMRandomizer.processing.ElementSwaps]::getCrystalOrbElementMap($c).GetEnumerator()){
  if($requirements.ContainsKey($entry.Key)-and$requirements[$entry.Key].Type.ToString()-eq'SpecificWeapon'){continue}
  if($entry.Value-ne255-and$entry.Value-notin$valid){throw 'Generated an unobtainable magic Orb'}
 }
 if($g.LastContext.bossEncounters.Bindings.Count-ne38){throw 'Boss roster changed'}
 if($n-eq2-or$n-eq7){$again=[SpellShuffleTestGenerator]::new();$rr=[byte[]]$o.Clone();if(-not$again.generate($o,$rr,$seed,$s)-or-not(Same $r $rr)){throw 'Seed not deterministic'}}
 "PASS complete restrictive seed $n / $($case.Shuffle): removed=$actual, valid magic families=$($valid.Count), recruitment=$($case.Characters), native boss owners=38"
 $n++
}
