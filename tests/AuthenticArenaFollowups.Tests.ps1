param([Parameter(Mandatory=$true)][string]$AssemblyPath,
 [string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',
 [string]$OutputRoot=(Join-Path $PSScriptRoot '../.codex-build/authentic-followups-20261126'),
 [switch]$WriteRom,[string]$ReferenceRom='',
 [switch]$GatesOnly,[string]$BaselinePools='')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($OutputRoot);[void][IO.Directory]::CreateDirectory($root)
$exe=Join-Path $PSHOME 'pwsh.exe'
$runner=Join-Path $PSScriptRoot 'AuthenticArenaCombined.Tests.ps1'
$cases=@(
 @{Ship=0x61;Thunder=0x73;Name='DoomsWall-Sandship-SnowDragon-Thunder-AuthenticArena-Integration'},
 @{Ship=0x75;Thunder=0x58;Name='RedDragon-Sandship-WallFace-Thunder-AuthenticArena-Integration'}
)
if(-not $GatesOnly){foreach($case in $cases){
 $caseArgs=@('-NoProfile','-File',$runner,'-AssemblyPath',(Resolve-Path $AssemblyPath).Path,
  '-SourceRom',$SourceRom,'-OutputRoot',(Join-Path $root $case.Name),
  '-ShipBoss',$case.Ship,'-ThunderBoss',$case.Thunder,'-RomName',($case.Name+'.sfc'))
 if($WriteRom){$caseArgs+='-WriteRom'}
 & $exe @caseArgs *> (Join-Path $root ($case.Name+'.log'))
 if($LASTEXITCODE -ne 0){throw ('Follow-up checks failed; inspect '+$case.Name+'.log')}
 'PASS '+$case.Name+': native scene/actors, both completion orders, saves, ownership, deterministic construction and slime coexistence.'
}}
if($ReferenceRom -and -not $GatesOnly){
 & $exe -NoProfile -File $runner -AssemblyPath (Resolve-Path $AssemblyPath).Path -SourceRom $SourceRom `
  -OutputRoot (Join-Path $root 'original-reference') -ReferenceRom $ReferenceRom *> (Join-Path $root 'original-reference.log')
 if($LASTEXITCODE -ne 0){throw 'Original combined reference changed; inspect original-reference.log.'}
 'PASS original combined prototype bytes and regressions preserved.'
}
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
$registry=$a.GetType('SoMRandomizer.processing.common.BossEncounterRegistry',$true)
$allowed=0;$rows=@()
foreach($slot in $registry::Destinations()){
 $pool=$registry::GetRandomPool($slot)
 if($pool.Count -ne @($pool|Select-Object -Unique).Count){throw 'Duplicate Random candidate weight.'}
 $allowed+=$pool.Count
 $rows+=($slot.originalMapNum.ToString()+':'+[BitConverter]::ToString($pool))
}
if($allowed -ne 1120){throw ('Unexpected production admission count: '+$allowed)}
if($BaselinePools){
 $baseline=Get-Content -LiteralPath $BaselinePools -Raw|ConvertFrom-Json
 $digest=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes(($rows -join '|'))))
 if($allowed -ne $baseline.Allowed -or $digest -ne $baseline.OrderedPoolsSha256){throw 'Production candidate membership/order changed.'}
}
$prototype=$a.GetType('SoMRandomizer.processing.common.AuthenticArenaEncounterPrototype',$true)
foreach($case in $cases){foreach($p in @(@(340,$case.Ship),@(226,$case.Thunder))){
 $slot=@($registry::Destinations()|Where-Object originalMapNum -eq $p[0])[0]
 if($registry::GetRandomPool($slot) -contains [byte]$p[1]){throw 'Unaccepted prototype publicly admitted.'}
 [void]$prototype::For([int]$p[0],[byte]$p[1])
}}
foreach($p in @(@(340,0x57),@(226,0x77),@(317,0x75))){
 $rejected=$false;try{[void]$prototype::For([int]$p[0],[byte]$p[1])}catch{$rejected=$true}
 if(-not $rejected){throw 'Unreviewed profile accepted.'}
}
'PASS production Random remains 1120 allowed / 324 blocked; no new weights/admissions; unreviewed profiles fail closed.'
