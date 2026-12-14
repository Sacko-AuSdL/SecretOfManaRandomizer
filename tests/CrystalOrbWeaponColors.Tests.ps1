param([string]$AssemblyPath='.codex-build/orb-weapon-colors-20261214/bin/SoMRandomizer.exe',[string]$OutputRom='.codex-build/orb-weapon-colors-20261214/Crystal-Orb-Weapon-Colors-Level20-Prototype1.sfc',[switch]$NoColors,[switch]$WriteRom,[string]$ArtifactDirectory='.codex-build/orb-weapon-colors-20261214/recheck')
$ErrorActionPreference='Stop';$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path);$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($a.Location)
Add-Type -Path @('SpellShuffleTestGenerator.cs','CrystalOrbWeaponColorDiagnostic.cs','DoppelgangerManualProfile.cs','DirectDiagnosticProfile.cs'|ForEach-Object{Join-Path (Join-Path $PSScriptRoot 'support') $_}) -ReferencedAssemblies $refs
$native=[IO.File]::ReadAllBytes('D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc');$o=[byte[]]::new(0x400000);[Array]::Copy($native,$o,$native.Length)
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$common.set('mode','open');$common.set('testOnly','yes');$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common);[DirectDiagnosticProfile]::Configure($s)
foreach($p in @(@('opBosses','random'),@('opGoal','vshort'),@('opFlammieDrumInLogic','yes'),@('opDisableHints','yes'),@('spellShuffle','party'),@('weaponCrafting','yes'),@('spellRemoval','percentage'),@('spellRemovalPercent','25'),@('crystalOrbWeaponBreaking','on'),@('opGPEleRando','yes'))){$s.set($p[0],$p[1])}
$plan='';foreach($item in @('Glove','Sword','Axe','Spear','Whip','Bow','Boomerang','Javelin','Undine','Gnome','Sylphid','Salamando','Lumina','Shade','Luna','Dryad','Flammie-Drum')){$plan+='p_(Start-with):'+$item+';'};$s.set('plandoSettings',$plan)
$g=[CrystalOrbWeaponColorDiagnostic]::new();$g.Colors=-not$NoColors;$r=[byte[]]$o.Clone();$seed='Orb-Weapon-Colours-20261214';if(-not$g.generate($o,$r,$seed,$s)){throw (([SoMRandomizer.logging.Logging]::specificMessageTypeLoggers['general'].logMessages|Select-Object -Last 3)-join ' ')}
Add-Type -Path @('SpellShuffleMachine.cs','CrystalOrbWeaponColorChecks.cs'|ForEach-Object{Join-Path (Join-Path $PSScriptRoot 'support') $_}) -ReferencedAssemblies $refs
if(-not$NoColors){[CrystalOrbWeaponColorChecks]::Run($r,$g.LastContext)}
$hash=([BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($r))).Replace('-','')
$again=[CrystalOrbWeaponColorDiagnostic]::new();$again.Colors=-not$NoColors;$repeat=[byte[]]$o.Clone();if(-not$again.generate($o,$repeat,$seed,$s)){throw 'Repeat generation failed'};if(-not[System.Linq.Enumerable]::SequenceEqual([byte[]]$r,[byte[]]$repeat)){throw 'Diagnostic generation not deterministic'}
$control=[CrystalOrbWeaponColorDiagnostic]::new();$control.Colors=$false;$plain=[byte[]]$o.Clone();if(-not$control.generate($o,$plain,$seed,$s)){throw 'Control generation failed'}
$c=$g.LastContext;$cc=$control.LastContext
if($c.randomFunctional.Next()-ne$cc.randomFunctional.Next()){throw 'Cosmetics consumed functional RNG'}
foreach($id in $cc.replacementEvents.Keys){if(-not[System.Linq.Enumerable]::SequenceEqual([byte[]]$c.replacementEvents[$id].ToArray(),[byte[]]$cc.replacementEvents[$id].ToArray())){throw ('Changed event '+$id)}}
foreach($at in @(0x185B1,0xEE7A,0x1FFE4)){if(-not[System.Linq.Enumerable]::SequenceEqual([byte[]]$r[$at..($at+4)],[byte[]]$plain[$at..($at+4)])){throw 'Accepted spell/menu hook changed'}}
foreach($range in @(@(0x81000,0x2000),@(0xC8000,210*119))){if(-not[System.Linq.Enumerable]::SequenceEqual([byte[]]$r[$range[0]..($range[0]+$range[1]-1)],[byte[]]$plain[$range[0]..($range[0]+$range[1]-1)])){throw 'Shared native palette table changed'}}
if($WriteRom){if(Test-Path $OutputRom){throw 'Preserving existing ROM'};[IO.File]::WriteAllBytes([IO.Path]::GetFullPath($OutputRom),$r)}
New-Item -ItemType Directory -Path $ArtifactDirectory -Force|Out-Null
$c.workingData.keysStartingWith('crystalOrbWeaponColors')|ForEach-Object{$_+'='+$c.workingData.get($_)}|Set-Content (Join-Path $ArtifactDirectory 'hooks.txt')
$c.workingData.keysStartingWith('orbDiagnosticEntry')|ForEach-Object{$_+'='+$c.workingData.get($_)}|Set-Content (Join-Path $ArtifactDirectory 'entries.txt')
'PASS deterministic diagnostic; identical functional RNG/events; original elemental/shared palette tables and Spell Shuffle/fullscreen hooks unchanged; SHA256='+$hash
