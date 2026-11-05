param([string]$RecordsPath=(Join-Path $PSScriptRoot 'BossManualAcceptance.csv'))
$ErrorActionPreference='Stop'
$rows=@(Import-Csv -LiteralPath $RecordsPath)
function Assert($ok,$why){if(-not $ok){throw $why}}
Assert (@($rows|Group-Object Map,BossId,Placement|Where-Object Count -ne 1).Count -eq 0) 'Duplicate manual record.'
foreach($pair in @(@('377','76'),@('361','68'))){
 $r=@($rows|Where-Object {$_.Map -eq $pair[0] -and $_.BossId -eq $pair[1] -and $_.Placement -eq 'direct'})
 Assert ($r.Count -eq 1 -and $r[0].StageA -eq 'passed' -and $r[0].StageB -eq 'passed') 'Latest consolidated Stage B acceptance missing.'
}
$blue=@($rows|Where-Object {$_.Map -eq '361' -and $_.BossId -eq '6B'})
Assert ($blue.Count -eq 1 -and $blue[0].PartyDefeat -eq 'passed' -and $blue[0].EntrySafety -eq 'under-review') 'Blue Spike KO evidence must retain entry review.'
$wall=@($rows|Where-Object {$_.Map -eq '377' -and $_.BossId -eq '61'})
Assert ($wall.Count -eq 1 -and $wall[0].StageA -eq 'issues') 'Wall failure must not become acceptance.'
foreach($pair in @(@('72','59'),@('204','71'))){
 $r=@($rows|Where-Object {$_.Map -eq $pair[0] -and $_.BossId -eq $pair[1] -and $_.Placement -eq 'direct'})
 Assert ($r.Count -eq 1 -and $r[0].PartyDefeat -eq 'not-tested') 'Untested KO must remain untested.'
}
'PASS: consolidated manual evidence preserved; Stage A/B, unresolved entry and untested KO remain distinct.'
