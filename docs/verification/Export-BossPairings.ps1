param(
    [Parameter(Mandatory=$true)][string]$AssemblyPath,
    [Parameter(Mandatory=$true)][string]$BaseRom,
    [Parameter(Mandatory=$true)][string]$OutputDirectory
)
$ErrorActionPreference = 'Stop'
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
$registry = $assembly.GetType('SoMRandomizer.processing.common.BossEncounterRegistry', $true)
$maps = $assembly.GetType('SoMRandomizer.processing.common.VanillaBossMaps', $true)
$describe = $registry.GetMethod('Describe', [Reflection.BindingFlags]'Static,NonPublic')
$rom = [IO.File]::ReadAllBytes((Resolve-Path $BaseRom).Path)
$slots = @($registry.GetMethod('Destinations').Invoke($null, @()) | Sort-Object originalMapNum)
$catalog = foreach ($slot in $slots) {
    $id = $slot.getOriginalBossId($rom)
    $keys = @($maps.GetFields([Reflection.BindingFlags]'Public,Static') |
        Where-Object { [object]::ReferenceEquals($_.GetValue($null), $slot) })
    if ($keys.Count -ne 1) { throw "Expected one model key for map $($slot.originalMapNum)" }
    $name = $slot.name -replace '^Mech Rider 1$', 'Mech Rider I' -replace '^Mech Rider 2$', 'Mech Rider II' -replace '^Mech Rider 3$', 'Mech Rider III'
    $destination = switch ($slot.originalMapNum) {
        100 { 'Northtown Castle rooftop (Mech Rider II)' }
        166 { 'Pandora Ruins (Wall Face)' }
        340 { 'Sandship (Mech Rider I)' }
        347 { 'Fire Palace (Minotaur)' }
        361 { 'Ice Palace (Triple Tonpole)' }
        418 { 'Grand Palace (Hexas)' }
        495 { 'Earth Palace (Fire Gigas)' }
        default { "$name arena" }
    }
    [pscustomobject]@{destination_id=$keys[0].Name; destination=$destination; destination_map=$slot.originalMapNum; native_boss_id=$id.ToString('X2'); boss=$name}
}
$pairings = for ($i=0; $i -lt $slots.Count; $i++) {
    $slot = $slots[$i]
    $pool = $registry.GetMethod('GetRandomPool').Invoke($null, @($slot.psobject.BaseObject))
    if ($pool.Count -ne 38 -or @($pool | Sort-Object -Unique).Count -ne 38) { throw "Unexpected pool for $($slot.name)" }
    foreach ($boss in $catalog | Sort-Object native_boss_id) {
        $id = [Convert]::ToByte($boss.native_boss_id, 16)
        if ($id -notin $pool) { throw "Boss $id is missing from $($slot.name)" }
        $b = $describe.Invoke($null, @($rom, $slot.psobject.BaseObject, $id, $null))
        [pscustomobject]@{destination_id=$catalog[$i].destination_id; boss_id=$boss.native_boss_id;
            execution=$b.Execution; physical_map=$b.PhysicalMap; template_map=$b.TemplateMap; adapter=$b.Adapter}
    }
}
New-Item -ItemType Directory -Force $OutputDirectory | Out-Null
$catalog | Export-Csv -Encoding UTF8 -NoTypeInformation (Join-Path $OutputDirectory 'catalog.csv')
$pairings | Export-Csv -Encoding UTF8 -NoTypeInformation (Join-Path $OutputDirectory 'pairings.csv')
"Exported $($catalog.Count) destinations and $($pairings.Count) context-free bindings."
