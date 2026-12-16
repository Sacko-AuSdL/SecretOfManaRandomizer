# Restored Open World Boss Swap

`opBosses=swap` is restored as a standalone choice, alongside Vanilla and Random. The default remains Random. The settings schema remains 1.49. Legacy Swap strings import and export correctly; no Swap-to-Random translation occurs. The six mystery presets again offer both Swap and Random as in the historical implementation.

The selector retains the historical ordered pairwise algorithm: for each unplanned destination, try at most 100 uniformly indexed partner draws, test compatibility in both directions, then exchange the two current assignments. This is not a Fisher-Yates shuffle or an independent Random draw. The reference inspected is `b5b429b6a1f51d2d4f3bf9978d76f361536aa19f` (`cbb63da^`), `BossSwaps.process` and the matching settings/presets.

Open World reuses the fully accepted 38-by-38 placement pools for reciprocal compatibility. Vanilla mode retains its historical compatibility arrays and selection path. No placement adapter, repeated-encounter guard or runtime capacity was relaxed.

Swap preserves every one of the 38 species exactly once. Boss Plando is applied through exchanges, and planned destinations are protected against subsequent partner draws. Contradictory duplicate-species Plando requests fail explicitly. Random retains independent draws, including supported duplicates and omissions, subject to existing whole-seed resource limits.

Verification: eight full Swap seeds each contained exactly 38 distinct species, including a Party Spell Shuffle/60% Spell Removal/Crafting/Mixed Orbs seed; deterministic repeat; cyclic Plando; explicit duplicate-plan rejection; native-prefix allocation never above two; crystal-arena capacity guards retained. Random produced 28 distinct species in 38 slots, demonstrating duplicates and omissions. Random and Vanilla control ROMs match the released executable byte-for-byte. The generation/settings suite passed 393 assertions; all 15 stat-growth/mode UI combinations passed. Separate exact-pool checks confirm all 1,444 individual placements.

Run `tests/Alpha4BossSwap.Tests.ps1 -AssemblyPath <hotfix executable> -BaselineAssemblyPath <released executable>` for the focused suite. Generated ROMs are local test artifacts and are not release assets. Existing accepted encounter implementations supply combat/rendering evidence; these selector tests do not claim new manual combat passes.
