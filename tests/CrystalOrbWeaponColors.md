# Crystal Orb weapon colours - accepted production feature

The eight weapon identities and Grand Palace palettes were visually accepted on 2026-12-14, including static weapon-room palette cycling. Representative manual gameplay passed; this does not assert individual manual activation passes for every combination. Acceptance is recorded in CrystalOrbWeaponColorsAcceptance.json. Production Open World generation automatically installs the accepted colours whenever resolved weapon requirements occur in Mixed or Weapon Only mode. No new checkbox is introduced. Weapon Crafting and the completed spell/boss projects are unchanged.

## Playable diagnostic

ROM: `D:\views\tools\bots\SecretOfManaRandomizer\.codex-build\orb-weapon-colors-20261214\roms\Crystal-Orb-Weapon-Colors-Level20-Visual-Prototype1-Final.sfc`

SHA-256: `DCC0A34DAA54FA306D5B98C9F46B9704D875F1A5B522D1B3A0204C0838C83B35`

Seed: `Orb-Weapon-Colours-20261214`. Girl, level 20; all three characters and eight weapons; rank-6 weapons, level-8 magic, 99 MP, four Faerie Walnuts and diagnostic gear. Party Spell Shuffle, 25% Spell Removal and production Weapon Crafting are enabled in the diagnostic for coexistence checks. Remaining world Orbs retain Mixed-mode requirements.

Start a **New Game**, finish the Sword pickup, then use the two guides at the familiar hub:

- Northern guide: Glove, Sword, Axe, Spear.
- Eastern guide: Whip, Bow, Boomerang, Javelin.
- The first seven rooms have a save NPC on the central aisle. Use Magic Rope and the two hub guides to change rooms; off-aisle in-room travel guides were removed after controller access checks.
- Magic Rope returns to the hub from all eight rooms. Use it to leave the eighth/Javelin room, which has no travel NPC.

The native Grand Palace has **seven** requirement rooms. The eighth is a diagnostic-only copy of its scenery in the Earth Orb room. It keeps the existing weapon checker and uses its own clear flag; it is not a production map change. The diagnostic room copy is solely to compare all eight weapon identities in one ROM.

## Accepted identities

| Weapon | Colour identity |
|---|---|
| Glove | Rose quartz / pink |
| Sword | Steel / blue-grey |
| Axe | Copper / orange-brown |
| Spear | Crimson / red |
| Whip | Indigo / blue-violet |
| Bow | Turquoise / green-cyan |
| Boomerang | Cobalt / royal blue |
| Javelin | Orchid / magenta |

Spear and Javelin deliberately use very different hues. Native elemental colours remain unchanged. The eight visual assignments are manually accepted; individual activation combinations were not all manually tested.

## Rendered comparisons

All frames are actual Mesen output. Images are cropped/assembled without recolouring or resampling.

- `.codex-build/orb-weapon-colors-20261214/comparison/Orb-Element-and-Weapon-Comparison.png`: eight existing elemental Orbs and eight proposed weapon Orbs, at native pixel resolution.
- `.codex-build/orb-weapon-colors-20261214/comparison/Grand-Palace-Weapon-Rooms.png`: all eight weapon-room framebuffers, each 256Ã—224.
- `comparison/weapons/` and `comparison/native/`: separate original frame captures.
- `comparison/rendered-palettes.json`: actual visible Orb CGRAM entries.
- `comparison/pixel-verification.json`: 437â€“447 rendered pixels and ten visible shades matched to the expected palettes for each weapon.

## Implementation and ownership

The existing CrystalOrbColors processor initializes the native Analyzer colour animation through E011; weapon Orbs retain its neutral $80 state internally and receive their accepted visible palette from the final colour processor. Grand Palace elemental recolouring selects native map palette sets through map headers.

Tracing actual rendering established that the visible crystal uses the native **fifteen-colour sprite palette**, not the separate five-colour effect palette. The new hook replaces only the source LDA at C1:E05A for an aligned nonplayer Orb record, its native $55 sprite palette, and a map with a resolved SpecificWeapon requirement. The native caller still writes both the live palette and its DF00 restoration copy. Native colour rotation, glints, shape, tile graphics and animation drivers remain in place. The accepted Spell Shuffle palette hooks are untouched.

