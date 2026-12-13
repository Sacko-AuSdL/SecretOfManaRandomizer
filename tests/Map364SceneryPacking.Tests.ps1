param([string]$AssemblyPath='.codex-build/crafting-20261213/bin/SoMRandomizer.exe',[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$ErrorActionPreference='Stop';$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path);$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($a.Location)
Add-Type -Path (Join-Path $PSScriptRoot 'support/SpellShuffleTestGenerator.cs') -ReferencedAssemblies $refs
$native=[IO.File]::ReadAllBytes($SourceRom);$original=[byte[]]::new(0x400000);[Array]::Copy($native,$original,$native.Length)
$hashes=@();foreach($repeat in 0..1){
 $common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
 foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opLogic','restrictive'),@('opFlammieDrumInLogic','yes'),@('opStartingLocation','southtown'),@('cannonTravelRandomization','chaos'),@('freeCannonTravel','on'),@('spellShuffle','off'),@('spellRemoval','percentage'),@('spellRemovalPercent','0'),@('spellRemovalDistribution','random'),@('crystalOrbWeaponBreaking','on'),@('opGPEleRando','yes'),@('opCharacters','startboth'),@('opBoyRole','OGboy'),@('opGirlRole','OGgirl'),@('opSpriteRole','OGsprite'))){$s.set($p[0],$p[1])}
 $g=[SpellShuffleTestGenerator]::new();$output=[byte[]]$original.Clone();if(-not$g.generate($original,$output,'Spell-Removal-Production-20261212-0',$s)){throw 'Original map364 seed failed'}
 if($g.LastContext.bossEncounters.Bindings.Count-ne38){throw 'Boss owners changed'}
 $hashes+=([BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($output))).Replace('-','')
}
if($hashes[0]-ne$hashes[1]){throw 'Scenery fallback changed deterministic generation'}
$dest=[SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations();$allowed=0;foreach($d in $dest){$allowed+=[SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($d).Count};if($dest.Count-ne38-or$allowed-ne1444){throw 'Compatibility pool changed'}
# Exact collision records remain attached to every remapped floor tile.
$scene=[SoMRandomizer.processing.common.NativeSlimeArenaScene]::Create($original,364,3,$false,0,0);$scene.ValidatePixels($original)
$h=[SoMRandomizer.processing.common.VanillaMapUtil]::getObjectOffset($original,364);$first=($original[$h+2]-band63)*384
for($y=0;$y-lt$scene.Height;$y++){for($x=0;$x-lt$scene.Width;$x++){$old=$original[0xB0400+$first+$scene.Bg[$y*$scene.Width+$x]];$id=$scene.Ids[$y*128+$x];for($n=0;$n-lt4;$n++){if($scene.Collisions[$id*4+$n]-ne$original[0xB0000+$old*4+$n]){throw 'Native collision changed'}}}}
if($scene.PaletteCount-gt4){throw 'Scenery exceeds owned palettes'}
'PASS original map364 seed twice, deterministic output, 1444 pools, bounded palettes, native collision and validated scenery pixels. SHA256='+$hashes[0]
