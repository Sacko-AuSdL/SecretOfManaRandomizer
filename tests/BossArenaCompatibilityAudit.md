# Open World boss arena compatibility and redirect architecture audit

Audit date: 2026-10-14. Branch: `feat/open-world-gameplay-options`.
Snapshot: HEAD `1fabbb3`, **including the current uncommitted Doppelganger Phase 1 implementation**.
Upstream comparison: local `upstream/main`, `1404b7b` (not a claim about a newer remote revision).

This is a design document, not an enabled compatibility list. No production
logic, map, event, RNG or candidate pool was changed for this audit. No ROMs
were generated and no seed sweep was run.

## 1. Conclusions and recommended first stage

The general model is feasible, but it requires **a shared binding/resource layer
plus explicit encounter and destination adapters**, not one generic death-event
swap. Arena geometry and the original location's progression must be separated.

Important findings:

- There are **38 logical boss selections and 38 randomized locations** in the
  current Open World selector. Sandship is the existing Mech Rider I location,
  not an additional independent draw. Mana Beast and Tasnica are outside this pool.
- Current Random-mode candidate lists contain **1,046 admitted pairings**:
  38 native identities, 886 direct substitutions and 122 redirect substitutions.
  These are source-support counts, **not 1,046 emulator-verified combinations**.
- Ordinary/donor-arena bosses already replace Lime and Dread: each slot admits
  **30 non-native donor bosses plus its own slime**. Do not propose this as an
  entirely new feature. The remaining exclusions are walls, the other slime,
  Kettle Kin, Tonpole, Triple Tonpole and Doppelgangers.
- The obvious scaling barriers are finite map IDs, bank-8 descriptor storage,
  singleton redirect bindings, global per-species position/stat writes, and
  destination event chains that do not always leave their arena.
- There is no evidence that all existing whitelist exclusions are fundamental
  engine incompatibilities. Conversely, an arena import or a candidate-list
  entry is not evidence of runtime safety.

**Recommended first implementation stage, pending approval:** introduce a
generation-time `BossEncounterBinding`/capability registry that wraps the proven
adapters without rewriting them; pilot a normal single-actor donor adapter for
**Frost Gigas in Jehk**, retaining Jehk's existing prize, return and full HP/MP
restoration. It can reuse the current private reverse-map capacity and native
Frost piece references, so it need not begin with a global map-loader rewrite.
Then add Minotaur only after allocating/importing its complete geometry safely.
The registry must describe *all* existing redirects, not just Doppelgangers.
No additional pairing should enter Random/Swap until deterministic structural
tests and manual acceptance pass. This is a small architecture pilot, not the
endpoint of expansion.

The user has accepted Phase 1 in both directions and Three-Sprites completion,
including normal Game Over after valid equipment. Keep that implementation.
The occasional Boy-shadow ghost in Three-Sprites remains **unconfirmed ownership
and cause**. Do not bundle an invented visual fix into redirect infrastructure.

## 2. Scope, extraction method and source authority

The matrix below comes from the current `getOpenWorldRandomPool` and
`canSwapInOpenWorld` methods, evaluated read-only against the already-built
isolated Debug assembly matching the production sources under review. Native
species, object events and base-piece extents were read from the headerless US
ROM through repository utilities. `tests/BossCompatibilityMatrix.csv` supplied
arena keys, but **its raw pools are not the effective Open World pools**:
Lime, Dread, Triple and Doppelganger adapters add/replace candidates dynamically.
All 38 effective Random lists contained unique entries in this snapshot.

Primary source references:

| Source | Relevant contract |
| --- | --- |
| [BossSwaps.cs](../SoMRandomizer/processing/common/BossSwaps.cs), `process`, lines 38, 155, 209, 315, 359, 446, 484, 536, 695, 790 | Modes, logical locations, uniqueness, plando, selection, physical arena choice, global positions/stats, adapter dispatch. |
| [VanillaBossMaps.cs](../SoMRandomizer/processing/common/VanillaBossMaps.cs), arena definitions and `VanillaBossMap` | Native map/object IDs, raw pools, spawn/entry positions, collision layers, piece exclusions and per-map callbacks. |
| [DoomWallBossArenaRedirect.cs](../SoMRandomizer/processing/common/DoomWallBossArenaRedirect.cs), `requiresRedirect/create` | Donor arena copies for the Northtown Doom location. |
| [LimeSlimeBossArenaRedirect.cs](../SoMRandomizer/processing/common/LimeSlimeBossArenaRedirect.cs), `canSwapInOpenWorld`, `createLimeInForeignSlot`, `createForeignBossInShadeSlot`, `patchLimeEntryEvent`, `patchLimeDeathEvent` | Bidirectional slime/ordinary routing, restricted entry list and neutral presentation boundary. |
| [DreadSlimeBossArenaRedirect.cs](../SoMRandomizer/processing/common/DreadSlimeBossArenaRedirect.cs), `ENTRIES/create*/patchEvents` | Bidirectional Dread routing and preserved Fortress tail. |
| [TripleTonpoleBossArenaRedirect.cs](../SoMRandomizer/processing/common/TripleTonpoleBossArenaRedirect.cs), `ENTRY_DOORS/ICE_BOSSES/create/CountingDeath` | Independent Ice location, transformed actors, exact-three completion and foreign private arena. |
| [DoppelgangerBossArenaRedirect.cs](../SoMRandomizer/processing/common/DoppelgangerBossArenaRedirect.cs), `getOpenWorldRandomPool/createForeign/createReverse/patchEvents` | Synthetic selection, native three actors, all-three status gate and Jehk-owned restoration. |
| [GeneratedMapUtil.cs](../SoMRandomizer/processing/common/GeneratedMapUtil.cs), `importVanillaBossArena` | Donor headers/pieces, consolidation, door-tile filtering and generic object construction. |
| [PrizeEvents.cs](../SoMRandomizer/processing/openworld/events/PrizeEvents.cs) / [OpenWorldSupportingEvents.cs](../SoMRandomizer/processing/openworld/events/OpenWorldSupportingEvents.cs) | Authoritative slot rewards, flags, returns and special entry/death edits. |
| [SandshipEvents.cs](../SoMRandomizer/processing/openworld/events/SandshipEvents.cs), `process/afterVictory` | Mech Rider I location: combat clear vs. later Captain reward. |
| [OpenWorldGenerator.cs](../SoMRandomizer/processing/openworld/OpenWorldGenerator.cs), constructor | BossSwaps -> EnemySwaps -> event generation -> scaling -> placement; later role/AI helpers. |
| [RomGenerator.cs](../SoMRandomizer/processing/common/RomGenerator.cs), serialization around lines 375-402 | Events, pieces, doors, full maps, then custom event handlers. |
| [OpenWorldGoalProcessor.cs](../SoMRandomizer/processing/openworld/OpenWorldGoalProcessor.cs), `process` / [OpenWorldLocations.cs](../SoMRandomizer/processing/openworld/randomization/OpenWorldLocations.cs), `getForSelectedOptions` | Goal accessibility and prize/simulator dependencies are separate from boss selection. |

