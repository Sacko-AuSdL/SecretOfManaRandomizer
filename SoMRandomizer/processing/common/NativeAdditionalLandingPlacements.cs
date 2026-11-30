using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.processing.common.structure;

namespace SoMRandomizer.processing.common
{
    // Existing species controllers, using already accepted same-arena targets.
    // No change to selection probabilities within the native AI or jump timing.
    public static class NativeAdditionalLandingPlacements
    {
        static string Key(int map) { return "NativeAdditionalLanding" + map; }
        public static bool Supports(int map, int boss) { return map == 361 && (boss == 0x5B || boss == 0x5D) || (map == 277 || map == 72) && boss == 0x76; }
        public static byte[] Candidates(int map) { return map == 361 ? new byte[]{0x5B,0x5D} : map == 277 || map == 72 ? new byte[]{0x76} : new byte[0]; }
        public static bool Has(RandoContext c, int map) { return c != null && c.workingData.hasSetting(Key(map)) && c.workingData.getInt(Key(map)) >= 0; }
        public static int Species(RandoContext c, int map) { return c.workingData.getInt(Key(map)); }
        public static DirectBossSpawn[] Targets(int map, int boss)
        {
            if (!Supports(map,boss)) throw new InvalidOperationException("Unsupported native landing recipe.");
            if (map == 277) return AcceptedDirectBossPlacements.BeakLandings;
            if (map == 72) return AcceptedJehkFix3.Landings;
            if (boss == 0x5B) return NativeArenaLandings.Targets(361,0x6B);
            // Exact accepted Ice Axe Beak target/return order.
            return new[]{new DirectBossSpawn(11,15),new DirectBossSpawn(8,15),new DirectBossSpawn(15,15),new DirectBossSpawn(8,14),new DirectBossSpawn(15,14),new DirectBossSpawn(9,16),new DirectBossSpawn(14,16),new DirectBossSpawn(10,18),new DirectBossSpawn(13,18),new DirectBossSpawn(8,15),new DirectBossSpawn(15,15)};
        }
        internal static void Prepare(RandoContext c, IDictionary<VanillaBossMaps.VanillaBossMap,byte> assignments)
        {
            foreach (int map in new[]{72,277,361})
            {
                byte boss=assignments.Single(p=>p.Key.originalMapNum==map).Value;
                if (Supports(map,boss) && assignments.Values.Count(b=>b==boss)!=1) throw new InvalidOperationException("Native landing operands require the existing singleton owner.");
                c.workingData.setInt(Key(map),Supports(map,boss)?boss:-1);
            }
        }
        internal static void Apply(byte[] original,byte[] rom,RandoContext c)
        {
            foreach(int map in new[]{72,277,361}.Where(m=>Has(c,m)))
            {
                if(c.generatedMaps.ContainsKey(map))throw new InvalidOperationException("Native landing arena redirected.");
                var target=VanillaMapUtil.getObjects(rom,map)[0];int boss=Species(c,map);
                if(target.getSpecies()!=(map==72?boss:0x71)||target.getEvent()!=(map==72?0x6BB:map==277?0x233:0x66A))throw new InvalidOperationException("Native landing callback owner changed.");
                var source=VanillaBossMaps.BY_VANILLA_BOSS_ID[(byte)boss];var actor=VanillaMapUtil.getObjects(original,source.originalMapNum)[source.originalObjNum];var spawn=Targets(map,boss)[0];
                actor.setXpos(spawn.X);actor.setYpos(spawn.Y);actor.setEvent(target.getEvent());actor.setEventVisFlag(target.getEventVisFlag());actor.setEventVisMinimum(target.getEventVisMinimum());actor.setEventVisMaximum(target.getEventVisMaximum());actor.setLayer2Collision(target.getLayer2Collision());VanillaMapUtil.putObject(rom,actor,map,0);
            }
        }
    }
}
