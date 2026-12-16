# Alpha 4 crafting exit hotfix

The released custom crafting ring restored saved OAM Y coordinates after the native menu had repacked sprite slots. This exposed stale duplicate sprites. Its partial OBJ palette restore also left NPC banks changed. The reproduced attribute-cancel path retained 24 stale upper-OAM sprites and changed 79 OBJ palette bytes.

The correction uses the native palette-backup restoration at C2:AB30 and native OAM reset at C0:E351. Normal field rendering rebuilds the party and NPCs. It also removes the old six-sprite hiding workaround on attribute-ring return. No crafting transaction, save format, price, equipment or spell rule changes.

Actual Mesen controller tests cover the eight exits/purchases listed in `tests/Alpha4CraftingExitEvidence.json`, two native Watts locations, native and duplicate roles, movement, map transitions and reset/Continue. Repeated visits retain four purchased points. All OBJ palette bytes match their pre-menu values and no stale upper-OAM sprites remain. Representative before/after gameplay captures were inspected; no repair Ring Menu was used to pass these checks. Forge-only corruption was not reproduced in the checked paths; native Forge behavior is retained.

The diagnostic ROM is `.codex-build/hotfix/manual/Alpha4-Hotfix-Weapon-Crafting.sfc`, SHA-256 `F924409E10A9C1CE46DE53E66A4DD1F1FBCAF5A46A7A46B35961D37BBB7A42A2`.

Start as Girl, level 20, with all three native roles, level-8 magic, 99 MP, four Walnuts, generous gold, weapons at ranks 0–7 and upgrade orbs. Party Spell Shuffle and 50% balanced Spell Removal are active. Pick up the Sword, then walk north inside Gaia's Navel's forge to Watts. The diagnostic uses native workshop graphics and an accessible native autosave entry. Existing field/service guides remain available outside this initial room.

Manual checklist: Forge and cancel; Craft and cancel at each depth; buy attributes repeatedly; infuse an eligible element; Leave. Immediately move away and check every party member and Watts without opening another Ring Menu. Revisit and confirm purchases persist after reset/Continue. This is representative visual acceptance, not another full crafting-policy acceptance round.

## Exact community reproduction, 16 December 2026

Seed `17C0BE3FF96FF2FE`: original ROM SHA-256 `4BD36E1DFC0440838CF63E5EF03F82E3BE1D2EC5A2DEA295A3328124CE5A03CD`. The supplied Snes9x flight state already contains damaged Mode-7 terrain; the second state captures corrupted Watts after Craft. Both originals were preserved. Native SRAM was extracted as a separate save fixture; Snes9x snapshots were never treated as Mesen states.

The released executable rebuilt the supplied gameplay/code/data identically; seven displayed checksum characters differ. This is not a claim of whole-ROM byte identity. The corrected normal-play ROM uses the same stated seed/settings and the existing crafting fix, with no diagnostic gameplay patches. It is `.codex-build/hotfix/manual/17C0-Alpha4-CraftingHotfix.sfc`, SHA-256 `6ACA9563E0D52BAF9643909712DEF52AAEBAF2FC2FCEF65826142A82A2881005`. A separately named native SRAM copy is prepared for Continue; old snapshots must not be loaded into changed code layouts.

The user selected the first response, **Watts and world map both remain correct**, after the exact Craft -> immediate cancel -> Flammie sequence in Snes9x. This supplies representative manual acceptance of the existing cleanup fix for the reported transition. No additional world-map patch was applied. The exact register/transfer that carried the stale state was not separately isolated; the verified correction is at the crafting lifecycle boundary.

The earlier six-profile spell tests did not include Craft and therefore did not exercise this trigger. The exact-seed Mesen controller fixture remained inconclusive and is not counted as a pass. Direct Snes9x UI automation failed to initialize with Windows error 1920, including after a retry. The separate community Cannon-only report has not received an individual reproduction/acceptance claim.