## 3. Full boss/location inventory and pairing matrix

The complete matrix covers **1444 pairings**. Rows are destination
locations; column IDs identify selected encounters in the inventory. Cells mean:

- **N**: implemented native identity (not a new placement).
- **D**: implemented direct substitution, including existing header/collision adaptations.
- **R**: implemented private/donor-arena redirect.
- **P**: currently blocked; a donor-arena redirect is an engineering candidate.
  A destination adapter, allocation and Mesen acceptance are still required.
- **B**: currently blocked; an encounter-specific and/or destination-specific
  adapter is required (slime, trio, trial), not just a pool edit.
- **U**: insufficiently understood/non-pool encounter; listed separately below.
- **\*** after N/D/R: Random admits the pair, but the pairwise Swap predicate
  does not. N* can still remain as the initial native assignment in Swap.

P/B are **proposals, not implemented support**. No P is a statement that a
particular imported fight is already safe. No blocked pairing was elevated to
proven direct support. Pairwise entries also do not override singleton, plando,
resource, goal-accessibility or reciprocal-Swap constraints.

### Boss and destination inventory

ID 80 is the synthetic Triple encounter; ID 81 is the synthetic shadow trio.
Neither is written as an enemy species. Death below means the native object
callback, except where an encounter uses its own completion gate.

| ID | Encounter / destination | Map | Completion | Base piece extent | Raw object count | Random / Swap admissions |
| --- | --- | --- | --- | --- | --- | --- |
| 81 | Doppelgangers | 72 / 48 | 4E5 (exit gate) | 2C8 32x32 | 3 | 2 / 2 |
| 57 | Mantis Ant | 260 / 104 | 112 | 014 30x30 | 1 | 31 / 30 |
| 58 | Wall Face | 166 / A6 | 16E | 0DD 22x30 | 1 | 35 / 10 |
| 59 | Tropicallo | 290 / 122 | 1B9 | 066 50x80 | 3 | 30 / 29 |
| 5A | Minotaur | 347 / 15B | 2CA | 187 40x40 | 1 | 27 / 26 |
| 5B | Spikey Tiger | 310 / 136 | 1E2 | 0C9 26x34 | 1 | 27 / 26 |
| 5C | Jabberwocky | 143 / 8F | 20C | 025 40x72 | 3 | 30 / 29 |
| 5D | Spring Beak | 60 / 3C | 251 | 126 30x30 | 1 | 27 / 26 |
| 5E | Frost Gigas | 364 / 16C | 66D | 20C 20x24 | 1 | 30 / 29 |
| 5F | Snap Dragon | 430 / 1AE | 4B8 | 2AF 50x60 | 7 | 27 / 26 |
| 60 | Mech Rider 1 | 340 / 154 | 2A1 | 1F2 39x32 | 1 | 23 / 22 |
| 61 | Doom's Wall | 407 / 197 | 553 | 26B 22x30 | 1 | 34 / 2 |
| 62 | Vampire | 408 / 198 | 559 | 0D5 30x30 | 3 | 27 / 26 |
| 63 | Metal Mantis | 377 / 179 | 527 | 25E 32x28 | 1 | 25 / 24 |
| 64 | Mech Rider 2 | 100 / 64 | 52F | 24B 48x36 | 2 | 26 / 25 |
| 65 | Kilroy | 317 / 13D | 36A | 091 40x40 | 1 | 23 / 22 |
| 66 | Gorgon Bull | 119 / 77 | 5A5 | 2DC 32x32 | 1 | 27 / 26 |
| 68 | Boreal Face | 79 / 4F | 381 | 195 32x32 | 1 | 27 / 26 |
| 69 | Great Viper | 325 / 145 | 282 | 0E9 120x120 | 1 | 27 / 26 |
| 6A | Lime Slime | 489 / 1E9 | 544 | 1B7 24x24 | 1 | 31 / 31 |
| 6B | Blue Spike | 111 / 6F | 5A2 | 2DC 32x32 | 1 | 27 / 26 |
| 6D | Hydra | 434 / 1B2 | 59B | 306 23x31 | 4 | 27 / 26 |
| 6E | Watermelon | 238 / EE | 4B4 | 36C 27x24 | 1 | 35 / 10 |
| 6F | Hexas | 418 / 1A2 | 4A2 | 082 32x52 | 3 | 27 / 26 |
| 70 | Kettle Kin | 46 / 2E | 4CA | 361 22x22 | 4 | 27 / 26 |
| 71 | Tonpole | 277 / 115 | 233 | 032 40x40 | 1 | 22 / 21 |
| 80 | Triple Tonpole | 361 / 169 | 66A (three actors) | 1D7 24x28 | 3 | 22 / 22 |
| 72 | Mech Rider 3 | 237 / ED | 4A4 | 343 36x34 | 1 | 26 / 25 |
| 73 | Snow Dragon | 230 / E6 | 5EF | 354 29x30 | 1 | 32 / 6 |
| 74 | Fire Gigas | 495 / 1EF | 237 | 082 32x52 | 1 | 30 / 29 |
| 75 | Red Dragon | 231 / E7 | 5F3 | 353 34x31 | 1 | 32 / 6 |
| 76 | Axe Beak | 213 / D5 | 5F1 | 30B 36x36 | 1 | 27 / 26 |
| 77 | Blue Dragon | 232 / E8 | 5F7 | 352 26x36 | 1 | 32 / 6 |
| 78 | Buffy | 244 / F4 | 422 | 348 82x100 | 1 | 27 / 26 |
| 79 | Dark Lich | 246 / F6 | 42D | 36F 36x40 | 3 | 32 / 6 |
| 7B | Dragon Worm | 204 / CC | 5ED | 36D 34x40 | 1 | 27 / 26 |
| 7C | Dread Slime | 488 / 1E8 | 425 | 1B7 24x24 | 1 | 31 / 31 |
| 7D | Thunder Gigas | 226 / E2 | 5F5 | 327 40x50 | 1 | 27 / 26 |

### Pairing matrix, columns 1-19

