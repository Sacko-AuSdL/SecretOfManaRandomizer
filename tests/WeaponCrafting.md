# Weapon Crafting — implementation stages

## Completed foundation (2026-12-12)

`WeaponCraftingRules` implements weapon-type-owned state, five freely distributable points, actual forged-rank limits, all eight element mappings, centralized prices and atomic transaction rules. Each point adds one native attribute point. The normal native 1–99 attribute cap is retained. Reset clears attributes and leaves the independent infusion intact. Same-element replacement and empty resets do not charge gold.

Infusion eligibility reuses `SpellAvailability.CanCastElement` with explicit currently joined physical slots, owned spirits and late Mana Magic state. It accepts any surviving spell of the effective element, including support spells. Seed sealing remains a separate required transaction condition. No Saber-specific permission is introduced. Temporary Saber ownership takes precedence; the permanent element becomes eligible again when the temporary value expires. This policy adds no status flags or life steal.

The native-table preparation helper clears all five fixed bonus fields in the 72 forms: byte 1 and only bits 0–1 of byte 2 at ROM `$101000 + 12 * form`. It preserves every other byte, including byte 2's type flags, weapon power, species bonus, accuracy and status properties. The optional `WeaponRandomizer` permanent-element table is cleared independently. Table bounds are validated before any mutation.

The 64-byte versioned save codec contains 48 bytes of payload, native-world fingerprint, seed tag, CRC-16 and inverse guards. Corrupt, old, unrelated-world or unrelated-seed data resolves to an empty state. Proposed per-slot storage is `+$2D0..+$30F`, outside the native payload and accepted music sidecar. **This is a codec, not an installed save hook.** No new SRAM/WRAM is written by production generation in this stage.

No gameplay setting, Watts interaction, equipment hook or save hook is activated yet. Existing production weapon behavior is unchanged. No crafting diagnostic ROM has been generated because the interactions are not usable yet.

## Native integration findings and next stage

- Native weapon inventory lives at `$7ECC54..$7ECC5B`. `C0:6481` and `D0:D1FB` decode the lower six rank bits and derive the current form from weapon type; do not use character proficiency as forged rank.
- `C0:4AFF..4B78` applies native weapon attribute fields. The fresh calculation is later capped by `C0:4BBE..4BF6`. Craft bonuses must enter this calculation once, before the cap, with physical actor and equipped weapon validated.
- Accepted `WattsWeaponLevelFix` already owns ROM `$7C20`; retain or chain its equipped-form update.
- Native temporary attack element is `$E195 + physical actor`. `ElementalDamage` uses it at `$C0:51FC` with Y=attacker and X=defender. A crafted affinity must not become a permanent Saber status, and must not overwrite an active temporary Saber. Preserve the existing optional ElementalDamage policy when integrating.
- Regular Watts forge event `$1B7` is reached both from `$23E` and Gaia's Navel's collected-prize path. Northtown `$378` has a separate direct upgrade-menu opcode. Preserve Gaia's one-time prize and the original Forge path when adding Forge / Customize / Leave. Use native choice events and private event ownership checks.
- Four native save slots each own `$400` bytes; backups occupy `$30:7000..7FFF`. Native data ends at `+$2BB`. Accepted music metadata is `+$2BC..+$2C5`. Native checksums and other-slot comparisons exclude the proposed crafting sidecar. Music already chains reset/load/save hooks; crafting must chain these owners, including muted-music and Autosave-off configurations.
- Native world checksums incorporate generation bytes `+$2B7/+$2B8`, which change when other slots are saved. The codec's fingerprint excludes those bytes, following accepted music ownership. Native slot copy/repair and Game Over/Continue must still be exercised with the eventual runtime hook.
- The custom WRAM page is nearly full. Do not reserve a new 48-byte WRAM block without proof. A working-state reservation must be verified against native copying, reset and backup repair before activation.

## Focused checks

`tests/WeaponCrafting.Tests.ps1` verifies all 252 distributions with at most five points; point prices by total allocation; forged-rank gating; all-five-in-one allocation; insufficient gold/invalid selection atomicity; reset and infusion ownership; temporary element precedence; native caps; all Shuffle/Removal modes with duplicate physical roles and joined-caster eligibility; CRC corruption rejection; seed/world separation; generation-counter exclusion; and byte-exact preservation outside native bonus/element fields.

These are policy, codec and native-table checks. They do **not** claim actual Watts purchases, SRAM save/reload, Saber expiration or equipped-stat recalculation have passed emulator testing. Those remain the next independently verifiable implementation stage.

Policy/native-table suite: 138,722 assertions passed. Actual reduced-forging processing changes its native price table while all crafting policy prices remain identical. An isolated complete restrictive seed is byte-identical before/after this foundation (SHA-256 `5C8919B253A78902FE200E4777EAB640B36645310D1C5F5F978E4DFF1D44A22A`).

Local build/test evidence: `.codex-build/crafting-20261212/`.
