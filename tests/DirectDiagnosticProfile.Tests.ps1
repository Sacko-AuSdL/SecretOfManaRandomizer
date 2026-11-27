param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'support/BossArenaStage1.ps1')
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @('DirectDiagnosticProfile.cs','DoppelgangerManualProfile.cs','DoppelgangerStatusMachine.cs'|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$common=[SoMRandomizer.config.settings.CommonSettings]::new();$s=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common);[DirectDiagnosticProfile]::Configure($s)
if($s.get('opStartChar') -ne 'girl' -or $s.get('opCharacters') -ne 'startboth' -or $s.getInt('opStartLevel') -ne 20){throw 'Future diagnostic settings mismatch.'}
$ready=[Collections.Generic.List[byte]]::new([byte[]]@(0));[DirectDiagnosticProfile]::AddSupplies($ready)
$again=[Collections.Generic.List[byte]]::new([byte[]]@(0));[DirectDiagnosticProfile]::AddSupplies($again);if(-not(Same $ready $again)){throw 'Diagnostic profile nondeterministic.'}
$last=@{};$items=0;$weapons=0;$walnuts=0
for($i=0;$i -lt $ready.Count;){$op=$ready[$i];if($op -eq 0x39){$sel=$ready[$i+1];$attr=$ready[$i+2];$val=$ready[$i+3];$a=[DoppelgangerStatusMachine]::CharacterAttributeAddress($original,$sel,$attr,$val);if($a -ne 0xE100+512*($sel-1)+$attr){throw 'Native player selector mismatch.'};if($attr -notin @(0x86,0x87)+@(0xC0..0xC7)){throw 'Unexpected HP/status/ownership write.'};$last[$a]=$val;$i+=4}elseif($op -eq 0x1E){if($ready[$i+1] -ge 0x80){$weapons++}else{$items++};$i+=2}elseif($op -in @(0x1F,0x2F,0x18,0x1B)){$i+=2}elseif($op -eq 0){$i++}else{throw 'Unexpected profile command.'}}
foreach($slot in 0..2){foreach($attr in 0xC0..0xC7){if($last[0xE100+$slot*512+$attr] -ne 0x88){throw 'Magic level8 not final.'}};foreach($attr in @(0x86,0x87)){if($last[0xE100+$slot*512+$attr] -ne 99){throw 'Insufficient diagnostic MP.'}}}
for($i=0;$i -lt $ready.Count-1;$i++){if($ready[$i] -eq 0x1E -and $ready[$i+1] -eq 0x44){$walnuts++}}
if($items -ne 24 -or $weapons -ne 8 -or $walnuts -ne 4){throw 'Supplies incomplete.'}
'PASS future diagnostic Girl/level20/all-party profile; native level8 proficiency writes to all players,99MP,24 restorative items including four Faerie Walnuts,eight rank6 weapons; no HP/status or production changes.'