| Destination | 81 | 57 | 58 | 59 | 5A | 5B | 5C | 5D | 5E | 5F | 60 | 61 | 62 | 63 | 64 | 65 | 66 | 68 | 69 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 81 Doppelgangers | N | R | B | B | B | B | B | B | B | B | B | B | B | B | B | B | B | B | B |
| 57 Mantis Ant | R | N* | P | D | D | D | D | D | D | D | D | P | D | D | D | D | D | D | D |
| 58 Wall Face | B | D* | N | D* | D* | D* | P | D* | D* | D* | D* | D | D* | D* | D* | D* | D* | D* | D* |
| 59 Tropicallo | B | D | P | N* | D | D | D | D | D | D | D | P | D | D | D | D | D | D | D |
| 5A Minotaur | B | D | P | D | N* | D | D | D | D | D | D | P | D | D | D | D | D | D | D |
| 5B Spikey Tiger | B | D | P | D | D | N* | D | D | D | D | D | P | D | D | D | D | D | D | D |
| 5C Jabberwocky | B | D | P | D | D | D | N* | D | D | D | D | P | D | D | D | D | D | D | D |
| 5D Spring Beak | B | D | P | D | D | D | D | N* | D | D | D | P | D | D | D | D | D | D | D |
| 5E Frost Gigas | B | D | P | D | D | D | D | D | N* | D | D | P | D | D | D | D | D | D | D |
| 5F Snap Dragon | B | D | P | D | D | D | D | D | D | N* | D | P | D | D | D | D | D | D | D |
| 60 Mech Rider 1 | B | D | P | D | D | D | P | D | D | D | N* | P | P | D | D | D | D | D | D |
| 61 Doom's Wall | B | R* | D | R* | R* | R* | R* | R* | R* | R* | R* | N | R* | R* | R* | R* | R* | R* | R* |
| 62 Vampire | B | D | P | D | D | D | D | D | D | D | D | P | N* | D | D | D | D | D | D |
| 63 Metal Mantis | B | D | P | D | D | D | P | D | D | D | D | P | D | N* | D | D | D | D | D |
| 64 Mech Rider 2 | B | D | P | D | D | D | P | D | D | D | D | P | P | D | N* | D | D | D | D |
| 65 Kilroy | B | D | P | D | D | D | P | D | D | D | D | P | P | D | D | N* | D | D | D |
| 66 Gorgon Bull | B | D | P | D | D | D | D | D | D | D | D | P | D | D | D | D | N* | D | D |
| 68 Boreal Face | B | D | P | D | D | D | D | D | D | D | D | P | D | D | D | D | D | N* | D |
| 69 Great Viper | B | D | P | D | D | D | D | D | D | D | D | P | D | D | D | D | D | D | N* |
| 6A Lime Slime | B | R | P | R | R | R | R | R | R | R | R | P | R | R | R | R | R | R | R |
| 6B Blue Spike | B | D | P | D | D | D | D | D | D | D | D | P | D | D | D | D | D | D | D |
| 6D Hydra | B | D | P | D | D | D | D | D | D | D | D | P | D | D | D | D | D | D | D |
| 6E Watermelon | B | D* | D | D* | D* | D* | P | D* | D* | D* | D* | D | D* | D* | D* | D* | D* | D* | D* |
| 6F Hexas | B | D | P | D | D | D | D | D | D | D | D | P | D | D | D | D | D | D | D |
| 70 Kettle Kin | B | D | P | D | D | D | D | D | D | D | D | P | D | D | D | D | D | D | D |
| 71 Tonpole | B | D | P | P | D | P | D | P | D | D | D | P | D | D | D | D | D | P | D |
| 80 Triple Tonpole | B | D | B | B | D | B | D | B | D | D | D | B | D | D | D | D | D | B | D |
| 72 Mech Rider 3 | B | D | P | D | D | D | P | D | D | D | D | P | P | D | D | D | D | D | D |
| 73 Snow Dragon | B | D* | D | D* | D* | D* | P | D* | D* | D* | D* | D | D* | D* | D* | D* | D* | D* | D* |
| 74 Fire Gigas | B | D | P | D | D | D | D | D | D | D | D | P | D | D | D | D | D | D | D |
| 75 Red Dragon | B | D* | D | D* | D* | D* | P | D* | D* | D* | D* | D | D* | D* | D* | D* | D* | D* | D* |
| 76 Axe Beak | B | D | P | D | D | D | D | D | D | D | D | P | D | D | D | D | D | D | D |
| 77 Blue Dragon | B | D* | D | D* | D* | D* | P | D* | D* | D* | D* | D | D* | D* | D* | D* | D* | D* | D* |
| 78 Buffy | B | D | P | D | D | D | D | D | D | D | D | P | D | D | D | D | D | D | D |
| 79 Dark Lich | B | D* | D | D* | D* | D* | P | D* | D* | D* | D* | D | D* | D* | D* | D* | D* | D* | D* |
| 7B Dragon Worm | B | D | P | D | D | D | D | D | D | D | D | P | D | D | D | D | D | D | D |
| 7C Dread Slime | B | R | P | R | R | R | R | R | R | R | R | P | R | R | R | R | R | R | R |
| 7D Thunder Gigas | B | D | P | D | D | D | D | D | D | D | D | P | D | D | D | D | D | D | D |

### Pairing matrix, columns 20-38

| Destination | 6A | 6B | 6D | 6E | 6F | 70 | 71 | 80 | 72 | 73 | 74 | 75 | 76 | 77 | 78 | 79 | 7B | 7C | 7D |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 81 Doppelgangers | B | B | B | B | B | B | B | B | B | B | B | B | B | B | B | B | B | B | B |
| 57 Mantis Ant | R | D | D | P | D | D | D | R | D | P | D | P | D | P | D | P | D | R | D |
| 58 Wall Face | R | D* | P | D | D* | D* | D* | R | D* | D | D* | D | D* | D | D* | D | D* | R | D* |
| 59 Tropicallo | R | D | D | P | D | D | D | R | D | P | D | P | D | P | D | P | D | R | D |
| 5A Minotaur | B | D | D | P | D | D | D | B | D | P | D | P | D | P | D | P | D | B | D |
| 5B Spikey Tiger | B | D | D | P | D | D | D | B | D | P | D | P | D | P | D | P | D | B | D |
| 5C Jabberwocky | R | D | D | P | D | D | D | R | D | P | D | P | D | P | D | P | D | R | D |
| 5D Spring Beak | B | D | D | P | D | D | D | B | D | P | D | P | D | P | D | P | D | B | D |
| 5E Frost Gigas | R | D | D | P | D | D | D | R | D | P | D | P | D | P | D | P | D | R | D |
| 5F Snap Dragon | B | D | D | P | D | D | D | B | D | P | D | P | D | P | D | P | D | B | D |
| 60 Mech Rider 1 | B | D | P | P | D | D | D | B | D | P | D | P | D | P | P | P | D | B | D |
| 61 Doom's Wall | B | R* | R* | R* | R* | R* | R* | B | R* | R* | R* | R* | R* | R* | R* | R* | R* | B | R* |
| 62 Vampire | B | D | D | P | D | D | D | B | D | P | D | P | D | P | D | P | D | B | D |
| 63 Metal Mantis | B | D | P | P | D | D | D | B | D | P | D | P | D | P | D | P | D | B | D |
| 64 Mech Rider 2 | R | D | P | P | D | D | D | R | D | P | D | P | D | P | P | P | D | R | D |
| 65 Kilroy | B | D | P | P | D | D | D | B | D | P | D | P | D | P | P | P | D | B | D |
| 66 Gorgon Bull | B | D | D | P | D | D | D | B | D | P | D | P | D | P | D | P | D | B | D |
| 68 Boreal Face | B | D | D | P | D | D | D | B | D | P | D | P | D | P | D | P | D | B | D |
| 69 Great Viper | B | D | D | P | D | D | D | B | D | P | D | P | D | P | D | P | D | B | D |
| 6A Lime Slime | N | R | R | R | R | P | P | B | R | R | R | R | R | R | R | R | R | B | R |
| 6B Blue Spike | B | N* | D | P | D | D | D | B | D | P | D | P | D | P | D | P | D | B | D |
| 6D Hydra | B | D | N* | P | D | D | D | B | D | P | D | P | D | P | D | P | D | B | D |
| 6E Watermelon | R | D* | P | N | D* | D* | D* | R | D* | D | D* | D | D* | D | D* | D | D* | R | D* |
| 6F Hexas | B | D | D | P | N* | D | D | B | D | P | D | P | D | P | D | P | D | B | D |
| 70 Kettle Kin | B | D | D | P | D | N* | D | B | D | P | D | P | D | P | D | P | D | B | D |
| 71 Tonpole | B | P | D | P | D | D | N* | R | D | P | D | P | P | P | D | P | D | B | D |
| 80 Triple Tonpole | B | B | D | B | D | D | D | N | D | B | D | B | B | B | D | B | D | B | D |
| 72 Mech Rider 3 | R | D | P | P | D | D | D | R | N* | P | D | P | D | P | P | P | D | R | D |
| 73 Snow Dragon | B | D* | P | D | D* | D* | D* | B | D* | N* | D* | D | D* | D | D* | D | D* | B | D* |
| 74 Fire Gigas | R | D | D | P | D | D | D | R | D | P | N* | P | D | P | D | P | D | R | D |
| 75 Red Dragon | B | D* | P | D | D* | D* | D* | B | D* | D | D* | N* | D* | D | D* | D | D* | B | D* |
| 76 Axe Beak | B | D | D | P | D | D | D | B | D | P | D | P | N* | P | D | P | D | B | D |
| 77 Blue Dragon | B | D* | P | D | D* | D* | D* | B | D* | D | D* | D | D* | N* | D* | D | D* | B | D* |
| 78 Buffy | B | D | D | P | D | D | D | B | D | P | D | P | D | P | N* | P | D | B | D |
| 79 Dark Lich | B | D* | P | D | D* | D* | D* | B | D* | D | D* | D | D* | D | D* | N* | D* | B | D* |
| 7B Dragon Worm | B | D | D | P | D | D | D | B | D | P | D | P | D | P | D | P | N* | B | D |
| 7C Dread Slime | B | R | R | R | R | P | P | B | R | R | R | R | R | R | R | R | R | N | R |
| 7D Thunder Gigas | B | D | D | P | D | D | D | B | D | P | D | P | D | P | D | P | D | B | N* |

