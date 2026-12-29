# Update 5 Weapon Crafting redesign

## Phase 1 implementation

The redesign is available only through the diagnostic generator. Production uses the existing Crafting implementation. Phase 1 installs crystal pickups and persistence. Its purchase model is exercised in tests, and its ROM has no redesigned purchase interface or combat hooks.

The selected simulation is authoritative. After Weapon Master repairs and final placement validation, every reachable eligible Nothing becomes one Crafting Crystal. The original placements still drive hints. The substituted prizes flow through the normal injector and spoiler output, including the existing Race Mode restrictions. Allocation makes no RNG draws. Explicit Plando prizes, chests, starter slots, Watts' Axe, the Sandship Captain, Mara and Shade are excluded. Skipping validation disables crystal allocation because the resulting spheres cannot prove reachability. Draft gift-delivery placements that the native pipeline removes never enter the candidate set.

Pickup IDs are dense in sorted event-number and replacement-slot order. Multiple rewards in one event keep distinct identities. Each claim sets one bit, increments the shared balance and emits a receipt. A repeated claim emits an empty receipt and returns to the surrounding event. Normal reward tails retain ownership of native flags and exits. Empty rosters work. Generation reports a capacity error above 80 claims.

### Save layout

| Payload offsets (decimal) | Contents |
| --- | --- |
| 0–31 | Four bytes per weapon. Bits 0–9 encode five 2-bit attribute counters. Bits 10–21 encode three 4-bit selections. Bits 22–25 encode two 2-bit stages. Bits 26–31 are spare. |
| 32 | Shared unspent balance |
| 33–42 | 80 per-location claim bits |
| 43–47 | Spare |

The version 2 extension uses the existing slot-local primary and backup records and validates version, seed plus claim roster, native save fingerprint and CRC. The live payload initializes cleanly. Phase 1 permits only issued claim bits and an unspent balance equal to the claim count. Reserved bytes and weapon records must be zero in Phase 1 ROMs. The purchase phase will need to validate populated records and accept a balance below the claim count. Legacy crafting payloads are incompatible with this preview.

### Approved purchase model

Each purchase costs one crystal and requires an owned weapon. There is no forge-rank gate.

| Category | Maximum | Sequential GP | Benefit |
| --- | ---: | --- | --- |
| Attribute | 3 | 500 / 1,500 / 3,000 | +5 to STR, AGI, CON, INT or WIS per allocation. Allocations can stack. |
| Element | 1 | 500 | One infusion |
| Status | 1 | 500 | One status effect |
| Enemy type | 1 | 500 | One species bonus |
| Accuracy | 2 | 500 / 1,500 | Increased Accuracy gives 85, Maximum Accuracy gives 100, from base 75. |
| Critical Hit | 2 | 500 / 1,500 | Increased Critical Rate gives raw 16, High Critical Rate gives raw 32, from base 0. |

A complete weapon costs 10 crystals and 10,500 GP. Native AGI, attribute caps, stamina, skill, target states, ranged penalties and Moon Energy will continue to determine effective combat results. Maximum Accuracy is a base value and does not guarantee a hit.

## Remaining combat decisions

### Status effects

The 72 native player weapon records at file offset `$101000` contain five proc masks. Randomized weapons use a separate six-mask catalogue in `WeaponRandomizer`. Native enemy attack records and randomized enemy ailments are a separate system.

| Effect | Mask | Native player forms | Randomized player catalogue | Recommendation |
| --- | --- | ---: | --- | --- |
| Slow | `$0004` | 3 | Yes | Offer at byte 20, 52/256 eligible hits |
| Sleep | `$0010` | 2 | Yes, labeled stun in the code | Defer |
| Confuse | `$0080` | 3 | Yes | Defer |
| Balloon | `$0100` | 3 | No | Defer |
| Poison | `$2000` | 2 | Yes | Offer at byte 30, 77/256 eligible hits |
| Engulf | `$4000` | 0 | Yes | Offer at byte 20, 52/256 eligible hits |
| Petrify | `$0040` | 0 | Yes | Defer |

