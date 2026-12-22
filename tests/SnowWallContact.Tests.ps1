param(
    [Parameter(Mandatory=$true)][string]$WallFaceRom,
    [Parameter(Mandatory=$true)][string]$DoomsWallRom,
    [Parameter(Mandatory=$true)][string]$NativeSnowRom,
    [Parameter(Mandatory=$true)][string]$BaselineSnowRom,
    [string]$DarkLichWallFaceRom,
    [string]$DarkLichDoomsWallRom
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

function Assert-Prediction($rom, $map, $species, $wallY, $distance, $velocity, $blocked) {
    $cpu = [SpellShuffleMachine]::new($rom)
    $cpu.P = 0
    $cpu.DB = 0x7E
    $cpu.DP = 0x200
    $cpu.X = 0xE200
    $cpu.Y = 1
    $cpu.Write(0x7E00DC, $map, 2)
    $cpu.Write(0x7E0287, 0xE600, 2)
    $cpu.Write(0x7EE780, $species, 1)
    $cpu.Write(0x7EE61E, 6, 2)
    $cpu.Write(0x7E024E, $wallY, 2)
    $cpu.Write(0x7E0250, 40, 2)
    $cpu.Write(0x7E0252, $distance, 2)
    $cpu.Write(0x7E025A, $velocity, 2)
    $cpu.Write(0x7E025E, $wallY+$distance, 2)
    $cpu.Write(0x7E0260, 2, 2)
    [void]$cpu.Stops.Add(0xC2130E)
    $cpu.Run(0xC21307, $true)
    if ($cpu.PC -ne 0xC2130E -or (($cpu.P -band 1) -ne [int]$blocked) -or
        $cpu.X -ne 0xE200 -or $cpu.Y -ne 1 -or $cpu.DP -ne 0x200 -or
        $cpu.DB -ne 0x7E -or $cpu.S -ne 0x1FD) {
        throw ('Prediction changed: map={0}, species={1:X2}, gap={2}, movement={3:X4}' -f $map,$species,$distance,$velocity)
    }
}


function Assert-PartyPriority($rom, $map, $species, $active, $playerY, $expected) {
    $cpu = [SpellShuffleMachine]::new($rom)
    $cpu.P = 0
    $cpu.X = 0xE290
    $cpu.Y = 0x20
    $cpu.Write(0x7E00DC, $map, 2)
    $cpu.Write(0x7E0029, 9, 1)
    $cpu.Write(0x7E0021, 0x17, 1)
    $cpu.Write(0x7E0E60, $active, 1)
    $cpu.Write(0x7EE68E, 0x7AF4, 2)
    $cpu.Write(0x7EE61E, 6, 2)
    $cpu.Write(0x7EE780, $species, 1)
    $cpu.Write(0x7EE632, 112, 2)
    $cpu.Write(0x7E0014, 0x0200, 2)
    $cpu.Write(0x7EE204, $playerY, 2)
    $cpu.Write(0x7EE292, 0x28B4, 2)
    [void]$cpu.Stops.Add(0xC0E6AB)
    $cpu.Run(0xC0E6A5, $true)
    if ($cpu.PC -ne 0xC0E6AB -or ($cpu.Read(0x7E0822, 2)) -ne $expected -or
        $cpu.X -ne 0xE290 -or $cpu.Y -ne 0x20 -or $cpu.S -ne 0x1FD) {
        throw ('Party OAM priority changed: map={0}, species={1:X2}, Y={2}' -f $map,$species,$playerY)
    }
}


$cases = @(@($WallFaceRom, 0x58, 230), @($DoomsWallRom, 0x61, 230))
if ($DarkLichWallFaceRom) { $cases += ,@($DarkLichWallFaceRom, 0x58, 246) }
if ($DarkLichDoomsWallRom) { $cases += ,@($DarkLichDoomsWallRom, 0x61, 246) }
foreach ($testCase in $cases) {
    $rom = [IO.File]::ReadAllBytes((Resolve-Path $testCase[0]))
    $species = $testCase[1]
    $map = $testCase[2]
    # The observed overlap and an advanced wall position use the same relative south face.
    foreach ($wallY in @(112, 160, 224)) {
        Assert-Contact $rom $map $species 6 $wallY ($wallY+42) 0x04 0x86
        Assert-Contact $rom $map $species 6 $wallY ($wallY+42) 0x05 0x87
        Assert-Contact $rom $map $species 6 $wallY ($wallY+39) 0x04 0x87
        Assert-Contact $rom $map $species 6 $wallY ($wallY-42) 0x04 0x87
        Assert-Prediction $rom $map $species $wallY 44 0x8200 $true
        Assert-Prediction $rom $map $species $wallY 45 0x8200 $false
        Assert-Prediction $rom $map $species $wallY 44 0x0200 $false
    }
    Assert-Contact $rom $map $species 5 112 154 0x04 0x87
    Assert-Contact $rom $map 0x73 6 112 154 0x04 0x87
    Assert-Contact $rom 231 $species 6 112 154 0x04 0x87
    Assert-Prediction $rom $map 0x73 112 44 0x8200 $false
    Assert-Prediction $rom 231 $species 112 44 0x8200 $false
    Assert-PartyPriority $rom $map $species 1 152 0x38B4
    Assert-PartyPriority $rom $map $species 1 151 0x28B4
    Assert-PartyPriority $rom $map $species 0 152 0x28B4
    # High BG1 terrain and Thanatos's scripted lead-in retain native contact and OBJ priority.
    foreach ($nativeMap in @(166, 232, 238, 245, 407)) {
        Assert-Prediction $rom $nativeMap $species 112 44 0x8200 $false
        Assert-PartyPriority $rom $nativeMap $species 1 152 0x28B4
    }
    Assert-PartyPriority $rom 231 $species 1 152 0x28B4
}
if ((Get-FileHash $NativeSnowRom).Hash -ne (Get-FileHash $BaselineSnowRom).Hash) {
    throw 'The native Snow Dragon control ROM differs from the baseline.'
}
"PASS contact, projection and party priority for $($cases.Count) wall assignments. Native Snow Dragon control is byte-identical."
