# Update 5 Crafting Crystal tracker contract

The existing Open World option is `weaponCrafting=yes`. Settings schema stays `1.49`. The redesigned implementation is active in Update 5 with this option enabled. Identify the runtime by the application release or the compatible version 2 save extension. Releases through Alpha 4.3 used the same option for legacy crafting.

## Weapon Orbs

`opWeaponOrbShuffle=default` retains legacy boss orb groups. `opWeaponOrbShuffle=full` shuffles the 33 native boss Orb rewards by destination. The spoiler reports each assigned weapon under its native destination event. The weapon's two native counters are the prize count at `$7E:CFB8 + family` and the forged rank counter at `$7E:CFB0 + family`, in Glove, Sword, Axe, Spear, Whip, Bow, Boomerang, Javelin order. Prize counters have a native initial offset, so their absolute values are not counts of individual checked locations. The isolated Update 5 release does not provide Weapon Master or Mandatory Mana Seeds tracker data.

## Checks and claims

The prize identity is `Crafting Crystal`. Its deterministic check key is the physical prize event number plus its zero-based replacement slot. This is the destination prize event, independent of the selected boss identity. Sort eligible crystal keys by numeric event and slot to obtain dense claim IDs, starting at zero. Do not assign IDs from spoiler line order or from boss identity. Claim IDs are meaningful only within that generated ROM.

The existing spoiler check line retains its event and flag annotations, and adds `[slot N] [crystal claim N]` for this prize. The flag is zero because the claim bitmap owns this collectible. Spoiler export continues to use the normal Race Mode suppression. Crystals remain optional and are allocated after ordinary progression validation. Explicit Plando Nothing prizes are preserved. The ongoing development branch performs its Weapon Master orb repairs before the same allocation step.

## Live state and native saves

| Address | Size | Meaning |
| --- | ---: | --- |
| `$30:6380` | 4 | Save record header while packaged by the save/load routines |
| `$30:6384` | 32 | Eight four-byte weapon-family records |
| `$30:63A4` | 1 | Unspent shared crystal balance |
| `$30:63A5` | 10 | Claims, little-endian bit order per byte. Claim `n` is bit `n % 8` of byte `n / 8`. |
| `$30:63AF` | 5 | Reserved, currently zero |

The live header is zeroed on New Game and need not be present for live reads. Consume the live snapshot only while the intended ROM is running, outside reset and load, and do not infer invalidity just from a zero header. A stable read can be checked against the roster and resource equation: `valid claims = unspent balance + sum of all purchases`. One permanent selection counts as one purchase, and progressive stages count by their numeric stage. Live menu and transaction scratch after the extension is not tracker state.

The slot-local 64-byte extension is at SRAM file offset `$02D0 + $400 × slot` for slots 0–3. The backup is at `$12D0 + $400 × slot`. Bytes 0–3 are `57 43 02 00`. Bytes 4–51 are the 48-byte payload. Bytes 52–53 hold the native save fingerprint, bytes 54–57 the seed and claim-roster tag, bytes 58–59 the CRC-16/CCITT over bytes 0–57, bytes 60–61 its bitwise complement, and bytes 62–63 are zero. Multi-byte integers are little-endian. The fingerprint is the native save checksum minus its two generation bytes modulo 65,536. The tag is the existing 32-bit seed tag function starting at 2166136261, XORing and multiplying by 16777619 for each UTF-16 code unit. The input is the seed, NUL, `crafting-crystals`, NUL, then the comma-separated roster. Each entry is `EEE/SS` in uppercase hex with widths three and two. Version 1 legacy crafting records are incompatible.

## Family record

| Bits | Field | IDs |
| --- | --- | --- |
| 0–9 | STR, AGI, CON, INT, WIS | Two bits per attribute in that order. Each allocation adds five. Sum at most three. |
| 10–13 | Element | 0 none, 1 Earth, 2 Water, 3 Fire, 4 Light, 5 Wind, 6 Dark, 7 Moon, 8 Wood |
| 14–17 | Status | 0 none, 1 Poison, 2 Slow, 3 Engulf |
| 18–21 | Enemy type | 0 none, 1 Humanoid, 2 Plant/Aquatic, 3 Insect/Machine, 4 Beast/Bird, 5 Slime/Reptile, 6 Undead, 7 Spirit/Gigas, 8 Dragon |
| 22–23 | Accuracy | Stages 0–2 are native base inputs 75, 85, 100 |
| 24–25 | Critical Hit | Stages 0–2 are native raw inputs 0, 16, 32 |
| 26–31 | Reserved | Zero |

Family order is Glove, Sword, Axe, Spear, Whip, Bow, Boomerang, Javelin. Rank, proficiency and temporary buffs are external to these records. The enemy type identifier selects one bit `1 << (id-1)`. The status masks are `$2000`, `$0004`, `$4000`, respectively. Status rate bytes are 30, 20 and 20 and use native immunity and damaging-hit rules. The damage options `elemDamage` and `speciesDamage` disable the corresponding purchases when off. Permanent infusion checks the sealed Seed, independent of the spell catalogue.

## Native ring presentation and acceptance

Snes9x manual testing of the earlier `eaecaf9` fixture passed all 33 functional checks. The user separately reported text-based category navigation, no direct exit from the Craft menu and stale Perfect Hitrate text on the Javelin. See SOM-028 through SOM-030 in the issue register. The final ring presentation awaits manual acceptance.