Native player weapon records with procs use byte 80 (205/256 eligible hits). Mana Sword stores 99 and a zero proc mask. Randomized weapon rate bytes are 40 to 100 in steps of 10, capped at 100. At `$C0:5125`, the target's `$E1AA` immunity mask is checked against the attacking mask from `$E199`. The roll is `floor(rngByte × 100 / 256)` and must be strictly below `$E1F7`. Pending HP damage in `$E1F1` must also be nonzero. All native boss rows `$57–$7F` in the US ROM use immunity `$7FFC`, covering every listed proc. Ordinary enemy immunity varies by species. Retain the runtime immunity checks, including where actors or transformations change the record.

The normal actor setup reads `+9/+10` into `$E199` at `$C0:49EC` and `+11` into `$E1F7` at `$C0:4573` and `$C0:45C1`. There is also an independent actor setup using `$D0:BDC5` and a separate chance write at `$C0:463B`. The next phase must verify actual player melee, projectile and charged attacks through their final actor ownership and hit paths before adding any additional writer. The shared proc check has no extra charge multiplier and remains conditional on landing a damaging hit. This phase did not measure projectiles or charged proc rates in gameplay.

Sleep can deny turns and doubles the pre-offset critical threshold at `$C0:533D–5344`; the hit path can then clear the sleep bit at `$C0:5119–5122`. Immobilizing effects and rapid multi-hit weapons can repeatedly deny turns against susceptible enemies. Start with low proc rates and no hard disables. Snowman is native to other mechanics but is absent from both player weapon catalogues above.

### Enemy-type bonuses

The weapon mask at `+5` is read into attacker `$E194`. The target species byte is loaded from `$101C00 + 29 × species + 14` into `$E192`. The current Randomizer species-damage hook at `$C0:51F7` checks mask intersection and changes the attack input to `min(255, attack + floor(attack/2))`. It runs before elemental, charge and critical processing, so the final HP increase depends on those calculations and the defender. For example, an attack input of 75 becomes 112 and 200 becomes 255. This is separate from the stock defender-side use of `$E194` at `$C0:50CC` and is controlled by `speciesDamage`, default on.

| Mask | Suggested menu group | Verified examples |
| --- | --- | --- |
| `$01` | Humanoids | Chobin Hood, Goblins. No native boss rows. |
| `$02` | Plants and aquatic | Mushboom, Iffish, Tropicallo, Boreal Face, Aegagropilon |
| `$04` | Insects and machines | Buzz Bee, Mantis Ant, Kilroy, Mech Riders, Kettle Kin |
| `$08` | Beasts and birds | Rabite, Minotaur, Spikey Tiger, Spring Beak, Axe Beak |
| `$10` | Slimes and reptiles | Green Drop, Lime and Dread Slime, Hydra, Tonpole, Great Viper |
| `$20` | Undead and dark creatures | Zombie, Wall Face, Doom's Wall, Vampire, Hexas, Dark Lich |
| `$40` | Spirits and Gigas | Specter, Ghost, Frost Gigas, Fire Gigas, Thunder Gigas |
| `$80` | Dragons | All five native dragon-family species, including Dragon Worm |

Stock weapon forms use every single-bit category except `$01`. The randomized catalogue uses `$01`, `$02`, `$08`, combined `$60` and `$80`. Offer single native masks rather than the broader `$60` bundle for the same cost. Use in-game species membership when describing categories. Hide or disable these purchases when species damage is disabled since no bonus would apply.

### Elemental infusion and replacement

Require only the matching sealed Mana Seed for redesigned infusion. The existing crafting implementation checks both the sealed seed and a joined character with a learned, surviving, effective-element spell. That second condition is sensitive to Shuffle, Removal and party roles and can permanently exclude affinities in an otherwise completable seed. A sealed Seed supplies an achievement gate without tying a scarce weapon resource to the magic catalogue. Keep standard affinity handling for combat and temporary Saber precedence.

