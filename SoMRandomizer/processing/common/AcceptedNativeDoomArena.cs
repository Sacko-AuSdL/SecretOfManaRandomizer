using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.processing.common.structure;

namespace SoMRandomizer.processing.common
{
    // Accepted native map407 recipe. Public candidate pools/RNG are unchanged.
    public static class AcceptedNativeDoomArena
    {
        const string Plan = "AcceptedNativeDoomBoss";
        public static readonly byte[] Bosses = { 0x57, 0x5B, 0x62, 0x6D, 0x5A, 0x5E, 0x60, 0x65, 0x71, 0x79, 0x64, 0x72, 0x66, 0x63, 0x78, 0x74, 0x7D, 0x80, 0x81, 0x70, 0x5F, 0x59, 0x68, 0x69, 0x7B, 0x5D, 0x76, 0x5C, 0x6B, 0x6F, 0x73, 0x75, 0x77, 0x6E };
        public static readonly int[] GateEvents = { 0x6BC, 0x6BD, 0x6BE };
        public static bool Supports(byte boss) { return Bosses.Contains(boss) || boss==0x6A || boss==0x7C; }
        public static int Boss(RandoContext c) { return c.workingData.hasSetting(Plan) ? c.workingData.getInt(Plan) : -1; }
        public static bool Has(RandoContext c) { return Boss(c) >= 0; }
        internal static void Prepare(RandoContext c, IDictionary<VanillaBossMaps.VanillaBossMap, byte> assignments)
        {
            byte boss = assignments[VanillaBossMaps.DOOMSWALL];
            c.workingData.setInt(Plan, Supports(boss) ? boss : -1);
            if (boss == 0x80) c.workingData.setInt(TripleTonpoleBossArenaRedirect.PROPERTY_SLOT_MAP, 407);
            if ((boss == 0x5B || boss == 0x59 || boss == 0x68) && assignments.Values.Count(b => b == boss) != 1)
                throw new InvalidOperationException("Native Doom Spikey requires exclusive landing operands.");
        }
        static void Require(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        internal static void Apply(byte[] original, byte[] rom, RandoContext c)
        {
            if (!Has(c)) return;
            byte boss = (byte)Boss(c);
            BossArenaGeometry.RequireNativeBoundaries(original, rom, 407, 408);
            Require(!c.generatedMaps.ContainsKey(407) && c.workingData.getInt(DoomWallBossArenaRedirect.PROPERTY_ENABLED) == 0, "Native Doom redirected.");
            var target = VanillaMapUtil.getObjects(rom, 407).Single();
            Require(target.getSpecies() == 0x61 && target.getEvent() == 0x553 && target.getEventVisFlag() == 0x2D
                && target.getEventVisMinimum() == 0 && target.getEventVisMaximum() == 3, "Native Doom actor contract changed.");
            var source = VanillaBossMaps.BY_VANILLA_BOSS_ID[boss >= 0x80 ? (byte)0x57 : boss];
            var actor = VanillaMapUtil.getObjects(original, source.originalMapNum)[source.originalObjNum];
            actor.setXpos(14); actor.setYpos((byte)(boss == 0x62 || boss == 0x78 ? 14 : 15));
            actor.setLayer2Collision(target.getLayer2Collision()); actor.setEvent(0x553);
            actor.setEventVisFlag(0x2D); actor.setEventVisMinimum(0); actor.setEventVisMaximum(3);
            VanillaMapUtil.putObject(rom, actor, 407, 0);
            rom[VanillaMapUtil.getObjectOffset(rom, 407) + 5] = (byte)(NativeSlimeArenaRendering.IsBg2Boss(boss) ? 0 : 25); // retain native Dark Lich BG2 initialization
            if (boss == 0x5B)
            {
                int[] xs = { 0x2DCBA, 0x2DCCD, 0x2DCE0 }, ys = { 0x2DCBF, 0x2DCD2, 0x2DCE5 };
                int[] x = { 14, 10, 18 }, y = { 15, 16, 18 };
                for (int i = 0; i < 3; i++)
                {
                    Require(rom.Skip(xs[i]).Take(2).SequenceEqual(original.Skip(xs[i]).Take(2)) && rom.Skip(ys[i]).Take(2).SequenceEqual(original.Skip(ys[i]).Take(2)), "Cat landing operands already owned.");
                    rom[xs[i]] = (byte)(x[i] * 16); rom[xs[i] + 1] = (byte)(x[i] >> 4);
                    rom[ys[i]] = (byte)(y[i] * 16); rom[ys[i] + 1] = (byte)(y[i] >> 4);
                }
            }
            BossArenaGeometry.RequireUnusedEvents(original, c, GateEvents);
            int[] doors = { 0x314, 0x315, 0x317 };
            for (int i = 0; i < 3; i++)
            {
                var e = new EventScript(); e.Add(0x42, 0x2D, 0x4F, (byte)(0x18 + (doors[i] >> 8)), (byte)doors[i]);
                e.End(); c.replacementEvents[GateEvents[i]] = e;
            }
            Require(VanillaMapUtil.getTriggers(rom, 407).SequenceEqual(new ushort[] { 0xB14, 0xB15, 0, 0 }), "Native Doom portal order changed.");
            int trigger = VanillaMapUtil.getTriggerOffset(rom, 407);
            for (int i = 0; i < 4; i++) { int id = GateEvents[Math.Min(i, 2)]; rom[trigger + 2 * i] = (byte)id; rom[trigger + 2 * i + 1] = (byte)(id >> 8); }
            var death = c.replacementEvents[0x553];
            var increments = new byte[] { 0x29, 0x2D, 0x29, 0x2D };
            int at = Enumerable.Range(0, death.Count - 3).Single(i => death.Skip(i).Take(4).SequenceEqual(increments));
            death.RemoveRange(at, 4); death.InsertRange(at, new byte[] { 0x30, 0x2D, 5 });
            death.InsertRange(0, new byte[] { 0x42, 0x2D, 0x4F, 0x10, 0 });
            // Preserve existing Orb/prize/music tail; no victory teleport.
        }
    }
}
