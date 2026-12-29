# Alpha 0.1 Update 5 release verification

This branch starts at the completed local Alpha 4.4 candidate `61f29e0`. The GitHub release list identified Alpha 4.3 as the latest public release. The Alpha 4.4 candidate ZIP was verified against its existing SHA-256 and retained. The isolated Update 5 branch includes the accepted Crafting redesign and Fully Randomized Weapon Orbs. Weapon Master, Mandatory Mana Seeds, and subsequent Cannon Travel development remain on the development branch.

Crystal allocation uses the ordinary final Open World simulation, excluding explicitly planned Nothing prizes and unvalidated Plando bypasses. The Orb backport retains early callback assignment so destination adapters can reuse the correct event. The Undine destination guard checks the assigned Orb byte and still validates every other byte of the completion event. This integration adjustment is relevant to future development of Fully Randomized Weapon Orbs.

## Focused results

- The Release build passed. The application version is `0.1.0-alpha.5` and settings schema is `1.49`.
- Headless construction of the actual MainForm verified the five public goals, both included controls, import/export, legacy defaults, and rejection of development settings before changing controls. The direct settings path also rejected the tested development settings.
- Generated all four Crafting and Orb combinations, repeated an identical Crafting seed, checked Mana Tree Revival with Swap and a fixed count, and generated separate Random and explicit Plando Nothing controls.
- Compared all 33 Orb callback assignments. Per-weapon totals matched, native Sword Orbs moved, and ordinary prize events remained byte-identical.
- Crafting Off and default Orbs matched the Alpha 4.4 ROM except for seven changed characters in the eight-character title verification field at `$3439–$3440`. The newly registered default Orb setting is included in the existing complete checksum.
- The production ROM was exercised in headless Mesen. The test used external setup and a native door into the real Gaia's Navel workshop. The real claim routine awarded one crystal across two attempts, the B controller route bought a stat once and requested the purchase sound, Y returned to the field, and Save/Continue preserved the purchase. Native Cannon Travel landed normally at Water Palace. The ROM contains no diagnostic guide, grants or patched routes.
- The earlier 33 manual gameplay passes and all 15 final manual presentation passes belong to the acceptance fixture. Manual testing of this packaged candidate is still pending.

The [verification tracker](../verification/README.md) retains all 1,444 individually compatible boss pairings and existing resource limits. The [tracker contract](../verification/Update-5-Crafting-Tracker.md) specifies crystal identity, stable claim IDs and version 2 storage. Race Mode continues to suppress spoilers.