One authoritative BGR555 ramp definition in CrystalOrbWeaponColors supplies both outputs:

- Orb shading comes from the original native $55 fifteen-colour palette.
- Room shading comes from native neutral/Shade Grand Palace palette set 92, preserving the native luminance structure and highlights.

The room source hook at C1:F657 selects allocated expanded-ROM palette data by the actual map. No shared palette set is overwritten, no extra OBJ/VRAM palette bank is allocated, and party/enemy palettes retain their original ownership. IDs unused in map headers are not assumed to be safe storage: later apparent palette IDs overlap native non-palette data.

Only weapon-room palette cycling is frozen to keep the requirement identity stable. Native tile animation and Orb palette rotation continue. Elemental rooms keep their existing recolouring and animation. There are no symbols, additional sprites, new overlays, requirement rolls, event changes, gameplay hooks or save-format changes in the colour implementation.

## Verification

- Isolated Debug build: **0 errors**, 27 existing warnings.
- **27,050** focused native-instruction assertions: all weapon palettes, fifteen-entry ownership, native player/NPC fallbacks, room source indexing, inactive/no-requirement byte identity, all eight correct weapons and incorrect-weapon rejection across all three player owners, and one-shot checker/event ownership.
- Melee checks execute the existing emitted contact hook. Bow, Boomerang and Javelin checks execute the existing projectile hook. These are native-code execution tests, **not eight controller-driven manual activation passes**.
- Requirement/resolver, Mixed-mode generation and reachability regressions passed. Correct and incorrect weapon dependencies and elemental dependencies remain distinct.
- All eight final-ROM Orb CGRAM palettes match the authoritative source modulo native rotation. Actual rendered pixels also match; this is not just an intermediate-buffer test.
- All eight delivered-ROM weapon rooms rendered in Mesen. Both hub NPC pages and access to the eighth/Javelin room passed controller interaction checks. Native elemental reference frames came from the control ROM's native element animation, without the weapon-colour hook.
- Controller-driven fullscreen weapon-status entry/return passed for all three party members. Palette code/data were verified byte-identical after the subsequent diagnostic-only NPC access correction. Used BG colours, Orb palette membership, world BG/FG tile buffers and collision caches remained correct. Streaming VRAM and animated CHR are not treated as immutable frame snapshots; transparent BG entry-zero differences are excluded.
- Fresh isolated save fixture `fixtures/OrbColors-Save-Final-Independent.sfc` is byte-identical to the delivered ROM. The fixture seeded a clear flag, then used native save, reset, controller selection of Game File/slot 0 and Continue. It loaded map 421 with the flag preserved; cleared re-entry to map 420 did not respawn the Orb. This verifies persistence/presentation; the fixture clear flag was not a claim of natural Orb activation.
- Diagnostic regeneration is deterministic, including exact final-ROM hash. Functional RNG, event scripts, original elemental/shared palette tables and accepted spell/fullscreen hooks are unchanged relative to the colour-disabled control.
- Historical inactive-prototype baselines remain byte-identical. Final active production checks are recorded below.
- Production boss pools remain **1,444 / 1,444**.

Evidence is under `.codex-build/orb-weapon-colors-20261214/`: `final-access-checks.log`, `delivered-render.log`, `final-runtime3.log` (three completed menu checks; its later original save-harness failure was superseded), `final-isolated-save.log`, `hub-guides-final.log`, `production-check.log`, and comparison JSON files. Earlier save harnesses selected New Game or attempted to choose a file before answering the save dialogue; no game code was changed to accommodate those harness errors.

## Preserved diagnostic instructions

1. Review the eight weapon colours against the elemental comparison, particularly Spear versus Javelin and the closest elemental hues. Confirm each room and Orb communicate the same requirement.
2. In each weapon room, try a wrong weapon, then the named weapon. Use actual projectiles for Bow, Boomerang and Javelin; no charge is required.
3. Check one fullscreen weapon-status return and continued Orb animation, then travel between rooms.
4. Optionally save after an activation, reset, choose **Game File** and that save, and confirm the cleared state/colours. Magic Rope returns to the hub.

