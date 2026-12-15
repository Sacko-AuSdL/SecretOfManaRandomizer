using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.hacks.openworld;
using SoMRandomizer.util.rng;

public static class SeedChecksumChecks
{
    static int checks;
    static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    static OpenWorldSettings Settings() { var c = new CommonSettings(); c.set("mode", "open"); return new OpenWorldSettings(c); }
    static string Hash(RandoSettings s, string seed = "audit-seed", uint rng = 0x1234ABCD)
    { return SeedChecksum.Compute(seed, SeedChecksum.Serialize(s), rng); }
    static string Alternate(StringValueSettings owner, string key, string value)
    {
        try { var options = owner.getOptionsValues(key); if (options.Length > 0) return options.First(v => v != value); }
        catch (KeyNotFoundException) { }
        try { var min = owner.getDoubleMinimum(key); var max = owner.getDoubleMaximum(key); return (value == min.ToString(CultureInfo.InvariantCulture) ? max : min).ToString(CultureInfo.InvariantCulture); }
        catch (KeyNotFoundException) { return value + "-checksum-probe"; }
    }
    sealed class FutureSettings : RandoSettings
    {
        public FutureSettings(CommonSettings c) : base(c) { setInitial("futureCosmeticSetting", false); setInitial("futureInactiveSetting", "a"); }
    }
    public static string Run()
    {
        checks = 0;
        var baseline = Hash(Settings());
        var baselineValues = SeedChecksum.Values(Settings());
        var covered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var registry in SeedChecksum.Registries())
        foreach (var pair in registry.registeredDefaults())
        {
            Check(covered.Add(pair.Key), "Ambiguous duplicate setting: " + pair.Key);
            var changed = Settings(); changed.set(pair.Key, Alternate(registry, pair.Key, baselineValues[pair.Key]));
            string hash = Hash(changed);
            Check(hash != baseline, "Setting absent from checksum: " + pair.Key);
            Check(Regex.IsMatch(hash, "^[0-9A-F]{8}$"), "Checksum format: " + pair.Key);
            Check(Hash(changed) == hash, "Nondeterministic setting checksum: " + pair.Key);
        }
        Check(Hash(Settings(), "different-seed") != baseline, "Seed absent");
        Check(Hash(Settings(), rng: 0x1234ABCE) != baseline, "Existing RNG verification absent");
        bool rejected = false;
        try { new CommonSettings().setApplicationLocal("spoilerLog", "no"); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "Registered option could be silently exempted from checksum");
        var c1 = new CommonSettings(); var c2 = new CommonSettings(); c1.set("mode", "open"); c2.set("mode", "open");
        var a = new OpenWorldSettings(c1); var b = new OpenWorldSettings(c2);
        a.set("weaponCrafting", "yes"); b.set("weaponCrafting", "true");
        a.set("spellRemovalAmount", "06"); b.set("spellRemovalAmount", "6");
        c1.setApplicationLocal("allOptions", "version=1.49 mode=open weaponCrafting=yes spellRemovalAmount=06 spoilerLog=true");
        c2.setApplicationLocal("allOptions", "spoilerLog=yes spellRemovalAmount=6 weaponCrafting=true mode=open version=1.49");
        Check(Hash(a) == Hash(b), "Order/boolean/numeric legacy aliases mismatch");
        var defaults = Settings(); defaults.set("spellRemovalAmount", "6"); defaults.set("weaponCrafting", "false");
        Check(Hash(defaults) == baseline, "Explicit legacy defaults mismatch");
        a.set("weaponCrafting", "no"); a.set("spellRemovalAmount", "6");
        c1.setApplicationLocal("allOptions", "mode=open version=1.49");
        Check(Hash(a) == baseline, "Omitted defaults mismatch");
        c1.setApplicationLocal("allOptions", "acMusic=no");
        Check(Hash(a) != baseline, "Inactive-mode serialized option excluded");
        c1.setApplicationLocal("allOptions", "weaponCrafting=yes");
        Check(Hash(a) != baseline, "Conflicting serialized value silently excluded");
        c1.setApplicationLocal("allOptions", "mode=open version=1.49");
        foreach (string path in new[] { "SourceROMName", "TargetROMName", "WindowLeft" }) c1.setApplicationLocal(path, "local-a");
        c1.set("buildDate", "local timestamp"); c1.setInt("currentGenerateProgress", 88);
        Check(Hash(a) == baseline, "Application-local metadata in checksum");
        foreach (string path in new[] { "SourceROMName", "TargetROMName", "WindowLeft" }) c1.setApplicationLocal(path, "local-b");
        Check(Hash(a) == baseline, "Path/window changes mismatch");
        a.set("plandoSettings", "P_mantisAnt:Hydra;P_tropicallo:Vampire;");
        b.set("weaponCrafting", "no");
        b.set("plandoSettings", "#" + Convert.ToBase64String(Encoding.UTF8.GetBytes("P_tropicallo:Vampire;P_mantisAnt:Hydra;")));
        c2.setApplicationLocal("allOptions", "mode=open version=1.49");
        Check(Hash(a) == Hash(b), "Equivalent Plando order/obfuscation mismatch");
        b.set("plandoSettings", "P_mantisAnt:Watermelon;P_tropicallo:Vampire;");
        Check(Hash(a) != Hash(b), "Plando assignment absent");
        a.set("plandoSettings", "p_(Start-with):Sword;p_(Start-with):Axe;"); b.set("plandoSettings", "p_(Start-with):Axe;p_(Start-with):Sword;");
        Check(Hash(a) != Hash(b), "Repeated-key Plando order lost");
        a.set("plandoSettings", "A"); b.set("plandoSettings", "A:A");
        Check(Hash(a) != Hash(b), "Ignored serialized Plando content discarded");
        var future = new FutureSettings(new CommonSettings()); string old = Hash(future); future.setBool("futureCosmeticSetting", true);
        Check(Hash(future) != old, "Future registered setting excluded");
        var rawCommon = new CommonSettings(); var raw = new OpenWorldSettings(rawCommon);
        rawCommon.setApplicationLocal("allOptions", "futureSerializedSetting=one"); old = Hash(raw);
        rawCommon.setApplicationLocal("allOptions", "futureSerializedSetting=two");
        Check(Hash(raw) != old, "Future serialized setting excluded");
        var culture = CultureInfo.CurrentCulture;
        try { CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE"); Check(Hash(defaults) == baseline, "Culture-dependent checksum"); }
        finally { CultureInfo.CurrentCulture = culture; }

        // Execute the actual title processor, checking the precise old RNG budget.
        var method = typeof(TitleMenuSeedHashDisplay).GetMethod("process", BindingFlags.Instance | BindingFlags.NonPublic);
        foreach (bool race in new[] { false, true })
        {
            var s = Settings(); s.set("raceMode", race ? "yes" : "no");
            var context = new RandoContext { randomFunctional = new DotNet110Random(123), checksumSettings = SeedChecksum.Serialize(s) };
            var oracle = new DotNet110Random(123); uint component = 0; for (int i = 0; i < 8; i++) component = (component << 4) | (uint)(oracle.Next() % 16);
            var output = new byte[0x10000];
            method.Invoke(new TitleMenuSeedHashDisplay(), new object[] { new byte[0x10000], output, "audit-seed", s, context });
            Check(context.randomFunctional.Next() == oracle.Next(), "RNG budget changed");
            string expected = SeedChecksum.Compute("audit-seed", context.checksumSettings, component);
            Check(Regex.IsMatch(expected, "^[0-9A-F]{8}$"), "Race hash prefix/width mismatch");
            byte[] pattern = VanillaEventUtil.getBytes("Hash check: " + expected, -1).ToArray();
            Check(Enumerable.Range(0x33F0, 0x348C - 0x33F0 - pattern.Length)
                .Any(at => output.Skip(at).Take(pattern.Length).SequenceEqual(pattern)), "Displayed checksum differs from canonical digest");
            var second = new byte[0x10000];
            method.Invoke(new TitleMenuSeedHashDisplay(), new object[] { new byte[0x10000], second, "audit-seed", s, new RandoContext { randomFunctional = new DotNet110Random(123), checksumSettings = context.checksumSettings } });
            Check(output.SequenceEqual(second), "Rendered title hash nondeterministic");
        }
        return "PASS " + covered.Count + " automatically discovered settings; " + checks + " checksum assertions; seed/Plando/RNG, legacy/order/culture, future options and exact eight-draw budget";
    }
}
