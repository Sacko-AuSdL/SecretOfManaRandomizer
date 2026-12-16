# Secret of Mana Randomizer - Alpha 0.1 Update 4.1

A focused hotfix for the Expanded Open World Alpha.

### Fixed and restored

- **Weapon Crafting graphics:** native party/NPC sprites and palettes are restored
  when leaving Watts' menus, including Craft, cancel, purchases and Leave.
- **Open World Boss Swap is back:** a standalone `opBosses=swap` option with the
  original pairwise exchange semantics, legacy settings import/export and presets.
  All **38 bosses appear exactly once** in Swap.
- **Boss Random remains independent:** supported duplicates and omissions remain
  possible. All **1,444 individual boss/location combinations** and existing
  resource/capacity protections are preserved. Vanilla mode is unchanged.

### Installation

Download and extract **`SecretOfManaRandomizer-Alpha-0.1-Update4.1.zip`**, then run
`SoMRandomizer.exe`. Requires Windows, .NET Framework 4.6.2 or a compatible newer
4.x runtime, and your own compatible US Secret of Mana ROM.
**No game ROM, saves or music pack are included.** Buildable source, player docs,
starter settings and dependency licenses are included. Back up existing ROMs and
saves; do not overwrite them. Settings schema remains **1.49**.

ZIP SHA-256:

```text
{{ZIP_SHA256}}
```

### Known limitations

- **Intermittent world-map corruption during Cannon Travel remains under
  observation.** The reported Craft/cancel/Flammie sequence passed targeted
  verification, but this release does **not** claim all world-map corruption fixed.
- Repeated encounters and mixed assignments retain reviewed resource limits;
  incompatible whole-seed Plando allocations are rejected.
- The 8,600 GP enemy-chest and Doppelganger Level 00 reports remain unconfirmed
  pending reproducible ROM/seed/state information.
- Simplified scenery, black slime backgrounds, static weapon-room palette cycling
  and accepted crafting-status/foreground cosmetic limitations remain.
- The eight-character settings Hash check retains Update 4's full canonical
  seed/settings/Plando coverage. Its 32-bit collisions are unavoidable; use full
  SHA-256 for exact identity.

No Weapon Master, experimental Weapon Power/Death Link or other unfinished
Update 5 features are included. No new combat-arena redirects are introduced.

### Feedback and credits

Please include seed, complete settings, generator version, ROM SHA-256,
emulator/version and reproduction steps; preserve a pre-failure save or state.
Do not share copyrighted ROMs publicly.

Based on [Moppleton's Secret of Mana Randomizer](https://github.com/Moppu/SecretOfManaRandomizer).
Manabite artwork and palette by **Tomm (Discord)**, used with permission.
LGPL-2.1-or-later; buildable source and applicable dependency licenses are included.
