# Secret of Mana Randomizer - Alpha 0.1 Update 5

### What's new

- **Redesigned Weapon Crafting.** Find shared Crafting Crystals at eligible empty rewards. At Watts, spend crystals and GP on permanent attributes, infusion, status effects, enemy-type damage, accuracy or critical hits. Use B to quote and confirm within the native ring, and Y to cancel or go back. Ordinary forging keeps your crafted bonuses. Crafting remains optional and off by default.
- **Fully Randomized Weapon Orbs.** Shuffle the 33 native boss Orb rewards individually, including Sword Orbs, while keeping each weapon's total. Orb rewards stay with their encounter locations. The Default setting keeps the previous behavior.
- This update includes the prepared Alpha 4.4 fixes since the public Alpha 4.3 release.

### Fixes

- Enemy-dropped gold chests use the correct enemy level with Vanilla Enemy Stats. The full Gold Drop multiplier range works, reward messages match the payout, and rewards add gold up to the wallet limit.
- Weapon charge percentages are readable in affected boss arenas.
- Replacement bosses display correctly in affected arenas across Open World Random, Swap and Plando. The stray Pandora Ruins pillar is gone for ordinary replacements.
- Vampire waits for the Ice Palace trap sequence to finish before combat starts, including in Boss Swap.
- Wall Face and Doom’s Wall no longer hide or trap the party in Snow Dragon’s arena or Dark Lich’s arena. Repeated Wall Face fights use each arena’s own defeat boundary.
- Doom’s Wall’s central eye can be hit with the Glove on the Northtown Castle rooftop.
- Composed scenery preserves native doors and triggers. After Watermelon replaces Hexas, the party can reach the Mana Fortress switch room and activate the fortress once the Orb requirements are met.

### Expanded repeated boss support

Spikey Tiger, Blue Spike, Spring Beak, Axe Beak, Tropicallo and Boreal Face can appear more than once in supported Random and Plando seeds. Each fight keeps its own jumps, landings or spawn positions, including Brambler spawns. All 1,444 individual placements remain available. Whole-seed resource limits still apply, and Swap still uses each boss exactly once.

### Known limitations

The reported Watermelon background issue awaits the original ROM and savestate. Intermittent Cannon Travel reports without a matching reproduction and residual Dark Lich graphical streaks remain under observation. Doppelgangers can display their native level of 00.

### Installation

Extract `SecretOfManaRandomizer-Alpha-0.1-Update5.zip` and run `SoMRandomizer.exe` on Windows with .NET Framework 4.6.2 or a compatible 4.x runtime. Supply your own compatible US ROM. Back up your existing ROMs and saves. The settings schema remains `1.49`. Redesigned Crafting uses a new save extension, so generate a fresh ROM and use separate saves.

ZIP SHA-256: `{{ZIP_SHA256}}`
