# Compatibility and issue tracking

Start with the [verification summary](SUMMARY.md) and [issue register](issues.json). The baseline is the isolated Alpha 4.4 hotfix at gameplay commit `b7fdc78`. Settings schema is 1.49. The previous prepared release was based on `85405fc`. The final candidate packages the later approved fixes and targeted evidence.

## Canonical records

| File | Purpose |
| --- | --- |
| [catalog.csv](catalog.csv) | Stable native encounter IDs, destination model fields, current display names and original map IDs. IDs 80 and 81 describe multi-actor encounters. |
| [pairings.csv](pairings.csv) | All 1,444 individually available pairings and their context-free registry bindings. |
| [evidence.json](evidence.json) | Named observations, aspect results, evidence provenance, source build, applicability, artifact references and cross-encounter campaigns. |
| [issues.json](issues.json) | Stable issue IDs, release and fix history, reproduction context, proposed or completed disposition and blocker status. |
| [SUMMARY.md](SUMMARY.md) | Generated view. Edit the data and regenerate this file. |
| [Legacy evidence index](../../tests/BossCompatibilityEvidence.md) | Existing historical ledgers and scope. The report joins them at read time without translating Stage A/B or equivalence into aspect-level verification. |
| [Update 5 Crafting redesign](Update-5-Crafting-Crystals.md) | Gated crystal allocation, Phase 1 acceptance and complete workshop verification. |
| [Crafting tracker contract and workshop fixture](Update-5-Crafting-Tracker.md) | Stable prize and save layout, live RAM and manual checklist. |

Pairing keys are a destination field from `VanillaBossMaps` and a hexadecimal encounter ID, for example `FIREGIGAS/5B`. The catalog uses descriptive labels where locations have easily confused names. `FIREGIGAS` is **Earth Palace (Fire Gigas), physical map 495** for the reported repeated legacy placements. Entry event `236` increments `EARTHPALACE_FLAG` and takes door `14B`. Completion `237` returns to Earth Palace's map 314. The diagnostic bind logs identify maps 230 and 495. Fire Palace's Minotaur slot is map 347. Older coordinate fixtures and notes that say “Fire Palace” for map 495 refer to Earth Palace. Tairead's separately reported Watermelon location remains unidentified.

`physical_map`, `template_map` and `adapter` are the registry's context-free description. For example, an adapter can use a donor template or reserved combat map. A real generated binding remains authoritative when allocation, repeated encounters or a specialized adapter alter routing. Record any such observed map on the exact observation or campaign. Pair availability does not assert that every combination of assignments can coexist. It also does not promise a reciprocal pairwise exchange.

## Result model

Each observation has a stable ID, an affected build, a source, a method, a status and independent aspect keys. One observation can cover several pairings only when the evidence directly covers each listed pairing. Findings about dispatchers, shared code and resource limits can remain campaign-level observations with no pairing result. An unlisted aspect is **unverified**. Use **not applicable** only for a mechanic the pairing does not use.

- **Passed** and **failed** describe what was checked on that build, at the strength of the recorded method.
- **Known vanilla** is a documented native behavior within the tested scope.
- **Awaiting reproduction** retains the reported symptom without claiming a diagnosis.
- **Current** means no known intervening change invalidates that narrowly scoped observation. **Historical** retains older evidence from a different or incompletely identified build. **Potentially stale** identifies affected work that needs review before reuse. **Superseded** preserves an earlier result after a relevant change.

The exported matrix returns all 20 aspect keys per pairing and every observation for each aspect. Provenance stays explicit for source inspection, generation, instruction replay, headless Mesen, controller gameplay, Snes9x manual checks, other manual evidence and community reports. For example, a HUD-visible screenshot can support rendering without proving melee, and a native event trace can support exit logic without proving a controller-driven clear.

Issue statuses include reported, awaiting reproduction, reproduced, root cause confirmed, fixed locally, automatically verified, manually approved, released, native behavior, duplicate and not reproducible with available evidence. Keep issue IDs stable. Link duplicates to the original issue and retain their distinct reproduction information. Null fields mean the information was not recovered. A proposed release stays out of `first_fixed_release` until publication. Use a short note for a remaining limitation even after the underlying issue is approved.

## Manual acceptance and remaining checks

