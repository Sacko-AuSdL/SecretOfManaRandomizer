param([Parameter(Mandatory=$true)][string]$AssemblyPath)
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'ConfiguredNativeWalls.Tests.ps1') -AssemblyPath $AssemblyPath -TargetMaps @(361) -Geometry
if(-not $?) {throw 'Native Ice Palace wall production checks failed'}
