param(
    [Parameter(Mandatory=$true)][string]$RoofDoomRom,
    [Parameter(Mandatory=$true)][string]$BaselineRom
)
$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $PSScriptRoot 'support/SpellShuffleMachine.cs')

function Run-Setter($rom, $map, $species, $plane, $slot) {
    $cpu = [SpellShuffleMachine]::new($rom)
    $cpu.P = 0x20
    $cpu.DB = 0x7E
    $cpu.A = 0xAB00 + $plane
    $cpu.X = $slot
    $cpu.Y = 0x12AB
    $cpu.Write(0x7E00DC, $map, 2)
    $cpu.Write(0x7E0000 + $slot + 0x1E7, $species, 1)
    [void]$cpu.Stops.Add(0xC216B5)
    $cpu.Run(0xC216B0, $true)
    if ($cpu.PC -ne 0xC216B5 -or $cpu.S -ne 0x1FD) {
        throw 'Z setter failed to return at its native continuation.'
    }
    return $cpu
}

$patched = [IO.File]::ReadAllBytes((Resolve-Path $RoofDoomRom))
$baseline = [IO.File]::ReadAllBytes((Resolve-Path $BaselineRom))
foreach ($case in @(
    @(100, 0x61, 3, 0xE600, 2), @(100, 0x61, 2, 0xE600, 2),
    @(100, 0x61, 0, 0xE600, 0), @(100, 0x61, 3, 0xE800, 2),
    @(100, 0x58, 3, 0xE600, 3), @(100, 0x64, 3, 0xE600, 3),
    @(100, 0x7E, 3, 0xE800, 3), @(377, 0x61, 3, 0xE600, 3),
    @(230, 0x61, 3, 0xE600, 3), @(407, 0x61, 3, 0xE600, 3)
)) {
    $map,$species,$plane,$slot,$expected = $case
    $before = Run-Setter $baseline $map $species $plane $slot
    $after = Run-Setter $patched $map $species $plane $slot
    $actual = $after.Read(0x7E0000 + $slot + 0x0B, 1)
    if ($actual -ne $expected -or $after.A -ne $before.A -or
        $after.P -ne $before.P -or $after.X -ne $before.X -or
        $after.Y -ne $before.Y -or $after.DB -ne $before.DB -or
        $after.DP -ne $before.DP) {
        throw ('Unexpected plane or caller state for map {0}, species {1:X2}, input {2} and slot {3:X4}' -f
            $map,$species,$plane,$slot)
    }
}
'PASS 10 rooftop Z-setter scope and caller-state checks.'
