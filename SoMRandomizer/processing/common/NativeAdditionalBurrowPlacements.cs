using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.processing.common.structure;

namespace SoMRandomizer.processing.common
{
    // Reuse the accepted opposite-species geometry, scoped helper reader and
    // native single-parent completion. No new AI, scenery or encounter events.
    public static class NativeAdditionalBurrowPlacements
    {
        static string Key(int map) { return "NativeAdditionalBurrow" + map; }
        public static byte[] Candidates(int map)
        { return map == 277 ? new byte[] { 0x68 } : map == 361 ? new byte[] { 0x59 } : new byte[0]; }
        public static bool Has(RandoContext c, int map)
        { return c != null && c.workingData.hasSetting(Key(map)) && c.workingData.getInt(Key(map)) >= 0; }
        public static byte Species(RandoContext c, int map)
        { if (!Has(c, map)) throw new InvalidOperationException("No burrow owner."); return (byte)c.workingData.getInt(Key(map)); }
        internal static void Prepare(RandoContext c, IDictionary<VanillaBossMaps.VanillaBossMap, byte> assignments)
        {
            foreach (int map in new[] { 277, 361 })
            {
                byte boss = assignments.Single(p => p.Key.originalMapNum == map).Value;
                bool selected = Candidates(map).Contains(boss);
                if (selected && assignments.Values.Count(b => b == boss) != 1)
                    throw new InvalidOperationException("Burrow coordinates require the existing singleton owner.");
                c.workingData.setInt(Key(map), selected ? boss : -1);
            }
        }
        internal static void Apply(byte[] original, byte[] rom, RandoContext c)
        {
            foreach (int map in new[] { 277, 361 }.Where(m => Has(c, m)))
            {
                if (c.generatedMaps.ContainsKey(map)) throw new InvalidOperationException("Native burrow arena redirected.");
                RequireScene(original, rom, c, map);
                var objects = VanillaMapUtil.getObjects(rom, map);
                var target = objects[0];
                if (objects.Count != (map == 277 ? 1 : 3) || target.getSpecies() != 0x71 || target.getEvent() != (map == 277 ? 0x233 : 0x66A))
                    throw new InvalidOperationException("Native burrow destination ownership changed.");
                if (objects.Skip(1).Any(a => a.getEventVisFlag() != 0 || a.getEventVisMinimum() != 15))
                    throw new InvalidOperationException("Extra Ice actors must remain hidden.");
                var points = map == 277
                    ? new[] { new DirectBossSpawn(18,10), new DirectBossSpawn(16,8), new DirectBossSpawn(20,10), new DirectBossSpawn(17,9), new DirectBossSpawn(19,12) }
                    : new[] { new DirectBossSpawn(10,14), new DirectBossSpawn(14,14), new DirectBossSpawn(12,17), new DirectBossSpawn(8,16), new DirectBossSpawn(16,16) };
                var floor = new DirectBossFloor(rom, map, map == 277 ? new Dictionary<byte, byte> { { 0xA0, 0 } } : new Dictionary<byte, byte>(), 4);
                foreach (var p in points) floor.RequirePocket(p.X, p.Y, 1, (byte)(map == 277 ? 0x4A : 0), 255);
                floor.RequireConnected(map == 277 ? 16 : 11, map == 277 ? 17 : 19, points, (byte)(map == 277 ? 0x4A : 0), 255);
                var source = VanillaBossMaps.BY_VANILLA_BOSS_ID[Species(c, map)];
                var actor = VanillaMapUtil.getObjects(original, source.originalMapNum)[source.originalObjNum];
                if (actor.getLayer2Collision() != target.getLayer2Collision()) throw new InvalidOperationException("Burrow collision layer differs.");
                actor.setXpos((byte)(map == 277 ? 18 : 11)); actor.setYpos((byte)(map == 277 ? 10 : 16));
                actor.setEvent(target.getEvent()); actor.setEventVisFlag(target.getEventVisFlag());
                actor.setEventVisMinimum(target.getEventVisMinimum()); actor.setEventVisMaximum(target.getEventVisMaximum());
                VanillaMapUtil.putObject(rom, actor, map, 0);
            }
        }
        internal static void RequireScene(byte[] original, byte[] rom, RandoContext c, int map)
        {
            // Registered native trio allocations shift the object prefix. They
            // do not replace this room or change its piece/trigger ownership.
            foreach (int boundary in new[] { map, map + 1 })
            {
                int shift = 0;
                foreach (string key in c.workingData.keysStartingWith("NativeObjectExpansion_"))
                {
                    int owner = int.Parse(key.Substring("NativeObjectExpansion_".Length));
                    if ((owner != 340 && owner != 407 && !NativeTrioPlacements.Positions.ContainsKey(owner)) || c.workingData.getInt(key) != 16)
                        throw new InvalidOperationException("Unrecognized native object allocation.");
                    if (boundary <= owner) shift += 16;
                }
                if (shift > 32 || VanillaMapUtil.getObjectOffset(rom, boundary) != VanillaMapUtil.getObjectOffset(original, boundary) - shift
                    || !rom.Skip(0x85000 + boundary * 2).Take(2).SequenceEqual(original.Skip(0x85000 + boundary * 2).Take(2)))
                    throw new InvalidOperationException("Native burrow boundary differs from registered allocation.");
            }
            var refs = VanillaMapUtil.getMapPieceReference(original, map);
            if (map == 277)
                foreach (var piece in refs.bgPieces.Concat(refs.fgPieces))
                    if (piece.eventVisibilityFlagId == 0xA9) piece.eventVisibilityFlagId = 0xA0;
            if (!rom.Skip(VanillaMapUtil.getObjectOffset(rom, map)).Take(8).SequenceEqual(original.Skip(VanillaMapUtil.getObjectOffset(original, map)).Take(8))
                || !VanillaMapUtil.makeMapPieceReference(refs).SequenceEqual(VanillaMapUtil.makeMapPieceReference(VanillaMapUtil.getMapPieceReference(rom, map)))
                || !VanillaMapUtil.getTriggers(rom, map).SequenceEqual(VanillaMapUtil.getTriggers(original, map)))
                throw new InvalidOperationException("Native burrow scenery/header/triggers changed.");
        }
    }
}
