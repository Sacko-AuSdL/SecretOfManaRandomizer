# Alpha 0.1 Update 4

Release candidate for community testing, prepared 2026-12-15. Proposed tag:
`v0.1.0-alpha.4`. Nothing has been pushed, tagged or published.

## Changes since Update 3

This scope was checked against `v0.1.0-alpha.3..3165e97`, rather than treating
historical working-tree experiments as released features.

- All **38 bosses x 38 destinations = 1,444** individual Open World Random and
  Plando pairings are supported. Direct arena adapters preserve destination
  progression; 18 existing crystal/donor executions remain. This is individual
  compatibility, not permission for unlimited repeated/mixed resource owners.
- Improved independent Doppelganger, Triple Tonpole and Lime/Dread Slime
  encounters within reviewed capacity limits. Shared allocation guards remain.
- Todo (Ice Country), Southtown and seed-deterministic Random starting locations,
  alongside Default/Potos and Kakkara, with reachability and goal restrictions.
- Spell Shuffle summons follow their effective elements. Accepted element colors
  cover the spell animation families while native enemy and unshuffled spells
  retain their intended behavior.
- Spell Removal: Fixed Amount, Random Amount and Percentage, with Random/Balanced
  distribution and progression/Orb eligibility derived from surviving spells.
  Fixed/Random amounts are capped at the actual eligible pool after Mana Magic
  protection; empty pools remove zero. Percentage calculation is unchanged.
- Optional **Weapon Crafting**, off by default: Watts menus, permanent independent
  per-weapon attributes, rank-limited points, elemental infusion, native save
  persistence and temporary Saber precedence. Crafting prices are independent
  of ordinary forging costs.
- Weapon-based Crystal Orbs use eight accepted weapon color identities globally,
  including Upper Land. Grand Palace alone also recolors requirement rooms;
  elemental colors and other environments retain their normal palettes.
- Associated fixes include independent duplicate-character Ring Menus, delayed
  boss activation during scripted entry, full-screen weapon/status restoration,
  native scenery/collision-state ownership, safe scenery palette packing, town
  start/save continuation and repeat-safe empty rewards at Shade/Mara.
- Release testing caught and corrected a Desktop .NET Framework generation-only
  dictionary enumeration failure in multi-state scenery composition (`358a8e5`).
  The exact failing combined-feature seed now passes the standalone application.
- The pending reviewed System.Text.Json 8.0.6 dependency correction and package
  lock are committed (`8ab8415`); build inputs no longer depend on a dirty project.
- RC3's eight-character Hash check covers the seed, all canonical settings and
  Plando, plus the existing RNG verification. All 169 registered options are
  mutation-tested automatically. No gameplay or additional RNG use is introduced;
  see the checksum document for normalization and 32-bit collision limitations.
- Pairwise Swap was retired from Open World; Random and Plando use the current
  compatibility model. Existing resource, singleton and encounter-capacity
  protections remain effective.

## Source milestones

Boss compatibility: `8f4e42c`, `9ef88fb`, `198f0c0`; repeated Dread: `fe20625`;
starts: `422edc4`; spell synchronization: `0e764ce`; spell palettes: `e20ac2a`;
Spell Removal/Percentage: `354b6ab`, `082c6dc`, `c490aac`;
Weapon Crafting acceptance/production: `083b594`, `480b203`;
Crystal Orb colors/production: `3f15b8f`, `3165e97`;
full-screen menu restoration: `3744fd7`, `0e024e7`, `6587ecc`;
bounded map-364 palette correction: `007a041`.

See the player guide and known issues before testing. Expanded Canoni Shuffle,
unfinished research and further EXP balancing are outside this release.
