# Spell palette Fix4 — diagnostic-only

Native summon synchronization is manually accepted. Fix3 palette passes: Air Blast/Undine, Gem Missile/Sylphid, Dispel Magic/Lumina and Defender/Dryad. Fireball/Gnome, Freeze/Salamando, Cure Water/Luna, Thunderbolt/Dryad and Lucent Beam/Shade were not accepted; exact wrong colours were not recorded. Other transitions, overlapping spells, BG2 combat, fullscreen status return and final graphics restoration passed.

Fix4 extends the existing source-owned five-colour prototype to the native per-frame ramp reload at C0:EE7A. It retains native animation order and grayscale highlights, and does not change affinity, damage, targets, levels, assignments or Orb rules. Normal generation never calls the explicit prototype installer.

Build Debug, then run `tests/SpellPalettePrototype.Tests.ps1 -AssemblyPath <exe>` and `tests/SpellPolishDiagnostic.Tests.ps1 -AssemblyPath <exe> -WriteRom`. The default output is `.codex-build/spell-polish/Spell-Animation-Elements-Level20-Fix4.sfc`. Use `-VerifyRom <path>` for deterministic in-memory parity without rewriting a ROM. Runtime fixtures use Mesen native queued replay and controller menu/cast input; snapshots are evidence, not manual acceptance.

The delivered ROM is `.codex-build/spell-palette-fix4-20261208/Spell-Animation-Elements-Level20-Fix4.sfc`, SHA-256 `644A3F0706CB7C0A30D0B0A20AC2B34984233C0B01B440C82D9658B84F29832C`. Girl20/allparty, magic8,99MP, four Walnuts, rank6 weapons. Sword pickup enters the hub. East guide: ordinary enemies and refill; north: accepted BG2 Snow Dragon/Fire Gigas. Full assignment rows match Fix3.

Prioritize these Girl spells (first slot under each spirit): Gnome/Fireball brown-gold; Salamando/Freeze orange-red; Luna/Cure Water gold; Dryad/Thunderbolt green; Shade/Lucent Beam purple. Retain four short regression casts: Girl Undine/Air Blast blue, Sylphid/Gem Missile yellow-green, Dryad second/Defender green, and Boy Lumina/Dispel Magic pale blue-violet. Watch the entire effect, not just its start. White highlights and independent screen flashes remain native. No repeat full boss/reward testing or summon investigation is requested.

Palette production activation remains gated on representative Fix4 visual acceptance. No manual Fix4 pass is claimed.
