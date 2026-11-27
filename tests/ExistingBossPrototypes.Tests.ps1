param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'),
 [string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/prototype-finish-20261124'),
 [ValidateSet('Undine','Ice')][string[]]$Cases=@('Undine','Ice'),[switch]$WriteDiagnostics)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$files=@('ExistingBossPrototypeChecks.cs','SpellShuffleTestGenerator.cs','DoppelgangerManualProfile.cs','SpellShuffleMachine.cs','DoppelgangerAutosaveChecks.cs','WallAdmissionChecks.cs','SystematicBossStageBChecks.cs','ArenaSceneGraphics.cs','ArenaScenePipelineChecks.cs','ArenaStaticScene.cs','SandshipTripleTonpoleChecks.cs','DoppelgangerEventMachine.cs')
Add-Type -Path @($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$out=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($out)
foreach($case in $Cases){
 $common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes')
 $s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
 foreach($p in @(@('opBosses','random'),@('opStartChar','girl'),@('opCharacters','startboth'),@('opStartLevel','20'),@('opDifficulty','easy'),@('opStartGold','65535'),@('opGoal','vshort'),@('spellShuffle','off'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'))){$s.set($p[0],$p[1])}
 $pins=Native-Pins
 $pilot=if($case -eq 'Undine'){$pins.tropicallo='Mantis-Ant';$pins.tonpole='Tropicallo';'NativeUndineTropicalloPilot'}else{$pins.doppelgangers='Mantis-Ant';$pins.tripleTonpole='Doppelgangers';'NativeIceShadowsPilot'}
 $plan=($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''
 foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plan+='p_(Start-with):'+$item+';'}
 $plan+=if($case -eq 'Ice'){'p_Triple-Tonpole:Gold-Key;'}else{'p_Undine-1:Gold-Key;p_Undine-2:Midge-Mallet;'};$s.set('plandoSettings',$plan)
 $g=[ExistingBossPrototypeGenerator]::new();$g.Pilot=$pilot;$r=[byte[]]$padded.Clone()
 if(-not $g.generate($padded,$r,('Existing-'+$case+'-2026'),$s)){throw ('Prototype generation failed: '+$case)}
 if($case -eq 'Undine'){[ExistingBossPrototypeChecks]::Undine($padded,$r,$g,[IO.File]::ReadAllBytes((Join-Path $FixtureRoot 'arena-round8/stagea-burrow/Tropicallo-Undine-Direct-StageA.sfc')))}else{[ExistingBossPrototypeChecks]::Ice($padded,$r,$g)}
 $again=[ExistingBossPrototypeGenerator]::new();$again.Pilot=$pilot;$rr=[byte[]]$padded.Clone()
 if(-not $again.generate($padded,$rr,('Existing-'+$case+'-2026'),$s) -or -not (Same $r $rr)){throw 'Gated production path is nondeterministic.'}
 if($WriteDiagnostics){
  $g=[ExistingBossPrototypeGenerator]::new();$g.Pilot=$pilot;$g.Manual=$true;$r=[byte[]]$padded.Clone()
  if(-not $g.generate($padded,$r,('Existing-'+$case+'-2026'),$s)){throw 'Manual access generation failed.'}
  $name=if($case -eq 'Ice'){'Doppelgangers-IcePalace-Native-Completion-Fix2.sfc'}else{'Tropicallo-Undine-Native-Scoped-Brambler-Fix2.sfc'}
  $file=Join-Path $out $name;if(Test-Path -LiteralPath $file){throw 'Refusing to overwrite an existing diagnostic.'}
  [IO.File]::WriteAllBytes($file,$r);Get-FileHash -LiteralPath $file -Algorithm SHA256
 }
}
'PASS requested encounter recipes and deterministic native construction; accepted Undine admission and existing singleton policy retained.'
