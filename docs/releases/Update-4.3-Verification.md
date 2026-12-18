# Update 4.3 verification

The Release build uses the isolated Update 4.2 hotfix branch. The spell
cursor fix was checked across 144 native sparse-layout selections, covering
both magic roles, all Spell Shuffle modes, and original and randomized roles.
Focused tests also cover the matching Analyze runtime and solver rules,
identification on a mismatch, and the unshuffled Analyze behavior.

The original reproduction used Snes9x 1.60. Balloon and Analyze independently
opened the Moon Palace Crystal Orb after separate reloads of the supplied
state. Native instruction replays verified Energy Absorb's effect, enemy
targeting and three-MP cost, and both Lumina activation paths in the patched
reproduction and a newly generated ROM.
