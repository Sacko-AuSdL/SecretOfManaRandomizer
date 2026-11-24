using System;
using System.Collections.Generic;
using System.Linq;

namespace SoMRandomizer.processing.common
{
    // Bounded diagnostic ownership over the existing native ship/Ice recipes.
    // The physical map is the encounter context; it already survives native
    // continuation. No new persistent flag or public duplicate policy is needed.
    public static class RepeatedDoppelgangerEncounters
    {
        public const string Pilot = "RepeatedDoppelgangerPilot";
        const string LastOwner = "RepeatedShadowIdleOwner";
        public static bool Enabled(RandoContext c)
        { return c != null && c.workingData.hasSetting(Pilot) && c.workingData.getBool(Pilot); }
        internal static bool CanPlan(RandoContext c, VanillaBossMaps.VanillaBossMap slot)
        { return Enabled(c) && new[]{72,340,361}.Contains(slot.originalMapNum); }
        internal static bool Allows(RandoContext c, IDictionary<VanillaBossMaps.VanillaBossMap,byte> assignments)
        {
            return Enabled(c) && assignments[VanillaBossMaps.DOPPELGANGERS] == 0x81
                && assignments.Where(p=>p.Value==0x81&&p.Key.originalMapNum!=72).Select(p=>p.Key.originalMapNum).OrderBy(m=>m).SequenceEqual(new[]{340,361})
                && NativeTrioPlacements.Prototype(c,361,0x81);
        }
        internal static int Completion(RandoContext c,int map)
        {
            if(!Enabled(c))return 0x6D6;
            if(map==340)return 0x6D6;
            if(map==361)return 0x6A9;
            throw new InvalidOperationException("Unreviewed repeated shadow destination.");
        }
        internal static bool CanChain(RandoContext c,int previous)
        { return Enabled(c)&&c.workingData.hasSetting(LastOwner)&&c.workingData.getInt(LastOwner)==previous; }
        internal static void Claim(RandoContext c,int map,int cpu,int completion)
        {
            if(!Enabled(c))return;
            if(completion!=Completion(c,map)||c.workingData.hasSetting("RepeatedShadowOwner_"+map))
                throw new InvalidOperationException("Duplicate repeated shadow event/dispatcher owner.");
            c.workingData.setInt("RepeatedShadowOwner_"+map,cpu);
            c.workingData.setInt(LastOwner,cpu);
        }
    }
}