Counts: N=38, D=886, R=122, P=233, B=165; total 1,444.
The 38 native identities plus 886 direct and 122 redirect pairings are the
1,046 Random admissions. Swap admissions total 833. These are capability
snapshots, not probability estimates or emulator acceptance counts.

### Other encounters, auxiliary actors and non-pool species

| Encounter/species | Current status; classification for proposed independent placements |
| --- | --- |
| Mana Beast `7F` | Fixed final encounter; not a `BossSwaps` slot/candidate. Special Mode-7/state-machine, final event/credits and Mana Sword mechanics require a separate adapter; **U** for every proposed cross-placement. Cosmetic Manabite does not establish combat relocation safety. |
| Tasnica miniboss | Not in this 38-slot selector. `PrizeEvents` event `2D1` uses its own actor test and unlocks an NPC/story sequence. **B/U**, not an ordinary boss-pool entry. |
| Brambler `67` | Spawned by Tropicallo/Boreal; not a standalone logical boss. **U** until spawning/completion semantics are independently established. |
| Chamber's Eye `6C`, Doom's Eye `7E` | Wall child actors, not standalone rewards. Preserve parent/child statistics and runtime spawning; **U** as independent encounters. |
| Biting Lizard `7A` | Tonpole's transformation result, not an independently selected candidate. Source notes it may work solo, but that is not a validated contract. **B/U** for standalone randomization. |
| Boy/Girl/Sprite shadows `2E/3F/20` | Physical members of selection `81`, never three separate randomized boss/prize locations. |
| Native Jabber phases / multiple Kettle NPC objects | Object variants within a logical location, not additional draws. |

### Potential direct replacements, separately from current support

No currently blocked pair is promoted to proven direct compatibility by this
audit. The most useful **likely direct experiments** are three shadows in normal
Mantis geometry (30x30), then Tropicallo's normal-display combat sub-area,
Jabber's combat area, and Frost's smaller 20x24 room. Their current classification
stays R/B, not D. Direct experiments need three relocated objects, validated
walkable positions/graphics, stable actor identities and one all-three gate.
Jabber's three phase objects are not spare actor slots; Tropicallo's other
objects are post-fight NPCs. Neither may simply be overwritten.

Room/piece dimensions measure stored geometry, not walkable floor. Great Viper's
120x120 base is a blank background piece, **not** a 120x120 combat floor. Header
special-display bits on walls/dragons are not proof they use the same hardware
Mode-7 rendering path as the slimes. Treat display, collision and animation
contracts individually.

## 4. What the current architecture actually does

### Selection and weighting

`opBosses` has `vanilla/swap/random`, default `random`. Vanilla bypasses
`BossSwaps`; it does not disable the rest of Open World's supporting events.
Random chooses from each effective candidate array with
`randomFunctional.Next() % Length`, then rejects already-used singleton bosses.
There is no duplicate-array weighting in the 38 audited pools, but modulo bias,
location order and singleton rejection mean **candidate counts are not measured
final probabilities**. No statistics were run.

Swap tries at most 100 compatible exchanges per unplanned slot. Both directions
must pass their admission method and planned slots cannot be stolen. Native
identities can remain even if a raw Swap list excludes moving that boss back.
There are 833 pairwise Swap admissions; this is not 833 possible complete
permutations. The matrix marks 213 Random admissions that fail the pairwise Swap
predicate. In particular ordinary bosses can be drawn for Doom in Random, but
Doom's inherited Swap list remains Wall Face/Doom's Wall. Simply widening one
direction cannot make an otherwise incompatible exchange valid.

Upstream singleton IDs are `58/59/5B/5D/68/6B/76`: Wall Face, Tropicallo, Spikey,
Spring Beak, Boreal, Blue Spike, Axe Beak. Their positions are global patches.
The fork adds `6A/7C/80` to the singleton list for private Lime/Dread/Triple
resources. Doppelgangers `81` are not globally unique: the retained native trial
and the one foreign Mantis trial can coexist, but `createForeign` prevents a
second foreign binding. Plando has special guards for the new encounters, but
legacy ordinary-plando validation is not a uniform capability registry; do not
interpret a forced byte value as an approved pairing.

### Existing redirect contracts

