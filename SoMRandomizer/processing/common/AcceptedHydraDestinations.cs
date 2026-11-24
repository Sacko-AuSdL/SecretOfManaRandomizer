using System;
using System.Linq;
using System.Collections.Generic;
using Slot=SoMRandomizer.processing.common.VanillaBossMaps.VanillaBossMap;
namespace SoMRandomizer.processing.common
{
    // Full manual Fix3 Stage B acceptance: native Watermelon and Snow Dragon.
    // No event, flag, door, collision, AI or reward ownership changes.
    public static class AcceptedHydraDestinations
    {
        static string Key(int map){return "AcceptedDirectHydra"+map;}
        public static bool Supports(int map){return map==238||map==230;}
        public static bool Has(RandoContext c,int map){return Supports(map)&&c.workingData.hasSetting(Key(map))&&c.workingData.getBool(Key(map));}
        public static bool Any(RandoContext c){return Has(c,238)||Has(c,230)||AcceptedNativeDoomArena.Boss(c)==0x6D||new[]{488,489}.Any(m=>NativeSlimeArenaRendering.Has(c,m)&&NativeSlimeArenaRendering.Species(c,m)==0x6D);}
        internal static void Prepare(RandoContext c,IDictionary<Slot,byte> assignments)
        { foreach(var slot in assignments.Keys.Where(s=>Supports(s.originalMapNum)))c.workingData.setBool(Key(slot.originalMapNum),assignments[slot]==0x6D); }
        internal static void Apply(byte[] original,byte[] rom,RandoContext c)
        {
            if(!Any(c))return;
            foreach(int map in new[]{230,238}.Where(m=>Has(c,m))){
                BossArenaGeometry.RequireNativeBoundaries(original,rom,map,map+1,false);
                if(c.generatedMaps.ContainsKey(map))throw new InvalidOperationException("Accepted Hydra destination redirected.");
                int at=VanillaMapUtil.getObjectOffset(rom,map);
                int native=VanillaMapUtil.getObjectOffset(original,map);
                if(!Enumerable.Range(0,8).All(i=>i==5?(rom[at+i]==original[native+i]||rom[at+i]==25):rom[at+i]==original[native+i])
                    ||VanillaMapUtil.getMapPieceReference(rom,map).fgPieces.Count!=0)
                    throw new InvalidOperationException("Accepted Hydra native display contract changed.");
                var target=VanillaMapUtil.getObjects(rom,map).Single();
                var source=VanillaBossMaps.HYDRA;
                var actor=VanillaMapUtil.getObjects(original,source.originalMapNum)[source.originalObjNum];
                actor.setXpos((byte)(map==238?13:12));actor.setYpos((byte)(map==238?11:16));
                actor.setEvent(target.getEvent());actor.setEventVisFlag(target.getEventVisFlag());
                actor.setEventVisMinimum(target.getEventVisMinimum());actor.setEventVisMaximum(target.getEventVisMaximum());
                actor.setLayer2Collision(target.getLayer2Collision());VanillaMapUtil.putObject(rom,actor,map,0);
                if(!rom.Skip(0x80100+25*9).Take(9).SequenceEqual(new byte[]{0,0x15,0,0,0x15,0x10,0x7D,0,0}))
                    throw new InvalidOperationException("Normal OBJ display profile25 changed.");
                rom[at+5]=25;
            }
            var maps=new List<int>();
            if(AcceptedDirectBossPlacements.SandshipOrdinary(c)==0x6D)maps.Add(340);
            maps.AddRange(new[]{230,238}.Where(m=>Has(c,m)));
            if(AcceptedNativeDoomArena.Boss(c)==0x6D)maps.Add(407);
            maps.AddRange(new[]{488,489}.Where(m=>NativeSlimeArenaRendering.Has(c,m)&&NativeSlimeArenaRendering.Species(c,m)==0x6D));
            AcceptedSandshipHydraFrame.InstallForMaps(rom,c,maps.ToArray());
            foreach(var leaf in AcceptedSandshipHydraFrame.Leaves)c.workingData.setInt("AcceptedHydraFrameLeaf"+leaf.Key,leaf.Value);
        }
    }
}
