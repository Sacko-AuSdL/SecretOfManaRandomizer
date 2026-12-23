param(
    [Parameter(Mandatory=$true)][string]$AssemblyPath,
    [Parameter(Mandatory=$true)][string]$FixtureDirectory
)

$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $PSScriptRoot 'support/SpellShuffleMachine.cs')
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
$maps = $assembly.GetType('SoMRandomizer.processing.common.VanillaBossMaps', $true)
$scriptReader = 0xC2392D
$checks = 0

function Assert-Coordinate($machine, [int]$map, [int]$species, [int]$site, [int]$operand, [int]$expected) {
    $machine.Stops.Clear()
    [void]$machine.Stops.Add($site + 4)
    $machine.P = 0x41
    $machine.S = 0x1FF
    $machine.DP = 0x200
    $machine.DB = 0x7E
    $machine.Y = 3
    $machine.X = $operand
    $machine.Write(0x7E00DC, $map, 2)
    $machine.Write(0x7E0287, 0xE600, 2)
    $machine.Write(0x7EE780, $species, 1)
    if ($site -eq $scriptReader) {
        $machine.Write(0x7E0230, $operand - 3, 3)
        $machine.X = 0xE600
    }
    $expectedX = $machine.X
    $expectedY = if ($site -eq $scriptReader) { 5 } else { 3 }
    $machine.Run($site, $true)
    if ($machine.A -ne $expected -or $machine.X -ne $expectedX -or $machine.Y -ne $expectedY -or
        ($machine.P -band 0x41) -ne 0x41 -or $machine.S -ne 0x1FD -or
        $machine.DB -ne 0x7E -or $machine.DP -ne 0x200) {
        throw ('Map {0}, actor {1:X2}, reader {2:X6}, operand {3:X6}: expected {4}, got {5}' -f
            $map, $species, $site, $operand, $expected, $machine.A)
    }
    $script:checks++
}

$cases = @(
    @{ Name='Spikey'; Species=0x5B; Cat=@(0xC2DCBA,0xC2DCBF,0xC2DCCD,0xC2DCD2,0xC2DCE0,0xC2DCE5) },
    @{ Name='BlueSpike'; Species=0x6B; Cat=@(0xC2DD24,0xC2DD29,0xC2DCFE,0xC2DD03,0xC2DD11,0xC2DD16) },
    @{ Name='Spring'; Species=0x5D; Bird=@(0xC267F8,0xC267FE,0xC2E4F5,0xC2E4FA) },
    @{ Name='Axe'; Species=0x76; Bird=@(0xC2683B,0xC26841,0xC2E553,0xC2E558) },
    @{ Name='Tropicallo'; Species=0x59; BodyIndex=0 },
    @{ Name='Boreal'; Species=0x68; BodyIndex=0x40 }
)

foreach ($case in $cases) {
    $rom = [IO.File]::ReadAllBytes((Resolve-Path (Join-Path $FixtureDirectory "Alpha44-Repeated-$($case.Name).sfc")).Path)
    $cpu = [SpellShuffleMachine]::new($rom)
    # Alternate arenas without clearing emulated WRAM. A third visit checks for stale ownership.
    foreach ($arenaName in 'SNOWDRAGON','FIREGIGAS','SNOWDRAGON') {
        $arena = $maps.GetField($arenaName).GetValue($null)
        $map = $arena.originalMapNum
        $species = $case.Species
        if ($case.Cat) {
            $expected = @($arena.spikeyCenterPos.xpos,$arena.spikeyCenterPos.ypos,
                $arena.spikeyLeftPos.xpos,$arena.spikeyLeftPos.ypos,$arena.spikeyRightPos.xpos,$arena.spikeyRightPos.ypos)
            for ($i=0; $i -lt $expected.Length; $i++) {
                Assert-Coordinate $cpu $map $species $scriptReader $case.Cat[$i] $expected[$i]
            }
            $original = $cpu.Read($case.Cat[2], 2)
            Assert-Coordinate $cpu $map 0x57 $scriptReader $case.Cat[2] $original
            Assert-Coordinate $cpu 92 $species $scriptReader $case.Cat[2] $original
        } elseif ($case.Bird) {
            $jump = $arena.springBeakJumpPositions[6 % $arena.springBeakJumpPositions.Count]
            Assert-Coordinate $cpu $map $species $case.Bird[0] 0 $arena.springBeakCenterPos.xpos
            Assert-Coordinate $cpu $map $species $case.Bird[1] 0 $arena.springBeakCenterPos.ypos
            Assert-Coordinate $cpu $map $species $scriptReader $case.Bird[2] $jump.xpos
            Assert-Coordinate $cpu $map $species $scriptReader $case.Bird[3] $jump.ypos
        } else {
            $body = $arena.tropicalloPositions[0]
            Assert-Coordinate $cpu $map $species 0xC249D9 $case.BodyIndex $body.xpos
            Assert-Coordinate $cpu $map $species 0xC249DF $case.BodyIndex $body.ypos
            # Different native attack patterns must select the same child slot.
            foreach ($pattern in 0,0x20,0x48) {
                for ($child=0; $child -lt 2; $child++) {
                    $position = $arena.bramblerPositions[$child]
                    Assert-Coordinate $cpu $map $species 0xC24634 ($pattern + 4*$child) $position.xpos
                    Assert-Coordinate $cpu $map $species 0xC2463A ($pattern + 4*$child) $position.ypos
                }
            }
        }
    }
}

"PASS $checks native-reader coordinate, fallback and register checks"
