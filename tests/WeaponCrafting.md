# Weapon Crafting — implementation stages

## Production status (2026-12-14)

Weapon Crafting Fix6 is fully manually accepted for production: **12/13 presentation/usability checks passed**, with the remaining minor character sprite/palette imperfections explicitly accepted as a cosmetic compromise. All **24 Fix4 gameplay checks remain valid**. The first-entry fix, repeated purchases, infusion returns and current weapon-status layout are accepted. Do not redesign these interfaces to pursue cosmetic perfection. Acceptance is recorded in `tests/WeaponCraftingAcceptance.json` (Sacko commit `083b594`).

The feature is available in **Open World → Misc → Weapon Crafting**, and is **Off by default**. Reproducible settings key: `weaponCrafting=yes` (enable) / `weaponCrafting=no` (disable). Old settings strings that omit the key remain Off. The public processor uses the exact accepted native installer after roles, spell availability, native menu patches and save owners are established. The legacy internal `weaponCraftingPrototype` context key enables description filtering before common weapon generation; it is not a public diagnostic mode. No test supplies, forced bosses, travel NPCs, levels or equipment are registered in production.

### Player rules

- At Watts, choose **Forge / Craft / Leave**. Forge retains ordinary forging costs. Craft uses its own independent price schedule.
- Each weapon type owns permanent STR/AGI/CON/INT/WIS allocations and one elemental infusion. Points follow the actual forged rank, capped at five; each point adds one native stat point. No reset is offered. Native stat caps remain.
- Successive points cost **500 / 1,000 / 2,000 / 3,000 / 5,000 GP** by total allocation. Infusion or replacement costs **5,000 GP**; buying an identical infusion does not charge.
- Infusion requires both the corresponding **sealed Mana Seed** and a currently joined party member able to cast a surviving spell of that **effective element**. Spell Shuffle roles/assignments and Spell Removal are respected. This does not impose a new Seed requirement on ordinary spell casting.
- Temporary Saber takes precedence over crafted affinity, and the crafted element resumes afterward. Crafted affinity respects the existing weapon elemental-damage policy.
- Normal forging retains the weapon type's crafting data. Fixed native attribute bonuses, old permanent affinities and their replaced status/description clauses are removed across all weapon forms when crafting is enabled. Unrelated power, accuracy and independent properties remain.
- Native in-ring confirmation protects transactions. Cancelled, unaffordable or full-capacity purchases do not charge or alter properties. Point purchases natively reload the same weapon and selected attribute, updating bonuses, points, next price/FULL and gold. Infusion returns to the same weapon's attribute ring.
- Crafting data is stored per native save slot with guarded seed/world-specific sidecars. Equipment recalculation does not accumulate bonuses. Ordinary save/Continue, autosave and Game Over retain their accepted behavior.

### Accepted interface and implementation

The native ring anchor, white outlined labels, framed confirmation, spirit icons and compact weapon-status layout are retained exactly. Field sprites are temporarily hidden while Craft is open so they cannot obscure labels; the background and HUD remain. Native OAM coordinates and actor palettes are restored on exit, verified against both pre-menu gameplay and native Forge. Minor remaining character sprite/palette imperfections are an accepted limitation.

Native input polling begins only after ring/controller initialization. A controlled stale-state replay reproduces the former pre-init stall in Fix5; the accepted guard passes it. Repeated purchases use native ring reinitialization with private entry ownership rotated to keep the selected attribute, rather than a partial CHR refresh.

Transient UI copies occupy unused native slot padding: `$30:6780..67FF` (actor palettes) and `$30:6B80..6BDF` (field-sprite Y coordinates). These are outside native save payloads and crafting/music sidecars, have no persisted gameplay meaning, and are overwritten at menu entry. The accepted save codec and SRAM size are unchanged.

### Final production verification

- Release build and a separate source snapshot containing only the proposed commit.
- Production UI checkbox default Off, serialization On/Off roundtrip and legacy-string compatibility.
- Two Crafting Off seeds byte-identical to their pre-integration baselines, including Party Spell Shuffle/Removal/randomized roles.
- Normal production generation with crafting across Off/Party/per-character Shuffle, Percentage Removal and normal/randomized/duplicate roles; deterministic repetition, destination ownership and all **1,444/1,444** boss pairs retained.
- Accepted Fix6 diagnostic reconstructed byte-for-byte in memory; no existing ROM is overwritten. Native transaction/save/stat/affinity, UI ownership, role/Removal and policy suites remain passing.

