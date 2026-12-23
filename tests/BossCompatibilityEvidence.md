# Boss compatibility evidence

For current pairings, issue history and explicit verification provenance, see
[Compatibility and issue tracking](../docs/verification/README.md).

These CSV files describe a measured **working-tree snapshot**, not a claim that
every recorded production adapter is already committed in the same Git revision.
The development tree still contains accepted adapters mixed with unfinished work.
Runtime implementations must be committed with their complete dependency closure.

`BossCompatibilityBaseline.json` preserves the original-source extraction and
the separate frozen pre-direct snapshot, including the documented absence of an
exact Git revision for the latter. Do not replace either with a later build.

`BossManualAcceptance.csv` records only reported emulator results. History keeps
superseded observations. `BossAcceptanceEquivalence.csv` is separate automated
evidence, bound to the exact verified assembly SHA-256. A changed build requires
revalidation; it never creates a manual Stage B pass.

`BossStructuralResults.csv` and `BossNovelCandidateQueue.csv` include pending
experiments. Their existence does not confer public eligibility or acceptance.
The inventory/comparison distinguish Random, pairwise Swap, placement and native
encounters; counts are not selection probabilities or guaranteed reciprocal swaps.

Run the independent policy regression with Windows PowerShell:

```powershell
./tests/BossAcceptancePolicy.Tests.ps1
```

The optional ROM-dependent inventory/equivalence scripts require the matching
development implementation, a built assembly and the user's local base ROM and
accepted diagnostic artifacts. No game ROMs are tracked here.
