using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.processing.common.structure;

namespace SoMRandomizer.processing.common
{
    // Exact two manually accepted level-20 prototype actor/landing recipes.
    // Original destination events own every reward, exit and clear flag.
    public static class AcceptedBlueSpikePlacements
    {
        const string Key = "AcceptedBlueSpikeMap";
        public static bool Supports(int map, byte boss) { return boss == 0x6B && (map == 277 || map == 72); }
        public static byte[] Candidates(int map) { return Supports(map, 0x6B) ? new byte[] { 0x6B } : new byte[0]; }
        public static bool Has(RandoContext c, int map) { return c.workingData.hasSetting(Key) && c.workingData.getInt(Key) == map; }
        internal static void Prepare(RandoContext c, IDictionary<VanillaBossMaps.VanillaBossMap, byte> assignments)
        {
            var owners = assignments.Where(p => Supports(p.Key.originalMapNum, p.Value)).ToArray();
            if (owners.Length > 0 && assignments.Values.Count(b => b == 0x6B) != 1)
                throw new InvalidOperationException("Blue Spike requires the existing singleton landing owner.");
            c.workingData.setInt(Key, owners.Length == 0 ? -1 : owners.Single().Key.originalMapNum);
        }
        internal static void Apply(byte[] original, byte[] rom, RandoContext c)
        {
            foreach (int map in new[] { 277, 72 }.Where(m => Has(c, m)))
            {
                if (c.generatedMaps.ContainsKey(map)) throw new InvalidOperationException("Accepted Blue Spike arena redirected.");
                var target = VanillaMapUtil.getObjects(rom, map)[0];
                if (target.getSpecies() != (map == 277 ? 0x71 : 0x6B) || target.getEvent() != (map == 277 ? 0x233 : 0x6BB))
                    throw new InvalidOperationException("Accepted Blue Spike completion owner changed.");
                var source = VanillaBossMaps.BY_VANILLA_BOSS_ID[(byte)0x6B];
                var actor = VanillaMapUtil.getObjects(original, source.originalMapNum)[source.originalObjNum];
                actor.setXpos((byte)(map == 277 ? 18 : 14)); actor.setYpos((byte)(map == 277 ? 10 : 16));
                actor.setEvent(target.getEvent()); actor.setEventVisFlag(target.getEventVisFlag());
                actor.setEventVisMinimum(target.getEventVisMinimum()); actor.setEventVisMaximum(target.getEventVisMaximum());
                actor.setLayer2Collision(target.getLayer2Collision());
                int[] xs = NativeArenaLandings.X(0x6B), ys = NativeArenaLandings.Y(0x6B);
                int[] x = map == 277 ? new[] { 18,16,20 } : new[] { 14,14,13 };
                int[] y = map == 277 ? new[] { 10,8,10 } : new[] { 16,12,9 };
                for (int i = 0; i < 3; i++)
                {
                    foreach (int at in new[] { xs[i], ys[i] })
                        if (rom[at] != original[at] || rom[at+1] != original[at+1]) throw new InvalidOperationException("Blue Spike landing owner conflict.");
                    Word(rom, xs[i], x[i] * 16); Word(rom, ys[i], y[i] * 16);
                }
                VanillaMapUtil.putObject(rom, actor, map, 0);
            }
        }
        static void Word(byte[] r, int at, int value) { r[at] = (byte)value; r[at+1] = (byte)(value >> 8); }
    }
}