- **Repeated coordinates**, `b7fdc78`. All 14 reported Snes9x checks passed. Spikey Tiger, Spring Beak and Boreal Face each passed in both Snow Dragon's arena and Earth Palace. Normal combat, completion, destination rewards and exits passed. Spring Beak resumed normal jumps after the fullscreen weapon-status menu, and Boreal Face resumed emergence and Brambler spawning. Blue Spike and Tropicallo have controller-driven completion evidence only. Axe Beak completed both fights with real controller damage in shortened diagnostic combat. Rewards, progression and original exits were traced in both arenas.
- **Hexas northern route**, `02c4d0e`. Watermelon no longer breaks the transition through door `3DD` to map 419. The native switch-room progression fix is manually approved. The southern boundary is a separate observation and matches the native reference at the tested positions.
- **Other arena fixes**. The repeated Wall Face threshold, Red Dragon Mantis Ant and both Ice Palace Vampire modes were manually accepted at `bd7e6d7`. The later Dark Lich wall overlap fix at `d88f7ba` passed for both walls. Snow Dragon wall visibility/contact and Northtown rooftop Glove access passed at `3fff51d` and `0f370a9`. The rooftop sideways contact observation remains native behavior. The Pandora pillar fix passed visually. Kilroy completed through native reward and exit using the reported seed and pre-entry native save, with boosted diagnostic combat.
- **Release preparation**. No confirmed open gameplay blocker is recorded. Axe Beak provides representative repeated-encounter post-victory Continue and cleared re-entry evidence. The cleared Snow Dragon route uses the native aftermath map 444. Other individual pairings remain unverified for those aspects unless explicitly recorded. The map-495 plant menu case was closed by manual acceptance after the automated return did not record another spawn. Residual Dark Lich streaks and unconfirmed community reports remain in the register.

The legacy ledgers preserve historic reports and exact Stage A/B wording. Some records do not identify their precise build, emulator version, physical combat map or individual checks. Historical failures remain visible even where a later fix passes. Do not interpret a generic legacy “passed” as a complete gameplay, save or rendering checklist.

## Cross-encounter scope

The six coordinate campaigns identify the two physical destinations in the same ROM, with hashes for the ROM and matching SRAM. They are distinct from the separate same-ROM Wall Face, repeated Dread, Doppelganger and Triple Tonpole campaigns. The evidence also tracks renderer ownership, scripted entry, functional tile preservation, native Mode 7 use, composed scenes and whole-seed resource guards.

Automatic Random may repeat cats, birds and plants when their assignments use the reviewed legacy readers. Specialized landings, Blue Spike presets, burrow adapters and the per-map cases in `UsesExclusiveAdapter` retain the shared-operand and actor-ownership guards. Swap remains one-of-each. Plando remains subject to native event and resource limits. A compatible pair in the CSV is not evidence that a different whole-seed allocation works.

Artifacts stay under ignored local paths. For the six coordinate fixtures, the evidence gives the generation seed, Plando pattern, diagnostic profile, hub and native entry events. The old diagnostic generator, if available locally, is referenced by path. Existing tests and evidence notes carry equivalent reproduction recipes for other cases. Hashes identify the archived files. Do not pair unrelated seeds, ROMs and saves.

Regrs suggested using non-boss room variants for ordinary replacements in native Layer 2 arenas. [SOM-026](issues.json) records the proposal, including the reported Aegagropilon exception and unverified Dark Lich observation. Review it only as future architecture work.

## On a new report

1. Record the exact release, seed, complete settings, emulator/version, symptom, boss and destination. Identify the physical map if available.
2. Search the issue register by symptom, affected subsystem and pairing. Compare the public release against the first fixed release or pending commit.
3. Look up the pairing and aspect history. Check relevant campaigns for whole-seed conflicts or shared behavior.
4. Request the original ROM hash and save or savestate only if current evidence cannot answer the report. Keep reproductions local and preserve their original files.
5. Reproduce the smallest remaining case. Identify whether the fault is local to the arena or shared across an owner, reader or dispatcher.
6. Implement and verify the scoped correction. Add a new issue disposition and evidence observations for separate source, automated and manual results. Keep earlier observations and flag affected coverage as potentially stale.
7. Refresh the summary, verify references and record the first fixed release only after publication.

From this directory, the Python standard-library tool can check the data or inspect one pairing. The PowerShell inventory extractor uses an existing matching build and local base ROM. It only reads registry bindings and does not run generation or an emulator.

```powershell
python report.py --check-summary
python report.py --pair FIREGIGAS/5B
python report.py --matrix path-to-local-export.json
python report.py --write-summary --check-summary
./Export-BossPairings.ps1 -AssemblyPath <matching-exe> -BaseRom <local-rom> -OutputDirectory <scratch-directory>
```
