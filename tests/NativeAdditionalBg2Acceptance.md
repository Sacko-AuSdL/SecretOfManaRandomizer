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
