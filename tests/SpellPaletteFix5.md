# Accepted element-dependent spell palettes

All nine representative transformations are manually accepted. Fix5 Fireball/Gnome passed against ordinary enemies, Snow Dragon and simultaneous enemy Freeze on 2026-12-09. The eight Fix4 passes and summon synchronization remain accepted; no repeat acceptance round is needed.

Production installs the unchanged Fix5 palette implementation for Party and Per Character Spell Shuffle, after cast ownership is resolved. Spell Shuffle Off installs no palette hooks. The installer remains idempotent for existing diagnostic callers. Native enemy effects, highlights, spell identity, damage, targets, affinity, proficiency and Orb eligibility remain unchanged. No diagnostic equipment, assignments, supplies or travel events are installed by this feature.

Run `tests/SpellPalettePrototype.Tests.ps1 -AssemblyPath <exe>` for native instruction-level palette ownership regressions and `tests/SpellPaletteProduction.Tests.ps1 -AssemblyPath <exe>` for normal generation, Off parity, duplicate/random roles, deterministic output and BG2 coexistence. Accepted ROM provenance and manual results remain in SpellPaletteFix5Evidence.json.
