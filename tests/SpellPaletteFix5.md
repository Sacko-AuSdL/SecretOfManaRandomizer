# Fireball earth palette — Fix5

Eight Fix4 spells are manually accepted; do not repeat that acceptance round. Fireball/Gnome remained unaccepted. It also retained fire-like red/orange phases against ordinary enemies without an enemy cast. A palette-average hue rotation preserves relative red/yellow phase hues, so successful transformed CGRAM writes did not guarantee an earth-like projectile.

Fix5 aligns chromatic earth ramps to brown/gold hues while retaining native value, white highlights and saturation scaling. All seven other complete element banks and all spell assignment rows match Fix4 exactly. Ownership, summon synchronization, timing, native enemy colours and gameplay are unchanged. No speculative ownership-lifetime change remains. Production colour activation is still disabled.

Run `tests/SpellPalettePrototype.Tests.ps1 -AssemblyPath <exe>` for130024 focused assertions, including native enemy Freeze queues. `tests/SpellPolishDiagnostic.Tests.ps1 -AssemblyPath <exe> -WriteRom` produces the level20/allparty/magic8/99MP/four-Walnuts profile. ROM provenance is in SpellPaletteFix5Evidence.json. Mesen probes use actual controller input for Fireball; controlled native instruction replay covers pending/active enemy ownership. Automated overlap fixtures may increase enemy HP for survival, but the playable ROM does not.

Manual check: Girl, first spell under Gnome (Fireball). East guide: ordinary enemies. North guide: Snow Dragon. Check consistent brown/gold projectiles at the start and through impact, including while/after the dragon casts. White cores remain native. No repeat nine-spell round is requested; only any directly observed regression needs a new check.
