import argparse
import csv
import json
from collections import Counter, defaultdict
from itertools import product
from pathlib import Path

HERE = Path(__file__).resolve().parent


def read_csv(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8"))


def require(condition, message):
    if not condition:
        raise ValueError(message)


def load():
    catalog = read_csv(HERE / "catalog.csv")
    pairs = read_csv(HERE / "pairings.csv")
    evidence = read_json(HERE / "evidence.json")
    issues = read_json(HERE / "issues.json")["issues"]
    destinations = {row["destination_id"]: row for row in catalog}
    bosses = {row["native_boss_id"]: row["boss"] for row in catalog}
    require(len(catalog) == len(destinations) == len(bosses) == 38, "Expected 38 unique bosses and destinations")
    require(len({row["destination_map"] for row in catalog}) == 38, "Duplicate original maps")
    entries = {row["destination_id"] + "/" + row["boss_id"]: row for row in pairs}
    expected = {"/".join(pair) for pair in product(destinations, bosses)}
    require(len(pairs) == 1444 and set(entries) == expected, "Pairings are not the complete unique cross-product")
    require(all(row["physical_map"].isdigit() and row["template_map"].isdigit() for row in pairs), "Invalid map ID")
    campaigns = {row["id"]: row for row in evidence["campaigns"]}
    observations = {row["id"]: row for row in evidence["observations"]}
    require(len(campaigns) == len(evidence["campaigns"]), "Duplicate campaign IDs")
    require(len(observations) == len(evidence["observations"]), "Duplicate evidence IDs")
    require(set(campaigns).isdisjoint(observations), "Campaign and evidence ID collision")
    require(len({row["id"] for row in issues}) == len(issues), "Duplicate issue IDs")

    for row in evidence["campaigns"]:
        combination = row.get("same_rom", [])
        require(len(set(combination)) == len(combination) and set(combination) <= expected, row["id"])
    indexed = defaultdict(list)
    for row in observations.values():
        require(row["method"] in evidence["methods"], row["id"])
        require(row["status"] in evidence["statuses"], row["id"])
        require(row["applicability"] in evidence["applicability"], row["id"])
        require(set(row["aspects"]) <= set(evidence["aspects"]), row["id"])
        require("campaign" not in row or row["campaign"] in campaigns, row["id"])
        require(bool(row["build"]) and bool(row.get("source")), row["id"])
        for pairing in row.get("pairings", []):
            require(pairing in entries, pairing)
            indexed[pairing].append(row)
    for row in issues:
        require(set(row["pairings"]) <= expected, row["id"])
        require(not (row["status"] == "released" and not row["first_fixed_release"]), row["id"])
    return catalog, entries, evidence, issues, indexed


def legacy_rows(tests, catalog):
    """Project the original ledgers without copying them or inferring aspects."""
    map_keys = {row["destination_map"]: row["destination_id"] for row in catalog}
    ledgers = ("BossManualAcceptance.csv", "BossManualAcceptanceHistory.csv", "BossAcceptanceEquivalence.csv")
    indexed = defaultdict(list)
    counts = []
    for name in ledgers:
        rows = read_csv(tests / name)
        matched = 0
        for line, row in enumerate(rows, 2):
            destination = map_keys.get(row["Map"])
            if destination:
                key = destination + "/" + row["BossId"].upper()
                indexed[key].append({"source": "tests/" + name, "csv_record_line": line, "record": row})
                matched += 1
        counts.append((name, matched, len(rows)))
    return indexed, counts

def matrix(catalog, entries, evidence, issues, indexed, legacy):
    destinations = {row["destination_id"]: row for row in catalog}
    bosses = {row["native_boss_id"]: row["boss"] for row in catalog}
    related = defaultdict(list)
    for issue in issues:
        for key in issue["pairings"]:
            related[key].append(issue["id"])
    for key, row in entries.items():
        by_aspect = defaultdict(list)
        for observation in indexed[key]:
            for aspect in observation["aspects"]:
                by_aspect[aspect].append({k: observation[k] for k in ("id", "status", "method", "build", "applicability")})
        destination = destinations[row["destination_id"]]
        yield dict(row, pairing_id=key, boss=bosses[row["boss_id"]], destination=destination["destination"],
                   destination_map=int(destination["destination_map"]),
                   physical_map=int(row["physical_map"]), template_map=int(row["template_map"]),
                   issues=related[key], legacy_evidence=legacy.get(key, []), verification={
                       aspect: by_aspect.get(aspect, [{"status": "unverified"}]) for aspect in evidence["aspects"]
                   })


def summary(entries, evidence, issues, indexed, legacy_counts):
    lines = ["# Verification snapshot", "", "Generated by `python report.py` from the tracking data.", "",
             f"Source snapshot `{evidence['build']['pairings'][:7]}`. Individual availability **{len(entries):,}/1,444**.", "",
             "Pair counts below are distinct within each method. Methods can overlap. Only explicit aspect records count.",
             "Pool inventory, campaign-only checks, community reports and equivalence do not confer runtime or manual passes.", "",
             "| Provenance | Current passed pairings | Historical or potentially stale passed pairings | Pairings with any recorded result |",
             "| --- | ---: | ---: | ---: |"]
    labels = {'headless_mesen': 'Headless Mesen', 'manual_snes9x': 'Manual Snes9x'}
    for method in evidence["methods"]:
        matching = {key: [r for r in results if r["method"] == method and
                          any(a != "rom_generation" for a in r["aspects"]) or
                          r["method"] == method and "rom_generation" in r["aspects"]]
                    for key, results in indexed.items()}
        current = sum(any(r["status"] == "passed" and r["applicability"] == "current" for r in rows) for rows in matching.values())
        older = sum(any(r["status"] == "passed" and r["applicability"] in ("historical","potentially_stale")
                        for r in rows) for rows in matching.values())
        lines.append(f"| {labels.get(method, method.replace('_', ' ').capitalize())} | {current} | {older} | {sum(bool(rows) for rows in matching.values())} |")
    lines += ["", "| Verification aspect | Pairings with current pass | Pairings with a current manual Snes9x pass |",
              "| --- | ---: | ---: |"]
    for aspect in evidence["aspects"]:
        passes = [[r for r in rows if r["status"] == "passed" and r["applicability"] == "current"
                   and aspect in r["aspects"]] for rows in indexed.values()]
        lines.append(f"| {aspect.replace('_', ' ')} | {sum(bool(rows) for rows in passes)} | "
                     f"{sum(any(r['method'] == 'manual_snes9x' for r in rows) for rows in passes)} |")
    lines += ["", "## Linked historical ledgers", "",
              "| Original ledger | Records linked by destination map | Total records |",
              "| --- | ---: | ---: |"]
    for name, matched, count in legacy_counts:
        lines.append(f"| [{name}](../../tests/{name}) | {matched} | {count} |")
    lines += ["", "Original Stage A/B and equivalence records remain separate from the normalized aspect counts above."]
    lines += ["", f"## Issue register ({len(issues)})", ""]
    counts = Counter(row["status"] for row in issues)
    for status, count in sorted(counts.items()):
        lines += [f"### {status.replace('_', ' ').capitalize()} ({count})", ""]
        for issue in issues:
            if issue["status"] == status:
                fixes = ", ".join(f"`{commit}`" for commit in issue["fix_commits"])
                disposition = f" - {issue['first_fixed_release'] or fixes}" if fixes else ""
                lines.append(f"- **{issue['id']}** {issue['title']}{disposition}")
        lines.append("")
    return "\n".join(lines).rstrip() + "\n"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--matrix", type=Path, help="Write the joined 1,444-pair JSON with full aspect history.")
    parser.add_argument("--check-summary", action="store_true", help="Check that the committed summary matches the data.")
    parser.add_argument('--write-summary', action='store_true', help='Refresh SUMMARY.md in place.')
    parser.add_argument('--pair', metavar='DESTINATION/BOSS', help='Print one pairing and its aspect history.')
    parser.add_argument("--legacy-tests", type=Path, default=HERE.parents[1] / "tests", help="Path to the original tracked tests directory.")
    args = parser.parse_args()
    catalog, entries, evidence, issues, indexed = load()
    legacy, legacy_counts = legacy_rows(args.legacy_tests, catalog)
    report = summary(entries, evidence, issues, indexed, legacy_counts)
    if args.pair:
        pair = args.pair.upper()
        require(pair in entries, f'Unknown pairing: {pair}')
        print(json.dumps(next(matrix(catalog, {pair: entries[pair]}, evidence, issues, indexed, legacy)), indent=2))
        return
    if args.matrix:
        export = list(matrix(catalog, entries, evidence, issues, indexed, legacy))
        args.matrix.write_text(json.dumps(export, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    if args.write_summary:
        (HERE / 'SUMMARY.md').write_text(report, encoding='utf-8')
    if args.check_summary:
        require((HERE / "SUMMARY.md").read_text(encoding="utf-8") == report, "SUMMARY.md is stale")
        print(f"PASS {len(entries)} pairings, {len(evidence['observations'])} observations, {len(issues)} issues")
    elif not args.write_summary:
        print(report, end="")


if __name__ == "__main__":
    main()
