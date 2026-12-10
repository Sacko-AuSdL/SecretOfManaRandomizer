param([Parameter(Mandatory=$true)][string]$AssemblyPath)
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'ConfiguredNativeWalls.Tests.ps1') -AssemblyPath $AssemblyPath -TargetMaps @(430) -Geometry
if(-not $?) {throw 'Native Snap Dragon wall production checks failed'}
