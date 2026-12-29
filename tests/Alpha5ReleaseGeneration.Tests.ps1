param(
 [Parameter(Mandatory)][string]$AssemblyPath,
 [Parameter(Mandatory)][string]$OutputPath,
 [Parameter(Mandatory)][string]$BaseRom,
 [switch]$Baseline,
 [switch]$Development
)
$ErrorActionPreference='Stop'
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll' | ForEach-Object FullName)+@($assembly.Location)
Add-Type -ReferencedAssemblies $refs -TypeDefinition @"
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.openworld;
public sealed class ReleaseGenerationProbe : OpenWorldGenerator {
 public RandoContext Context;
 protected override void generate(byte[] original, byte[] output, string seed, RandoSettings settings, RandoContext context) {
  Context = context;
  base.generate(original, output, seed, settings, context);
 }
}
"@
$original=[IO.File]::ReadAllBytes((Resolve-Path $BaseRom).Path)
$out=[IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputPath)).FullName
[Environment]::CurrentDirectory=$out
function Generate([string]$Name,[string]$Options) {
 $common=[SoMRandomizer.config.settings.CommonSettings]::new()
 $settings=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
 $common.set('mode','open')
 $common.set('version','1.49')
 foreach($piece in $Options.Split(' ')){ $p=$piece.Split('=',2);$settings.set($p[0],$p[1]) }
 $rom=[byte[]]::new(0x400000); $original.CopyTo($rom,0)
 $gen=[ReleaseGenerationProbe]::new()
 if (!$gen.generate($original,$rom,'CraftAudit-MasterAny',$settings)) { throw ("Generation failed: $Name " + ((Get-Content (Join-Path $out "log_CraftAudit-MasterAny.txt") -Tail 16) -join "`n")) }
 [IO.File]::WriteAllBytes((Join-Path $out "$Name.sfc"),$rom)
 "PASS $Name $( (Get-FileHash (Join-Path $out "$Name.sfc")).Hash )" | Write-Host
 return @{Rom=$rom;Context=$gen.Context}
}
$base='opLogic=restrictive opStartGold=1000 opCharacters=startboth opGoal=vshort opFlammieDrumInLogic=yes opBosses=vanilla'
$default=Generate 'OffDefault' $base
if ($Baseline) {return}
if ($Development) {
 $base = $base.Replace('opGoal=vshort','opGoal=weaponMaster')
 $one=Generate 'WeaponMaster' "$base weaponCrafting=yes opWeaponOrbShuffle=full"
 $two=Generate 'Mandatory' 'weaponCrafting=yes opGoal=mtr opNumSeeds=7 opMtrMandatoryMode=random opMtrMandatoryCount=all opWeaponOrbShuffle=full opBosses=swap spellShuffle=party spellRemoval=percentage'
 foreach($run in @($one,$two)) {
  if($run.Context.workingData.getInt('craftingCrystalPhase1RosterCount') -lt 1){throw 'Missing production roster'}
 }
 return
}
$on=Generate 'OnDefault' "$base weaponCrafting=yes"
$repeat=Generate 'OnRepeat' "$base weaponCrafting=yes"
if (![Linq.Enumerable]::SequenceEqual[byte]($on.Rom,$repeat.Rom)){throw 'Production Crafting generation is nondeterministic'}
$full=Generate 'OffFull' "$base opWeaponOrbShuffle=full"
$both=Generate 'OnFull' 'weaponCrafting=yes opWeaponOrbShuffle=full opGoal=mtr opNumSeeds=5 opBosses=swap opLogic=restrictive'
$random=Generate 'OnRandom' "$($base.Replace('opBosses=vanilla','opBosses=random')) weaponCrafting=yes opWeaponOrbShuffle=full"
$planned=Generate 'OnPlando' "$base weaponCrafting=yes opWeaponOrbShuffle=full plandoSettings=p_Luka-2:Nothing;"
if ($planned.Context.workingData.get('craftingCrystalPhase1Roster').Split(',') -contains '132/01'){throw 'Pinned Nothing was converted'}
foreach($run in @($on,$both,$planned)) {
 $roster=$run.Context.workingData.get('craftingCrystalPhase1Roster')
 $count=$run.Context.workingData.getInt('craftingCrystalPhase1RosterCount')
 if($count -lt 1 -or $count -ne $roster.Split(',').Count){throw 'Invalid production crystal roster'}
 $addr=$run.Context.workingData.getInt('weaponCraftingCrystalClaim0')
 if ($addr -le 0){throw 'No claim hook'}
 "PASS production roster ($count) $roster"
}
$ids=@(0x112,0x16E,0x1B9,0x2CA,0x1E2,0x20C,0x251,0x66D,0x4B8,0x2A1,0x553,0x559,0x527,0x52F,0x36A,0x5A5,0x381,0x282,0x544,0x5A2,0x59B,0x4B4,0x4A2,0x4CA,0x233,0x4A4,0x5EF,0x237,0x5F3,0x5F1,0x5F7,0x5ED,0x5F5)
$native=@(1,5,3,7,6,5,6,6,7,4,4,6,0,7,7,5,5,1,7,6,4,3,4,5,0,3,5,2,0,7,6,2,1)
$assigned=$full.Context.workingData.getIntArray('openWorldBossOrbDestinations')
if ($assigned.Count -ne 33 -or -not [Linq.Enumerable]::SequenceEqual[int]([int[]]($native | Sort-Object),[int[]]($assigned | Sort-Object))) {throw 'Orb counts changed'}
$changed=0;$swordMoved=$false
for($i=0;$i -lt 33;$i++) {
 $script=$full.Context.replacementEvents[$ids[$i]].ToArray()
 $old=if($default.Context.replacementEvents.ContainsKey($ids[$i])){$default.Context.replacementEvents[$ids[$i]].ToArray()}else{[SoMRandomizer.processing.common.VanillaEventUtil]::getVanillaEvent($original,$ids[$i]).ToArray()}
 $slots=@(0..($old.Count-2) | Where-Object { $old[$_] -eq 0x25 -and $old[$_+1] -eq $native[$i] })
 if($slots.Count -ne 1 -or $script[$slots[0]+1] -ne $assigned[$i]){throw "Orb event $i mismatch"}
 if($native[$i] -ne $assigned[$i]){
  $changed++
  if($native[$i] -eq 1){$swordMoved=$true}
 }
 $old[$slots[0]+1]=[byte]$assigned[$i]
 if(-not [Linq.Enumerable]::SequenceEqual[byte]([byte[]]$old,[byte[]]$script)){throw 'Destination event changed outside orb callback'}
}
if(!$swordMoved -or !$changed){throw 'Native Sword slots were not shuffled'}
$nonOrb=$default.Context.replacementEvents.Keys | Where-Object { $_ -notin $ids }
foreach($id in $nonOrb){
 if(!$full.Context.replacementEvents.ContainsKey($id) -or
    -not [Linq.Enumerable]::SequenceEqual[byte]($default.Context.replacementEvents[$id],$full.Context.replacementEvents[$id])) {
  throw "Non-orb event changed: $id"
 }
}
'PASS 33 destination-owned callbacks, Sword Orb movement, exact totals and ordinary event stability'
$indexes=$on.Context.eventHackMgr.GetType().GetField('indexesByName',[Reflection.BindingFlags]'Instance,NonPublic').GetValue($on.Context.eventHackMgr)
'PASS first native claim command ' + $indexes['Crafting Crystal 0']
'ROMSET complete'

