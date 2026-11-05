param(
 [Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc'
)
$ErrorActionPreference='Stop'
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
function T($n){return $a.GetType('SoMRandomizer.'+$n,$true)}
function Assert($b,$s){if(-not $b){throw $s}}
$cp=[CodeDom.Compiler.CompilerParameters]::new();$cp.GenerateInMemory=$true
foreach($r in @($a.Location,'System.dll','System.Core.dll')){[void]$cp.ReferencedAssemblies.Add($r)}
$c=([Microsoft.CSharp.CSharpCodeProvider]::new()).CompileAssemblyFromFile($cp,[string[]]@((Join-Path $PSScriptRoot 'support/BorealIceProductionChecks.cs')))
Assert (-not $c.Errors.HasErrors) ($c.Errors|Out-String)
$gType=$c.CompiledAssembly.GetType('BorealIceProductionGenerator');$check=$c.CompiledAssembly.GetType('BorealIceProductionChecks')
$original=[IO.File]::ReadAllBytes((Resolve-Path $SourceRom).Path);$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
function Generate($mode,$selected,$coexist,$none=$false){
 $common=[Activator]::CreateInstance((T 'config.settings.CommonSettings'));$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes')
 $s=[Activator]::CreateInstance((T 'config.settings.OpenWorldSettings'),[object[]]@($common))
 foreach($v in @(@('opBosses',$mode),@('opShop','no'),@('opDisableHints','yes'),@('opGoal','vshort'),@('opLogic','restrictive'),@('opCharacters','startboth'),@('opStartChar','girl'),@('opFlammieDrumInLogic','no'),@('spellShuffle','off'),@('crystalOrbWeaponBreaking','off'))){$s.set($v[0],$v[1])}
 if($none){$s.set('opEnemies','none')}
 $pins=@{mantisAnt='Mantis-Ant';wallFace='Wall-Face';tropicallo='Tropicallo';minotaur='Minotaur';spikeyTiger='Spikey-Tiger';jabberwocky='Jabberwocky';springBeak='Spring-Beak';frostGigas='Frost-Gigas';snapDragon='Snap-Dragon';mechRider1='Mech-Rider-1';doomsWall="Doom's-Wall";vampire='Vampire';metalMantis='Metal-Mantis';mechRider2='Mech-Rider-2';kilroy='Kilroy';gorgonBull='Gorgon-Bull';borealFace='Mantis-Ant';greatViper='Great-Viper';limeSlime='Lime-Slime';blueSpike='Blue-Spike';hydra='Hydra';watermelon='Watermelon';hexas='Hexas';kettleKin='Kettle-Kin';tonpole='Tonpole';mechRider3='Mech-Rider-3';snowDragon='Snow-Dragon';fireGigas='Fire-Gigas';redDragon='Red-Dragon';axeBeak='Axe-Beak';blueDragon='Blue-Dragon';buffy='Buffy';darkLich='Dark-Lich';dragonWorm='Dragon-Worm';dreadSlime='Dread-Slime';thunderGigas='Thunder-Gigas';tripleTonpole=$(if($selected){'Boreal-Face'}else{'Mantis-Ant'})}
 if((T 'processing.common.VanillaBossMaps').GetField('DOPPELGANGERS')){$pins.doppelgangers='Doppelgangers'}
 if($coexist){$pins.mantisAnt='Triple-Tonpole';$pins.tropicallo='Lime-Slime';$pins.limeSlime='Minotaur';$pins.jabberwocky='Dread-Slime';$pins.dreadSlime='Mantis-Ant';$pins.doomsWall='Mantis-Ant'}
 $s.set('plandoSettings',((@($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join '')+'p_Triple-Tonpole:Gold-Key;'))
 $g=[Activator]::CreateInstance($gType);$rom=[byte[]]$padded.Clone()
 $method=(T 'processing.common.RomGenerator').GetMethod('generate',[type[]]@([byte[]],[byte[]],[string],(T 'config.settings.RandoSettings')))
 Assert ($method.Invoke($g,@($padded,$rom,'BorealIce-Production-2026',$s))) 'Production generation failed.'
 return ,$rom
}
foreach($case in @(@('random',$true,$false,$false),@('swap',$true,$false,$false),@('random',$true,$true,$false),@('random',$true,$true,$true),@('random',$false,$false,$false))){
 $r=Generate $case[0] $case[1] $case[2] $case[3];$check.GetMethod('Run').Invoke($null,@($r,$case[1]))
 $repeat=Generate $case[0] $case[1] $case[2] $case[3]
 Assert ([Linq.Enumerable]::SequenceEqual([byte[]]$r,[byte[]]$repeat)) 'Generation not deterministic.'
 'PASS: '+$case[0]+' selected='+$case[1]+' coexist='+$case[2]+' noEnemies='+$case[3]
}
$slot=(T 'processing.common.VanillaBossMaps').GetField('TRIPLE_TONPOLE').GetValue($null)
$pool=(T 'processing.common.TripleTonpoleBossArenaRedirect').GetMethod('getOpenWorldRandomPool').Invoke($null,@($slot))
Assert (@($pool|Where-Object {$_ -eq 0x68}).Count -eq 1) 'Boreal must appear exactly once in the Ice pool.'
Assert ((T 'processing.common.TripleTonpoleBossArenaRedirect').GetMethod('canSwapInOpenWorld').Invoke($null,@($slot,[byte]0x68))) 'Boreal Swap admission missing.'
# Prepare must reject duplicate ownership before the late writer can run.
$assign=[Collections.Generic.Dictionary[SoMRandomizer.processing.common.VanillaBossMaps+VanillaBossMap,byte]]::new()
foreach($s in (T 'processing.common.VanillaBossMaps').GetField('BY_VANILLA_BOSS_ID').GetValue($null).Values){$assign[$s]=$s.getOriginalBossId($original)}
if((T 'processing.common.VanillaBossMaps').GetField('DOPPELGANGERS')){$s=(T 'processing.common.VanillaBossMaps').GetField('DOPPELGANGERS').GetValue($null);$assign[$s]=0x81}
$assign[$slot]=0x68;$ctx=[Activator]::CreateInstance((T 'processing.common.RandoContext'));$rejected=$false
try{[void](T 'processing.common.AcceptedDirectBossPlacements').GetMethod('Prepare',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,@($ctx,$assign))}catch{$rejected=$_.Exception.ToString().Contains('exclusive global')}
Assert $rejected 'Duplicate Boreal coordinate ownership accepted.'
'PASS: focused Boreal production validation; no ROM files emitted.'
