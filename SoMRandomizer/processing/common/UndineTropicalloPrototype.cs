using System;
using System.Collections.Generic;
using System.Linq;

namespace SoMRandomizer.processing.common
{
    // Existing Round8 combat recipe, now using the scoped Brambler reads.
    // Manually accepted native Undine combat; destination events stay unchanged.
    internal static class UndineTropicalloPrototype
    {
        internal const string Pilot = "NativeUndineTropicalloPilot", Selected = "NativeUndineTropicalloSelected";
        internal static bool Admits(int map,byte boss) { return map==277&&boss==0x59; }
        internal static bool Has(RandoContext c)
        { return c.workingData.hasSetting(Selected) && c.workingData.getBool(Selected); }
        internal static void Prepare(RandoContext c, IDictionary<VanillaBossMaps.VanillaBossMap, byte> assignments)
        {
            bool selected = assignments[VanillaBossMaps.TONPOLE] == 0x59;
            if (selected && assignments.Values.Count(b => b == 0x59) != 1)
                throw new InvalidOperationException("Undine Tropicallo requires the existing singleton body-table owner.");
            c.workingData.setBool(Selected, selected);
        }
        internal static void Apply(byte[] original, byte[] rom, RandoContext c)
        {
            if (!Has(c)) return;
            if (c.generatedMaps.ContainsKey(277) || c.replacementDoors.ContainsKey(0x144))
                throw new InvalidOperationException("Undine Tropicallo cannot replace a redirected arena.");
            var target = VanillaMapUtil.getObjects(rom, 277).Single();
            if (target.getSpecies() != 0x71 || target.getEvent() != 0x233)
                throw new InvalidOperationException("Native Undine actor/completion contract changed.");
            var floor = new DirectBossFloor(rom, 277, new Dictionary<byte, byte>{{0xA0,0}}, 4);
            var points = new[]{new DirectBossSpawn(18,10),new DirectBossSpawn(16,8),new DirectBossSpawn(20,10),
                new DirectBossSpawn(17,9),new DirectBossSpawn(19,12)};
            foreach (var p in points) floor.RequirePocket(p.X,p.Y,1,0x4A,255);
            floor.RequireConnected(16,17,points,0x4A,255);
            var actor = VanillaMapUtil.getObjects(original,290)[0];
            actor.setXpos(18); actor.setYpos(10); actor.setEvent(target.getEvent());
            actor.setEventVisFlag(target.getEventVisFlag()); actor.setEventVisMinimum(target.getEventVisMinimum());
            actor.setEventVisMaximum(target.getEventVisMaximum()); actor.setLayer2Collision(target.getLayer2Collision());
            VanillaMapUtil.putObject(rom,actor,277,0);
            NativeDreadTropicallo.Apply(rom,c,277,new[]{18,16,20},new[]{10,8,10},new[]{17*16,19*16},new[]{9*16,12*16});
        }
    }
}
