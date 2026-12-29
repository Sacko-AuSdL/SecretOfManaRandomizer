# Secret of Mana Randomizer
It's a multi-mode randomizer for the SNES game Secret of Mana.

## Alpha 0.1 Update 5

Open World's optional **Weapon Crafting** redesign adds shared Crafting
Crystals at eligible empty rewards. Bring crystals and GP to Watts to buy
permanent weapon improvements. Ordinary forging still raises weapon rank and
attack power while keeping purchased bonuses.

**Weapon Orb Shuffle** can individually shuffle the 33 native boss Orb rewards,
including Sword Orbs. Rewards follow their encounter locations and each weapon
keeps its total number of Orbs. Default keeps the earlier grouped behavior.

Update 5 also includes the prepared Alpha 4.4 corrections. All 1,444 individual
Open World boss placements remain available, subject to whole-seed resource
limits. Boss Swap uses each boss once. Random allows supported duplicates.

See the [Update 5 guide](docs/releases/Update-5-Player-Guide.md),
[release changelog](docs/releases/Alpha-0.1-Update-5.md) and
[known issues](docs/releases/Update-4-Known-Issues.md).

The settings-string schema remains `version=1.49`. Older public settings can
still be imported. Use the same application release and settings to reproduce a
seed. No game ROM or diagnostic save is distributed.

The eight-character [Hash check](docs/releases/Update-4-Checksum.md) includes the
seed, all canonical Randomizer settings (including cosmetics, inactive options
and Plando) and the existing RNG verification component. Its 32-bit collision
limitations are documented; use full SHA-256 for exact ROM/package identity.

Features:
- Open world randomizer - the current most popular mode. Grants Flammie Drum early, and randomly distributes spells, mana seeds, characters, etc. to various locations.
- Vanilla randomizer - randomly swaps enemies, bosses, spells, etc. for a full vanilla run
- Ancient cave - older mode that procedurally generates maps.  Needs work!
- Boss rush - older mode where you fight all bosses in a random order.  Needs work!
- Chaos - older mode where you proceed through randomly-linked vanilla maps.  Needs work!

- For all modes, various optional quality of life improvements and bugfixes.

# Building
Check out and load the .sln in Visual Studio.  I've been using VS 2017.  Anything later than that should theoretically also work.

I'll be posting releases, so unless you're actively working on the project, you shouldn't need to build it.

# Using

The current release scope is documented in the Update 5 links above.
[ProjectClosure.json](tests/ProjectClosure.json) is a dated consolidation snapshot,
not the current compatibility count. Historical Alpha preparation files remain
available as release history; they are not current development gates.

Instructions will be here eventually for how to use the rando.  For now join the discord and ask if you have questions.

Releases will be posted here (no music pack)

and also here: https://secretofmanaancientcave.blogspot.com/ (with music pack)

# Contributing
Blerp

# Discord
https://discord.gg/YfmUHqU

We run a weekly open world seed, and this is currently the main source of general information, questions, etc. for the randomizer.
