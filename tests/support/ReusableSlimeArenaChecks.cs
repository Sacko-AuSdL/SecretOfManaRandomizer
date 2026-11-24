using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;
using SoMRandomizer.processing.openworld;

public sealed class ReusableSlimeTestGenerator : OpenWorldGenerator
{
    public bool Pilot = true, Manual;
    public RandoContext Context;
    public string Error;
    public ReusableSlimeTestGenerator()
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        ((List<RandoProcessor>)typeof(RomGenerator).GetField("commonHacks", flags).GetValue(this)).RemoveAll(p => p.GetType().Name == "WeaponPowerCalculator");
    }
    protected override void generate(byte[] o, byte[] r, string seed, RandoSettings s, RandoContext c)
    {
        try {
        Context = c;
        typeof(RandoContext).GetField("reusableSlimeArenaPilot", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(c, Pilot);
        base.generate(o, r, seed, s, c); Context = c;
        if (!Manual) return;
        var ready = c.replacementEvents[0x103]; DoppelgangerManualProfile.AddSupplies(ready, false);
        ready.RemoveRange(ready.Count - 3, 2); // supplies only; use the real guarded entrance below
        // Publish a REAL safe-world autosave after supplies, before entering a
        // boss map (whose native policy deliberately skips autosave).
        var entry = new EventScript(); entry.Door(0x8E); entry.Jump(0x10C); ready.InsertRange(ready.Count - 1, entry);
        DoppelgangerManualProfile.ApplyEquipment(r);
        // Two ordinary NPCs in the REAL destination return rooms offer the
        // same small native choice menu. No return door/reward is replaced.
        BossArenaGeometry.RequireUnusedEvents(o, c, 0x6C1, 0x6C2, 0x6C3, 0x6C4);
        var menu = new EventScript(); menu.AddDialogueBoxWithChoices("Crystal arena tests\n", new byte[] { 2, 11 }, new[] { "Potos", "Dwarf" },
            new[] { EventScript.GetJumpCmd(0x6C2), EventScript.GetJumpCmd(0x6C3) }, EventScript.GetJumpCmd(0)); menu.End(); c.replacementEvents[0x6C1] = menu;
        var first = new EventScript(); first.Logic(0x10, 12, 15, EventScript.GetJumpCmd(0x6C4)); first.Door(0x8E); first.Jump(0x10C); first.End(); c.replacementEvents[0x6C2] = first;
        var second = new EventScript(); second.Logic(0x15, 8, 15, EventScript.GetJumpCmd(0x6C4)); second.Door(0x52); second.Jump(0x1BE); second.End(); c.replacementEvents[0x6C3] = second;
        var done = new EventScript(); done.AddDialogueBox("Already completed.\nNo repeat rewards."); done.End(); c.replacementEvents[0x6C4] = done;
        foreach (var pair in new[] { new[] { 131, 9 }, new[] { 287, 0 } })
        {
            var npc = VanillaMapUtil.getObjects(r, pair[0])[pair[1]]; npc.setAlwaysVisible(); npc.setEvent(0x6C1); VanillaMapUtil.putObject(r, npc, pair[0], pair[1]);
        }
        } catch (Exception e) { Error = e.ToString(); throw; }
    }
}

public static class ReusableSlimeArenaChecks
{
    static void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
    static bool Same(byte[] a, byte[] b) { return a.SequenceEqual(b); }

