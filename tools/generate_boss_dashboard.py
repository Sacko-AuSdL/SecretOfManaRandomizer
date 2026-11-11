"""Build the offline boss dashboard from reviewed CSV evidence. No ROM access."""
import argparse
import csv
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
INPUTS = ["BossCompatibilityBaselineComparison.csv", "BossCompatibilityBaseline.json",
          "BossCompatibilityInventory.csv", "BossManualAcceptance.csv",
          "BossAcceptanceEquivalence.csv", "BossStructuralResults.csv",
          "BossNovelCandidateQueue.csv", "BossManualAcceptanceHistory.csv"]

def truth(value):
    return str(value).lower() == "true"

def read_csv(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))

def unique(rows, fields):
    result = {}
    for row in rows:
        key = tuple(str(row[field]) for field in fields)
        if key in result:
            raise ValueError(f"Duplicate {fields}: {key}")
        result[key] = row
    return result

def build_data(root=ROOT):
    tests = root / "tests"
    pairs = read_csv(tests / INPUTS[0])
    inventory = unique(read_csv(tests / INPUTS[2]), ("Map", "Id"))
    manual_rows = read_csv(tests / INPUTS[3])
    unique(manual_rows, ("Map", "BossId", "Placement"))
    equivalence = unique(read_csv(tests / INPUTS[4]), ("Map", "BossId", "Placement"))
    structural = unique(read_csv(tests / INPUTS[5]), ("Map", "BossId", "Placement"))
    queue = read_csv(tests / INPUTS[6])
    history = read_csv(tests / INPUTS[7]) if (tests / INPUTS[7]).exists() else []
    provenance = json.loads((tests / INPUTS[1]).read_text(encoding="utf-8-sig"))
    indexed = unique(pairs, ("Map", "BossId"))
    maps = sorted({int(row["Map"]) for row in pairs})
    ids = sorted({row["BossId"] for row in pairs})
    if len(pairs) != 1444 or len(maps) != 38 or len(ids) != 38:
        raise ValueError("Expected exactly 38 Ã— 38 = 1,444 cells")
    if set(indexed) != {(str(m), boss) for m in maps for boss in ids}:
        raise ValueError("Missing boss/destination cells")
    if set(indexed) != set(inventory):
        raise ValueError("Inventory roster differs from comparison")
    output = []
    for key, source in sorted(indexed.items(), key=lambda item: (int(item[0][0]), item[0][1])):
        inv = inventory[key]
        for a, b in [("CurrentRandom", "Random"), ("CurrentSwap", "Swap")]:
            if truth(source[a]) != truth(inv[b]):
                raise ValueError(f"Stale admission evidence: {key}/{a}")
        native = truth(inv["Native"])
        proofs = [r for r in manual_rows if (r["Map"], r["BossId"]) == key]
        eq = equivalence.get((*key, "direct"), {})
        valid_eq = bool(eq) and eq["Status"] == "verified-equivalent" and inv.get("EquivalenceStatus") == "verified-equivalent"
        if valid_eq and not (truth(source["CurrentRandom"]) and truth(source["CurrentSwap"]) and source["CurrentPlacement"] == "Direct"):
            raise ValueError(f"Equivalence does not match production binding: {key}")
        direct_proofs = [p for p in proofs if p["Placement"] == "direct"]
        accepted_prototype = bool(direct_proofs and direct_proofs[0]["StageA"] == "passed" and not native
                                  and source["CurrentPlacement"] != "Direct"
                                  and source["DiagnosticNovelty"] != "existing-support-regression-only")
        diagnostic = structural.get((*key, "direct"), {})
        # An old resolved failure belongs in history, never in active blockers.
        blocked = diagnostic.get("StructuralStatus", "").startswith("blocked") or any(p["StageA"] == "issues" for p in proofs)
        row = dict(source)
        row.update(combatCaveat=any(p["StageA"] == "combat-caveat" for p in proofs), native=native, family=inv["Family"], manual=proofs, equivalence=eq,
                   equivalenceValid=valid_eq, diagnostic=diagnostic,
                   acceptedPrototype=accepted_prototype, explicitlyBlocked=blocked,
                   history=[h for h in history if (h["Map"], h["BossId"]) == key],
                   blockers=diagnostic.get("Blocker", ""), resources=inv.get("Resources", ""),
                   adapter=inv.get("Adapter", ""), completion=inv.get("Completion", ""),
                   reentry=inv.get("Reentry", ""), restriction=inv.get("Restriction", ""))
        for field in ["OriginalSourceRandom", "OriginalSourceSwap", "BaselineRandom", "BaselineSwap", "CurrentRandom", "CurrentSwap", "DiagnosticOnlyNovel", "DocumentedRepair"]:
            row[field] = truth(row[field])
        row["conversion"] = (row["CurrentPlacement"] == "Direct" and not native
                             and row["BaselinePlacement"] in ("DonorCopy", "Specialized", "DestinationCopy"))
        row["newDirect"] = (not native and source["CurrentPlacement"] == "Direct" and source["BaselinePlacement"] not in ("Direct", "Native"))
        output.append(row)
    summaries = []
    for label, prefix, place in [("Original source", "OriginalSource", "OriginalSourcePlacement"),
                                  ("Pre-direct snapshot", "Baseline", "BaselinePlacement"),
                                  ("Current working tree", "Current", "CurrentPlacement")]:
        admitted = [r for r in output if r[prefix + "Random"]]
        summaries.append(dict(label=label, random=len(admitted), swap=sum(r[prefix + "Swap"] for r in output),
                              direct=sum(not r["native"] and r[place] == "Direct" for r in admitted),
                              native=sum(r["native"] for r in admitted)))
    stats = dict(comparisons=summaries, cells=len(output),
                 manualA=sum(r["StageA"] == "passed" for r in manual_rows),
                 manualCaveat=sum(r["StageA"] == "combat-caveat" for r in manual_rows),
                 manualFailed=sum(r["StageA"] == "issues" for r in manual_rows),
                 manualB=sum(r["StageB"] == "passed" for r in manual_rows),
                 equivalents=sum(r["equivalenceValid"] for r in output),
                 conversions=sum(r["conversion"] for r in output),
                 acceptedPrototypes=sum(r["acceptedPrototype"] for r in output),
                 novelPrototypes=sum(r["DiagnosticOnlyNovel"] for r in output),
                 unavailable=sum(not r["CurrentRandom"] and not r["CurrentSwap"] for r in output))
    if summaries[0]["random"] != provenance["OriginalSource"]["Random"] or summaries[0]["swap"] != provenance["OriginalSource"]["Swap"]:
        raise ValueError("Original-source counts disagree with provenance")
    if summaries[1]["random"] != provenance["Random"] or summaries[1]["swap"] != provenance["Swap"]:
        raise ValueError("Frozen pre-direct counts disagree with provenance")
    return dict(rows=output, stats=stats, queue=queue, provenance=provenance,
                inputHashes={name: hashlib.sha256((tests/name).read_bytes()).hexdigest() for name in INPUTS if (tests/name).exists()})

def render(data):
    template = (Path(__file__).with_name("boss_dashboard.html")).read_text(encoding="utf-8")
    payload = json.dumps(data, ensure_ascii=False, sort_keys=True, separators=(",", ":")).replace("<", "\\u003c")
    return template.replace("__BOSS_DATA__", payload)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=ROOT/".codex-build/compatibility-dashboard/BossCompatibilityDashboard.html")
    args = parser.parse_args()
    data = build_data()
    html = render(data)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(html, encoding="utf-8", newline="\n")
    print(args.output.resolve())
    print(json.dumps(data["stats"], indent=2))

if __name__ == "__main__":
    main()