Current evidence: `.codex-build/crafting-production-20261214/`. The accepted ROM remains `.codex-build/crafting-fix6-20261214/Weapon-Crafting-Native-Level20-Fix6-Final.sfc`, SHA-256 `C6506F38C9AE3059E3A2BC2041C378B80F1A429B99F866E7319B9A4932AEDD1F`. No further manual acceptance is required for this feature.

The sections below retain historical development evidence.

## Fix5 UI baseline (superseded by manual feedback)

All 24 Fix4 gameplay checks are manually accepted and recorded in `tests/WeaponCraftingAcceptance.json` (Sacko commit `bb74036`). Mechanics, pricing, elemental eligibility, forging persistence, Saber precedence and save/Continue are closed. Fix5 changes presentation and native menu integration only; it remains diagnostic-only pending visual/usability acceptance.

Watts now offers **Forge / Craft / Leave** at distinct native choice columns. Forge opens the native weapon ring directly, preserving its ordinary prices and transaction protection. Craft retains native weapon and eligible-spirit icons. Attribute entries use STR/AGI/CON/INT/WIS/ELM labels and current bonus digits built from the native font in the existing 16x16 icon buffer and VBlank upload path. No new menu engine, palette bank or graphics scheduler is introduced.

The native ring information window shows the weapon/rank, selected attribute and bonus or spirit, used/free points, purchase price and current 24-bit gold. Purchases use native in-ring **Okay?** confirmation; cancellation stays in the ring, and successful purchases return directly to weapon selection. Long nested purchase/confirmation events are removed. A crafting-only bounded vertical anchor keeps the circle below the information window and above the HUD, chaining the existing FreeWalking bounds protection where installed.

The apparent ring discrepancy had two crafting-specific causes: private entry keys occupied native equipment-owner bits, producing unrelated party-marker sprites; native forge availability shading interpreted attribute entries as weapons/Orbs. Fix5 reserves the low two owner bits and bypasses that shading only while crafting. Native spirit icons remain unchanged. Background palette comparison matches normal Forge apart from the phase of the existing five-colour hub animation. Raw font/CHR differences are expected during native text loading and are not treated as scenery corruption.

Weapon status retains TYPE/ENERGY ORB and unrelated mechanical properties. Actual native high-resolution layout is 64 columns, with each `$7F` advancing one 32-column half-row. Explicit native column controls place STR/AGI/CON in the left half, INT/WIS in the right, and Element/Craft on the next physical row. The font has no plus glyph, so consistent `STR:1` notation is used. Obsolete fixed-stat/element clauses and optional flavor prose stay removed only in crafting contexts.

Fix4 remains preserved at `.codex-build/crafting-20261213/Weapon-Crafting-Native-Level20-Fix4.sfc` (SHA-256 `C00F9344E6422A93E86BD354B549643E3925B9328D461F7767F21616D4679F77`). Fix5 artifacts and its UI-only checklist are in `.codex-build/crafting-20261214/`.

## Completed foundation (2026-12-12)

`WeaponCraftingRules` implements weapon-type-owned state, five freely distributable points, actual forged-rank limits, all eight element mappings, centralized prices and atomic transaction rules. Each point adds one native attribute point. The normal native 1–99 attribute cap is retained. Points are permanent under the current policy. Same-element replacement does not charge gold.

Infusion eligibility reuses `SpellAvailability.CanCastElement` with explicit currently joined physical slots, owned spirits and late Mana Magic state. It accepts any surviving spell of the effective element, including support spells. Seed sealing remains a separate required transaction condition. No Saber-specific permission is introduced. Temporary Saber ownership takes precedence; the permanent element becomes eligible again when the temporary value expires. This policy adds no status flags or life steal.

The native-table preparation helper clears all five fixed bonus fields in the 72 forms: byte 1 and only bits 0–1 of byte 2 at ROM `$101000 + 12 * form`. It preserves every other byte, including byte 2's type flags, weapon power, species bonus, accuracy and unrelated status properties. Element-associated statuses are removed under Fix4. The optional `WeaponRandomizer` permanent-element table is cleared independently. Table bounds are validated before any mutation.

