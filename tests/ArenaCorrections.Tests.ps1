param(
    [Parameter(Mandatory=$true)][string]$AssemblyPath,
    [Parameter(Mandatory=$true)][string]$FixtureDirectory
)
$ErrorActionPreference = 'Stop'
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath))
$placements = $assembly.GetType('SoMRandomizer.processing.common.AcceptedDirectBossPlacements', $true)
$ordinary = $placements.GetMethod('UsesOrdinaryBossDisplay', [Reflection.BindingFlags]'Static,NonPublic')
$maps = $assembly.GetType('SoMRandomizer.processing.common.VanillaBossMaps', $true)
$roster = @($maps.GetField('BY_VANILLA_BOSS_ID').GetValue($null).Keys) + @(0x81)
$special = @(0x58,0x61,0x6A,0x6E,0x73,0x75,0x77,0x79,0x7C)
if ($roster.Count -ne 38) { throw 'Unexpected Open World roster.' }
foreach ($boss in $roster) {
    $expected = $boss -notin $special
    if ($ordinary.Invoke($null,@([byte]$boss)) -ne $expected) {
        throw ('Display ownership changed for species {0:X2}.' -f $boss)
    }
}

Add-Type -Path (Join-Path $PSScriptRoot 'support/SpellShuffleMachine.cs')
function Read-Fixture($name) {
    return ,([IO.File]::ReadAllBytes((Join-Path $FixtureDirectory "Alpha44-$name.sfc")))
}
function Assert-Arena($rom,$map,$index,$boss,$profile) {
    $header = 0x80000 + [BitConverter]::ToUInt16($rom,0x87000 + 2*$map)
    if ($rom[$header+13+8*$index] -ne $boss -or $rom[$header+5] -ne $profile) {
        throw ('Incorrect combat assignment or display on map {0}.' -f $map)
    }
}
$red = Read-Fixture 'RedMantis'
Assert-Arena $red 231 0 0x57 25
$controls = Read-Fixture 'DisplayControls'
Assert-Arena $controls 231 0 0x73 0
Assert-Arena $controls 232 0 0x7C 14
Assert-Arena $controls 246 2 0x79 0
Assert-Arena $controls 238 0 0x7D 25
foreach ($mode in 'Random','Swap') {
    $ice = Read-Fixture "IceVamp$mode"
    Assert-Arena $ice 361 0 0x62 2
    if ($ice[0xC481] -ne 0x22 -or $ice[0xFD12] -ne 0x22 -or
        ($ice[0xFD13] -eq 3 -and $ice[0xFD14] -eq 0 -and $ice[0xFD15] -eq 0xC2)) {
        throw "$mode failed to install the encounter entry guard."
    }
}

$wall = Read-Fixture 'DualWallFace'
Assert-Arena $wall 230 0 0x58 0
Assert-Arena $wall 246 2 0x58 0
foreach ($case in @(@(230,0xF8),@(246,0x1A0),@(166,0x118))) {
    $map,$limit=$case
    foreach ($distance in -1,0,1) {
        $x = 0xE600
        $cpu = [SpellShuffleMachine]::new($wall)
        $cpu.P = 0
        $cpu.DB = 0x7E
        $cpu.X = $x
        $cpu.Y = 0x22
        $cpu.Write(0x7E00DC,$map,2)
        $cpu.Write(0x7EE632,$limit+$distance,2)
        $cpu.Write(0x7EE790,0,2)
        foreach ($hp in 0x7EE182,0x7EE382,0x7EE582) { $cpu.Write($hp,100,2) }
        $cpu.Run(0xC27DF1,$true)
        $expected = if($distance -lt 0){100}else{0}
        foreach ($hp in 0x7EE182,0x7EE382,0x7EE582) {
            if ($cpu.Read($hp,2) -ne $expected) {
                throw ("Wrong wipe threshold on map {0}, offset {1}." -f $map,$distance)
            }
        }
        if ($cpu.X -ne $x -or $cpu.Y -ne 0x22 -or $cpu.S -ne 0x1FF) {
            throw 'Wall Face threshold changed caller state.'
        }
    }
}
'PASS 38 display owners, 9 generated arena outcomes, both Ice guards and 9 native threshold boundaries.'
