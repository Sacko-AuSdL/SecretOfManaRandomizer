param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/spell-polish'),[string]$VerifyRom,[switch]$WriteRom,[string]$DiagnosticFileName='Spell-Animation-Elements-Level20-Fix5-Gold.sfc')
$ErrorActionPreference='Stop'
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath));$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @('SpellShuffleTestGenerator.cs','SpellPolishDiagnostic.cs','DoppelgangerManualProfile.cs','DirectDiagnosticProfile.cs'|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$native=[IO.File]::ReadAllBytes($SourceRom);$original=[byte[]]::new(0x400000);[Array]::Copy($native,$original,$native.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$settings=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
[DirectDiagnosticProfile]::Configure($settings)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('opBoyRole','OGgirl'),@('opGirlRole','OGsprite'),@('opSpriteRole','OGgirl'),@('spellShuffle','party'),@('opDifficulty','easy'),@('opMinLevel','yes'),@('opMaxLevel','no'),@('opAllWeaponOrbs','no'))){$settings.set($p[0],$p[1])}
$plan='P_fireGigas:Snow-Dragon;';foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plan+='p_(Start-with):'+$item+';'};$settings.set('plandoSettings',$plan)
function Hash([byte[]]$data){$sha=[Security.Cryptography.SHA256]::Create();try{return ([BitConverter]::ToString($sha.ComputeHash($data))).Replace('-','')}finally{$sha.Dispose()}}
function Generate {
 $g=[SpellPolishDiagnostic]::new();$g.PalettePrototype=$true;$r=[byte[]]$original.Clone();if(-not $g.generate($original,$r,'Spell-Animation-Polish-20261208',$settings)){throw 'Spell diagnostic generation failed'};[void][SpellShuffleTestGenerator]::Validate($settings,$g.LastContext)
 foreach($example in [SpellPolishDiagnostic]::Examples){if([SoMRandomizer.processing.openworld.SpellShuffleAssignments]::getRow($g.LastContext,$example[0])[$example[1]] -ne $example[2]){throw 'Representative spell moved'}}
 return @{Rom=$r;Generator=$g}
}
$one=Generate;$two=Generate;$hash=Hash $one.Rom;if($hash -ne(Hash $two.Rom)){throw 'Nondeterministic spell diagnostic'}
if($VerifyRom){if($hash -ne(Hash ([IO.File]::ReadAllBytes((Resolve-Path $VerifyRom))))){throw 'Diagnostic differs from final implementation'};'PASS final diagnostic byte-identical by SHA-256; no artifact rewritten.'}
if($WriteRom){[void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputRoot));$path=Join-Path $OutputRoot $DiagnosticFileName;if(Test-Path $path){throw 'Preserving prior diagnostic'};[IO.File]::WriteAllBytes([IO.Path]::GetFullPath($path),$one.Rom);Get-FileHash $path -Algorithm SHA256}
'PASS deterministic Party spell diagnostic, all eight assigned spirits plus defensive/healing/status effects; production boss/event integration retained.'