The 64-byte versioned save codec contains 48 bytes of payload, native-world fingerprint, seed tag, CRC-16 and inverse guards. Corrupt, old, unrelated-world or unrelated-seed data resolves to an empty state. Per-slot storage is `+$2D0..+$30F`, outside the native payload and accepted music sidecar. This section describes the committed foundation; the gated native integration below now installs the codec in a playable diagnostic.

No production gameplay setting is exposed. Existing production weapon behavior remains unchanged. The native integration below is installed only by the diagnostic generator.

## Native integration reference

- Native weapon inventory lives at `$7ECC54..$7ECC5B`. `C0:6481` and `D0:D1FB` decode the lower six rank bits and derive the current form from weapon type; do not use character proficiency as forged rank.
- `C0:4AFF..4B78` applies native weapon attribute fields. The fresh calculation is later capped by `C0:4BBE..4BF6`. Craft bonuses must enter this calculation once, before the cap, with physical actor and equipped weapon validated.
- Accepted `WattsWeaponLevelFix` already owns ROM `$7C20`; retain or chain its equipped-form update.
- Native temporary attack element is `$E195 + physical actor`. `ElementalDamage` uses it at `$C0:51FC` with Y=attacker and X=defender. A crafted affinity must not become a permanent Saber status, and must not overwrite an active temporary Saber. Preserve the existing optional ElementalDamage policy when integrating.
- Regular Watts forge event `$1B7` is reached both from `$23E` and Gaia's Navel's collected-prize path. Northtown `$378` has a separate direct upgrade-menu opcode. Preserve Gaia's one-time prize and the original Forge path when adding Forge / Craft / Leave. Use native choice events and private event ownership checks.
- Four native save slots each own `$400` bytes; backups occupy `$30:7000..7FFF`. Native data ends at `+$2BB`. Accepted music metadata is `+$2BC..+$2C5`. Native checksums and other-slot comparisons exclude the proposed crafting sidecar. Music already chains reset/load/save hooks; crafting must chain these owners, including muted-music and Autosave-off configurations.
- Native world checksums incorporate generation bytes `+$2B7/+$2B8`, which change when other slots are saved. The codec's fingerprint excludes those bytes, following accepted music ownership. Native slot copy/repair and Game Over/Continue must still be exercised with the eventual runtime hook.
- The custom WRAM page is nearly full. Do not reserve a new 48-byte WRAM block without proof. A working-state reservation must be verified against native copying, reset and backup repair before activation.

## Focused checks

`tests/WeaponCrafting.Tests.ps1` verifies all 252 distributions with at most five points; point prices by total allocation; forged-rank gating; all-five-in-one allocation; insufficient gold/invalid selection atomicity; permanent allocation and infusion ownership; temporary element precedence; native caps; all Shuffle/Removal modes with duplicate physical roles and joined-caster eligibility; CRC corruption rejection; seed/world separation; generation-counter exclusion; and byte-exact preservation outside native bonus/element fields.

These foundation checks cover policy, codec and native tables. The separate native-code and emulator checks below cover the integration; they do not replace manual acceptance of the new gameplay interface.

Policy/native-table suite: 138,722 assertions passed. Actual reduced-forging processing changes its native price table while all crafting policy prices remain identical. An isolated complete restrictive seed is byte-identical before/after this foundation (SHA-256 `5C8919B253A78902FE200E4777EAB640B36645310D1C5F5F978E4DFF1D44A22A`).

Local build/test evidence: `.codex-build/crafting-20261212/`.

## Playable gated integration (2026-12-13)

`WeaponCraftingNative.cs` and `WeaponCraftingWatts.cs` install the feature only when explicitly called by `tests/support/WeaponCraftingDiagnostic.cs`. There is no production settings option or normal-generator registration. The gameplay prototype remains uncommitted pending representative manual acceptance.

