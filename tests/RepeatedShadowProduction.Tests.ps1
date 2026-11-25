param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path (Join-Path $PSScriptRoot 'support/SpellShuffleTestGenerator.cs') -ReferencedAssemblies $refs
$registry=T 'processing.common.BossEncounterRegistry'
$describe=$registry.GetMethod('Describe',[Reflection.BindingFlags]'Static,NonPublic')
$slots=@($registry.GetMethod('Destinations').Invoke($null,@()));$ids=@($slots|ForEach-Object{$_.getOriginalBossId($original)})
$random=0;$direct=0;$identities=0;$redirect=0
foreach($slot in $slots){
 $pool=@($registry.GetMethod('GetRandomPool').Invoke($null,@($slot)))
 if(@($pool|Sort-Object -Unique).Count -ne $pool.Count){throw 'Duplicate candidate weight.'}
 foreach($id in $ids){if($id -notin $pool){continue};$random++
  $binding=$describe.Invoke($null,@($original,$slot,$id,$null))
  if($id -eq $slot.getOriginalBossId($original)){$identities++}
  elseif($binding.Execution.ToString() -in @('Direct','DestinationCopy')){$direct++}else{$redirect++}
 }
}
if($slots.Count -ne 38 -or $random -ne 1120 -or $direct -ne 1064 -or $identities -ne 38 -or $redirect -ne 18){throw "Unexpected production totals: $random/$direct/$identities/$redirect"}
'PASS authoritative1120 Random/324 blocked;1064 direct substitutions/38 identities/18 crystal redirects; no duplicate weights.'
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes')
$settings=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opStartingLocation','random'),@('opLogic','restrictive'))){$settings.set($p[0],$p[1])}
$hashes=@()
foreach($seed in @('Accepted-Shadow-Public-2026-A','Accepted-Shadow-Public-2026-B','Accepted-Shadow-Public-2026-A')){
 $g=[SpellShuffleTestGenerator]::new();$r=[byte[]]$padded.Clone()
 if(-not $g.generate($padded,$r,$seed,$settings)){throw 'Ordinary Random generation failed.'}
 [void][SpellShuffleTestGenerator]::Validate($settings,$g.LastContext)
 if([SoMRandomizer.processing.common.ReusableSlimeArena]::Multiple($g.LastContext,0x7C)){throw 'Unaccepted repeated Dread escaped its gate.'}
 $hashes+=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($r))
}
if($hashes[0] -ne $hashes[2]){throw 'Ordinary Random generation is nondeterministic.'}
'PASS two unplanned Random seeds; deterministic repeat and Random Starting Location/progression validation; repeated Dread remains gated. No ROMs written.'