| Adapter | Physical arena | Destination ownership / restrictions |
| --- | --- | --- |
| Doom | Map `1FE/510`; compressed donor pieces `3ED/3F5` | Entry doors `14F/150`; local entry `552`, death `553`, return `314`. 32 donor species; wall parents remain in native 407. Random expansion is implemented, not ordinary Swap expansion. |
| Lime in foreign slot | Map `1FA/506`, exact native Lime geometry and actor bits | Nine audited entry slots; original destination death event. Native entry `(16,12)`, layer 1, transition `80`; death type `0F`. Stage before reward/level-up presentation. |
| Other boss in Shade/Lime slot | Map `1FC/508`, selected donor geometry | 30 donors, no Kettle/Tonpole. Door `03A`; entry `543` selects death type `02`; death `544` sets Shade state, Door `286`, fixed orb, then `542`. This unlocks Shade; it is not an invented direct boss prize. |
| Dread in foreign slot | Map `1F6/502`, native piece `1B7` on both layers | Same nine entry slots; native `(16,12)/layer1/80`, death type `0F`, original slot death + shared neutral stage. |
| Other boss in Dread/Fortress slot | Map `1F8/504`, selected donor geometry | 30 donors. Entry `424/152` changes only special death type; preserve `425`: Fortress flag, death type 2, `731`, **Door C0 -> prize -> Door C0 -> 42C**. |
| Foreign Triple Tonpole | Map `1F4/500`, native Ice pieces `1D7/1D8`, three real `71` actors | Ten entries (nine slime entries plus Undine Tonpole). Private flag `E3`, events `6D2/6D3`, exact-three callbacks; Undine-specific `6D4/147` return bridge. Half-HP balance is Triple-only and includes transformed `7A`. |
| Native Ice Palace slot | Map `361`, Triple or 21 ordinary species | Independent of Undine Cave. Ordinary substitute hides extra actors and preserves `66A` tail; native trio counts three. Existing pool deliberately omits jumping/table bosses, walls, slimes and shadows. |
| Foreign Doppelgangers | Map `1F2/498`, exact native trial pieces `2C8/2C9`, three shadows | Mantis only; events `6D5/6D6`, Potos state, `112`, Door `08E`. Native three actor `4A` comparisons; no global kill counter or death hook. |
| Other boss in Jehk | Map `1F1/497`, currently Mantis geometry only | Door `304`; real death `6BB` arms Jehk flag `3F=5`; `4E5` awards Jehk prize, returns `038`, restores full HP/status through `41B` and MP through `2F84`. Completed re-entry is return-only `6BA`. |

The nine shared slime entry slots are Mantis, Wall Face, Tropicallo, Jabber,
Mech Rider II, Watermelon, Mech Rider III, Frost Gigas and Fire Gigas.
Their entry events/doors are respectively `10C/08D`, `16D/032`, `1BE/051`,
`084/0A0`, `52E/35D`, `4B3/358`, `4A3/3F6`, `66B/2CA`, `236/14B`.
These are **entry/exit contract restrictions**, not a claim other floor geometry
cannot host a slime. Metal Mantis and Hexas, for example, do not automatically
leave their room in their current reward events.

The neutral map is `1FB/507`, Door `10B`, real blank piece `0E9` on both layers,
normal display setup. Shared map-load hook ROM `00BC45` / CPU `C0BC45` invokes
the existing dialogue reset only on this stage and restores regular style
`7EA162=0`. Do not remove this proven pre-message cleanup or revive empty-piece
staging and generic message-delay experiments.

### Destination rewards are not synonymous with boss death

- Tropicallo `1B9` owns two random prizes, fixed orb and progression, return `052`.
- Jabber `20C` clears hostility, opens Water Palace access, returns `0A1`; Luka
  `132` owns two prizes. A donor must not award a fabricated Jabber boss prize.
- Fire Gigas `237`, Tonpole `233`, Great Viper `282`, Spring Beak `251` and
  Lime `544` unlock further location/NPC rewards rather than uniformly awarding
  one random item themselves.
- Sandship boss death `2A1` sets ship clear and returns `1FF`; Captain `2A3`
  awards the random prize once; Morie `2A2` supplies a repeatable hint. The
  destination adapter must preserve that separation and crew/map 91 behavior.
- Frost `66D` includes Ice/Santa flags, orb, prize, return `2CB` and dialogue.
- Metal Mantis `527` refreshes its room and jumps to music; Hexas `4A2` refreshes
  progression in place. Private-arena completion needs an explicit return bridge
  before returning control, not just the existing script unchanged.
- Mech Rider II `52F` chooses a normal return when Drum is in logic and Flammie
  flight otherwise. Mech Rider III `4A4` also unlocks Fortress access.
- Native Dread's accepted same-position double `C0` reload remains authoritative.
- Jehk restoration is location-specific. Never apply it globally to all bosses.

### Goal/settings dependencies

`opGoal=vshort` sets `fastManaFort=true`; `vlong` sets false. `mtr` has different
completion and disables the usual Fortress route; Christmas goals have their
own progression. These options do **not** change the 38 BossSwaps slot inventory
or its candidate pools. They change accessibility, event tails and the locations
that placement/simulation consumes. Buffy/Dread prizes are added by
`OpenWorldLocations` for the Mana Beast goal; short uses whip/cutting dependencies,
long uses the full Fortress prerequisite set. Thus a selected but goal-inactive
boss map is not necessarily a required/randomized prize check.

`preserveEarlyBosses` applies to Vanilla Rando only (Tropicallo/Spikey/Tonpole),
not this OW inventory. Vanilla Rando always swaps and still keeps its inherited
sequential Triple handling. Do not expand its support accidentally. Boss Rush,
Ancient Cave and Chaos have separate importers; synthetic `80/81` must not be
mistaken for native species just because another mode has a special importer.

## 5. Restriction inventory: inherited vs. fork

| Restriction | Origin and real reason | Safe removal direction |
| --- | --- | --- |
| Regular vs. layer-2/header-sensitive pools | Upstream `VanillaBossMaps` and `layer2Bosses` list. Walls, Watermelon, elemental dragons and Dark Lich rely on visual/collision setup. | Native donor template; validate complete display restoration and destination returns. |
| Small/platform/scrolling rooms | Upstream Mech Rider/Metal Mantis/Kilroy and other explicit lists. Relative spawn, attack sweep, jumping/podium and layer constraints. | Redirect instead of widening lists on unmeasured floor space. |
| Global hardcoded position tables | Upstream; native boss scripts are patched per species, not per map. | Keep uniqueness initially; later map/binding-indexed position tables if justified. |
| Slimes excluded from ordinary raw lists | Upstream true Mode-7 entry/body/core assumptions; fork admits nine audited routes and donor swaps into their locations. | Extend destination adapter inventory with tested explicit-return bridges. |
| One foreign Lime, Dread, Triple binding | Fork allocation/workingData singleton, not a fundamental ban on multiple fights. | Immutable per-location bindings plus independently allocated arena identity/state. |
| Jehk only Mantis, shadows only Mantis | Fork Phase-1 gate and fixed Potos/one-map implementation. | General normal-boss donor adapter + destination descriptors; later three-shadow completion adapters. |
| Ice ordinary pool inherited from Tonpole | Fork intentionally conservative after making Ice independent; native multi-actor transformations/counters remain special. | Ordinary donor redirect before adding incompatible direct placements. |
| Kettle Kin/Tonpole omitted from Shade/Fortress donor sets | Fork importer/spawn/transformation validation limits. Current generator deliberately keeps one native boss object. | Explicit multi-object/spawn-aware adapters; not cosmetic pool expansion. |
| Children and Mana Beast excluded | Upstream; children have parent-owned completion, Mana Beast has unique final machinery. | Keep excluded pending separate proven contracts. |
| Native map bounds from output ROM | Previously fixed fork structural corruption. Generated pointers can corrupt preceding native spans/code. | Never regress: origRom owns BOTH native boundaries; outRom receives mutations. |
| Raw entry-door byte scans | Current Lime scans replacement events; Dread has explicit event IDs but still matches bytes. | Structured event commands and named insertion points, not increasingly broad raw-byte replacement. |
| Native donor trigger/flag contamination | Existing generic imports intentionally strip triggers/doors but visibility and object metadata also matter. | Template sanitization + slot adapter; never call the donor's story completion. |

