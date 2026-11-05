using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common.structure;
namespace SoMRandomizer.processing.common
{
    /// <summary>Runtime-accepted destination bindings, applied after native-object writers.</summary>
    public sealed class AcceptedDirectBossPlacements : RandoProcessor
    {
        public const string BOREAL_ICE="AcceptedDirectBorealIce";
        public static bool HasBorealIce(RandoContext c){return c.workingData.hasSetting(BOREAL_ICE)&&c.workingData.getBool(BOREAL_ICE);}
        public static bool UsesLateActor(RandoContext c,int map){return map==361&&HasBorealIce(c);}
        internal static void Prepare(RandoContext c,IDictionary<VanillaBossMaps.VanillaBossMap,byte> assignments)
        {
            bool selected=assignments[VanillaBossMaps.TRIPLE_TONPOLE]==SomVanillaValues.BOSSID_BOREAL;
            if(selected&&assignments.Values.Count(b=>b==SomVanillaValues.BOSSID_BOREAL)!=1)
                throw new InvalidOperationException("Direct Ice Boreal requires exclusive global burrow coordinates.");
            c.workingData.setBool(BOREAL_ICE,selected);
        }
        protected override string getName(){return "Accepted direct Boreal Ice binding";}
        protected override bool process(byte[] original,byte[] output,string seed,RandoSettings settings,RandoContext c)
        {
            if(HasBorealIce(c))ApplyBorealIce(original,output,c);
            return true;
        }
        static void Require(bool value,string why){if(!value)throw new InvalidOperationException(why);}
        static void Word(byte[] r,int at,int v){r[at]=(byte)v;r[at+1]=(byte)(v>>8);}
        static void ApplyBorealIce(byte[] original,byte[] output,RandoContext c)
        {
            const int map=361;
            Require(!c.generatedMaps.ContainsKey(map) && !c.replacementDoors.ContainsKey(0x2C2),"Ice direct scene is already owned.");
            BossArenaGeometry.RequireNativeDestination(original,output,map);
            var objects=VanillaMapUtil.getObjects(output,map);
            Require(objects.Count==3 && objects[0].getSpecies()==0x71 && objects[0].getEvent()==0x66A
                && objects[0].getEventVisFlag()==0x25 && objects[0].getEventVisMinimum()==0 && objects[0].getEventVisMaximum()==0,
                "Ice native actor contract changed.");
            Require(objects.Skip(1).All(a=>a.getEventVisFlag()==0 && a.getEventVisMinimum()==15 && a.getEventVisMaximum()==15),"Extra Ice actors must remain hidden.");
            var points=new[]{new DirectBossSpawn(10,14),new DirectBossSpawn(14,14),new DirectBossSpawn(12,17),
                new DirectBossSpawn(8,16),new DirectBossSpawn(16,16)};
            var floor=new DirectBossFloor(output,map,new Dictionary<byte,byte>(),4);
            foreach(var p in points.Concat(new[]{new DirectBossSpawn(11,16)}))floor.RequirePocket(p.X,p.Y,1,0,255);
            floor.RequireConnected(11,19,points,0,255);
            var words=Enumerable.Range(0,12).SelectMany(i=>new[]{0x24A33+4*i,0x24A35+4*i})
                .Concat(new[]{0x2464B,0x2464D,0x2464F,0x24651});
            foreach(int at in words)Require(output.Skip(at).Take(2).SequenceEqual(original.Skip(at).Take(2)),"Boreal coordinates already owned.");
            var actor=VanillaMapUtil.getObjects(original,79).Single();
            Require(actor.getSpecies()==0x68 && actor.getEvent()==0x381 && actor.getSpawnPriority(),"Native Boreal actor contract changed.");
            Require(actor.getLayer2Collision()==objects[0].getLayer2Collision(),"Ice collision layer changed.");
            actor.setXpos(11);actor.setYpos(16);CopyDestination(actor,objects[0]);
            for(int i=0;i<12;i++){Word(output,0x24A33+4*i,points[i%3].X*16);Word(output,0x24A35+4*i,points[i%3].Y*16);}
            // Preserve the accepted interleaved native coordinate table and
            // native secondary-helper indexing quirk; no Brambler AI patch.
            Word(output,0x2464B,8*16);Word(output,0x2464D,16*16);
            Word(output,0x2464F,16*16);Word(output,0x24651,16*16);
            VanillaMapUtil.putObject(output,actor,map,0);
        }
        static void CopyDestination(MapObject actor,MapObject destination)
        {
            actor.setEvent(destination.getEvent());actor.setEventVisFlag(destination.getEventVisFlag());
            actor.setEventVisMinimum(destination.getEventVisMinimum());actor.setEventVisMaximum(destination.getEventVisMaximum());
        }
    }
}
