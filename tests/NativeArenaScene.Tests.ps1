param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc',[string]$FixtureRoot=(Join-Path $PSScriptRoot '../.codex-build'))
$ErrorActionPreference='Stop'
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath))
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($assembly.Location)
Add-Type -Path @((Join-Path $PSScriptRoot 'support/NativeArenaSceneChecks.cs'),(Join-Path $PSScriptRoot 'support/ArenaSceneGraphics.cs'),(Join-Path $PSScriptRoot 'support/SpellShuffleMachine.cs')) -ReferencedAssemblies $refs
$supplied=[IO.File]::ReadAllBytes((Resolve-Path $SourceRom));$base=[byte[]]::new(0x400000);[Array]::Copy($supplied,$base,$supplied.Length)
foreach($case in @(@(364,'wall-feedback-fix2/roms/WallFace-FrostGigas-Direct-Fix2.sfc'),@(377,'rendering-fix3/roms/DoomsWall-MetalMantis-Fix3.sfc'),@(488,'arena-variety-next/slime-stageb/Mantis-NativeDread-Production-StageB.sfc'),@(489,'wall-fix5/roms/DoomsWall-NativeLime-Direct-Fix5b.sfc'))){
 $fixture=Join-Path $FixtureRoot $case[1]
 [NativeArenaSceneChecks]::Run($base,[IO.File]::ReadAllBytes((Resolve-Path $fixture)),[int]$case[0])
}
