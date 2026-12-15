# Update 4 release-candidate verification

Prepared 2026-12-15. The exact candidate source commit and hashes are in
`RELEASE.json` and `RELEASE-SCOPE.json`; `SHA256SUMS.txt` covers package contents.
No release tag or publication has been performed.

## Final candidate checks

- Isolated **Release/net462** build: **0 errors, 25 existing compiler warnings**.
  Build source is exported committed code plus explicitly reviewed release
  metadata, verified against the final commit before packaging. Git's Windows
  export may convert LF to CRLF; only that byte transformation is permitted.
  The source archive contains the exact compiled bytes, and the manifest records
  both exported and committed hashes. The dirty tree is not a build input.
- Locked dependency restore passed from the existing package cache, resolving
  System.Text.Json 8.0.6. Embedded and loose JSON DLLs match that package.
  This is not a new live vulnerability audit; the initial sandbox feed attempt
  was unavailable, so no current online advisory coverage is claimed.
- Real standalone Windows application/CLI, using normal production generation
  and the restrictive progression solver: **six successful cases** (default,
  supported legacy settings, all-feature combination, alternate/duplicate-role
  configuration, mixed Plando and deterministic repeat).
- The combined case uses Southtown, Chaos/free Cannon Travel, randomized roles,
  Party Spell Shuffle, 25% balanced Spell Removal, Crafting and Mixed Orbs.
  The alternate case uses Random start, duplicate roles, Per Character Shuffle,
  Fixed Amount removal and Weapon Only Orbs. Plando also exercises Random Amount
  removal and simultaneous slime, shadow, Triple and BG2 boss assignments.
- Deterministic combined ROM bytes match across independent CLI processes. No
  debug progression, test-only solver bypass, travel NPCs or diagnostic supplies
  were used. Generated verification ROMs stay local and are not packaged.
- **19 actual UI-binding settings round trips/imports** pass across starts,
  bosses, shuffle, removal, crafting and Orbs. Defaults remain level 1, 0 starting
  gold and no diagnostic weapon Orbs. Crafting and removal default Off.
- Still-supported legacy options retain schema 1.49. Retired Pairwise Swap is
  explicitly rejected by the UI; users must choose Random or Vanilla instead.
- Separate Crafting and Spell Removal UI/serialization tests passed, including
  Percentage limits and legacy omitted Crafting staying Off.
- Production Orb/coexistence tests passed: **320 + 479 + 558 + 350 assertions**,
  plus diagnostic-room exclusion and accepted/production installer equivalence.
  Off and resolved Magic-only output is byte-identical to the no-color pipeline.
  Crafting, Party/Per Character Shuffle, removal, randomized/duplicate roles,
  unchanged destination events/maps and normal supplies remain covered.
- All **38 x 38 = 1,444 unique individual Random/Plando pair eligibilities**
  remain available. Existing repeat/resource guards and 18 existing redirects
  are preserved; no new redirect or unbounded repeated capacity is enabled.
- The confirmed pre-fix Desktop CLR failure was reproduced in a saved log, fixed
  by snapshotting scenery-map keys, and passed an exact-seed standalone regression
  and the final full combined-case repeat. The correction does not change order,
  scenery data, native collision or boss eligibility.

## RC2 Spell Removal amount correction

The original planner rejected a valid configured amount above the eligible pool.
RC2 caps Fixed Amount at that pool and uses an inclusive Random Amount range of
1 through the capped maximum. Empty pools remove zero with no count-selection
RNG draw. Percentage rounding/calculation, Mana Magic protection, surviving-spell
Orb eligibility and the downstream progression solver are unchanged.

Targeted verification passed 558 capped-amount/protection/determinism assertions,
328 Percentage assertions and 15,779 existing model/native-runtime assertions.
Restrictive generation covers protected-pool caps, a single-caster random cap and
both Fixed/Random no-caster parties. The standard six release CLI cases and
coexistence checks are rerun on RC2; their within-pool requests preserve RC1 ROM
bytes. The RC1 package remains untouched. Follow-up evidence is under
`.codex-build/alpha-update4-removal-cap-20261215/`.

## RC3 complete settings checksum

RC2 was manually accepted before this focused verification change. RC3 discovers
and includes all 169 registered settings across every mode, plus extra serialized
parameters. The registry-driven test passes 701 assertions covering per-setting
mutations, inactive/cosmetic/spoiler values, full seed, Plando, order/default/alias
equivalence, future options, application-local exclusions, rendered hash bytes and
the unchanged eight RNG draws. Two additional actual UI checks confirm that
nondefault inactive values serialize and round-trip correctly. No manually curated
setting inclusion list exists.

Release CLI integration and RC2/RC3 byte comparisons verify that gameplay bytes
outside the title hash area are unchanged. Real Crafting Off/On checksums differ;
reordered equivalent options produce identical ROMs. Previously accepted Crafting,
spell, palette and menu behavior is reused rather than investigated again. See
`Update-4-Checksum.md` for collision limits and
`.codex-build/alpha-update4-checksum-rc3/` for focused evidence.

Seven RC2/RC3 ROM comparisons passed outside offsets 0x33F0-0x348B, covering all
six release CLI fixtures and the additional Crafting counterpart. Default Off
checks as `482A3B92`, while the same seed with Crafting On checks as `83CE7B69`.
Only the title area changes from RC2. The reordered/default-alias counterpart is
fully byte-identical to the ordinary RC3 Crafting-On ROM. RC3 reuses RC2's unchanged
feature coexistence and settings logs, explicitly marked as reused evidence;
no complete individual-feature regression campaign was repeated.

## Acceptance evidence reused

Existing manual gameplay/visual evidence is retained for boss families, repeated
Dread/Triple/Doppelganger encounters, starts, fullscreen menus, all eight summon
drivers, nine representative spell palettes, Spell Removal, Weapon Crafting Fix6
(24 gameplay checks plus accepted presentation/cosmetic compromise) and Crystal
Orb colors. Global Orb coverage at all 14 sites, four native non-Palace rendered
comparisons, 27,050 native-instruction assertions and 2,090 global assertions were
already verified during the accepted Orb integration. They were not needlessly
rerun or misrepresented as new manual acceptance.

Individual pairing eligibility does not mean all 1,444 combinations were manually
played, nor that arbitrary repeated whole-seed allocations are safe. Existing
native rendering, destination-completion and representative acceptance evidence
underpins the risk-based integration.

## Packaging and remaining checks

The package follows the previous Alpha layout: executable/runtime DLLs, player
guide, changelog, known issues, starter options, source archive, dependency
licenses/notices, manifest and checksums. An explicit allowlist excludes ROMs,
saves, savestates, logs, PDBs, test outputs and untracked experimental sources.
Every included source input is compared to the final commit, every archive member
is verified and internal checksums are generated. No music pack is bundled.

A fresh complete playthrough or clean-machine Windows GUI test is not claimed.
These remain useful community alpha checks. Final maintainer approval is required
before any tag, push or publication. See KnownIssues.md for accepted limitations
and the two unconfirmed gameplay reports.

Local verification evidence: `.codex-build/alpha-update4-20261215/` contains
`build-final.log`, `restore-offline.log`, `production-final.log`,
`verification-final/results.json`, `framework-regression.log`,
`coexistence.log`, `crafting-settings.log` and `removal-settings.log`.