The `bc2e98b` fixture uses the owned-weapon ring, then a seven-entry category ring. Attributes has five icons, Status has three, and Element and Enemy Type have eight each. Y goes back one level. Leave on the category ring closes the workshop. Accuracy and Critical Hit quote the next stage directly. Confirmations revalidate purchases and return to the originating ring. The native panel shows shared crystals and GP, attribute progress and price, and installed selections. The eligibility notices explain blocked choices on selection.

Native icon mappings reuse armor for Attributes, Gnome for Element, an herb for Status, Axe for Enemy Type, Bow for Accuracy, Sword for Critical Hit and an item icon for Leave. The elemental ring uses the eight spirit icons. The attribute, status and enemy rings use combinations of native equipment, items and spirits with explicit labels.

The old description generator retained the Perfect hitrate text for forms 13, 35, 58 and 70. All four were already normalized to ordinary accuracy 75, including the uncrafted Javelin in the original save. The fix filters obsolete bonus text in the gated redesign. When randomized descriptions are absent, weapon status skips the obsolete vanilla descriptions. All 72 combat rows match the accepted fixture, including the native temporary Mana Sword parameters. The save and tracker formats are unchanged.

Headless Mesen exercised the rings with controller inputs, verified cancellation and purchase balances, compared the field sprite palette to its pre-interaction copy, and checked a native autosave through reset and Continue. A focused playback entered the Gaia's Navel office through a diagnostic door, then used controller input to fly to Water Palace. The native Cannon entry resumed in bank `$00`. Another playback rendered the maximum supported balance and wallet with one unowned weapon, and a dense Axe record rendered through the native weapon status screen. See the `rings-*.png` captures in the fixture directory.

## Inline ring presentation

The Snes9x review of `bc2e98b` confirmed working rings and approved the weapon level display. The reviewer asked for letter icons, button-only exit, purchases inside the ring and a readable Limit label. The final diagnostic at `b3dbf35` subsequently passed all 15 manual presentation checks, including the audible native purchase sound.

`ba6f71a` restores the previous native glyph buffer and palette treatment. Categories use A, E, S, T, AC and CR, and attributes use STR, AGI, CON, INT and WIS. The existing native weapon, spirit and other category-specific icons are retained. The native action tail skips the forge rebuild for a consumed inline action. The ring cursor and selection remain active and quote data is transient. The save format and tracker ABI are unchanged.

Controller-driven Mesen verification covered 120-frame holds, Y cancellation without closing the ring, intentional rotation, three attribute purchases, blocked Water, both Accuracy stages, Critical Hit quote cancellation and immediate field control after backing out. Separate controller playback verified the sprite palette, native autosave and Continue, travel from Gaia's Navel to Water Palace and return from the native fullscreen status screen. See the `ux-*.png` captures in the diagnostic folder.

## Native interaction acceptance candidate

The manual Snes9x review of `ba6f71a` approved inline purchases, category and attribute glyphs, the weapon level display and corrected Javelin information. It identified remaining interaction and presentation changes. The 33 earlier gameplay passes remain a separate result.

`b3dbf35` removes Leave from Watts' Forge/Craft entry and uses native B and Y throughout. The pending icon enters the original native marked-icon blink path at `$C0:794A`, rendered by `$C0:6E21`. Cancelling, changing selection or completing a purchase clears the marker at `$C0:7908`. A committed purchase requests effect `$2C` through the same dispatcher as native shops and forging. Headless playback traced the requests. The native purchase sound was also heard and accepted in Snes9x.

The Element ring filters by sealed Seeds and the elemental damage setting. Spell ownership and available currency do not affect the list. A purchase leaves only the installed icon in the current ring. Returning to Element then shows the installed infusion and its limit in the category ring. With no valid elements, the category provides a notice without opening another ring.

Status uses PSN, SLW and ENG. Enemy Type uses HUM, PLT, INS, BST, REP, UND, SPI and DRG for the eight existing groups. The info panel uses the existing full group names. The native weapon level display, save layout and tracker ABI are unchanged.

## Manual workshop fixture

Use `CrystalWorkshop-Final.sfc` and matching `CrystalWorkshop-Final.srm` from `.codex-build/crystal-crafting-native-final/` in an isolated Snes9x save directory. Choose **Continue**, fourth autosave slot, then walk north to the first guide. Start with **11 crystals and 245,535 GP**. Earth, Fire and Wind Seeds are sealed. Water remains unsealed.

1. At Watts, confirm the opening choices are **Forge** and **Craft**. Press Y to leave, then reopen and select **Craft**, **Glove**, then **Attributes**.
2. Hold **B** on an attribute. Verify the selected icon blinks and the price remains inline without charging. Cancel with Y and verify blinking stops. Quote again and press B separately to buy. Listen for one native purchase sound. The new balance is **10 crystals and 245,035 GP**.
3. Check that Element offers **Gnome, Salamando and Sylphid**. Undine should be absent. Inspect the Status and Enemy Type letter icons and the highlighted names.
4. Back out with Y to the field, move immediately, then inspect the native fullscreen weapon level display.

The fixture uses native grants and actual claim IDs. Its workshop and shortcuts are diagnostic only.