## 6. Recommended reusable architecture

### Binding and adapter separation

Generate one immutable record per selected logical destination:

```text
BossEncounterBinding
  destinationId / logicalSlotMap
  selectedEncounterId (native species or synthetic encounter)
  executionKind (native, direct, donor-copy, special)
  physicalMapId / templateId
  entryEventIds / entryDoorIds / entry contract
  actor definitions / expected slot identities
  authoritative completionEventId / prize-location identities
  persistent completion predicate / re-entry behavior
  cleanup + return contract / destination level bounds
  resource ownership / validation status
```

The ROM owns all bindings simultaneously. A map/door or private wrapper event
identifies a binding; do not select reward routing from one unsaved global
`last boss slot` byte. Prefer distinct physical map IDs per binding. Share
**immutable compressed geometry/palette data**, not completion flags or mutable
actor scripts. If later resource pressure requires a shared physical room,
explicit persistent binding context, save/load recovery and all-entry validation
become prerequisites; it is not a safe first-stage shortcut.

Two adapter axes are necessary:

| Encounter adapter | Duties |
| --- | --- |
| Ordinary single actor | Native object metadata; correct movement/attack positions; one real death callback; no donor story logic. |
| Layer/background-rendered boss | Arena header/display/collision, body/child resources and specialized death sequence. |
| Mode-7 slime | Exact native coordinate/door contract, death type `0F`, body/core frame, stage/reset before any generic message. |
| Transforming trio | Three actor objects, transformed re-entry/balance, once-per-real-death count, reset/revisit/save policy. |
| Three shadows | Fixed three species/appearances and all-three live actor-status gate; do not treat as ordinary `>=57` species. |
| Scripted spawn encounter | Kettle Kin, child-spawners, future stand-alone transformed forms; preserve initialization and object lifecycle. |

Destination adapters own entry gates, persistent clear predicates, rewards,
post-clear map refresh/flags, alternate entry points, return path, healing and
NPC prize handoff. A **combat-clear gate** and a **prize-claimed gate** may be
different (Sandship). Apply the full destination success continuation, not just
its apparent final door/jump. Generated wrapper events may guard/bridge it but
must not duplicate its rewards or borrow donor flags.

### Generation lifecycle

1. Read settings/plando; build goal-aware destination descriptors and encounter capabilities.
2. Select bosses with the existing functional RNG policy. Cache one assignment.
3. Choose direct where the *whole* contract is approved; otherwise choose an approved donor/special template deterministically.
4. Reserve maps/objects/pieces/events/doors/state **before** publishing pointers.
5. Build all bindings and isolated arenas; retain origRom native traversal boundaries.
6. Generate existing destination events/prizes, then bind explicit structured success/entry points.
7. Publish runtime map->binding/scaling metadata, spoilers and location identities; run existing placement/simulation.
8. Serialize events/pieces/doors and safe map structures; audit final ownership and encoded references.

Before a new capability is enabled, migration of each accepted path should be
byte-identical or have a justified equivalence test and Mesen confirmation.
Keep current adapters callable as fallbacks. Existing seeds need not match a
future expanded candidate pool, but identical seed/settings/version must.
Use no gameplay RNG and no untracked second selection when generating events.

### Runtime completion and save/load

Entry checks the destination's completed predicate before spawning actors.
Re-entry after completion follows that destination's return-only path. Death
must come from the bound actor(s), not an exit touch or a global enemy callback.
An all-three gate must not despawn two living actors after the first death.

For slimes, restore death type `02`, enter the proven blank regular stage and
reset dialogue before allowing level-up/orb/prize text. Resume the destination
event and its native return. No player-control interval is permitted on stage.
Do not reset native Game Over state speculatively.

Use existing saved progression/prize flags where sufficient. If a multi-actor
counter or `reward pending` phase needs new state, allocate it per binding and
include it in the actual save/autosave layout; verify reset and revive semantics.
Test soft reset during presentation as well as normal completed re-entry. A
stage-door autosave taken after a clear flag but before the prize must not turn
into a permanently lost reward on load. Do not reorder already-approved native
tails without proving that edge case and preservation requirements.

### Shared position/stat safety

Geometry cloning alone does not remove singleton requirements. BossSwaps writes
Tropicallo/Boreal/Spikey/beak coordinates into global routines/tables, and writes
destination-derived stats into one row per species (`101C00 + 29*species`).
Two copies in different geometries can overwrite each other's contracts.
For early expansion keep singleton rules. When allowing duplicates, either all
instances use the same native geometry/position signature, or add a proven
map-indexed position adapter. Mixed direct/non-native and donor-copy placements
of the same positional boss need explicit conflict handling. Unscaled stat
behavior must also be addressed; scaled mode alone is not sufficient.

Synthetic `80/81` are never enemy-stat indices. Wall eyes and Biting Lizard use
their own child rows. NoEnemies/AI swap/role permutation must not remove or
replace bound encounter actors. MinMaxLevel must derive private map bounds from
the recipient, and boss-growth accounting must count one logical encounter,
not three shadows or three callbacks by accident.

Do not design death-animation dispatch from the old BossSwaps stat-row comment
at offset `+20`: native CPU `C05644` loads that **word into immunity `$E1AA,Y`**.
It is not a death-animation identifier. Current shadow immunity is `7FFF`.
Useful runtime identities are current map `7E00DC`, original species
`$E1E7,X`, current visual species `$E180,X`, HP `$E182,X`, status `$E190,X`
(death bit `8000`) and animation request `$E011,X`. Player offsets are
`0000/0200/0400`; current trial enemy offsets are `0600/0800/0A00`.
These are actor-instance fields, not permanent logical-location identifiers.
Death-type event state is `7ECF0B`; persistent destination flags live in the
event-flag system. Native Game Over must remain authoritative; do not synthesize
event `7FF` to compensate for invalid manual gear or a guessed cleanup issue.

## 7. Resource allocation and coexistence risks

### Current fixed map ownership