- Watts uses a short native choice event for Forge / Craft / Leave, followed by the native Watts weapon ring, a six-option attribute/infusion ring, and a filtered native spirit ring. The Forge branch directly opens the native upgrade menu and retains native prices and equipped-form updates. Common Watts entry paths and Northtown share the customization implementation; Gaia's one-time reward and unavailable/busy interactions retain their original ownership.
- Each of the eight weapon types owns five attribute counts and an independent infusion. Point capacity uses the actual inventory forged rank, capped at five. Transactions validate ownership, capacity, seed/spell eligibility and full 24-bit gold before charging. Cancelling, insufficient funds and identical infusions do not mutate crafting data or gold. No reset transaction or reset menu entry is installed. Crafting prices remain independent of reduced/normal forging costs.
- Fixed native attribute fields and generated permanent affinities are removed for every weapon form in crafting contexts. Unrelated power, accuracy, species/status and type properties remain intact. Obsolete fixed-stat description clauses are omitted without changing weapon mechanics or functional RNG.
- Crafted attributes enter the native fresh equipment calculation once and retain native caps. The hook preserves the native return-register/flag contract. Equipment changes recalculate rather than accumulating bonuses. Crafted affinity participates in the existing damage policy only while no temporary Saber element is active; it does not install persistent Saber status or life steal.
- Native weapon-status descriptions append the crafted attributes and infusion. Watts status fields use bounded native text scratch space (at most twelve glyphs per formatter), rather than treating the short dynamic-name buffer as a full dialogue buffer. STR/AGI/CON/INT/WIS replace the ambiguous one-letter notation. Optional flavor prose is omitted in crafting contexts to leave room for unrelated mechanical properties and crafted bonuses.
- Four save slots and their native backup records receive independent guarded sidecars. Reset/load/save chain the existing music/autosave owners. Working state occupies unused slot-zero SRAM padding at `$30:6380..63CF`; sidecars use `+$2D0..+$30F`, without increasing SRAM or consuming another WRAM block. Invalid sidecars resolve to empty crafting state. World identity excludes mutable native generation counters.

### Reproducible focused checks

Run with PowerShell 7 and an isolated assembly containing all four prototype partial source files:

```powershell
tests/WeaponCraftingNative.Tests.ps1 -AssemblyPath .codex-build/crafting-20261214/bin/SoMRandomizer.exe -Matrix
tests/WeaponCraftingDescription.Tests.ps1 -AssemblyPath .codex-build/crafting-20261213/bin/SoMRandomizer.exe
```

The native suite passes 5,225 assertions over emitted transaction/stat/affinity/save/load routines, all four slot/backup addresses, corrupt-load rejection, upgrade persistence and bounded menu fields. Native initialization/refresh are explicit component-test boundaries. Fix5 adds 144 focused UI assertions covering native glyph ownership, 24-bit gold, price/rank limits, status half-row widths and bounded ring positioning. The compiler matrix adds 720 assertions across 24 Spell Shuffle/Removal/normal-and-duplicate-role cases. Full-world generation succeeds with 38 encounter owners. Crafting-off production generation retains the known byte-identical result.

Headless Mesen on the final byte-identical diagnostic uses controller input for weapon/attribute/spirit ring navigation, Sword AGI +1 (500 GP), Axe Gnome infusion (5,000 GP), cancellation, and native Sword forging from rank 1 to 2 (400 GP under this seed's normal forge recipe). Both crafting owners survive the upgrade. Manual slot zero, field autosave slot three and reset/Continue preserve the attribute and infusion. Native save and weapon-status interfaces return normally. Travel to the field is diagnostic-assisted. A separate Snow Dragon / Fire Gigas check verifies fullscreen restoration, subsequent natural combat and an uncontaminated moving BG2 canvas. These are automated emulator checks, not manual acceptance.

Isolated Debug build: zero errors and 27 existing warnings. Fix5 evidence, controller replay (`runtime9.log`), final byte-identical ROM, manifest and UI-only checklist are in `.codex-build/crafting-20261214/`. The scoped UI runtime covers declined native confirmation, attribute/infusion purchases, direct forging, native save/autosave/Continue and status return. The BG2 regression passes fullscreen return, all three party members, 41 canvas ownership checks and subsequent natural damage. The crafting-off original map-364 seed still generates twice deterministically with SHA-256 `FBCE8D85EDCEA110963B523621B32B8EF3F03495F66C474F4F05F703C02D38AC`; all 1,444 Random pairs remain allowed.

### Acceptance closed

Fix6 is manually accepted, including the explicit cosmetic compromise. All previously accepted gameplay checks remain valid. Production availability is opt-in and defaults Off; no additional visual polish or manual test round is pending.
