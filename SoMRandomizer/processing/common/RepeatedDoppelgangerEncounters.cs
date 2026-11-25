using System;
using System.Collections.Generic;
using System.Linq;

namespace SoMRandomizer.processing.common
{
    // Accepted bounded ownership over the existing native ship/Ice recipes.
    // The physical map is the encounter context; it already survives native
    // continuation. Only the manually accepted native Jehk plus ship/Ice
    // combination can bypass the existing foreign-encounter singleton.
    public static class RepeatedDoppelgangerEncounters
    {
        public const string Pilot = "RepeatedDoppelgangerPilot";
        const string LastOwner = "RepeatedShadowIdleOwner";
        const string Policy = "RepeatedShadowAcceptedPolicy", Runtime = "RepeatedShadowAcceptedRuntime";
        static bool Flag(RandoContext c,string key)
        { return c!=null&&c.workingData.hasSetting(key)&&c.workingData.getBool(key); }
        static bool Bounded(int map){return map==72||map==340||map==361;}
        // Called only by the Open World Random selector, never Vanilla Rando.
        internal static void Configure(RandoContext c){c.workingData.setBool(Policy,true);c.workingData.setBool(Runtime,false);}
        public static bool Enabled(RandoContext c)
        { return Flag(c,Pilot)||Flag(c,Runtime); }
        internal static bool CanPlan(RandoContext c, VanillaBossMaps.VanillaBossMap slot)
        {
            if(!Bounded(slot.originalMapNum))return false;
            if(Flag(c,Pilot))return true;
            List<string> native;
            return Flag(c,Policy)&&c.plandoSettings.TryGetValue("P_doppelgangers",out native)
                &&native.Count>0&&native[0]=="Doppelgangers";
        }
        internal static bool CanSelect(RandoContext c,VanillaBossMaps.VanillaBossMap slot,
            IEnumerable<VanillaBossMaps.VanillaBossMap> assigned,IDictionary<VanillaBossMaps.VanillaBossMap,byte> assignments)
        {
            if(!Flag(c,Policy)||!Bounded(slot.originalMapNum))return false;
            var shadows=assigned.Where(s=>assignments[s]==0x81).ToArray();
            return shadows.All(s=>Bounded(s.originalMapNum))
                &&(slot==VanillaBossMaps.DOPPELGANGERS||shadows.Contains(VanillaBossMaps.DOPPELGANGERS));
        }
        internal static bool Allows(RandoContext c, IDictionary<VanillaBossMaps.VanillaBossMap,byte> assignments)
        {
            if(assignments[VanillaBossMaps.DOPPELGANGERS]!=0x81)return false;
            int[] foreign=assignments.Where(p=>p.Value==0x81&&p.Key.originalMapNum!=72).Select(p=>p.Key.originalMapNum).OrderBy(m=>m).ToArray();
            if(Flag(c,Pilot))return foreign.SequenceEqual(new[]{340,361})&&NativeTrioPlacements.Prototype(c,361,0x81);
            return Flag(c,Policy)&&foreign.Length>0&&foreign.Length<=2&&foreign.All(m=>m==340||m==361);
        }
        internal static void Prepare(RandoContext c,IDictionary<VanillaBossMaps.VanillaBossMap,byte> assignments)
        { if(Flag(c,Policy))c.workingData.setBool(Runtime,assignments.Count(p=>p.Value==0x81)>1&&Allows(c,assignments)); }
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
