import importlib.util
import json
import unittest
import sys
import shutil
import subprocess
sys.dont_write_bytecode = True
from pathlib import Path
from unittest.mock import patch

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location("boss_dashboard", ROOT/"tools/generate_boss_dashboard.py")
dashboard = importlib.util.module_from_spec(spec)
spec.loader.exec_module(dashboard)

class DashboardTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.data = dashboard.build_data()

    def test_complete_unique_matrix_and_independent_modes(self):
        rows = self.data["rows"]
        self.assertEqual(len(rows), 1444)
        self.assertEqual(len({(r["Map"], r["BossId"]) for r in rows}), 1444)
        self.assertTrue(any(r["CurrentRandom"] != r["CurrentSwap"] for r in rows))
        for prefix, summary in zip(["OriginalSource", "Baseline", "Current"], self.data["stats"]["comparisons"]):
            self.assertEqual(summary["random"], sum(r[prefix+"Random"] for r in rows))
            self.assertEqual(summary["swap"], sum(r[prefix+"Swap"] for r in rows))
            placement = prefix+"Placement"
            self.assertEqual(summary["direct"], sum(r[prefix+"Random"] and r[placement] == "Direct" and not r["native"] for r in rows))

    def test_acceptance_is_exact_pair_and_not_invented(self):
        self.assertEqual(self.data["stats"]["manualB"], 27)
        rows = {(r["Map"], r["BossId"]): r for r in self.data["rows"]}
        snow = rows["377", "73"]
        self.assertEqual(snow["manual"][0]["StageA"], "passed")
        self.assertNotEqual(snow["manual"][0]["StageB"], "passed")
        self.assertTrue(snow["history"])
        for boss in ["69", "6F"]:
            self.assertFalse(rows["488", boss]["manual"])
            self.assertFalse(rows["488", boss]["equivalenceValid"])
        self.assertTrue(rows["277", "6F"]["OriginalSourceRandom"])
        self.assertFalse(rows["277", "6F"]["DiagnosticOnlyNovel"])

    def test_conversion_excludes_native_and_keeps_other_admission(self):
        for row in self.data["rows"]:
            if row["conversion"]:
                self.assertFalse(row["native"])
                self.assertEqual(row["CurrentPlacement"], "Direct")
                self.assertIn(row["BaselinePlacement"], ["DonorCopy", "Specialized", "DestinationCopy"])
            if row["acceptedPrototype"]:
                self.assertTrue(any(p["Placement"] == "direct" and p["StageA"] == "passed" for p in row["manual"]))
                self.assertNotEqual(row["CurrentPlacement"], "Direct")
        self.assertFalse(self.data["provenance"]["ExactGitRevisionAvailable"])

    def test_reject_missing_duplicate_and_stale_admission(self):
        original = dashboard.read_csv
        def damaged(kind):
            def read(path):
                rows = original(path)
                if path.name == "BossCompatibilityBaselineComparison.csv":
                    if kind == "missing": return rows[:-1]
                    if kind == "duplicate": return rows+[rows[0].copy()]
                    rows[0]["CurrentRandom"] = str(not dashboard.truth(rows[0]["CurrentRandom"]))
                return rows
            return read
        for kind in ["missing", "duplicate", "stale"]:
            with self.subTest(kind=kind), patch.object(dashboard, "read_csv", damaged(kind)):
                with self.assertRaises(ValueError): dashboard.build_data()

    def test_offline_and_reproducible(self):
        first, second = dashboard.render(self.data), dashboard.render(dashboard.build_data())
        self.assertEqual(first, second)
        self.assertNotIn("__BOSS_DATA__", first)
        self.assertNotIn("<script src=", first)
        self.assertNotIn("https://", first)
        self.assertNotIn("fetch(", first)
        self.assertIn('id="boss-data" type="application/json"', first)
        payload = first.split('<script id="boss-data" type="application/json">')[1].split('</script>')[0]
        self.assertEqual(len(json.loads(payload)["rows"]), 1444)

    def test_round10_accepted_combat_and_pending_integration_remain_separate(self):
        self.assertEqual(self.data["stats"]["manualA"], 50)
        self.assertEqual(self.data["stats"]["manualCaveat"], 0)
        self.assertEqual(self.data["stats"]["manualFailed"], 0)
        self.assertEqual(self.data["stats"]["equivalents"], 14)
        for row in self.data["rows"]:
            if row["Map"] in ["230", "238"] and row["BossId"] == "6D":
                self.assertFalse(row["explicitlyBlocked"])
                self.assertFalse(row["acceptedPrototype"])
                self.assertTrue(row["CurrentRandom"])
                self.assertTrue(row["CurrentSwap"])
                self.assertEqual(row["manual"][0]["StageB"], "passed")
                self.assertFalse(row["equivalenceValid"])

    @unittest.skipUnless(shutil.which("node"), "Optional Node runtime unavailable")
    def test_actual_frontend_filters_and_colors_without_browser(self):
        # Pure function tests in V8, not a browser/DOM preview or screenshot.
        runtime = dashboard.render(self.data).split("<script>")[1].split("</script>")[0]
        functions = runtime.split("function detail(")[0]
        harness = "const assert=require('node:assert/strict');const input=" + json.dumps(self.data) + ";\n"
        harness += "const controls={basis:{value:'Random'},snapshot:{value:'Current'},filter:{value:'all'},search:{value:''}};const document={getElementById:id=>id==='boss-data'?{textContent:JSON.stringify(input)}:controls[id]};\n"
        harness += functions
        harness += """
const find=(map,id)=>rows.find(r=>r.Map===map&&r.BossId===id);
assert.equal(category(find('277','6F')),'existing');
assert.equal(category(find('377','73')),'conversion');
controls.snapshot.value='OriginalSource';assert.equal(category(find('377','73')),'unavailable');
controls.snapshot.value='Current';controls.filter.value='conversion';
assert.equal(matches(find('489','69')),true);assert.equal(matches(find('277','6F')),false);
controls.filter.value='accepted';assert.equal(matches(find('488','6F')),false);
const blank={explicitlyBlocked:false,acceptedPrototype:false,CurrentRandom:false,diagnostic:{}};
controls.lens={value:'eligibility'};
assert.equal(cellVisual(find('377','73'))[0],'#326a71');
const accepted=find('72','69');assert.equal(accepted.combatCaveat,false);
assert.equal(accepted.equivalenceValid,true);assert.equal(accepted.CurrentRandom,true);
const hydra=find('238','6D');assert.equal(hydra.acceptedPrototype,false);assert.equal(hydra.CurrentRandom,true);assert.equal(hydra.manual[0].StageB,'passed');
assert.equal(placementMark(find('489','69')),'D');
controls.filter.value='improvements';assert.equal(matches(find('489','69')),true);
controls.filter.value='caveat';assert.equal(matches(accepted),false);
assert.equal(category(blank),'unavailable');assert.equal(category({...blank,explicitlyBlocked:true}),'blocked');
assert.notEqual(colors.blocked[0],colors.unavailable[0]);
assert.ok(rows.some(r=>r.CurrentRandom!==r.CurrentSwap));
"""
        result = subprocess.run([shutil.which("node"), "-"], input=harness, text=True, encoding="utf-8", capture_output=True)
        self.assertEqual(result.returncode, 0, result.stderr)

if __name__ == "__main__":
    unittest.main()
