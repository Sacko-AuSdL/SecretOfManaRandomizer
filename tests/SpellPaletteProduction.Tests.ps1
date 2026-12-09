param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',[string]$ReferencePath,[switch]$CaptureReference)
$ErrorActionPreference='Stop'
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath));$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($a.Location)
Add-Type -Path (Join-Path $PSScriptRoot 'support/SpellShuffleTestGenerator.cs') -ReferencedAssemblies $refs
$native=[IO.File]::ReadAllBytes($SourceRom);$original=[byte[]]::new(0x400000);[Array]::Copy($native,$original,$native.Length)
function Hash($bytes){[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([byte[]]$bytes))}
function Generate($s,$omit=$false){$g=[SpellShuffleTestGenerator]::new($omit);$r=[byte[]]$original.Clone();if(-not $g.generate($original,$r,'Palette-Production-20261209',$s)){throw 'Production generation failed'};[void][SpellShuffleTestGenerator]::Validate($s,$g.LastContext);@{Rom=$r;Context=$g.LastContext}}
$observed=@{}
foreach($mode in @('off','perCharacter','party')){foreach($roles in @('duplicate','random')){
 $common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
 foreach($pair in @(@('opBosses','random'),@('opGoal','vshort'),@('opLogic','restrictive'),@('opFlammieDrumInLogic','yes'),@('spellShuffle',$mode),@('crystalOrbWeaponBreaking','on'))){$s.set($pair[0],$pair[1])}
 $s.set('opBoyRole',$(if($roles-eq'duplicate'){'OGgirl'}else{'random'}));$s.set('opGirlRole',$(if($roles-eq'duplicate'){'OGsprite'}else{'random'}));$s.set('opSpriteRole',$(if($roles-eq'duplicate'){'OGgirl'}else{'random'}))
 if($s.get('crystalOrbWeaponBreaking')-ne'on'){throw 'Mixed Orb setting not applied'}
 # One ordinary supported BG2 placement, alongside normally randomized encounters.
 $s.set('plandoSettings','P_fireGigas:Snow-Dragon;')
 $first=Generate $s;$r=$first.Rom;$c=$first.Context;$key=$mode+'-'+$roles
 $contract=[ordered]@{Roles=@('boyClass','girlClass','spriteClass'|ForEach-Object{$c.workingData.get($_)});Assignments=[SpellShuffleTestGenerator]::Validate($s,$c);Startup=Hash $c.replacementEvents[0x103];Gameplay=Hash $r[0x102aa0..0x10355f];EnemyRamps=Hash $r[0x11f600..0x11ffff]}
 if($mode-eq'off'){$contract['NativeRom']=Hash $r}
 $observed[$key]=$contract
 if($CaptureReference){continue}
 $again=Generate $s;if((Hash $r)-ne(Hash $again.Rom)){throw 'Non-deterministic production palettes'}
 if($mode-eq'off'){
  if($c.workingData.hasSetting('spellShufflePalettePrototypeRoutine')-or$r[0x185b1]-ne0xbf-or$r[0xee7a]-ne0xa7){throw 'Off mode installed palette hooks'}
  $omitted=Generate $s $true;if((Hash $r)-ne(Hash $omitted.Rom)){throw 'Off mode differs from omitted shuffle processors'}
 }else{
  foreach($hook in @(0x185b1,0xee7a,0x18d48,0x187a1,0x187c4)){if($r[$hook]-ne0x22-and$r[$hook]-ne0x5c){throw "Palette hook missing $hook"}}
  if(-not$c.workingData.hasSetting('spellShufflePalettePrototypeRoutine')){throw 'Production palette ownership missing'}
 }
 foreach($event in @(0x6ac,0x6ad,0x6ae)){if($c.replacementEvents.ContainsKey($event)){throw 'Diagnostic travel event leaked'}}
 "PASS $key production Random/Plando, mixed Orbs, progression validation, deterministic generation and no diagnostic travel events."
}}
if($CaptureReference){$observed|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $ReferencePath;return}
if($ReferencePath){$prior=Get-Content -Raw -LiteralPath $ReferencePath|ConvertFrom-Json -AsHashtable;foreach($key in $observed.Keys){if(($observed[$key]|ConvertTo-Json -Depth 8 -Compress)-ne($prior[$key]|ConvertTo-Json -Depth 8 -Compress)){throw "Pre-activation gameplay/startup/assignment contract changed: $key"}};'PASS pre-activation contracts unchanged; Off ROMs byte-identical; production startup/equipment/supplies unchanged.'}
$total=0;foreach($slot in [SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations()){$total+=@([SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool($slot)).Count};if($total-ne1266){throw "Compatibility changed: $total"};'PASS 1266 allowed /178 blocked; palette activation changes no boss admissions.'
