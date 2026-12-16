# Alpha 4 crafting exit hotfix

The released custom crafting ring restored saved OAM Y coordinates after the native menu had repacked sprite slots. This exposed stale duplicate sprites. Its partial OBJ palette restore also left NPC banks changed. The reproduced attribute-cancel path retained 24 stale upper-OAM sprites and changed 79 OBJ palette bytes.

The correction uses the native palette-backup restoration at C2:AB30 and native OAM reset at C0:E351. Normal field rendering rebuilds the party and NPCs. It also removes the old six-sprite hiding workaround on attribute-ring return. No crafting transaction, save format, price, equipment or spell rule changes.

Actual Mesen controller tests cover the eight exits/purchases listed in `tests/Alpha4CraftingExitEvidence.json`, two native Watts locations, native and duplicate roles, movement, map transitions and reset/Continue. Repeated visits retain four purchased points. All OBJ palette bytes match their pre-menu values and no stale upper-OAM sprites remain. Representative before/after gameplay captures were inspected; no repair Ring Menu was used to pass these checks. Forge-only corruption was not reproduced in the checked paths; native Forge behavior is retained.

The diagnostic ROM is `.codex-build/hotfix/manual/Alpha4-Hotfix-Weapon-Crafting.sfc`, SHA-256 `F924409E10A9C1CE46DE53E66A4DD1F1FBCAF5A46A7A46B35961D37BBB7A42A2`.

Start as Girl, level 20, with all three native roles, level-8 magic, 99 MP, four Walnuts, generous gold, weapons at ranks 0–7 and upgrade orbs. Party Spell Shuffle and 50% balanced Spell Removal are active. Pick up the Sword, then walk north inside Gaia's Navel's forge to Watts. The diagnostic uses native workshop graphics and an accessible native autosave entry. Existing field/service guides remain available outside this initial room.

Manual checklist: Forge and cancel; Craft and cancel at each depth; buy attributes repeatedly; infuse an eligible element; Leave. Immediately move away and check every party member and Watts without opening another Ring Menu. Revisit and confirm purchases persist after reset/Continue. This is representative visual acceptance, not another full crafting-policy acceptance round.

The separate world-map report has not yet been reproduced. Six released-build Shuffle/Removal configurations completed four controller-driven takeoffs/landings each, elemental grant, an actual spell cast and reset/Continue. Representative captured maps look intact. Acquisition and transport setup use diagnostic native-event dispatch; item menus, casting and flights use controller input. These results do not establish that the community report is invalid. No speculative world-map fix has been applied; the affected seed/settings or ROM/savestate is still needed for a configuration-specific reproduction.
