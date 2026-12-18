# Update 4.3 player settings guide

Extract the entire ZIP into a writable folder and run `SoMRandomizer.exe` on
Windows with .NET Framework 4.6.2 or compatible later Framework installed. Supply
your own unmodified US Secret of Mana ROM. No game ROM, music pack or save is
included. Optional external music remains separate.

Save the seed, full options string, generator version/hash and original generated
ROM before playing. Share these privately with a savestate when reporting issues.
Do not overwrite existing ROMs/saves. Default equipment, level, MP and supplies
remain normal; this is not a diagnostic build.

The Hash check includes all settings, including inactive/cosmetic/spoiler
options, the full seed and existing RNG verification. Key ordering and equivalent
legacy defaults are normalized. The eight hex characters are a short 32-bit
fingerprint with possible collisions; full ROM SHA-256 identifies exact bytes.
See the checksum document for details. This retains the Update 4 RC3 algorithm.

## Settings added or completed

- **Boss Randomization** (`opBosses`): `vanilla`, `swap`, `random` (default).
  Swap restores the original pairwise exchange algorithm, preserving all 38 boss
  species exactly once. Random assigns each location independently and may
  include duplicates and omit species. Expanded Random/Plando supports all 1,444
  individual pairings; whole-seed resource/capacity protections remain in force.
  Swap Plando preserves the roster through exchanges; contradictory duplicate
  species requests are rejected. Legacy `opBosses=swap` strings import directly.
- **Starting Location** (`opStartingLocation`): `default`, `kakkara`, `iceCountry`,
  `southtown`, `random`. Random resolves deterministically among valid existing
  starts, subject to Flammie/goal restrictions. The resolved location is recorded
  in seed/spoiler information.
- **Spell Shuffle** (`spellShuffle`): `off`, `perCharacter`, `party`. Effective
  elements determine accepted summon animations and spell colors automatically;
  there is no separate color checkbox. Gameplay spell identity remains intact.
- **Spell Removal** (`spellRemoval`): `off`, `fixed`, `random`, `percentage`.
  `spellRemovalAmount` is the Fixed Amount or Random Amount maximum. Fixed removes
  up to that amount, capped at eligible entries. Random selects 1 through the
  smaller of that maximum and the eligible count; an empty pool removes zero.
  `spellRemovalPercent` is 0-100 and
  rounds nearest with halves upward. Distribution is `random` or `balanced`.
  `spellRemovalManaMagic` controls whether the two Mana Magic entries may be
  removed. Requirements use actual surviving party spells and effective elements.
- **Weapon Crafting** (`weaponCrafting=yes`): optional, **default `no`**. Visit
  Watts for Forge Weapon / Customize Weapon / Leave. Crafted properties belong
  to each weapon type, survive upgrades and saves, and use forged-rank points
  capped at five. Purchases are permanent; replacement/eligibility and displayed
  prices follow the accepted crafting rules. Temporary Saber overrides permanent
  infusion, then restores it. Ordinary forge-cost settings do not set craft prices.
- **Crystal Orb Shuffle** (`crystalOrbWeaponBreaking`): `off`, `on` (Mixed),
  `weaponOnly`. All weapon Orbs receive their requirement color automatically.
  Glove: pink; Sword: blue-grey; Axe: copper; Spear: crimson; Whip: indigo;
  Bow: turquoise; Boomerang: cobalt; Javelin: magenta. Only Grand Palace also
  recolors rooms. Elemental Orb/room colors are unchanged.

With Spell Shuffle enabled, Analyze activates an elemental Crystal Orb that
matches its assigned element. For other Orbs, Analyze reports the requirement.
With Spell Shuffle off, Analyze retains its usual Sylphid behavior.

Settings strings retain `version=1.49 mode=open`; Update 4.3 is application release
`0.1.0-alpha.4.3`. Importing an old string does not guarantee an identical ROM to an
older release. The starter options are ordinary randomized configurations, not
fixed boss/item assignments or diagnostic grants.

Report failures with reproducible details. The known-issues document distinguishes
accepted cosmetic compromises from unconfirmed gameplay reports.

## Building the bundled source

Extract `Source/Alpha-0.1-Update-4.3-source.zip`, install a current .NET SDK on
Windows and run `dotnet restore SoMRandomizer/SoMRandomizer.csproj --locked-mode`,
then `dotnet build SoMRandomizer/SoMRandomizer.csproj -c Release --no-restore`.
The package lock pins the reviewed graph; NuGet access is required unless those
packages are already cached. Settings schema 1.49 is intentionally separate from
assembly version 1.0.0.4, file version 1.0.4.3 and public release 0.1.0-alpha.4.3.
