param(
    [Parameter(Mandatory=$true)][string]$AssemblyPath,
    [Parameter(Mandatory=$true)][string]$BaseRom,
    [Parameter(Mandatory=$true)][string]$HexasRom
)
$ErrorActionPreference = 'Stop'
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath))
$sceneType = $assembly.GetType('SoMRandomizer.processing.common.NativeSlimeArenaScene', $true)
$scenePlan = $assembly.GetType('SoMRandomizer.processing.common.NativeAdditionalBg2Placements', $true)
$stock = [IO.File]::ReadAllBytes((Resolve-Path $BaseRom))
$generated = [IO.File]::ReadAllBytes((Resolve-Path $HexasRom))
$aliases = $sceneType.GetProperty('IndexedTileAliases', [Reflection.BindingFlags]'Instance,NonPublic')
$ownerMaps = @(361,46,72,79,100,226,237,244,260,277,317,347,364,377,434,488,489,495) +
    @($scenePlan.GetField('Maps').GetValue($null))
function Get-Header($rom, $map) { 0x80000 + [BitConverter]::ToUInt16($rom,0x87000 + 2*$map) }
$indexedMaps = @($ownerMaps | Sort-Object -Unique | Where-Object { ($stock[(Get-Header $stock $_)+3] -band 3) -ne 0 })
if (($indexedMaps -join ',') -ne '111,119,418') { throw 'Review the revised indexed-trigger map set.' }

$scenesChecked = 0
$hexasAliases = $null
foreach ($map in $indexedMaps) {
    foreach ($limit in @(0,4)) {
        $states = $scenePlan.GetMethod('States').Invoke($null,@([int]$map))
        $scenes = [Array]::CreateInstance($sceneType,$states.Length)
        for ($i=0; $i -lt $states.Length; $i++) {
            $scenes[$i] = $sceneType.GetMethod('Create').Invoke($null,@($stock,[int]$map,[int]$states[$i],$false,0,$limit))
        }
        $other = [Array]::CreateInstance($sceneType,$scenes.Length-1)
        [Array]::Copy($scenes,1,$other,0,$other.Length)
        $sceneType.GetMethod('ShareAtlas').Invoke($scenes[0],@($stock,$other))
        foreach ($scene in $scenes) {
            # ValidatePixels checks exact packed pixels, collision records and
            # indexed events at every cell, including dormant scene states.
            $scene.ValidatePixels($stock)
            $scenesChecked++
        }
        if ($map -eq 418 -and $limit -eq 0) { $hexasAliases = $aliases.GetValue($scenes[0]) }
    }
}
if ($hexasAliases.Count -eq 0) { throw 'The Hexas fixture must exercise indexed graphics aliases.' }

Add-Type -Path (Join-Path $PSScriptRoot 'support/SpellShuffleMachine.cs')
$inputId = @($hexasAliases.Keys)[0]
foreach ($hook in @(0xC0D67B,0xC1B9A3)) {
    foreach ($check in @(@(418,0,191),@(418,0x40,$inputId),@(419,0,$inputId))) {
        $cpu = [SpellShuffleMachine]::new($generated)
        $cpu.P = 0x20
        $cpu.X = 0x200
        $cpu.DB = 0x7E
        $cpu.Write(0x7E00DC,$check[0],2)
        $cpu.Write(0x7E000B,$check[1],1)
        $cpu.Write(0x7E0006,$inputId,1)
        $cpu.Write(0x7E0000,$inputId,1)
        $cpu.Write(0x7EE24C,191,1)
        $cpu.Write(0x7E004D,191,1)
        $stop = $hook + $(if($hook -eq 0xC0D67B){5}else{4})
        [void]$cpu.Stops.Add($stop)
        $cpu.Run($hook,$true)
        if (($cpu.A -band 255) -ne $check[2] -or $cpu.X -ne 0x200 -or $cpu.PC -ne $stop -or
            ($cpu.P -band 3) -ne $(if($check[2] -eq 191){3}else{0})) {
            throw ('Indexed event CPU contract failed at {0:X6}, map {1}, layer {2:X2}.' -f $hook,$check[0],$check[1])
        }
    }
}
"PASS $scenesChecked composed states and both native tile consumers, including unrelated layers and maps."