Start with permanent one-time element, status and species choices. Consuming another crystal makes experimentation costly. GP-only replacements turn a permanent build choice into repeatable boss preparation. Refunds add reset and accounting complexity. A clear confirmation should explain the commitment when purchases are implemented.

## Verification and next phase

`tests/CrystalCraftingPhase1.Tests.ps1` exercises the model, claim capacity, real Plando Nothing, deterministic generation, sibling rewards and event tails, RNG parity, the emitted event interpreter and native save hooks. The latter cover receipts, duplicate claims, two isolated slots, New Game, incompatible payloads and corrupt payloads. Three generated fixtures allocated 11 (Weapon Master plus Fully Randomized Weapon Orbs), 7 (Mana Tree Revival with All Required Seeds) and 9 (Weapon Master Random with one pre-allocation orb repair). The repaired seed retained at least eight reachable orbs for each family. Crafting Off was byte-identical with or without the diagnostic gate. Tests used the Update 5 working source and the compatible local US ROM. Controller gameplay, rendered acquisition and live Snes9x Continue were not part of this verification.

### Dialogue regression and Fix2

The original Snes9x manual check was partial and failed. New Game, Mantis Ant combat, the first pickup, saving and continuing worked. Subsequent dialogue and GP windows displayed orange/yellow corruption. Luka's reward could not be collected without the Water Seed.

The subsequent Snes9x Fix2 check passed all 11 manual checks. This covers the crystal receipt, ordinary and inn/GP dialogue before and after acquisition, reset/Continue, duplicate prevention, Luka's Seed prerequisite, both rewards and subsequent dialogue.

The native `$57` command uses `$7EA22F–$7EA23B` for 12 characters plus the terminator. The original 23-character receipt wrote 11 extra bytes through `$7EA246`. In the rendered reproduction, the original claim wrote `$929D` into `$7EA23E`, where the native dialog initializer at `$C0:0EB0` keeps a color word. The consumer at `$C0:0E1C` copied that value into `$000604/$000614`. The original word was `$2C00`. The overwrite was observed during the claim before the exit or autosave. The same bytes belong to the native save image, so using already affected SRAM can retain the corruption.

Fix2 uses a 12-character receipt and checks the encoded length when building the ROM. The instruction test guards adjacent memory and checks the event ABI, including data bank, direct page and stack. Headless Mesen reproduced the orange overlay in the original build and rendered the corrected NPC, inn and GP windows normally. The equivalent seed with the previous Crafting implementation also retained the normal word and rendered normally. The sampled dialogue tilemap region agreed across all three runs. No changed PPU mode or layer enable was required to produce the corruption.

### Luka in the original seed

Water Palace Luka is on map 139. Event `$130` requires Water Seed flag `$90` to be nonzero in this restrictive seed, then calls `$132` before the flag `$11` reaches `$B`. Collecting the Water Seed sets `$90` to one. No separate sealing action is required. The crystal occupies reward slot 1, the check normally labeled Luka's second reward. Event `$132` presents that slot first, followed by the slot 0 Axe Orb, during the same conversation. It then sets the native completion flag. The crystal substitution did not alter these conditions.

The Water Seed is in the Javelin Orb chest check in the Matango inn chest room, map 338, event `$692`. The player at Luka without the Water Seed cannot collect either reward. A route in this seed is through the Flammie Drum from Gnome's second reward (`$22E`). That check requires Luna magic from Undine's first reward for the Earth Palace Orb, the Whip from Pandora chest 1 and the Earth Seed from Pandora's Spear Orb chest. The diagnostic provides a dedicated shortcut to test the same reward without replaying that progression.

### Compact manual fixture

Use the matching `CrystalCrafting-Dialogue-QuickCheck.snes-test.sfc` and `.srm` together in an isolated Snes9x save directory. Choose Continue on the fourth autosave slot. The Potos test room menu opens automatically on entry. Reset and Continue after any dialogue that closes the menu to reopen it.