    // Executes generated event command flow, with native music/orb/UI routines
    // as explicit boundaries. This is not combat or frame/PPU emulation.
    sealed class Events
    {
        readonly RandoContext c;
        public byte[] Flags = new byte[256];
        public int Map, LastDoor = -1, Orbs, ItemGrants, Ends;
        public bool Window;
        public readonly List<int> Doors = new List<int>();
        public Events(RandoContext context) { c = context; Flags[0x10] = 11; Flags[0x15] = 7; Flags[0x38] = 5; Flags[0x4E] = 3; }
        public void Run(int id)
        {
            int pc = 0; var stack = new Stack<Tuple<int, int>>();
            for (int steps = 0; steps < 10000; steps++)
            {
                if (id == 0) { Check(!Window, "Jump-to-end left a dialogue open."); Ends++; return; }
                var b = c.replacementEvents.ContainsKey(id) ? c.replacementEvents[id] : VanillaEventUtil.getVanillaEvent(c.originalRom, id);
                int op = b[pc++];
                if (op == 0) { Check(!Window, "Event end left a dialogue open."); Ends++; return; }
                if (op == 2) { if (stack.Count == 0) return; var f = stack.Pop(); id = f.Item1; pc = f.Item2; }
                else if (op == 0x42) { int flag = b[pc++], range = b[pc++]; if (Flags[flag] < (range >> 4) || Flags[flag] > (range & 15)) pc += 2; }
                else if (op >= 0x10 && op <= 0x17) { id = ((op - 0x10) << 8) | b[pc]; pc = 0; }
                else if (op >= 0x18 && op <= 0x1B) { LastDoor = ((op - 0x18) << 8) | b[pc++]; Doors.Add(LastDoor); Map = VanillaDoorUtil.getDoor(c.outputRom, LastDoor).getTargetMap(); }
                else if (op >= 0x20 && op <= 0x27)
                {
                    int call = ((op - 0x20) << 8) | b[pc++];
                    if (call >= 0x500 && call <= 0x507) { Orbs++; }
                    else if (call < 0x700) { stack.Push(Tuple.Create(id, pc)); id = call; pc = 0; }
                }
                else if (op == 0x30) { int flag = b[pc++]; Flags[flag] = b[pc++]; }
                else if (op == 0x29 || op == 0x2A) { int flag = b[pc++]; Flags[flag] = (byte)((Flags[flag] + (op == 0x29 ? 1 : 15)) & 15); }
                else if (op == 0x1E) { ItemGrants++; pc++; }
                else if (op == 0x40) pc += 4;
                else if (op == 0x28 || op == 0x2F || op == 0x1F) pc++;
                else if (op == 0x50) Window = true;
                else if (op == 0x51) Window = false;
                else if (op == 0x52 || op == 6 || op >= 0x7F) { }
                else throw new Exception("Unsupported crystal event opcode " + op.ToString("X2") + " in " + id.ToString("X3"));
            }
            throw new Exception("Crystal event failed to finish.");
        }
        public void ReloadFlags()
        {
            var save = new SpellShuffleMachine(c.outputRom) { P = 0x20, DB = 0x7E, X = 0, Y = 0xCF00 };
            for (int i = 0; i < 256; i++) save.Write(0x7ECF00 + i, Flags[i], 1);
            save.Run(0xC756F6, true);
            var load = new SpellShuffleMachine(c.outputRom) { P = 0x20, DB = 0x7E, X = 0, Y = 0xCF00 };
            for (int i = 0; i < 128; i++) load.Write(0x306000 + i, save.Read(0x306000 + i, 1), 1);
            load.Run(0xC7588B, true);
            for (int i = 0; i < 256; i++) Check(Flags[i] == load.Read(0x7ECF00 + i, 1), "Native SRAM lost an instance/context/prize flag.");
        }
    }

