# Remaining native black-slime placements — 2026-12-12

Both Lime Slime (6A) and Dread Slime (7C) use direct execution in these destination maps:

| Destination | Map | Reviewed execution |
| --- | ---: | --- |
| Metal Mantis | 377 | Native single-object aftermath |
| Dragon Worm | 204 | Native clearing; existing connected lower-floor position |
| Thunder Gigas | 226 | Native single-object aftermath |
| Snap Dragon | 430 | Preserve progression NPC; retire only accepted decorative stand-ins |
| Doom's Wall | 407 | Reuse accepted native northern progression gates and flag claim |
| Hexas | 418 | Preserve dormant native object records |
| Kettle Kin | 46 | Preserve dormant native object records |
| Buffy | 244 | Restore before native delegated presentation JSR731 |
| Dark Lich | 246 | Restore before native delegated presentation JSR736 |
| Ice Palace Triple Tonpole | 361 | Single native callback; preserve original prize and switch flags |
| Jehk Doppelgangers | 72 | Reuse accepted 6BB -> 4E5 single-boss completion and native return |
| Great Viper | 325 | Accepted primary-floor layer swap |
| Vampire | 408 | Accepted duplicated primary floor; canonical incoming collision layer |
| Hydra | 434 | Accepted primary-floor layer swap; verified native height1 approach |

Acceptance basis: the user's full Dread/Snow Dragon same-map aftermath acceptance, accepted native Mode7 rendering/contact/growth, and focused automated production equivalence. These are **28 automated admissions, not 28 new manual passes**.

`NativeSlimeRemainingProduction.Tests.ps1` checks both species at every destination: direct physical ownership, exact original completion/reward tail after removing the scoped presentation transition, exactly-once guard, unmodified native initializers and Mode7 interpreter, actor capacity, camera and complete primary collision equivalence, native movement probes and nine aftermath/clear/type states. Restored object spans retain every non-boss record, except previously accepted unused Snap story stand-ins; layer-swap actor collision bits follow the preserved primary floor.

The JSR41B operand 1B in Dragon Worm/Great Viper is explicitly protected from being mistaken for a door opcode. Delegated callbacks are bound only after their authoritative producer has run. The native Jehk entrance may be reused only when all four door bytes match.

Local runtime evidence: `.codex-build/native-finish-20261212/`.

- `snap-runtime-npcs.log`: actual controller-driven melee damage, positive-HP1 acceleration followed by another native attack, native terminal death, original reward event, ordinary map restoration, cleared re-entry, and restored B4 progression NPC. The initial assertion incorrectly expected an empty room; the corrected assertion recognizes the required NPC.
- `hydra-native-return-runtime.log`: actual melee before and after the fullscreen weapon-status screen, native death following positive-HP1 acceleration, original reward/exit to435, cleared re-entry and actual reset/Continue on435 with flag40=4/death-type2. The movement probe uses the measured native party height1, not the unrelated height2 assumption.
- `final-production-checks.log`: all1444 individual Random capability pairs, unchanged18 existing redirects, three ordinary unrestricted restrictive-logic seeds with Party Spell Shuffle/randomized roles, deterministic repeated generation, and reviewed slime repetition guards.
- `mixed-capacity-checks.log`: two accepted independent Triple Tonpole owners + native/Ice shadows + opposite-species black slimes + BG2 + Party Spell Shuffle; unsafe third object-prefix owner rejected.

Limits remain: reviewed two-foreign-owner slime repetition, original growth/goal constraints, bounded independent Triple ownership, shared two-object-prefix expansion capacity, and nine live enemy slots. Full individual pairing compatibility does not mean arbitrary repeated assignments are safe. No new combat arena redirects, copied destination maps, global collision changes, EXP changes or diagnostic production equipment were introduced.
