param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$SourceRom='D:/views/tools/bots/Secret of Mana (US) (1993) (Action Role Playing Game) (Super Nes).sfc')
$ErrorActionPreference='Stop';$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath));$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($a.Location)
Add-Type -Path @('SpellShuffleMachine.cs','ArenaSceneGraphics.cs'|ForEach-Object{Join-Path $PSScriptRoot ('support/'+$_)}) -ReferencedAssemblies $refs
$o=[IO.File]::ReadAllBytes($SourceRom);$cap=[ArenaVramCapture]::new($o);$m=$cap.Cpu
# Actual Sandship4bpp descriptor: DF:FCC0,112 glyphs, native DMA mode1.
$m.Write(0x2115,0x80,1);$m.Write(0x2116,0xD00,2);$m.Write(0x4300,1,1);$m.Write(0x4301,0x18,1);$m.Write(0x4302,0xDFFCC0,3);$m.Write(0x4305,112*32,2);$m.Write(0x420B,1,1)
$decoded=[SoMRandomizer.processing.common.NativeSlimeArenaScene]::DecodeNativeBackground($o,340)
if(-not[Linq.Enumerable]::SequenceEqual([byte[]]$cap.Vram[0x1A00..0x27FF],[byte[]]$decoded[0x1A00..0x27FF])-or$m.Read(0x4302,2)-ne0xAC0){throw 'Native compositor source differs from hardware DMA bank wrapping'}
'PASS all112 Sandship glyphs; DF:FCC0 +0E00 wraps to DF:0AC0; supplied stock2MiB ROM requires no expanded-data read.'
