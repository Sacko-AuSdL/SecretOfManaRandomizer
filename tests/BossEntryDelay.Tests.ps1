param([string]$AssemblyPath=(Join-Path $PSScriptRoot '../.codex-build/entry-delay-20261123/bin-debug/SoMRandomizer.exe'),[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',[string]$Label='After',[switch]$Before,[switch]$EmitFixtures,[string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/entry-delay-20261123'),[string]$AcceptedRoot=(Join-Path $PSScriptRoot '../.codex-build'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory((Join-Path $root 'fixtures'))
$source=Get-Content (Join-Path $PSScriptRoot 'support/BossEntryDelayChecks.cs') -Raw
if($Before){$source=$source.Substring(0,$source.IndexOf('public static class BossEntryDelayChecks'))}
$temp=Join-Path $root ('fixture-'+$Label+'.cs');[IO.File]::WriteAllText($temp,$source)
Add-Type -Path @($temp,(Join-Path $PSScriptRoot 'support/SpellShuffleTestGenerator.cs'),(Join-Path $PSScriptRoot 'support/SpellShuffleMachine.cs'),(Join-Path $PSScriptRoot 'support/DoppelgangerManualProfile.cs'),(Join-Path $PSScriptRoot 'support/DoppelgangerAutosaveChecks.cs')) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length);$results=@()
foreach($case in @('ice-vampire','ice-tiger','ice-shadows','ship-shadows','ice-triple','native-mantis','unrelated')){
 $common=[SoMRandomizer.config.settings.CommonSettings]::new();foreach($p in @(@('mode','open'),@('version','1.49'),@('testOnly','yes'))){$common.set($p[0],$p[1])}
 $s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
 foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opStartChar','girl'),@('opCharacters','startboth'),@('opStartLevel','20'),@('opDifficulty','easy'),@('spellShuffle','off'),@('opDisableHints','yes'))){$s.set($p[0],$p[1])}
 $pins=Native-Pins
 if($case -in @('ice-vampire','ice-tiger','ice-shadows')){$pins.tripleTonpole='Vampire'}
 if($case -eq 'ice-tiger'){$pins.blueSpike='Mantis-Ant';if(0x6B -in [SoMRandomizer.processing.common.BossEncounterRegistry]::GetRandomPool([SoMRandomizer.processing.common.VanillaBossMaps]::TRIPLE_TONPOLE)){$pins.tripleTonpole='Blue-Spike'}}
 if($case -eq 'ship-shadows'){$pins.mechRider1='Doppelgangers';$pins.doppelgangers='Mantis-Ant'}
 $plan=($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'}) -join ''
 foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plan+='p_(Start-with):'+$item+';'}
 $plan+='p_Triple-Tonpole:Gold-Key;p_Sandship-Captain:Midge-Mallet;';$s.set('plandoSettings',$plan)
 $g=[BossEntryDelayProbeGenerator]::new();$g.Case=$case;$r=[byte[]]$padded.Clone()
 if(-not $g.generate($padded,$r,'Boss-Entry-Control-2026',$s)){throw ('Entry fixture failed: '+$case+' '+$g.Error)}
 [void][SpellShuffleTestGenerator]::Validate($s,$g.LastContext)
 if(-not $Before){[BossEntryDelayChecks]::Run($original,$r,$g.LastContext,($case -in @('ice-vampire','ice-tiger','ice-shadows')))}
 if($case -eq 'ice-vampire'){$referenceVampire=[byte[]]$r.Clone()}
 if(-not $Before -and $case -eq 'ice-tiger'){
  $accepted=[IO.File]::ReadAllBytes((Join-Path $AcceptedRoot 'boss-round1-feedback/roms/BlueSpike-IcePalace-Direct-StageB.sfc'))
  [BossEntryDelayChecks]::Tiger($original,$r,$g.LastContext,$accepted,$referenceVampire)
 }
 $path=Join-Path $root ('fixtures/'+$Label+'-'+$case+'.sfc')
 if($EmitFixtures){if(Test-Path -LiteralPath $path){if(-not(Same ([IO.File]::ReadAllBytes($path)) $r)){throw ('Existing fixture differs: '+$path)}}else{[IO.File]::WriteAllBytes($path,$r)}}
 $row=[ordered]@{Case=$case;Path=$path;SHA256=([BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($r))).Replace('-','');StartupOnly=($case -eq 'ice-shadows');Tick=0;Gate=0}
 if(-not $Before){$row.Tick=$g.LastContext.workingData.getInt('BossEntryDelayTick');$row.Gate=$g.LastContext.workingData.getInt('BossEntryDelayGate')}
 $results+=$row
}
$results|ConvertTo-Json -Depth 4|Set-Content (Join-Path $root ('fixtures-'+$Label+'.json'))
'PASS seven bounded entry fixtures constructed and checked; Ice shadows remain a startup-only test overlay, not a public admission.'
