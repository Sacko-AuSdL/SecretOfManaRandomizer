# Native BG2 production acceptance — 2026-12-09

35 new direct admissions: Snow Dragon, Red Dragon, Blue Dragon, Watermelon and Dark Lich in each of Spikey Tiger, Dragon Worm, Spring Beak, Axe Beak, Blue Spike, Hexas and Gorgon Bull. These are new Random/Plando admissions, not donor conversions.

Production: **1,302 allowed / 142 blocked**, comprising 1,246 direct substitutions, 38 native identities and the same 18 existing redirects. No existing pair removed; no duplicate weights.

Acceptance uses previously accepted native renderers and risk-based automated evidence. No new individual manual passes are claimed. See `NativeAdditionalBg2Evidence.json` for pair IDs, test scope and limitations.

Reproduce after building the application:

```powershell
pwsh -NoProfile -File tests/AdditionalBg2Placements.Tests.ps1 -AssemblyPath <isolated-debug>/SoMRandomizer.exe
pwsh -NoProfile -File tests/AdditionalBg2Coexistence.Tests.ps1 -AssemblyPath <isolated-debug>/SoMRandomizer.exe
pwsh -NoProfile -File tests/SpellPaletteProduction.Tests.ps1 -AssemblyPath <isolated-debug>/SoMRandomizer.exe
```

Decorative palette simplification only affects the reviewed seven scenes. Original terrain shapes, two collision planes, native extra object records, destination rewards/events, doors and clear flags are preserved. Boss/player palettes are outside the simplified scenery bank set. Blue Spike includes final native state 4; Gorgon Bull includes state 7.

29 boss families support all 38 destinations: Mantis Ant, Tropicallo, Minotaur, Spikey Tiger, Jabberwocky, Spring Beak, Frost Gigas, Snap Dragon, Mech Rider 1, Vampire, Metal Mantis, Mech Rider 2, Kilroy, Gorgon Bull, Boreal Face, Great Viper, Blue Spike, Hydra, Hexas, Kettle Kin, Tonpole, Mech Rider 3, Fire Gigas, Axe Beak, Buffy, Dragon Worm, Thunder Gigas, Triple Tonpole, Doppelgangers.

Remaining restrictions: Wall Face 28, Doom’s Wall 29, Lime Slime 28, Dread Slime 28, Snow Dragon 5, Red Dragon 6, Blue Dragon 6, Watermelon 6, Dark Lich 6. Walls still need encounter-specific geometry/lifecycle evidence; foreign affine slimes retain their native rendering/resource restrictions. The remaining BG2 scenes need their processed layer/multiple-flag adapters or further bounded resource reduction.

Tropicallo, Great Viper and Vampire prototypes remain gated and uncommitted. No new redirects, maps, doors, events, actor-prefix expansions or capacity relaxations are introduced by these production admissions.

## Follow-on: native Sandship

Four additional direct Random/Plando admissions: Red Dragon, Blue Dragon, Watermelon and Dark Lich. Existing Snow Dragon/Sandship remains unchanged byte-for-byte; it keeps its accepted legacy implementation. The new cases reuse the same five-bank scene compiler at (18,12), native door $193, event $2A1 and clear flag $28 (14 to 15).

Final production: **1,306 allowed / 138 blocked**, with 1,250 direct substitutions, 38 native identities and the same 18 redirects. These four are new admissions, not donor conversions. See `NativeSandshipBg2Evidence.json`.

The five BG2 families now each support 33/38 arenas. Their remaining five destinations are Tropicallo, Jabberwocky, Snap Dragon, Vampire and Great Viper. A bounded Jabberwocky probe found eight distinct native collision states across its three scenery flags, so those pieces cannot be removed as purely decorative. Tropicallo has unresolved approach/terminal-completion evidence; the Vampire/Great Viper prototypes still exceed the current 192-tile scene representation and need their processed layer recipes. Wall restrictions (57) and affine-slime restrictions (56) remain protected.

Run `AdditionalBg2Placements.Tests.ps1 -TargetMaps 340` for the four new cases, and `AdditionalBg2Coexistence.Tests.ps1 -Sandship` for 23 simultaneous BG2 owners with a supported foreign Doppelganger owner. Existing repeated-encounter capacity guards are unchanged.
