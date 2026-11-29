using System;
using System.Linq;
using System.Collections.Generic;
using Slot=SoMRandomizer.processing.common.VanillaBossMaps.VanillaBossMap;
namespace SoMRandomizer.processing.common
{
    // Accepted native multipart combat and location-owned completion recipes.
    // No event, flag, door, collision, AI or reward ownership changes.
    public static class AcceptedHydraDestinations
    {
        static string Key(int map){return "AcceptedDirectHydra"+map;}
        static readonly int[] Maps={230,238,100,317,237,231,166,232,246,377};
        public static bool Supports(int map){return Maps.Contains(map);}
        public static bool Has(RandoContext c,int map){return Supports(map)&&c.workingData.hasSetting(Key(map))&&c.workingData.getBool(Key(map));}
        static bool Jehk(RandoContext c){return c.doppelgangerExpansion!=null&&c.doppelgangerExpansion.DirectJehk&&c.doppelgangerExpansion.JehkBoss==0x6D;}
        public static bool Any(RandoContext c){return Jehk(c)||Maps.Any(m=>Has(c,m))||AcceptedNativeDoomArena.Boss(c)==0x6D||new[]{488,489}.Any(m=>NativeSlimeArenaRendering.Has(c,m)&&NativeSlimeArenaRendering.Species(c,m)==0x6D);}
        internal static void Prepare(RandoContext c,IDictionary<Slot,byte> assignments)
        { foreach(var slot in assignments.Keys.Where(s=>Supports(s.originalMapNum)))c.workingData.setBool(Key(slot.originalMapNum),assignments[slot]==0x6D); }
        internal static void Apply(byte[] original,byte[] rom,RandoContext c)
        {
            if(!Any(c))return;
            foreach(int map in Maps.Where(m=>Has(c,m))){
                BossArenaGeometry.RequireNativeBoundaries(original,rom,map,map+1,false);
                if(c.generatedMaps.ContainsKey(map))throw new InvalidOperationException("Accepted Hydra destination redirected.");
                int at=VanillaMapUtil.getObjectOffset(rom,map);
                int native=VanillaMapUtil.getObjectOffset(original,map);
                if(!Enumerable.Range(0,8).All(i=>i==5?(rom[at+i]==original[native+i]||rom[at+i]==25):rom[at+i]==original[native+i])
                    ||(map==230||map==238)&&VanillaMapUtil.getMapPieceReference(rom,map).fgPieces.Count!=0)
                    throw new InvalidOperationException("Accepted Hydra native display contract changed.");
                var slot=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map);
                var target=VanillaMapUtil.getObjects(rom,map)[slot.originalObjNum];
                var source=VanillaBossMaps.HYDRA;
                var actor=VanillaMapUtil.getObjects(original,source.originalMapNum)[source.originalObjNum];
                // Exact accepted prototype anchors, including Red's generated
                // (18,10) anchor rather than the raw native actor's (12,16).
                actor.setXpos((byte)(map==238?13:map==100||map==237||map==246?16:map==317?19:map==231?18:map==166?14:map==377?15:12));
                actor.setYpos((byte)(map==238?11:map==100||map==237?20:map==317?22:map==231?10:map==166?13:map==246?19:map==377?15:16));
                actor.setEvent(target.getEvent());actor.setEventVisFlag(target.getEventVisFlag());
                actor.setEventVisMinimum(target.getEventVisMinimum());actor.setEventVisMaximum(target.getEventVisMaximum());
                actor.setLayer2Collision(target.getLayer2Collision());VanillaMapUtil.putObject(rom,actor,map,slot.originalObjNum);
                // The accepted post-generation Kilroy prototype retained its
                // native scroll profile26. The late actor path skips that writer.
                if(map==317)rom[at+4]=0x26;
                bool ordinaryDisplay=map==230||map==238||map==231||map==166||map==232||map==246;
                if(ordinaryDisplay&&!rom.Skip(0x80100+25*9).Take(9).SequenceEqual(new byte[]{0,0x15,0,0,0x15,0x10,0x7D,0,0}))
                    throw new InvalidOperationException("Normal OBJ display profile25 changed.");
                if(ordinaryDisplay)rom[at+5]=25;
            }
            var maps=new List<int>();
            if(AcceptedDirectBossPlacements.SandshipOrdinary(c)==0x6D)maps.Add(340);
            maps.AddRange(Maps.Where(m=>Has(c,m)));
            if(Jehk(c))maps.Add(72);
            if(AcceptedNativeDoomArena.Boss(c)==0x6D)maps.Add(407);
            maps.AddRange(new[]{488,489}.Where(m=>NativeSlimeArenaRendering.Has(c,m)&&NativeSlimeArenaRendering.Species(c,m)==0x6D));
            AcceptedSandshipHydraFrame.InstallForMaps(rom,c,maps.ToArray());
            foreach(var leaf in AcceptedSandshipHydraFrame.Leaves)c.workingData.setInt("AcceptedHydraFrameLeaf"+leaf.Key,leaf.Value);
        }
    }
}