| Maps (hex) | Current owner |
| --- | --- |
| `1F0` / 496 | Untouched empty boundary that terminates reachable Fire Gigas map 495; not free scratch space. |
| `1F1`, `1F2`, `1F3` | Reverse Jehk arena, foreign trial, ending sentinel. |
| `1F4`, `1F5` | Foreign Triple arena + sentinel. |
| `1F6`, `1F7` | Foreign Dread arena + sentinel. |
| `1F8`, `1F9` | Fortress donor arena + sentinel. |
| `1FA`, `1FB`, `1FC`, `1FD` | Foreign Lime, neutral stage, Shade donor arena, sentinel. |
| `1FE`, `1FF` | Doom donor arena + sentinel. |

This tail is effectively spoken for. Sentinels are not immediately playable
free maps: their pointers terminate preceding object/piece/trigger spans.
Reclaiming one requires correctly packed headers and all adjacent boundaries,
plus a final reference audit. No new globally safe map IDs were certified here.

### Encodings and storage

- Door descriptors store **9-bit map IDs** and 7-bit X/Y; native doors number
  `000-3FF` in ROM `083000-083FFF`. Expanding ROM space does not create map 512.
  `DoorExpansion` is procgen infrastructure, not permission to silently extend OW.
- Native full-map objects, piece references and triggers use 16-bit bank-8
  offsets (`087000`, `085000`, `084000` tables) and the next pointer as end.
  Both ends must be valid independently of whether a map is reachable.
- `EventExpander` relocates event bytes/pointers, but normal script jump/call
  IDs remain 11-bit (`000-7FF`). Its larger name/dialogue pointer handling does
  not create arbitrary new executable event IDs.
- `MapPieceExpander` supports expanded **data offsets**, but the piece identity
  table still has `000-3FF` entries. Share immutable pieces where safe; reuse
  exact native pieces when no donor doors/conditional overlays remain.
- ROM output is 4 MiB, free-space emission begins at `200000`, and many features
  share that budget. Every routine/piece/event must stay within real output and
  bank constraints. Availability is seed/settings-dependent.
- `FullMapReplacer` is for procgen: it assumes the supplied maps are the only
  maps in use and writes through native bank-8 collections. It is **not a safe
  sparse OW allocator**; its own TODO asks for 24-bit relocation. Do not invoke
  it as a generic fix over an intact Open World.

### Known fixed data spans

| Owner | ROM ranges / identities |
| --- | --- |
| Doom | Objects `08E068-08E077`; refs `088FA8-088FB3`; trigger `088FB4-088FB5`; pieces `3ED/3F5`. |
| Nesoberi | Trigger data `088FBE-088FC9`; must remain intact. |
| Lime/stage/Shade | Objects `08E080-08E08F`, header `08E090-08E097`, objects `08E098-08E0A7`; refs `088FCA-088FD5`, `088FD6-088FE1`, `088FE2-088FED`; empty trigger boundary `088FEE`. Pieces `3E4/3E5`, `3E6/3DA`, shared blank `0E9`. |
| Dread/Fortress | Objects `08FEE0-08FEEF`, `08FEF0-08FEFF`; refs `08FF00-08FF0B`, `08FF0C-08FF17`; pieces `1B7` and `3D3/3D4`. |
| Triple | Objects `08FF20-08FF3F`; refs `08FF40-08FF4B`; trigger `08FF4C-08FF4D`; native pieces `1D7/1D8`. |
| Doppelganger | Objects `08FF50-08FF7F`; refs `08FF80-08FF97`; triggers `08FF98-08FFA3`; native pieces `014/015` and `2C8/2C9`. |
| Sandship | Pieces `3CC/3CD`; trigger insertion around `084F7E`, adjusting that collection's native boundaries. |

Native executable data at approximately `08E0B0-08FED5` is **not allocation
space**. `08FFA4-08FFFF` is only 92 bytes to the bank end, not a certified new
multi-arena reserve. All writers and reachability still need checking.

Existing private event allocations include `6D2/6D3/6D4`,
`6D5/6D6/6B9/6BA/6BB`. Entry doors are usually reused destination doors; shared
stage door `10B` was proven unused before repurposing. An END-only native event,
empty native map, or unused piece is not free until all native/generated objects,
triggers, scripts, code references and option-dependent owners are audited.
Do not reuse Cannon menu events, prize flags or Christmas state accidentally.

### Multiple independent redirects

A one-actor private map needs at least 16 object bytes (8 header + 8 actor);
three actors need 32. Two simple piece refs cost 12; each trigger costs 2.
Every independent physical map also consumes an ID and an end-boundary contract.
Compressed geometry can be shared among copies of the same template. Completion
events may be shared only if routing is still binding-specific and persistent.
One neutral stage can remain shared if execution returns to a known saved event
continuation without spawning or accepting input.

The current adapters support several *different kinds* simultaneously (Doom,
one foreign Lime, one foreign Dread, one foreign Triple, one foreign trial and
their reverse slots), with existing coexistence tests. They do not provide an
arbitrary number of same-kind redirects. A future allocator should reserve all
resources transactionally in sorted destination order, fail closed on exhaustion
and emit a manifest. Do not partially publish pointers then discover a collision.

Two expansion paths are possible: a conservative goal-aware audited map/descriptor
pool (preferred first), or explicit 24-bit descriptor-loader extensions and more
usable map identities (larger engine work). Reusing unreachable story maps is
only valid after proving goal/setting-specific absence of every alternate route;
it is not safe merely because the usual playthrough never visits them.

## 8. Incremental implementation roadmap

All seeds below are **proposed deterministic manual configurations**, not ROMs
generated in this audit. Use Random mode with explicit boss plando, no progression
overrides for production regression, and the existing validated equipment profile
only for fast manual tests. Pin other special slots native unless a coexistence
test explicitly needs them. Verify normal Game Over separately; do not use
invincibility or invalid gear. Restore normal Sword acquisition outside manual ROMs.

### Stage 1 — Common binding inventory and normal-donor pilot (recommended next)

- Scope: describe current direct/redirect decisions in one generation-time
  registry, delegate to accepted implementations, then admit Frost Gigas -> Jehk
  as a manual-only pilot. Minotaur is a second pilot after safe piece allocation.
  This begins removing the whole **ordinary-boss -> Jehk** family restriction.
- Architecture: separate Jehk destination adapter from Mantis donor template;
  preserve map `1F1`, event `6BB`, flag `3F`, return/heal tail. Frost's two native
  pieces can fit existing refs; Minotaur needs consolidation/overlay handling.
  Use the actual native Frost Door `2CA` entry contract for the copied arena,
  not the different generic import entry coordinates or the old Mantis door.
  Do not prematurely generalize shadows or discard the native trial.
- Risk: native donor walk-ons, wrong completion arm, positional/stat dispatch
  bypassed by the early synthetic-slot branch, inadequate map-piece allocation.
- Automated: registry equals current matrix until explicitly changed; final
  map/door/event bytes, Jehk HP/MP, pre-death exit rejection, all existing
  Doppel/slime/wall/Triple tests, default-start isolation and feature-off controls.
- Manual seeds: `ArenaAudit-S1-Frost-Jehk-2026`,
  `ArenaAudit-S1-Minotaur-Jehk-2026`, plus an unchanged Phase-1 control.
  Victory must award only Jehk's prize, return 038 and restore HP/MP once.
