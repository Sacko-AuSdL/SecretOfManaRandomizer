# Update 4.1 verification

## Scope

Based on released `v0.1.0-alpha.4` (`d808dcef41510da03711664a40f8e83f7937b37e`).
Functional commits: `b8be433` (crafting cleanup), `f545ded` (Boss Swap).
`45e5f5a` records targeted manual acceptance. Release preparation changes only
version labels, documentation and packaging. No unfinished Update 5 work is used.

## Reused successful verification

- Crafting: 5,219 transaction/save/stat/affinity assertions, 209 menu assertions,
  24 runtime matrix cases / 720 assertions; controller-driven rendering across
  exit/purchase paths, repeated visits, two Watts locations and duplicate roles.
  All 256 OBJ palette bytes restored; stale menu OAM removed by native cleanup.
  Crafting Off outputs matched the released baseline in six profiles.
- User Snes9x verification: exact reported seed, native Continue/autosave,
  Craft -> immediate cancel -> Flammie: Watts and world map remained correct.
  Old Snes9x states were not treated as compatible Mesen fixtures.
- Boss Swap: 393 generation/settings assertions; eight seeds each contain every
  boss exactly once, deterministic repeat, cyclic/conflicting Plando and mixed
  feature generation. All 15 stat-growth/mode UI combinations passed.
- Expanded pools: 38 exact arena pool comparisons, 1,444 allowed / 0 blocked.
  Random duplicates/omissions demonstrated; Random and Vanilla controls were
  byte-identical to the released executable. Capacity guards remain unchanged.

## Final release checks

One final Release build from a committed source export; binary version and
settings/pool smoke checks; source/package manifests and per-file SHA-256;
unchanged dependency bytes and starter profiles against the published Update 4
package. Successful full suites above are reused, not rerun for packaging.
The player ZIP contains buildable source and licenses, but no ROMs, saves,
untracked diagnostic sources or unreleased development checkout files.

## Limits

Debug-assisted completion is not claimed as new manual acceptance. No clean-machine
Windows run or fresh complete playthrough is claimed. Cannon Travel world-map
corruption remains under observation. A targeted Craft/Flammie pass does not
establish a universal Mode-7/world-map fix. See KnownIssues.md.
