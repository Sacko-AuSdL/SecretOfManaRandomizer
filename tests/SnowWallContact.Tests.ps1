param(
    [Parameter(Mandatory=$true)][string]$WallFaceRom,
    [Parameter(Mandatory=$true)][string]$DoomsWallRom,
    [Parameter(Mandatory=$true)][string]$NativeSnowRom,
    [Parameter(Mandatory=$true)][string]$BaselineSnowRom
)
$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $PSScriptRoot 'support/SpellShuffleMachine.cs')

function Assert-Contact($rom, $map, $species, $parentType, $wallY, $playerY, $existing, $expected) {
    $cpu = [SpellShuffleMachine]::new($rom)
    $cpu.P = 0x20
    $cpu.DB = 0x7E
    $cpu.DP = 0x200
    $cpu.X = 0xE200
    $cpu.Y = 1
    $cpu.S = 0x1FF
    $cpu.Write(0x7E00DC, $map, 2)
    $cpu.Write(0x7E0287, 0xE600, 2)
    $cpu.Write(0x7EE780, $species, 1)
    $cpu.Write(0x7EE61E, $parentType, 2)
    $cpu.Write(0x7E024E, $wallY, 2)
    $cpu.Write(0x7E0250, 40, 2)
    $cpu.Write(0x7E025E, $playerY, 2)
    $cpu.Write(0x7E024A, 0x83, 1)
    $cpu.Write(0x7EE229, $existing, 1)
    [void]$cpu.Stops.Add(0xC21339)
    $cpu.Run(0xC21334, $true)
    if ($cpu.PC -ne 0xC21339 -or ($cpu.A -band 0xFF) -ne $expected -or
        $cpu.X -ne 0xE200 -or $cpu.Y -ne 1 -or $cpu.DP -ne 0x200 -or
        $cpu.DB -ne 0x7E -or $cpu.S -ne 0x1FD) {
        throw ('Wall contact decision or caller state changed: map={0}, species={1:X2}, Y={2}/{3}, flags={4:X2}' -f
            $map,$species,$wallY,$playerY,($cpu.A -band 0xFF))
    }
}

foreach ($testCase in @(@($WallFaceRom, 0x58), @($DoomsWallRom, 0x61))) {
    $rom = [IO.File]::ReadAllBytes((Resolve-Path $testCase[0]))
    $species = $testCase[1]
    # The observed overlap and an advanced wall position use the same relative south face.
    foreach ($wallY in @(112, 160, 224)) {
        Assert-Contact $rom 230 $species 6 $wallY ($wallY+42) 0x04 0x86
        Assert-Contact $rom 230 $species 6 $wallY ($wallY+42) 0x05 0x87
        Assert-Contact $rom 230 $species 6 $wallY ($wallY+39) 0x04 0x87
        Assert-Contact $rom 230 $species 6 $wallY ($wallY-42) 0x04 0x87
    }
    Assert-Contact $rom 230 $species 5 112 154 0x04 0x87
    Assert-Contact $rom 230 0x73 6 112 154 0x04 0x87
    Assert-Contact $rom 231 $species 6 112 154 0x04 0x87
}
if ((Get-FileHash $NativeSnowRom).Hash -ne (Get-FileHash $BaselineSnowRom).Hash) {
    throw 'The native Snow Dragon control ROM differs from the baseline.'
}
'PASS 30 contact decisions and caller-state checks. Native Snow Dragon control is byte-identical.'