Visual acceptance is complete; no further palette redesign or manual retesting is requested. The installer uses every resolved SpecificWeapon route (all 14 current locations), including Upper Land; only Grand Palace maps 420–426 receive room recolouring. All seven non-Palace map headers and their native background palette sources are covered by the global regression suite. The acceptance record distinguishes representative manual gameplay from automated coverage. Existing diagnostics and player ROMs/saves are preserved.

## Global coverage

`CrystalOrbGlobalColors.Tests.ps1` checks the authoritative route list against all 14 reviewed sites and executes the native sprite loader for all eight weapon identities at every site. It checks unchanged non-Palace headers/background palette reads, untouched shared palette tables and a byte-identical no-op for Magic-only requirements.

| Location | Map | Orb weapon colours | Additional room recolouring |
|---|---:|---|---|
| Earth Palace | 291 | Yes | No |
| Matango | 307 | Yes | No |
| Fire Palace 1 | 348 | Yes | No |
| Fire Palace 2 | 345 | Yes | No |
| Fire Palace 3 | 240 | Yes | No |
| Upper Land | 41 | Yes | No |
| Luna Palace | 35 | Yes | No |
| Grand Palace 1–7 | 420–426 | Yes | Yes |

Absent/disabled Orbs have no active requirement and are not introduced by the colour feature. Magic requirements retain native elemental colours. Rendering fixtures use actual native maps and native door entry near the Orbs; fixed requirements, visibility/supplies and debug travel are diagnostic-only, not production progression changes or new manual acceptance.

Rendered global verification (Mesen): Upper Land/Javelin, Matango/Axe, Fire Palace/Bow and Luna Palace/Spear all showed the accepted weapon palettes. Actual visible pixels matched their fifteen-entry OBJ palettes. Non-Palace background palette members and collision caches matched the neutral control; native decorative palette cycling remained active (phase differences allowed). Evidence: `.codex-build/orb-weapon-production-20261214/global-native-entry/comparison/Global-Orb-Weapon-Colors.png` and `results.json`. The global native-loader suite passed 2,090 assertions.

## Production integration

The Open World processor runs after accepted boss, spell and crafting hooks and before the seed/hash display. Its production path accepts only the seven Grand Palace maps for room recolouring; the old diagnostic eighth-room marker is ignored. Every resolved SpecificWeapon map remains eligible for Orb recolouring. Off mode and active modes that resolve no weapon requirements emit no hook/data and change no output bytes. Test supplies, fixed requirements, room copies and travel NPCs are compiled only in test helpers, not the application.

Final production verification on the isolated committed-source Release build:

- Release build: **0 errors**, 27 existing warnings.
- Off and Magic-only resolved configurations are byte-identical to the same production pipeline without the colour processor. Mixed and Weapon Only install the accepted colours automatically; existing setting values remain `off,on,weaponOnly`, with no new colour setting.
- Repeated generation is deterministic. Weapon Crafting, Party/Per Character Spell Shuffle, Percentage Spell Removal, randomized roles and duplicate roles are covered. Destination events, gameplay requirements, functional RNG and collision/map pieces remain unchanged.
- Final emitted production code/data match the accepted installer core. The legacy diagnostic regenerates to its exact accepted SHA-256 with **27,050** native-instruction assertions passing. The global suite passed **2,090** assertions; requirement/reachability and correct/incorrect weapon regressions also passed.
- No diagnostic maps, doors, equipment, supplies or travel-NPC events enter production. All **1,444 / 1,444** individual boss/location combinations remain available.
- Final logs and generation hashes are in `.codex-build/orb-weapon-production-20261214/`: `isolated-production-checks.log`, `isolated-production/results.json`, `production-isolated-build.log`, `accepted-replay.log`, `requirements-final.log` and `activation-final.log`.

No additional manual acceptance is required. The accepted limitation is static weapon-room palette cycling; native Orb animation and elemental-room behaviour are preserved.