1. Choose **Talk** and **Inn** to inspect the ordinary dialogue and GP window before the reward. Decline the stay.
2. Choose **Reward** to run the real Mantis Ant completion reward without replaying the fight. Confirm **Got crystal!** and the return to the test room. Check **Talk** and **Inn** again.
3. Reset and Continue from the autosave. Confirm dialogue still renders correctly. **Reward** again must not award another crystal.
4. Choose **More → Luka** before collecting the seed. Luka should ask for it. Choose **More → Seed**, then **More → Luka** again. The same conversation should show the crystal and the Axe Orb. A later interaction should give the normal save dialogue.

This fixture changes the diagnostic dispatch and return destination only. It uses the real reward, inn, save and Luka logic. Headless playback passed a native reset and Continue with one stored crystal in the event-dispatch fixture, and a separate controller check opened the walk-on menu from the manual fixture's matching SRAM. After the seed, Luka left the balance at two, the Axe Orb prize flag at one and the native Water Palace completion flag at `$B`. The corrected original seed ran its native reward sequence and original exit with scripted event entry.

### Complete gated workshop

The later runtime milestone at `eaecaf9` adds all six purchase categories. The weapon ring uses native ownership and restores native field sprites and palettes on exit. The category and confirmation screens use native dialogue. Each confirmation authorizes one transaction for the quoted choice and weapon at the quoted price. The transaction verifies the current weapon, unlock, resources and limits before updating the packed record and calling native stat refresh. A purchase-only quote can be cancelled without charging.

The ordinary weapon records retain attack growth, animation and projectile data. The combat readers supply crafted inputs to native attribute, accuracy, critical, species, affinity and status processing. A permanent rank-eight Sword uses the same crafting rules as other ordinary forms. The native temporary Mana Sword row and temporary Saber precedence are preserved. Save version 2 now validates populated records, with used and unspent crystals accounting for all claimed bits. See the [tracker contract](Update-5-Crafting-Tracker.md) for the full ABI and manual checklist.

Focused Release verification exercised every category, stacked attributes, unowned and unaffordable purchases, seal and disabled damage checks, category limits, stale confirmations, status immunity and damaging-hit conditions, native species amplification, Saber precedence and critical proficiency/ranged scaling. Native save-hook replay preserved the populated record, and Phase 1 tests retained save-slot isolation, zero claims, legacy Crafting Off parity, all three generation fixtures, explicit Plando Nothing and Weapon Master orb repair priority. The gated runtime also generated a Mandatory Mana Seeds seed with Fully Randomized Weapon Orbs, shuffled and removed spells and randomized roles.

Headless Mesen exercised the real Watts weapon ring, cancelled a confirmation, bought a Glove strength upgrade, forged the Glove once, exited the workshop and verified the rank and bonus through native autosave, reset and Continue. A separate rendered fullscreen check used a diagnostic-dense Axe record and showed the status, element, species, two stacked/mixed attributes and both completed stage labels. Combat hit and equipment code was verified at instruction level. Controller-driven charged and projectile combat and broader manual presentation checks still await acceptance. Production remains on the existing Crafting implementation.


### Manual gameplay and native presentation

The user approved 33 representative functional checks on `eaecaf9`, including native combat, transaction costs and restrictions, forging, and Save/Continue. They separately rejected the text-based menu presentation and reported incomplete Leave behavior and misleading Javelin text. The gated ring correction is documented in [the workshop guide](Update-5-Crafting-Tracker.md#native-ring-presentation-and-acceptance). The final presentation remains pending manual approval.


## Production activation

The existing `weaponCrafting=yes` setting now activates the approved Crystal Workshop. The previous diagnostic ROM received all 15 manual presentation passes, including the audible native purchase sound, in addition to the earlier 33 gameplay passes. The settings schema and version 2 Workshop tracker contract are unchanged. The production option remains off by default.
