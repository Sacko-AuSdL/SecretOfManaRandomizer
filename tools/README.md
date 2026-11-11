# Offline boss compatibility dashboard

From the repository root, run:

```powershell
python tools/generate_boss_dashboard.py
python tests/BossCompatibilityDashboard.Tests.py
```

Open `.codex-build/compatibility-dashboard/BossCompatibilityDashboard.html` locally.
The generated HTML is self-contained and performs no network requests. It is a
build artifact; commit the generator/template and reviewed evidence, not the HTML.

The page distinguishes original source, frozen pre-direct baseline and measured
working tree; Random and pairwise Swap admission; native/direct/donor placement;
reported manual results; build-bound automated equivalence; and pending diagnostics.
It does not certify untested placements or claim the current source snapshot is
fully committed. See `tests/BossCompatibilityEvidence.md` for provenance and scope.

The generator validates the 38-by-38 roster and rejects missing, duplicate or
inconsistent evidence. Tests include deterministic rendering, offline constraints,
filter/color logic and negative controls for stale or malformed datasets. Node.js,
when available, runs frontend logic tests without opening a browser. Visual browser
QA is a separate step and is not implied by these tests.
