# Open World Spell Removal

## Settings and counting

| Key | Values/default |
| --- | --- |
| `spellRemoval` | `off` (default), `fixed`, `random`, `percentage` |
| `spellRemovalAmount` | 1â€“63; default6; fixed count or inclusive random maximum |
| `spellRemovalPercent` | 0–100; default25; eligible-pool percentage, nearest integer with halves upward |
| `spellRemovalDistribution` | `random` (default), `balanced` |
| `spellRemovalManaMagic` | `yes` (default), `no` |

A removed entry is **one physical character + destination spell slot**, after effective Spell Shuffle assignments. Duplicate roles and duplicate actual spell IDs retain independent entries. Each obtainable caster has21 slots; a normal two-caster party has42 and three casters have63. Absent characters contribute no entries. Mana Magic protection removes those variants from the eligible removal pool, reducing the actual maximum. Fixed Amount removes up to the configured amount, capped at the eligible pool. Random Amount selects inclusively from 1 through the smaller of the configured maximum and eligible pool. An empty pool removes zero without a removal-selection RNG roll. Configured values outside 1-63 still fail validation; valid requests do not fail merely because the eligible pool is smaller. Removal is resolved once before placement, without retry rolls.

Random chooses freely from eligible entries. Balanced repeatedly selects an assigned spirit with the fewest removals among spirits still having eligible entries, then selects an entry within it. Exhausted spirits are skipped. This balances counts subject to each spirit's capacity, using effective assigned spirits rather than original spell identities. No healing, absorption, saber or other powerful spell gets automatic protection.

## Availability and progression

`SpellAvailability` runs after character existence/roles and Spell Shuffle assignments, before ElementSwaps and item placement. With Shuffle Off it resolves identity rows without enabling shuffle runtime/colours. Removal Off returns without RNG, writes or allocations.

The immutable `Entries` view records physical owner, destination, actual effect, effective element, unlock spirit and late Mana Magic requirement. `CanCastElement` accepts owned spirits and late-unlock state; a caller must restrict queries to actually recruited party members. It includes support spells as well as offensive spells and is available for future Weapon Crafting without implementing that feature.

Orb eligibility additionally filters native Orb-targetable effects and the special Analyze/Sylphid path. Removed entries never contribute. Existing simulator/matcher alternative paths require both the actual physical caster and the spirit unlocking its surviving slot. Gift goals retain distinct spirit ownership requirements. When no Orb-compatible magic survives, existing no-magic/weapon-Orb policies apply, including non-randomized Grand Palace defaults. Impossible forced magic Orbs fail explicitly. Native goals already support no-magic parties; no new mandatory Mana Magic dependency or artificial reward is introduced.

## Runtime and discovery

Seed-constant masks are applied to native learned bytes before the existing role-aware menu builders and cursor readers. Native grants, unlock flags, spell identities, target/effect data, damage, proficiency and enemy magic remain intact. Newly granted or reloaded removed bits are masked before use; no new SRAM format or WRAM reservation is required.

Native cursors store spell **bit indices**, not compact menu ordinals. Invalid cursors move to the first actually learned surviving bit; valid cursors remain unchanged. Spirit ordinals are clamped before native selection scans, preventing stale menu loops. Entirely empty lists return the existing no-spells carry path. Removal never adds an in-game message. Details go only to the existing spoiler logger, respecting normal spoiler/race settings.

## Verification (2026-12-12)

- `SpellRemoval.Tests.ps1`:15,779 model/native-runtime assertions covering counts, random bounds, balanced effective elements, protected Mana Magic, all shuffle modes, duplicate/absent roles, no-caster rejection, full removal, native confirm with stale cursors, empty menus, sanitizer ABI and idempotent learned/save-state handling.
- `SpellRemovalSettings.Tests.ps1`: actual WinForms option controls, integer limits, default values, settings-string serialization and UI roundtrip.
- `SpellRemovalGeneration.Tests.ps1`: six complete restrictive-logic cases, including no spells, Mixed/normal Orbs, fixed Grand Palace, solo/findable characters, randomized starting character/roles, duplicate roles, Chaos/Free Cannon Travel, deterministic generation and all38 boss owners.
- Removal Off produced byte-identical4MiB ROMs against the pre-feature build for Off, Per Character and Party Shuffle.
- Existing affinity regression:4,075 assertions passed for damage, absorption, enemy/native effects, queue/caster ownership and duplicate roles.
- Mesen controller test: actual surviving Fireball in a normal field and Snow Dragon BG2 fight; removed learned bits stay absent; fullscreen weapon-status return plus continued gameplay; native autosave/reset/Continue retains availability. No learned-byte or cast-queue writes were used to force those results.
- Historical SpellShuffle/Party allocation checks were corrected separately in `c490aac`: core, summon and palette regions each retain their own bank bound (8/4/24 KiB); native hook writes and actual per-slot cursor ownership are checked. The three suites pass 1,070 + 466 + 4,075 assertions.

Local logs: `.codex-build/spell-removal-20261212/`. Representative manual acceptance uses `Spell-Removal-Party-Level20-Fix2.sfc` (SHA256 `EA3B8EC58D0BC27521CE579C973B0925FFD92E2803CEE189898EBA9F516514FC`). Exact remaining/removed entries and short directions are in `Manual-Spell-Removal-Checklist.md` beside the ROM. Fix2 was fully manually accepted on2026-12-12: both surviving Girl spells, empty spirits, Sprite Ice Saber, removed entries unavailable, synchronization/palettes, repeated menus, fullscreen status return, and save/reset/Continue. Percentage reuses this accepted runtime.

The established1,444 individual boss pairs, existing18 redirects and repeated-encounter capacity guards are unchanged. Diagnostic supplies, assignments and travel NPCs are test helpers only. EXP balancing and expanded Canoni Shuffle are untouched. Weapon Crafting development is tracked separately in `WeaponCrafting.md`.

Percentage uses the eligible pool after physical roles, effective assignments and Mana Magic protection. For example,50% of21 entries removes11;50% of40 protected entries removes20. Zero percent and an empty eligible pool remove0 without removal-selection RNG. Fixed/Random Amounts use the eligible-pool caps described above.
