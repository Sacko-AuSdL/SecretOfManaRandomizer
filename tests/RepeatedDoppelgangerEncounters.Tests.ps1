param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/repeat-finish-20261124/shadows'),
 [string]$DiagnosticName='Two-Doppelgangers-Sandship-IcePalace-Independent.sfc',[switch]$WriteRom,[switch]$StartIce)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
$files=@('RepeatedDoppelgangerChecks.cs','SpellShuffleTestGenerator.cs','DoppelgangerManualProfile.cs','SpellShuffleMachine.cs','DoppelgangerAutosaveChecks.cs','WallAdmissionChecks.cs','SystematicBossStageBChecks.cs','ArenaSceneGraphics.cs','ArenaScenePipelineChecks.cs','ArenaStaticScene.cs','SandshipTripleTonpoleChecks.cs','DoppelgangerEventMachine.cs')
Add-Type -Path @($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('version','1.49');$common.set('testOnly','yes')
$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
foreach($p in @(@('opBosses','random'),@('opStartChar','girl'),@('opCharacters','startboth'),@('opStartLevel','20'),@('opDifficulty','easy'),@('opStartGold','65535'),@('opGoal','vshort'),@('spellShuffle','off'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('crystalOrbWeaponBreaking','on'))){$s.set($p[0],$p[1])}
$pins=Native-Pins;$pins.mechRider1='Doppelgangers';$pins.tripleTonpole='Doppelgangers'
$plan=($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''
foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plan+='p_(Start-with):'+$item+';'}
$plan+='p_Sandship-Captain:Gold-Key;p_Triple-Tonpole:Midge-Mallet;p_Doppel:Sea-Hare-Tail;';$s.set('plandoSettings',$plan)
$g=[RepeatedShadowGenerator]::new();$r=[byte[]]$padded.Clone()
if(-not $g.generate($padded,$r,'Repeated-Native-Shadows-2026',$s)){throw ('Generation failed: '+$g.Error)}
[RepeatedDoppelgangerChecks]::Run($padded,$r,$g)
$again=[RepeatedShadowGenerator]::new();$rr=[byte[]]$padded.Clone()
if(-not $again.generate($padded,$rr,'Repeated-Native-Shadows-2026',$s) -or -not (Same $r $rr)){throw 'Repeated shadow construction is nondeterministic.'}
$public=[RepeatedShadowGenerator]::new();$public.Pilot=$false;$rejected=[byte[]]$padded.Clone()
if($public.generate($padded,$rejected,'Repeated-Native-Shadows-2026',$s) -or $public.Error -notmatch 'unique|incompatible'){throw 'Public duplicate policy changed or failed for an unrelated reason.'}
$mixed=[RepeatedShadowGenerator]::new();$mixedRom=[byte[]]$padded.Clone()
$mixedPlan=$plan.Replace('P_mantisAnt:Mantis-Ant;','P_mantisAnt:Lime-Slime;').Replace('P_tropicallo:Tropicallo;','P_tropicallo:Lime-Slime;').Replace('P_tonpole:Tonpole;','P_tonpole:Triple-Tonpole;')
$s.set('plandoSettings',$mixedPlan)
if(-not $mixed.generate($padded,$mixedRom,'Repeated-Shadow-Slime-Triple-Coexistence-2026',$s)){throw ('Coexistence failed: '+$mixed.Error)}
[RepeatedDoppelgangerChecks]::Run($padded,$mixedRom,$mixed)
if(-not [SoMRandomizer.processing.common.ReusableSlimeArena]::Multiple($mixed.LastContext,0x6A) -or [SoMRandomizer.processing.common.NativeTrioPlacements]::Map($mixed.LastContext,0x80) -ne 277){throw 'Coexistence omitted repeated Lime or native Undine Triple.'}
'PASS repeated shadows coexist with two shared Lime instances and native Undine Triple; private event ranges and both native-prefix owners remain independent.'
$s.set('plandoSettings',$plan)
if($WriteRom){
 $g=[RepeatedShadowGenerator]::new();$g.Manual=$true;$g.StartIce=[bool]$StartIce;$r=[byte[]]$padded.Clone()
 if(-not $g.generate($padded,$r,'Repeated-Native-Shadows-2026',$s)){throw ('Manual access generation failed: '+$g.Error)}
 [RepeatedDoppelgangerChecks]::ManualAccess($padded,$r,$g)
 $root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
 if([IO.Path]::GetFileName($DiagnosticName) -ne $DiagnosticName -or [IO.Path]::GetExtension($DiagnosticName) -ne '.sfc'){throw 'DiagnosticName must be a plain .sfc filename.'}
 $file=Join-Path $root $DiagnosticName;if(Test-Path -LiteralPath $file){throw 'Refusing diagnostic overwrite.'}
 [IO.File]::WriteAllBytes($file,$r);Get-FileHash -LiteralPath $file -Algorithm SHA256
}
'PASS bounded native repeat ownership and determinism; public singleton retained. Manual acceptance remains pending.'
