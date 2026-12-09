param([string]$AssemblyPath,[switch]$Sandship)
$ErrorActionPreference='Stop'
$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc'
. tests/support/BossArenaStage1.ps1
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path tests/support/SpellShuffleTestGenerator.cs -ReferencedAssemblies $refs
$orig=[byte[]]::new(0x400000);[Array]::Copy($original,$orig,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('spellShuffle','party'),@('crystalOrbWeaponBreaking','on'))){$s.set($p[0],$p[1])}
$pins=Native-Pins;$owners=0
foreach($slot in [SoMRandomizer.processing.common.BossEncounterRegistry]::Destinations()){
 if([SoMRandomizer.processing.common.NativeSlimeArenaRendering]::Supports($slot.originalMapNum,0x73)){
 $key=@($pins.Keys|Where-Object {($pins[$_]-replace '-',' ')-eq$slot.name})[0];if(-not$key){throw "Unknown key $($slot.name)"};$pins[$key]='Snow-Dragon';$owners++
 }}
# Exercise both existing bounded prefix owners alongside all native BG2 owners.
$pins['doppelgangers']='Doppelgangers';$owners--;$pins['mechRider1']='Doppelgangers';$pins['tripleTonpole']='Doppelgangers'
if($Sandship){$pins['mechRider1']='Red-Dragon';$owners++}
$s.set('plandoSettings',(($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''))
$hashes=@();$extent=0
for($i=0;$i-lt2;$i++){
 $g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$orig.Clone();if(-not$g.generate($orig,$r,'BG2-Max-Coexistence-20261209',$s)){$detail=([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general'] | Where-Object {$_ -is [SoMRandomizer.logging.DebugLogger]} | ForEach-Object {$_.logMessages} | Select-Object -Last 12) -join [Environment]::NewLine;throw ('Max coexistence generation failed: '+$detail)}
 [void][SpellShuffleTestGenerator]::Validate($s,$g.LastContext)
 if($g.LastContext.workingOffset-ge$r.Length){throw 'ROM allocation exceeded'};$extent=$g.LastContext.workingOffset
 $hashes+=([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($r)))
}
if($hashes[0]-ne$hashes[1]){throw 'Max coexistence non-deterministic'}
"PASS $owners simultaneous native BG2 owners, bounded Doppelganger prefix owners, Party Shuffle/Mixed Orbs, progression and deterministic generation; ROM extent=$($extent.ToString('X6'))/400000"
