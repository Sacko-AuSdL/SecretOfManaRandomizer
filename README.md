# Secret of Mana Randomizer
It's a multi-mode randomizer for the SNES game Secret of Mana.

## Alpha 0.1 Update 4

The next community-test candidate includes all 1,444 individual Open World
boss/location pairings, bounded repeated encounters, Todo/Southtown/Random starts,
element-aware Spell Shuffle animations and palettes, Spell Removal, optional
Weapon Crafting and weapon-colored Crystal Orbs. Crafting remains off by default.
See the [Update 4 changelog](docs/releases/Alpha-0.1-Update-4.md),
[player settings guide](docs/releases/Update-4-Player-Guide.md) and
[known limitations](docs/releases/Update-4-Known-Issues.md).
The settings-string schema remains `version=1.49`; the application release is
`0.1.0-alpha.4`. Existing options can be imported, but identical ROMs across
different application releases are not promised. Use the same binary and settings
to reproduce a seed. Generated ROMs and saves are never distributed in the package.

RC3's eight-character [Hash check](docs/releases/Update-4-Checksum.md) includes the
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

The current release scope is documented in the Update 4 links above.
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
