using System;
using System.Linq;
using System.Reflection;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.openworld;

public sealed class PlayableMenuGenerator : SpellShuffleTestGenerator
{
    public bool Manual;
    protected override void generate(byte[] o, byte[] r, string seed, RandoSettings s, RandoContext c)
    {
        base.generate(o, r, seed, s, c);
        if (!Manual) return;
        var ready = c.replacementEvents[0x103]; DoppelgangerManualProfile.AddSupplies(ready, false);
        ready.RemoveRange(ready.Count - 3, 2);
        var door = new SoMRandomizer.processing.common.structure.EventScript(); door.Door(0x8E);
        ready.InsertRange(ready.Count - 1, door); DoppelgangerManualProfile.ApplyEquipment(r);
    }
}
public static class PlayableBuildChecks
{
    static void Check(bool b, string s) { if (!b) throw new Exception(s); }
    public static string Policy(byte[] original)
    {
        var configure = typeof(ReusableSlimeArena).GetMethod("Configure", BindingFlags.Static | BindingFlags.NonPublic);
        var repeat = typeof(ReusableSlimeArena).GetMethod("CanRepeatLime", BindingFlags.Static | BindingFlags.NonPublic);
        var plans = typeof(ReusableSlimeArena).GetMethod("ValidatePlans", BindingFlags.Static | BindingFlags.NonPublic);
        foreach (string growth in new[] { "player", "timed", "bosses", "vanilla" }) foreach (string goal in new[] { "manabeast", "manatree", "xmas2020", "xmas2020b" })
        {
            var s = new OpenWorldSettings(new CommonSettings()); s.set("opStatGrowth", growth);
            var c = new RandoContext(); c.workingData.set(OpenWorldGoalProcessor.GOAL_SHORT_NAME, goal); configure.Invoke(null, new object[] { s, c });
            bool enabled = growth != "vanilla" && !goal.StartsWith("xmas");
            var bosses = new System.Collections.Generic.Dictionary<VanillaBossMaps.VanillaBossMap, byte> { { VanillaBossMaps.MANTISANT, 0x6A }, { VanillaBossMaps.TROPICALLO, 0x6A } };
            var assigned = new[] { VanillaBossMaps.MANTISANT };
            Check((bool)repeat.Invoke(null, new object[] { c, VanillaBossMaps.TROPICALLO, assigned, bosses }) == enabled, "Accepted Lime policy ignores growth/goal restrictions.");
            Check(!(bool)repeat.Invoke(null, new object[] { c, VanillaBossMaps.WALLFACE, assigned, bosses }), "Unaccepted repeated location admitted.");
            bool rejected = false; try { plans.Invoke(null, new object[] { c, bosses.Keys, bosses }); } catch (TargetInvocationException e) { rejected = e.InnerException is InvalidOperationException; }
            Check(rejected == !enabled, "Unsafe Lime plans were not rejected.");
            bosses[VanillaBossMaps.MANTISANT] = bosses[VanillaBossMaps.TROPICALLO] = 0x7C;
            rejected = false; try { plans.Invoke(null, new object[] { c, bosses.Keys, bosses }); } catch (TargetInvocationException e) { rejected = e.InnerException is InvalidOperationException; }
            Check(rejected == !enabled, "Dread repeated ownership ignores growth/goal restrictions.");
        }
        return "PASS production repeated-Lime/Dread scope: two accepted foreign destinations only, scaled growth, non-Christmas goals; other repeated locations remain gated.";
    }
    public static string Generated(PlayableMenuGenerator g, OpenWorldSettings s)
    {
        var c = g.LastContext;
        Check(c.bossEncounters.Bindings.Count == 38, "Boss roster lost locations.");
        if (s.get("opBoyRole") == "OGgirl") Check(c.workingData.hasSetting("SlotRingElement8"), "Duplicate roles lack slot-owned cursor installation.");
        Check(typeof(ReusableSlimeArena).Assembly.GetType("SoMRandomizer.processing.common.NativeAffineSlimeFrames") == null, "Offline affine research leaked into ordinary build.");
        foreach (var map in VanillaBossMaps.BY_VANILLA_BOSS_ID.Values.Distinct())
            Check(BossEncounterRegistry.GetRandomPool(map).Distinct().Count() == BossEncounterRegistry.GetRandomPool(map).Length, "Duplicate candidate weight introduced.");
        return "PASS ordinary " + s.get("opBosses") + " generation: 38 locations, final shuffle hooks, duplicate-role cursor integration and unique candidate weights; research renderer excluded. " + SpellShuffleTestGenerator.Validate(s, c);
    }
}