- Rollback: disable the two new capabilities and delegate to original adapter;
  preserve validated Mantis path. Registry-only migration must have no RNG effect.

### Stage 2 — Resource allocator and several simultaneous bindings

- Scope: remove one-foreign-arena limitations only after independently audited
  map IDs/descriptors are available; preserve direct substitutions by default.
- Architecture: explicit ownership manifest, immutable per-slot runtime routing,
  shared geometry, per-binding completion state, map-level scaling metadata.
  Keep position-sensitive species unique until their map-indexed contract exists.
- Risk: next-pointer overlap, exhausted map IDs, autosave context loss, shared
  counters, accidental donor progression. This is a prerequisite, not a pool edit.
- Automated: adversarial occupied spans, adjacent-map boundaries, same-kind
  multi-binding isolation, NoEnemies, scaling, save/load and exhausted-budget
  failure without any ROM output publication.
- Manual seed: `ArenaAudit-S2-Coexist-2026`, with two distinct redirected locations
  under a specifically verified allocation plan; clear in both orders, save/load
  between them, revisit each, verify different rewards and returns.
- Rollback: no new allocator-backed capabilities; retain all fixed accepted ones.

### Stage 3 — Extend both slime directions and constrained ordinary locations

- Scope: slimes -> Metal Mantis/Hexas/Sandship/Buffy or other bounded targets,
  plus the currently excluded ordinary/spawn-aware donors -> Shade/Fortress.
  Existing 30-donor reverse support stays unchanged. Try **one new destination
  adapter**, such as Metal Mantis, before admitting the whole family.
- Architecture: explicit return bridge for in-place reward rooms; HP/scaling and
  all-message Mode-7 cleanup before continuing slot logic. Sandship requires its
  NPC reward handoff. Tonpole/Kettle require their own encounter adapters.
- Risk: unreturned private stage, compact textbox state, lost Captain reward,
  transformation and summoned-object events. No generic global healing.
- Automated: structured entry edits, completion events with/without fixed orbs,
  destination flags/doors, native Dread double-C0 tail, exact-once NPC prizes,
  native code preservation, all options/short-long goals without seed sweeps.
- Manual seeds: `ArenaAudit-S3-Lime-MetalMantis-2026`,
  `ArenaAudit-S3-Dread-Sandship-2026`, `ArenaAudit-S3-Kettle-Shade-2026` (only
  after its spawn adapter), normal save/load/Game Over and dialogue checks.
- Rollback: remove only new capabilities; retain existing slime/stage mechanism.

### Stage 4 — Layer/background bosses at regular locations

- Scope: Wall Face/Doom/Watermelon/elemental dragons/Dark Lich -> ordinary
  destinations through their own native templates, not mismatched direct rooms.
  Extend two-way Swap only when the inverse pairing is also safe.
- Architecture: donor-specific graphics/child/body/death adapters; preserve the
  location event and add any necessary post-special-display return stage.
- Risk: child actor count/VRAM, instant wall-kill limits, death presentation and
  global position tables. Do not equate layer-2 and slime Mode-7 handling.
- Automated: child statistics, complete headers/metadata, consistent position
  signatures, alternate entry doors, slot prize/death tails and multi-map state.
- Manual seeds: `ArenaAudit-S4-Wall-Mantis-2026`,
  `ArenaAudit-S4-RedDragon-Sandship-2026`; verify attacks, children, Game Over,
  complete reward sequence and return, including ranged weapons.
- Rollback: whitelist to accepted layer/display combinations; no shared death hacks.

### Stage 5 — General multi-actor encounters and direct shadow experiments

- Scope: Triple and shadows in additional regular/special logical locations;
  ordinary/other encounters in Ice and Jehk. Separately try direct shadows in
  native Mantis geometry, then Tropicallo/Jabber/Frost only after validation.
- Architecture: stable actor bindings, destination-owned all-three/counter state,
  transformation lifecycle, safe exits and multiple independent instances.
- Risk: recycled enemy slots, duplicate callbacks, partial clear saved state,
  simultaneous graphical load and premature rewards. Preserve the unresolved
  ghost anomaly as a separate diagnostic issue, not a justification to hide actors.
- Automated: every subset of three defeated actors, repeated callbacks, no
  first-kill victory, multiple contexts, transformations, no ordinary-enemy changes.
- Manual seeds: `ArenaAudit-S5-Shadows-Tropicallo-2026`,
  `ArenaAudit-S5-Triple-Shade-2026`, `ArenaAudit-S5-DirectShadows-Mantis-2026`,
  plus Three-Sprites and mixed-role controls.
- Rollback: restore Phase-1 and accepted Triple capability tables independently.

### Stage 6 — Optional engine extensions / genuinely special exclusions

Only if earlier work demonstrates insufficient resources or a compelling
benefit: map-indexed hardcoded positions/stat handling, full-map descriptor
expansion, standalone child forms or Mana Beast relocation. These are separate
investigations, not small whitelist fixes. Mana Beast's final mechanics remain
excluded until a specific native-equivalent contract is proven.

## 9. Priority list and open runtime questions

High-value ordering:

1. Shared binding/capability inventory and ownership manifest, without altering accepted routes.
2. Ordinary native-donor encounters -> Jehk, pilot Frost then Minotaur.
3. Safe simultaneous bindings/resources; do not exhaust the current map tail.
4. More slime target **location adapters** (in-place and NPC rewards), preserving current reverse support.
5. Layer/background donor templates -> ordinary locations and symmetric Swap.
6. Spawn/multi-actor adapters -> remaining constrained locations.
7. Direct three-shadow placement; per-map positions; final unique encounters last.

Mesen questions that static support cannot answer:

- Do the new donor entries initialize all party/actor/camera/display state,
  including after Game Over and save/load? Proven corrected slime doors must stay.
- Does a proposed direct room have three reachable spawn positions and enough
  graphics/animation capacity? Width/height and generic import success are insufficient.
- Do actor deaths/transforms/revives signal exactly once, without recycling a
  slot whose status another actor is still checking?
- Does every special display return to full-height regular dialogue before
  level-up, fixed orb and random prize, not just before the final event text?
- Do the two native sides/alternate entrances of each location resolve to the
  same completion binding after reload?
- Does soft reset at a stage-door autosave resume or safely finish pending
  reward delivery, with neither duplication nor permanent loss?
- Which actor/effect owns the occasional Three-Sprites Boy-shadow ghost? Use
  the existing ROM and targeted actor-state capture; do not invent a fix here.
- Are candidate restrictions merely floor/position limits, or do animations
  assume native body layers/children/source-map state? Test an explicit contract.

Audit validation: exhaustive read-only 38x38 extraction; separate Swap predicate;
native metadata/event IDs; local-upstream comparison; source ownership review.
No new emulator acceptance is claimed. Production builds/tests and seed smoke
generation were not rerun because this task changed documentation only.

**Implementation is not authorized by this document. Await approval for Stage 1.**