    public static string Run(ReusableSlimeTestGenerator g, byte[] rom)
    {
        var c = g.Context; var all = ReusableSlimeArena.Instances(c); Check(all.Length == 2, "Expected two foreign instance bindings.");
        // Map511 is an unused boundary/sentinel, not a native composite room;
        // parsing its nonexistent end pointer reads unrelated bank data.
        for (int map = 0; map < 511; map++)
        {
            Check(!VanillaMapUtil.getObjects(c.originalRom, map).Any(o => o.getEventVisFlag() == ReusableSlimeArena.ContextFlag), "Native object visibility owns the context flag.");
            var pieces = VanillaMapUtil.getMapPieceReference(c.originalRom, map);
            Check(!pieces.bgPieces.Concat(pieces.fgPieces).Any(p => p.eventVisibilityFlagId == ReusableSlimeArena.ContextFlag), "Native scene visibility owns the context flag.");
        }
        var a = all.Single(i => i.SourceMap == 260); var b = all.Single(i => i.SourceMap == 290);
        Check(a.PhysicalMap == b.PhysicalMap && a.Context != b.Context && a.Wrapper != b.Wrapper && a.DeathEvent != b.DeathEvent, "Instances share completion ownership.");
        Check(a.ClearFlag == 0x10 && a.Completed == 12 && b.ClearFlag == 0x15 && b.Completed == 8, "Destination clear contracts changed.");
        var actor = VanillaMapUtil.getObjects(rom, a.PhysicalMap).Single();
        Check(actor.getSpecies() == a.Species && actor.getEvent() == a.Dispatcher, "Shared arena actor or callback is incorrect.");
        Check(actor.getEventVisFlag() == 0 && actor.getEventVisMinimum() == 0 && actor.getEventVisMaximum() == 15,
            "Clearing one location would hide the shared actor from another instance.");
        Check(VanillaMapUtil.getHeader(rom, a.PhysicalMap).getMode7Enabled(), "Authentic Mode7 arena missing.");
        Check(VanillaMapUtil.getObjectOffset(rom, a.PhysicalMap + 1) - VanillaMapUtil.getObjectOffset(rom, a.PhysicalMap) == 16, "Shared object count/pointers invalid.");
        foreach (var i in all)
        {
            var door = VanillaDoorUtil.getDoor(rom, i.EntryDoor);
            Check(door.getTargetMap() == i.PhysicalMap && door.getXpos() == 16 && door.getYpos() == 12 && door.getTransitionType() == 0x80 && !door.getLayer2Collision(), "Native slime camera/entry contract changed.");
            Check(c.bossEncounters.Bindings.Single(x => x.DestinationMap == i.SourceMap).Adapter == "ReusableSlimeArena", "Registry omits experimental shared execution.");
            Check(DoppelgangerAutosaveChecks.Probe(rom, i.EntryDoor, 100)[0] == 0, "Autosave created inside shared boss arena.");
        }
        Check(DoppelgangerAutosaveChecks.Probe(rom, 0x10B, 100)[0] == 0, "Autosave created on transient reward stage.");
        foreach (int door in new[] { 0x8E, 0x52 })
        {
            var expected = c.originalRom.Skip(0x83000 + door * 4).Take(4).ToArray();
            // Existing Open World return avoids Kilroy's open hole. Preserve
            // THAT accepted destination contract, not the obsolete vanilla XY.
            if (door == 0x52) { expected[1] = (byte)(29 * 2 | expected[1] & 1); expected[2] = (byte)(40 * 2 | expected[2] & 1); }
            Check(Same(rom.Skip(0x83000 + door * 4).Take(4).ToArray(), expected), "Location return door was replaced.");
            Check(DoppelgangerAutosaveChecks.Probe(rom, door, 0)[0] == 0, "Defeated party overwrote continuation.");
            Check(DoppelgangerAutosaveChecks.Probe(rom, door, 100)[0] == 1, "Safe destination return no longer autosaves.");
            Check(DoppelgangerAutosaveChecks.LoadDoor(rom, door, a.EntryDoor) == door, "Native continuation did not restore the saved safe door.");
        }
        foreach (bool reverse in new[] { false, true }) foreach (bool reload in new[] { false, true })
        {
            var m = new Events(c); var order = reverse ? new[] { b, a } : new[] { a, b };
            foreach (var i in order)
            {
                m.Run(i.EntryEvent); Check(m.Map == i.PhysicalMap && m.Flags[ReusableSlimeArena.ContextFlag] == i.Context && m.Flags[0x0B] == 15, "Wrong encounter context on entry.");
                if (reload) m.ReloadFlags(); // native packed persistence, not a fabricated copy
                int orbs = m.Orbs, grants = m.ItemGrants, start = m.Doors.Count;
                m.Run(i.Dispatcher);
                Check(m.Flags[i.ClearFlag] == i.Completed && m.Flags[ReusableSlimeArena.ContextFlag] == 0 && m.Orbs == orbs + 1 && !m.Window, "Completion did not claim once, close dialogue and clear only this destination.");
                Check(m.Doors.Skip(start).First() == 0x10B && m.LastDoor == (i.SourceMap == 260 ? 0x8E : 0x52), "Mode7 cleanup/reward/native return ordering changed.");
                Check(m.ItemGrants >= grants && m.Flags[0x38] == 5 && m.Flags[0x4E] == 3, "Native Shade/Fortress progression leaked into foreign reward.");
                Check(i.SourceMap == 260 ? m.Flags[0x37] == 1 : m.Flags[0x5C] == 1 && m.Flags[0x29] == 1,
                    "Location-owned Gold Key/Midge Mallet/Sea Hare Tail collection flags were not granted.");
                int collected = m.ItemGrants;
                m.Run(i.Dispatcher); Check(m.Orbs == orbs + 1 && m.ItemGrants == collected, "Duplicate death rewarded again.");
                if (reload) m.ReloadFlags();
                int doors = m.Doors.Count; m.Run(i.EntryEvent); Check(m.Doors.Count == doors && m.Flags[ReusableSlimeArena.ContextFlag] == 0, "Cleared reentry restarted a completed encounter.");
            }
            Check(m.Orbs == 2 && m.Flags[0x10] == 12 && m.Flags[0x15] == 8, "Completing the second encounter lost the first.");
        }
        // Actual emitted map-resolution routine, including native/no-context
        // negative cases and all register/stack ownership.
        int routine = ReusableSlimeArena.LevelMapRoutine(rom, c);
        foreach (int map in new[] { a.PhysicalMap, a.PhysicalMap == 506 ? 502 : 506, 488, 489, 260, 131 }) foreach (int context in new[] { 0, a.Context, b.Context, 15 })
        {
            var m = new SpellShuffleMachine(rom) { P = 0x10, A = 0xBEEF, X = 0x56, Y = 0x78, DB = 0x7E, DP = 0x200, S = 0x1FFF };
            m.Write(0x7E00DC, map, 2); m.Write(0x7ECF00 + ReusableSlimeArena.ContextFlag, context, 1); m.Run(routine);
            int expected = map == a.PhysicalMap && context == a.Context ? 260 : map == a.PhysicalMap && context == b.Context ? 290 : map;
            Check(m.A == expected && m.X == 0x56 && m.Y == 0x78 && m.DB == 0x7E && m.DP == 0x200 && m.S == 0x1FFF && m.P == 0x10, "Logical-map lookup escaped context or clobbered caller state.");
        }
        foreach (int map in new[] { 488, 489 })
        {
            Check(VanillaMapUtil.getObjects(rom, map).Single().getSpecies() == (map == 488 ? 0x7C : 0x6A), "Original native slime was replaced.");
            Check(Same(VanillaMapUtil.makeMapPieceReference(VanillaMapUtil.getMapPieceReference(rom, map)), VanillaMapUtil.makeMapPieceReference(VanillaMapUtil.getMapPieceReference(c.originalRom, map))), "Original native slime scene changed.");
        }
        foreach (int at in new[] { 0x28883, 0x288D0, 0x20266, 0x20439 }) Check(Same(rom.Skip(at).Take(40).ToArray(), c.originalRom.Skip(at).Take(40).ToArray()), "Native slime AI/Mode7 writer was changed.");
        return "PASS two foreign crystal instances share one physical map; both completion orders, native packed SRAM context/clear/prize persistence, once-only rewards, native return doors, completed reentry, autosave exclusions and logical map lookup; native slimes/Mode7 AI preserved. Combat/manual emulator acceptance is separate.";
    }
}
