param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',[string[]]$Cases=@('Metal','Dread','Both','DualDoom'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$cp=[CodeDom.Compiler.CompilerParameters]::new();$cp.GenerateInMemory=$true
foreach($ref in @($assembly.Location,'System.dll','System.Core.dll')){[void]$cp.ReferencedAssemblies.Add($ref)}
$files=@('WallAdmissionChecks.cs','SystematicBossStageBChecks.cs','ArenaSceneGraphics.cs','ArenaScenePipelineChecks.cs','ArenaStaticScene.cs','SpellShuffleMachine.cs','SandshipTripleTonpoleChecks.cs','DoppelgangerAutosaveChecks.cs','DoppelgangerEventMachine.cs')
$build=([Microsoft.CSharp.CSharpCodeProvider]::new()).CompileAssemblyFromFile($cp,[string[]]@($files|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}))
Assert-True (-not $build.Errors.HasErrors) ($build.Errors|Out-String)
$generator=$build.CompiledAssembly.GetType('WallAdmissionGenerator');$checks=$build.CompiledAssembly.GetType('WallAdmissionChecks')
$padded=[byte[]]::new(0x400000);[Array]::Copy($original,$padded,$original.Length)
$invoke=(T processing.common.RomGenerator).GetMethod('generate',[type[]]@([byte[]],[byte[]],[string],(T config.settings.RandoSettings)))
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../.codex-build/accepted-fixes-20261123'))
foreach($case in $Cases){foreach($flammie in @('yes','no')){
 $common=[Activator]::CreateInstance((T config.settings.CommonSettings));foreach($p in @(@('mode','open'),@('version','1.49'),@('testOnly','yes'))){$common.set($p[0],$p[1])}
 $s=[Activator]::CreateInstance((T config.settings.OpenWorldSettings),[object[]]@($common))
 foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opStartChar','girl'),@('opCharacters','startboth'),@('opStartLevel','20'),@('opDifficulty','easy'),@('opDisableHints','yes'),@('spellShuffle','off'),@('opFlammieDrumInLogic',$flammie))){$s.set($p[0],$p[1])}
 $pins=Native-Pins
 if($case -ne 'Dread'){$pins.metalMantis="Doom's-Wall";$pins.doomsWall='Mantis-Ant'}
 if($case -in @('Dread','Both')){$pins.dreadSlime='Wall-Face';$pins.wallFace='Mantis-Ant'}
 if($case -eq 'DualDoom'){$pins.limeSlime="Doom's-Wall"}
 $map=if($case -eq 'Dread'){488}else{377}
 $plan=($pins.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$pins[$_]+';'})-join ''
 $plan+=if($map -eq 488){'p_Dread-Slime:Gold-Key;'}else{'p_NTC-Metal-Mantis:Gold-Key;'}
 $s.set('plandoSettings',$plan);$seed='Accepted-Wall-'+$case+'-2026'
 $g=[Activator]::CreateInstance($generator);[byte[]]$r=$padded.Clone()
 Assert-True ($invoke.Invoke($g,[object[]]@($padded,$r,$seed,$s))) ('Production generation failed: '+$generator.GetField('Error').GetValue($null))
 $accepted=if($map -eq 377){'.codex-build/rendering-fix3/roms/DoomsWall-MetalMantis-Fix3.sfc'}else{'.codex-build/wall-expansion/roms/WallFace-NativeDread-Direct-StageA.sfc'}
 try{$checks.GetMethod('Run').Invoke($null,@($padded,$r,$map,[IO.File]::ReadAllBytes((Resolve-Path $accepted)),($case -eq 'DualDoom')))}catch{Write-Output $_.Exception.InnerException.ToString();throw}
 if($case -eq 'Metal' -and $flammie -eq 'yes'){
  $first=Hash $r;$again=[Activator]::CreateInstance($generator);[byte[]]$repeat=$padded.Clone();Assert-True ($invoke.Invoke($again,[object[]]@($padded,$repeat,$seed,$s))) 'Repeat generation failed';Assert-True ($first -eq (Hash $repeat)) 'Wall production is nondeterministic'
 }
 'PASS '+$case+' FlammieInLogic='+$flammie
}}
$duplicate=Native-Pins;$duplicate.dreadSlime='Wall-Face'
$s.set('plandoSettings',(($duplicate.Keys|Sort-Object|ForEach-Object{'P_'+$_+':'+$duplicate[$_]+';'})-join ''))
$g=[Activator]::CreateInstance($generator);[byte[]]$invalid=$padded.Clone()
Assert-True (-not $invoke.Invoke($g,[object[]]@($padded,$invalid,'Reject-Shared-WallFace-Threshold',$s))) 'Duplicate global Wall Face threshold owner was allowed'
Assert-True ($generator.GetField('Error').GetValue($null).Contains('singleton threshold owner')) 'Duplicate rejected for an unrelated reason'
'PASS unsafe duplicate Wall Face plando rejected; existing Random singleton selection unchanged.'
'PASS bounded accepted-wall production, opposite Flammie policies, deterministic generation and shared-hook coexistence; no new manual acceptance claimed.'
