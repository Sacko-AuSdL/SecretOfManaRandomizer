# Alpha 0.1 Update 4.1

Hotfix based exclusively on the published Update 4 tag. No Update 5 development
features are included. Settings schema remains 1.49.

## Fixed

- Restore native field sprites/OAM and the complete native OBJ palette after
  Weapon Crafting exit. Party members and Watts no longer retain stale custom
  menu sprite data. Forge, Craft, cancel, purchase and Leave paths share cleanup.
- Restore Open World Boss Swap (`opBosses=swap`) alongside Vanilla and Random,
  including UI, legacy settings and mystery presets. The original reciprocal
  pairwise algorithm preserves each of the 38 boss species exactly once.
- Retain expanded boss compatibility: 38 by 38 = 1,444 individual pairings.
  Random still permits duplicates/omissions. Existing resource guards and
  Plando validation remain active. Vanilla mode remains unchanged.

## Evidence and limits

The reported Craft/cancel/Flammie sequence passed targeted manual verification.
Intermittent Cannon Travel world-map corruption remains under observation;
this release does not claim that all world-map corruption is fixed.
See KnownIssues.md and Verification.md in the player ZIP for details.

Weapon Master, experimental Weapon Power/Death Link, diagnostic travel NPCs,
forced equipment and other unreleased development work are excluded. Existing
Update 4 features, including optional crafting, Spell Shuffle/Removal, weapon
Orb colors and the complete settings Hash check, remain available.
