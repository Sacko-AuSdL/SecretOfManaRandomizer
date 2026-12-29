using System;
using SoMRandomizer.util;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common.structure;

namespace SoMRandomizer.processing.common
{
    /// <summary>Accepted destination-arena bindings. No general direct-placement admission.</summary>
    public sealed class AcceptedDirectBossPlacements : RandoProcessor
    {
        public static readonly byte[] SandshipOrdinaryBosses={0x5C,0x62,0x6D,0x78};
        const string SANDSHIP_ORDINARY="AcceptedDirectSandshipOrdinary";
        public static int SandshipOrdinary(RandoContext c){return c.workingData.hasSetting(SANDSHIP_ORDINARY)?c.workingData.getInt(SANDSHIP_ORDINARY):-1;}
        public static bool HasSandshipOrdinary(RandoContext c){return SandshipOrdinary(c)>=0;}
        public const string SHADOW_SHIP="AcceptedDirectSandshipShadows";
        public static bool HasSandshipShadows(RandoContext c){return c.workingData.hasSetting(SHADOW_SHIP)&&c.workingData.getBool(SHADOW_SHIP);}
        public const string BLUE_FROST = "AcceptedDirectBlueFrost";
        public static byte FrostDragon(RandoContext c) { return c.workingData.hasSetting("AcceptedDirectFrostDragon") ? (byte)c.workingData.getInt("AcceptedDirectFrostDragon") : (byte)0x77; }
        public static bool HasBlueFrost(RandoContext c) { return c.workingData.hasSetting(BLUE_FROST) && c.workingData.getBool(BLUE_FROST); }
        public const string SPIKEY_UNDINE = "AcceptedDirectSpikeyUndine";
        const string ICE_SINGLE="EquivalentDirectIceSingle";
        public static int IceSingle(RandoContext c){return c.workingData.hasSetting(ICE_SINGLE)?c.workingData.getInt(ICE_SINGLE):-1;}
        public static bool HasIceSingle(RandoContext c){return IceSingle(c)>=0;}
        public const string BOREAL_ICE = "AcceptedDirectBorealIce";
        public static bool HasBorealIce(RandoContext c) { return c.workingData.hasSetting(BOREAL_ICE) && c.workingData.getBool(BOREAL_ICE); }
        public const string SPRING_UNDINE = "AcceptedDirectSpringUndine", SNOW_SANDSHIP = "AcceptedDirectSnowSandship";
        public static bool HasSpring(RandoContext c) { return c.workingData.hasSetting(SPRING_UNDINE) && c.workingData.getBool(SPRING_UNDINE); }
        public static bool HasSnow(RandoContext c) { return c.workingData.hasSetting(SNOW_SANDSHIP) && c.workingData.getBool(SNOW_SANDSHIP); }
        public static bool UsesLateActor(RandoContext c,int map) { return NativeBlackSlimePlacements.Has(c,map) || NativeAdditionalLandingPlacements.Has(c,map) || AcceptedBlueSpikePlacements.Has(c,map) || NativeAdditionalBurrowPlacements.Has(c,map) || map==407 && AcceptedNativeDoomArena.Has(c) || AcceptedHydraDestinations.Has(c,map) || NativeSlimeArenaRendering.Has(c,map) || map==277 && (HasSpikey(c)||HasSpring(c)||UndineTropicalloPrototype.Has(c)) || map==340 && (HasSnow(c)||HasSandshipOrdinary(c)) || map==364 && HasBlueFrost(c) || map==361 && (HasBorealIce(c)||HasIceSingle(c)) || map==72 && AcceptedJehkFix3.Has(c); }
        public static readonly int[] BeakX={0x1CE398,0x1CE3D0,0x1CE3D4,0x1CE3A0,0x1CE3A4,0x1CE3A8,0x1CE3AC,0x1CE3B0,0x1CE3B4,0x2E4F5,0x2E51E};
        public static readonly int[] BeakY={0x1CE39A,0x1CE3D2,0x1CE3D6,0x1CE3A2,0x1CE3A6,0x1CE3AA,0x1CE3AE,0x1CE3B2,0x1CE3B6,0x2E4FA,0x2E523};
        // Accepted Fix2: same eleven native operands, including lower-left (17,12).
        public static readonly DirectBossSpawn[] BeakLandings={
            new DirectBossSpawn(18,10),new DirectBossSpawn(16,8),new DirectBossSpawn(20,10),
            new DirectBossSpawn(17,9),new DirectBossSpawn(17,12),new DirectBossSpawn(20,10),
            new DirectBossSpawn(18,11),new DirectBossSpawn(19,12),new DirectBossSpawn(19,14),
            new DirectBossSpawn(16,8),new DirectBossSpawn(20,10)};
        public const int SANDSHIP_MAP = 340, GAP = 0x88FF0, FIRST_OBJECTS = 0x89000, EXTRA_BYTES = 16;
        public static readonly DirectBossSpawn[] TripleSpawns = {
            new DirectBossSpawn(12,16),new DirectBossSpawn(24,16),new DirectBossSpawn(18,12) };
        public static bool HasSpikey(RandoContext c)
        { return c.workingData.hasSetting(SPIKEY_UNDINE) && c.workingData.getBool(SPIKEY_UNDINE); }
        internal static void Prepare(RandoContext c,IDictionary<VanillaBossMaps.VanillaBossMap,byte> assignments)
        {
            NativeBlackSlimePlacements.Prepare(c,assignments);
            NativeAdditionalLandingPlacements.Prepare(c,assignments);
            AcceptedBlueSpikePlacements.Prepare(c,assignments);
            NativeAdditionalBurrowPlacements.Prepare(c,assignments);
            UndineTropicalloPrototype.Prepare(c,assignments);
            NativeTrioPlacements.Prepare(c,assignments);
            NativeSlimeArenaRendering.Prepare(c,assignments);
            AcceptedNativeDoomArena.Prepare(c,assignments);
            AcceptedHydraDestinations.Prepare(c,assignments);
            byte ship=assignments[VanillaBossMaps.MECHRIDER1];
            c.workingData.setBool(SHADOW_SHIP,ship==0x81);
            c.workingData.setInt(SANDSHIP_ORDINARY,SandshipOrdinaryBosses.Contains(ship)?ship:-1);
            byte ice=assignments[VanillaBossMaps.TRIPLE_TONPOLE];
            c.workingData.setInt(ICE_SINGLE,ice==0x73||ice==0x75||ice==0x77||ice==0x79||ice==0x6E||ice==0x76||ice==0x6B?ice:-1);
            if(ice==0x76 && assignments.Values.Count(b=>b==0x76)!=1)throw new InvalidOperationException("Direct Ice Axe Beak requires exclusive landing operands.");
            bool borealIce=assignments[VanillaBossMaps.TRIPLE_TONPOLE]==SomVanillaValues.BOSSID_BOREAL;
            if(borealIce && assignments.Values.Count(b=>b==SomVanillaValues.BOSSID_BOREAL)!=1)
                throw new InvalidOperationException("Direct Ice Boreal requires exclusive global burrow coordinates.");
            c.workingData.setBool(BOREAL_ICE,borealIce);
            byte frost=assignments[VanillaBossMaps.FROSTGIGAS];
            c.workingData.setInt("AcceptedDirectFrostDragon",frost);
            c.workingData.setBool(BLUE_FROST,frost==0x73||frost==0x75||frost==0x77);
            bool spikey=assignments[VanillaBossMaps.TONPOLE]==SomVanillaValues.BOSSID_SPIKEY;
            if(spikey && assignments.Values.Count(b=>b==SomVanillaValues.BOSSID_SPIKEY)!=1)
                throw new InvalidOperationException("Direct Undine Spikey requires exclusive global landing coordinates.");
            c.workingData.setBool(SPIKEY_UNDINE,spikey);
            if(assignments[VanillaBossMaps.DOPPELGANGERS]==SomVanillaValues.BOSSID_SPIKEY && assignments.Values.Count(b=>b==SomVanillaValues.BOSSID_SPIKEY)!=1)
                throw new InvalidOperationException("Direct Jehk Spikey requires exclusive global landing coordinates.");
            bool spring=assignments[VanillaBossMaps.TONPOLE]==0x5D;
            if(spring && assignments.Values.Count(b=>b==0x5D)!=1)
                throw new InvalidOperationException("Direct Undine Spring Beak requires exclusive global landing coordinates.");
            if(assignments[VanillaBossMaps.DOPPELGANGERS]==0x5D && assignments.Values.Count(b=>b==0x5D)!=1)
                throw new InvalidOperationException("Direct Jehk Spring Beak requires exclusive global landing coordinates.");
            c.workingData.setBool(SPRING_UNDINE,spring);
            c.workingData.setBool(SNOW_SANDSHIP,assignments[VanillaBossMaps.MECHRIDER1]==0x73);
        }
        protected override string getName() { return "Accepted direct Sandship Triple / Undine Spikey bindings"; }
        protected override bool process(byte[] original,byte[] output,string seed,RandoSettings settings,RandoContext c)
        {
            // Deliberately LAST among native-object writers. EnemySwaps and
            // NoEnemies use original native spans; moving these objects earlier
            // would cause their writes to address different records.
            if(c.doppelgangerExpansion!=null && c.doppelgangerExpansion.JehkBoss==SomVanillaValues.BOSSID_SPIKEY) ApplyJehkSpikey(original,output,c);
            AcceptedJehkFix3.Apply(original,output,c);
            AcceptedNativeDoomArena.Apply(original,output,c);
            AcceptedHydraDestinations.Apply(original,output,c);
            if(HasIceSingle(c)) ApplyIceSingle(original,output,c);
            if(HasBorealIce(c)) ApplyBorealIce(original,output,c);
            UndineTropicalloPrototype.Apply(original,output,c);
            if(HasSpikey(c)) ApplySpikey(original,output,c);
            if(HasSpring(c)) ApplySpring(original,output,c);
            if(HasSnow(c)) ApplySnow(original,output,c);
            if(HasSandshipOrdinary(c)) ApplySandshipOrdinary(original,output,c);
            if(HasBlueFrost(c)) ApplyBlueFrost(original,output,c);
            if(TripleTonpoleBossArenaRedirect.isDirectSandship(c)) ApplySandship(original,output,c);
            NativeAdditionalLandingPlacements.Apply(original,output,c);
            AcceptedBlueSpikePlacements.Apply(original,output,c);
            NativeAdditionalBurrowPlacements.Apply(original,output,c);
            NativeBlackSlimePlacements.Apply(original,output,c);
            NativeSlimeArenaRendering.Apply(original,output,c);
            NativeBlackSlimePlacements.InstallFinish(output,c);
            if(HasSandshipShadows(c)) AcceptedSandshipDoppelgangers.Apply(output,c);
            NativeDoomTrio.Apply(output,settings,c);
            NativeTrioPlacements.Apply(original,output,settings,c);
            NativeReptilePlacements.Apply(original,output,c);
            c.bossCoordinateOwners.Install(output,c);
            NativeWallArenaPlacements.InstallRepeatedFaceThresholds(output,c);
            ApplyReplacementDisplayProfiles(original,output,c);
            return true;
        }
        internal static bool UsesOrdinaryBossDisplay(byte boss)
        {
            return !NativeSlimeArenaRendering.IsBg2Boss(boss)
                && boss!=SomVanillaValues.BOSSID_WALLFACE && boss!=SomVanillaValues.BOSSID_DOOMSWALL
                && boss!=SomVanillaValues.BOSSID_LIMESLIME && boss!=SomVanillaValues.BOSSID_DREADSLIME;
        }

        static void ApplyReplacementDisplayProfiles(byte[] original,byte[] rom,RandoContext context)
        {
            if(context.bossEncounters==null)return;
            var canvasRooms=new[]{VanillaBossMaps.WALLFACE,VanillaBossMaps.SNOWDRAGON,VanillaBossMaps.REDDRAGON,
                VanillaBossMaps.BLUEDRAGON,VanillaBossMaps.AEGRTOJNFSDGHOPALNIAPLEIAN,VanillaBossMaps.DARKLICH};
            foreach(var slot in canvasRooms)
            {
                var encounter=context.bossEncounters.Bindings.Single(b=>b.DestinationMap==slot.originalMapNum);
                if(encounter.PhysicalMap!=slot.originalMapNum || encounter.SelectedEncounter==slot.getOriginalBossId(original)
                    || !UsesOrdinaryBossDisplay(encounter.SelectedEncounter))continue;

                // These six native Mode 1 combat rooms use BG2 as the boss canvas.
                // Match the native header/profile after every arena adapter has run.
                // Imported scenes, Mode 7 replacements and scripted lead-ins (including
                // Thanatos's map 245) retain their own display state.
                int header=VanillaMapUtil.getObjectOffset(rom,slot.originalMapNum);
                if((rom[header+3]&0xF8)==0xF0 && rom[header+5]==0)
                    rom[header+5]=25;
            }
        }

        static void Require(bool value,string why) { if(!value) throw new InvalidOperationException(why); }
        static void Word(byte[] r,int at,int v) { r[at]=(byte)v;r[at+1]=(byte)(v>>8); }
        static void ApplyJehkSpikey(byte[] original,byte[] r,RandoContext c) {
            Require(c.doppelgangerExpansion.DirectJehk,"Jehk Spikey must preserve destination geometry.");
            int[] xs={0x2DCBA,0x2DCCD,0x2DCE0},ys={0x2DCBF,0x2DCD2,0x2DCE5};
            // Exact three positions from the accepted Stage A diagnostic.
            int[] x={14,14,13},y={16,12,9};
            // These accepted native landings cross mixed 00/04/4A collision
            // tiles and areas with no foreground piece (native cache tile 0).
            // Do not impose the Gigas-only uniform 4A/FG-present predicate.
            Require(r.Skip(VanillaMapUtil.getObjectOffset(r,72)).Take(8).SequenceEqual(original.Skip(VanillaMapUtil.getObjectOffset(original,72)).Take(8)),"Jehk native header changed.");
            for(int i=0;i<3;i++){
                Require(r.Skip(xs[i]).Take(2).SequenceEqual(original.Skip(xs[i]).Take(2)) && r.Skip(ys[i]).Take(2).SequenceEqual(original.Skip(ys[i]).Take(2)),"Jehk cat landing operands already owned.");
                Word(r,xs[i],x[i]*16);Word(r,ys[i],y[i]*16);
            }
        }
    public static readonly int[] IceAxeX={0x1CE39C,0x1CE3D8,0x1CE3DC,0x1CE3B8,0x1CE3BC,0x1CE3C0,0x1CE3C4,0x1CE3C8,0x1CE3CC,0x2E553,0x2E579};
    public static readonly int[] IceAxeY={0x1CE39E,0x1CE3DA,0x1CE3DE,0x1CE3BA,0x1CE3BE,0x1CE3C2,0x1CE3C6,0x1CE3CA,0x1CE3CE,0x2E558,0x2E57E};
 static readonly DirectBossSpawn[] IceAxe={new DirectBossSpawn(11,15),new DirectBossSpawn(8,15),new DirectBossSpawn(15,15),new DirectBossSpawn(8,14),new DirectBossSpawn(15,14),new DirectBossSpawn(9,16),new DirectBossSpawn(14,16),new DirectBossSpawn(10,18),new DirectBossSpawn(13,18),new DirectBossSpawn(8,15),new DirectBossSpawn(15,15)};
 static void ApplyIceSingle(byte[] original,byte[] r,RandoContext c){
  byte boss=(byte)IceSingle(c);bool dragon=boss==0x73||boss==0x75||boss==0x77;bool bg2=dragon||boss==0x79||boss==0x6E;Require(bg2||boss==0x76||boss==0x6B,"Unknown accepted Ice recipe.");
  BossArenaGeometry.RequireNativeBoundaries(c.originalRom,r,361,362,false);Require(!c.generatedMaps.ContainsKey(361)&&!c.replacementDoors.ContainsKey(0x2C2),"Ice arena redirected.");
  var objects=VanillaMapUtil.getObjects(r,361);var target=objects[0];Require(target.getSpecies()==0x71&&target.getEvent()==0x66A,"Native Ice control contract changed.");
  Require(objects.Skip(1).All(a=>a.getEventVisFlag()==0&&a.getEventVisMinimum()==15),"Extra Ice actors not hidden.");
  var floor=new DirectBossFloor(r,361,new Dictionary<byte,byte>(),4);
  var points=bg2?new[]{new DirectBossSpawn(11,14)}:boss==0x6B?NativeArenaLandings.Targets(361,boss):IceAxe;
  foreach(var p in points)floor.RequirePocket(p.X,p.Y,bg2?2:1,0,255);floor.RequireConnected(11,19,points,0,255);
  if(boss==0x76){
   foreach(var from in points)foreach(var to in points)for(int i=0;i<=128;i++){double x=from.X+(to.X-from.X)*i/128.0,y=from.Y+(to.Y-from.Y)*i/128.0;foreach(int xx in new[]{(int)Math.Floor(x),(int)Math.Ceiling(x)})foreach(int yy in new[]{(int)Math.Floor(y),(int)Math.Ceiling(y)})floor.RequirePocket(xx,yy,0,0,255);}
   foreach(int at in IceAxeX.Concat(IceAxeY))Require(r.Skip(at).Take(2).SequenceEqual(c.originalRom.Skip(at).Take(2)),"Axe coordinate owner conflict.");
   for(int i=0;i<IceAxe.Length;i++){Word(r,IceAxeX[i],IceAxe[i].X*16);Word(r,IceAxeY[i],IceAxe[i].Y*16);}
  }else if(bg2){int at=VanillaMapUtil.getObjectOffset(r,361);r[at+4]=(byte)((r[at+4]&0xC0)|0x2E);r[at+5]=0;}
  var source=VanillaBossMaps.BY_VANILLA_BOSS_ID[boss];var actor=VanillaMapUtil.getObjects(c.originalRom,source.originalMapNum)[source.originalObjNum];
  Require(actor.getSpecies()==boss&&actor.getSpawnPriority(),"Native source actor mismatch.");actor.setXpos(points[0].X);actor.setYpos(points[0].Y);actor.setEvent(target.getEvent());actor.setEventVisFlag(target.getEventVisFlag());actor.setEventVisMinimum(target.getEventVisMinimum());actor.setEventVisMaximum(target.getEventVisMaximum());actor.setLayer2Collision(target.getLayer2Collision());VanillaMapUtil.putObject(r,actor,361,0);
 }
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
        static void ApplySpikey(byte[] original,byte[] output,RandoContext c)
        {
            BossArenaGeometry.RequireNativeDestination(original,output,277,new Dictionary<byte,byte>{{0xA9,0xA0}});
            var jumps=new DirectBossJumpPositions(new[]{new DirectBossSpawn(18,10),new DirectBossSpawn(16,8),new DirectBossSpawn(20,10)},new[]{0x2DCB7,0x2DCCA,0x2DCDD},1);
            BossArenaGeometry.RequireEvent(c,0x232,new byte[]{0x42,0xA0,0,0x17,4,0});
            BossArenaGeometry.RequireEvent(c,0x233,new byte[]{0x25,SoMRandomizer.processing.openworld.OpenWorldBossOrbRewards.GetDestinationFamily(c,0x233,0),0x27,0x84,0x29,0xA0,0x0A,0x17,0x0B,0});
            var control=VanillaMapUtil.getObjects(output,277);
            Require(control.Count==1 && control[0].getSpecies()==0x71 && control[0].getEvent()==0x233,
                "Undine native actor is already owned.");
            var floor=new DirectBossFloor(output,277,new Dictionary<byte,byte>{{0xA0,0}});
            jumps.RequireGeometry(floor,16,17,0x4A,0);
            var actor=VanillaMapUtil.getObjects(original,310).Single();
            Require(actor.getSpecies()==0x5B && actor.getEvent()==0x1E2 && actor.getSpawnPriority(),"Native Spikey actor contract changed.");
            actor.setXpos(18);actor.setYpos(10);CopyDestination(actor,control[0]);
            Require(actor.getLayer2Collision()==control[0].getLayer2Collision(),"Undine collision layer changed.");
            jumps.ApplyCoordinates(original,output);
            VanillaMapUtil.putObject(output,actor,277,0);
        }
        static void ApplySandshipOrdinary(byte[] original,byte[] output,RandoContext c)
        {
            const int map=340;byte boss=(byte)SandshipOrdinary(c);
            Require(SandshipOrdinaryBosses.Contains(boss),"Unaccepted ordinary Sandship boss.");
            Require(!c.generatedMaps.ContainsKey(map)&&!c.replacementDoors.ContainsKey(0x193),"Sandship destination is already redirected.");
            BossArenaGeometry.RequireNativeBoundaries(original,output,map,map+1,false);
            int at=VanillaMapUtil.getObjectOffset(output,map);
            Require(output.Skip(at).Take(8).SequenceEqual(original.Skip(VanillaMapUtil.getObjectOffset(original,map)).Take(8)),"Native Sandship header changed.");
            var target=VanillaMapUtil.getObjects(output,map).Single();
            Require(target.getSpecies()==0x60&&target.getEvent()==0x2A1&&target.getEventVisFlag()==0x28&&target.getEventVisMinimum()==14&&target.getEventVisMaximum()==14,"Sandship native completion contract changed.");
            var source=VanillaBossMaps.BY_VANILLA_BOSS_ID[boss];
            var actor=VanillaMapUtil.getObjects(original,source.originalMapNum)[source.originalObjNum];
            Require(actor.getSpecies()==boss&&actor.getSpawnPriority(),"Native Sandship replacement actor changed.");
            byte y=(byte)((boss==0x5C||boss==0x6D)?15:12);var floor=new DirectBossFloor(output,map,new Dictionary<byte,byte>{{0x28,14}},0x17);
            var points=(boss==0x5C||boss==0x6D)?new[]{new DirectBossSpawn(14,y),new DirectBossSpawn(18,y),new DirectBossSpawn(22,y)}:new[]{new DirectBossSpawn(18,y)};
            foreach(var point in points)floor.RequirePocket(point.X,point.Y,2,0,255);
            floor.RequireConnected(16,20,points,0,255);
            actor.setXpos(18);actor.setYpos(y);CopyDestination(actor,target);actor.setLayer2Collision(target.getLayer2Collision());
            // Exact accepted Stage A/B actor recipe. No new map, AI operand,
            // rendering hook, reward event, inventory change or RNG consumption.
            VanillaMapUtil.putObject(output,actor,map,0);
            if(boss==0x6D && !AcceptedHydraDestinations.Any(c)) AcceptedSandshipHydraFrame.Install(output,c);
        }
        static void ApplySnow(byte[] original,byte[] output,RandoContext c)
        {
            Require(!c.generatedMaps.ContainsKey(340) && !c.replacementDoors.ContainsKey(0x193),"Sandship direct scene is already owned.");
            var control=VanillaMapUtil.getObjects(output,340);
            Require(control.Count==1 && control[0].getSpecies()==0x60 && control[0].getEvent()==0x2A1,"Sandship native actor is already owned.");
            var floor=new DirectBossFloor(output,340,new Dictionary<byte,byte>{{0x28,14}},0x17);
            floor.RequirePocket(18,12,2,0,255);floor.RequireConnected(16,20,new[]{new DirectBossSpawn(18,12)},0,255);
            int at=VanillaMapUtil.getObjectOffset(output,340);
            Require(output[at+4]==0x21 && output[at+5]==6,"Sandship display contract changed.");
            var actor=VanillaMapUtil.getObjects(original,230).Single();
            Require(actor.getSpecies()==0x73 && actor.getLayer2Collision()==control[0].getLayer2Collision(),"Native dragon actor contract changed.");
            actor.setXpos(18);actor.setYpos(12);CopyDestination(actor,control[0]);
            // Fix1: dragon owns BG2 scrolling. Fix2: native unmosaicked display without ship half-add.
            output[at+4]=0x2E;output[at+5]=0;
            VanillaMapUtil.putObject(output,actor,340,0);
        }
        static void ApplyBlueFrost(byte[] original,byte[] output,RandoContext c)
        {
            const int map=364;
            Require(!c.generatedMaps.ContainsKey(map) && !c.replacementDoors.ContainsKey(0x2CA),"Frost destination is already owned.");
            BossArenaGeometry.RequireNativeBoundaries(original,output,map,map+1,false);
            var target=VanillaMapUtil.getObjects(output,map).Single();
            Require(target.getSpecies()==0x5E && target.getEvent()==0x66D,"Frost native actor contract changed.");
            var floor=new DirectBossFloor(output,map,new Dictionary<byte,byte>{{target.getEventVisFlag(),target.getEventVisMinimum()}},4);
            floor.RequirePocket(10,14,2,0,255);floor.RequireConnected(10,20,new[]{new DirectBossSpawn(10,14)},0,255);
            int at=VanillaMapUtil.getObjectOffset(output,map);
            Require((output[at+4]&63)==0x20 && output[at+5]==2,"Frost display profile is already owned.");
            byte boss=FrostDragon(c);var source=VanillaBossMaps.BY_VANILLA_BOSS_ID[boss];
            var actor=VanillaMapUtil.getObjects(original,source.originalMapNum)[source.originalObjNum];
            Require(actor.getSpecies()==boss,"Native dragon actor changed.");
            actor.setXpos(10);actor.setYpos(14);CopyDestination(actor,target);actor.setLayer2Collision(target.getLayer2Collision());
            // Exact manually accepted Round1 recipe. No shared AI operands,
            // sprite data, new arena allocation or RNG. Background caveat retained.
            output[at+4]=(byte)((output[at+4]&0xC0)|0x2E);output[at+5]=0;
            VanillaMapUtil.putObject(output,actor,map,0);
        }
        static void CopyDestination(MapObject actor,MapObject destination)
        {
            actor.setEvent(destination.getEvent());actor.setEventVisFlag(destination.getEventVisFlag());
            actor.setEventVisMinimum(destination.getEventVisMinimum());actor.setEventVisMaximum(destination.getEventVisMaximum());
        }
        static void ApplySpring(byte[] original,byte[] output,RandoContext c)
        {
            Require(!c.generatedMaps.ContainsKey(277) && !c.replacementDoors.ContainsKey(0x144),"Undine direct arena is already owned.");
            BossArenaGeometry.RequireEvent(c,0x232,new byte[]{0x42,0xA0,0,0x17,4,0});
            BossArenaGeometry.RequireEvent(c,0x233,new byte[]{0x25,SoMRandomizer.processing.openworld.OpenWorldBossOrbRewards.GetDestinationFamily(c,0x233,0),0x27,0x84,0x29,0xA0,0x0A,0x17,0x0B,0});
            var control=VanillaMapUtil.getObjects(output,277);
            Require(control.Count==1 && control[0].getSpecies()==0x71 && control[0].getEvent()==0x233,"Undine native actor is already owned.");
            var floor=new DirectBossFloor(output,277,new Dictionary<byte,byte>{{0xA0,0}});
            foreach(var point in BeakLandings) floor.RequirePocket(point.X,point.Y,1,0x4A,0);
            floor.RequireConnected(16,17,BeakLandings,0x4A,0);
            foreach(var from in BeakLandings)foreach(var to in BeakLandings)for(int i=0;i<=128;i++)
            {
                double x=from.X+(to.X-from.X)*i/128.0,y=from.Y+(to.Y-from.Y)*i/128.0;
                foreach(int tx in new[]{(int)Math.Floor(x),(int)Math.Ceiling(x)})foreach(int ty in new[]{(int)Math.Floor(y),(int)Math.Ceiling(y)})
                    floor.RequirePocket(tx,ty,0,0x4A,0);
            }
            foreach(int at in BeakX.Concat(BeakY))
                Require(output.Skip(at).Take(2).SequenceEqual(original.Skip(at).Take(2)),"Spring Beak coordinates already owned.");
            foreach(int at in new[]{0x2E4F2,0x2E51B})
                Require(output.Skip(at).Take(3).SequenceEqual(new byte[]{0x11,0x2B,0}) && output.Skip(at+5).Take(3).SequenceEqual(new byte[]{0x11,0x32,0}),"Native Beak setter contract changed.");
            var actor=VanillaMapUtil.getObjects(original,60).Single();
            Require(actor.getSpecies()==0x5D && actor.getLayer2Collision()==control[0].getLayer2Collision(),"Native Beak actor contract changed.");
            actor.setXpos(18);actor.setYpos(10);CopyDestination(actor,control[0]);
            for(int i=0;i<BeakX.Length;i++){Word(output,BeakX[i],BeakLandings[i].X*16);Word(output,BeakY[i],BeakLandings[i].Y*16);}
            VanillaMapUtil.putObject(output,actor,277,0);
        }
        static void ApplySandship(byte[] original,byte[] output,RandoContext c)
        {
            Require(!c.generatedMaps.ContainsKey(SANDSHIP_MAP) && !c.replacementDoors.ContainsKey(0x193),
                "Sandship direct arena is already owned.");
            int prior=c.workingData.hasSetting("NativeObjectExpansion_407")?16:0;
            Require(VanillaMapUtil.getObjectOffset(output,0)==FIRST_OBJECTS-prior
                && VanillaMapUtil.getObjectOffset(output,SANDSHIP_MAP)==0x8CFE8-prior
                && VanillaMapUtil.getObjectOffset(output,SANDSHIP_MAP+1)==0x8CFF8-prior,"Native object-prefix boundaries changed.");
            // Doom ends at 088FB5; Nesoberi at 088FC9; Lime/Dread refs and
            // triggers end at 088FEF. Check the FINAL ROM before claiming padding.
            Require(output.Skip(GAP-prior).Take(EXTRA_BYTES).All(b=>b==0xFF),"Sandship object-prefix padding is already owned.");
            for(int map=0;map<=SANDSHIP_MAP+1;map++)
                Require(VanillaMapUtil.getObjectOffset(output,map)==VanillaMapUtil.getObjectOffset(original,map)-prior,
                    "Native object pointer already relocated: "+map);
            var control=VanillaMapUtil.getObjects(output,SANDSHIP_MAP);
            Require(control.Count==1 && control[0].getSpecies()==0x60 && control[0].getEvent()==0x2A1,
                "Sandship native actor is already owned.");
            var floor=new DirectBossFloor(output,SANDSHIP_MAP,new Dictionary<byte,byte>{{0x28,14}},0x17);
            foreach(var p in TripleSpawns) floor.RequirePocket(p.X,p.Y,2,0,255);
            floor.RequireConnected(16,20,TripleSpawns,0,255);
            Require(c.replacementEvents[0x28A].SequenceEqual(new byte[]{0x42,0x28,0xFF,0x12,0xA8,0x30,0xE3,0,0x19,0x93,0x27,4,0}),
                "Final Sandship event binding is missing.");
            int end=VanillaMapUtil.getObjectOffset(output,SANDSHIP_MAP+1);
            NativeBossObjectExpansion.Expand(output,c,340);
            var actors=VanillaMapUtil.getObjects(original,361);
            Require(actors.Count==3,"Native Triple actor contract changed.");
            for(int i=0;i<3;i++)
            {
                var actor=actors[i];Require(actor.getSpecies()==0x71 && actor.getEvent()==0x66A,"Wrong native Triple actor.");
                actor.setXpos(TripleSpawns[i].X);actor.setYpos(TripleSpawns[i].Y);
                actor.setEventVisFlag(TripleTonpoleBossArenaRedirect.COUNT_FLAG);actor.setEventVisMinimum(0);actor.setEventVisMaximum(2);
                actor.setEvent(TripleTonpoleBossArenaRedirect.DEATH_EVENT);
                VanillaMapUtil.putObject(output,actor,SANDSHIP_MAP,i);
            }
        }
    }
    // Manually accepted Hydra/Sandship Fix2. One map/species/owner-scoped
    // selector restores the native BG1 frame for both the body and its shadow.
    // No world coordinates, AI, damage, flags or reward scripts are changed.
    public static class AcceptedSandshipHydraFrame
    {
        public static int Start,End,LeafLength;
        public static readonly int[] Hooks={0x2200D,0x2202D};
        public static bool Owns(int at){return at>=Start&&at<End||Hooks.Any(h=>at>=h&&at<h+5);}
    internal static void Install(byte[] r,RandoContext c)
    { InstallForMaps(r,c,new[]{340}); }
    // Each leaf is the accepted selector with ONLY its map comparison changed.
    // A dispatcher is needed only when more than one accepted map owns Hydra.
    public static readonly Dictionary<int,int> Leaves=new Dictionary<int,int>();
    internal static void InstallForMaps(byte[] r,RandoContext c,int[] maps)
    {
        foreach(int h in Hooks) if(!r.Skip(h).Take(5).SequenceEqual(new byte[]{0xA5,0x8D,0x29,3,0}))
            throw new InvalidOperationException("Hydra screen-frame selector is already owned.");
        Leaves.Clear();
        var b=new List<byte>();var labels=new Dictionary<string,int>();var branches=new List<Tuple<int,string>>();
        Action<byte[]> emit=x=>b.AddRange(x);
        Action<int,string> branch=(op,label)=>{b.Add((byte)op);branches.Add(Tuple.Create(b.Count,label));b.Add(0);};
        emit(new byte[]{8,0xA5,0x8D,0x29,3,0,0xC9,2,0});branch(0xD0,"original");
        emit(new byte[]{0xAF,0xDC,0,0x7E,0xC9,0x54,1});branch(0xD0,"original");
        emit(new byte[]{0xBF,0xE7,1,0x7E,0x29,0xFF,0,0xC9,0x6D,0});branch(0xF0,"fix");
        // Fix1's actual-species test cannot identify the separate native shadow.
        // Require BOTH native shadow routines and a valid physical Hydra owner.
        emit(new byte[]{0xBD,0x8E,0,0xC9,0x1D,0x31});branch(0xD0,"original");
        emit(new byte[]{0xBD,0x90,0,0xC9,0x82,0x31});branch(0xD0,"original");
        emit(new byte[]{0xDA,0xBD,0xB0,0,0xC9,0,0xE6});branch(0x90,"unwind");
        emit(new byte[]{0xC9,0,0xF8});branch(0xB0,"unwind");
        emit(new byte[]{0x89,0xFF,1});branch(0xD0,"unwind");
        emit(new byte[]{0xAA,0xBF,0xE7,1,0x7E,0x29,0xFF,0,0xFA,0xC9,0x6D,0});branch(0xD0,"original");
        labels.Add("fix",b.Count);emit(new byte[]{0x28,0xA9,1,0,0x6B});
        labels.Add("unwind",b.Count);emit(new byte[]{0xFA});
        labels.Add("original",b.Count);emit(new byte[]{0x28,0xA5,0x8D,0x29,3,0,0x6B});
        foreach(var v in branches){int delta=labels[v.Item2]-v.Item1-1;if(delta<-128||delta>127)throw new Exception("Shadow selector branch exceeds native range.");b[v.Item1]=(byte)delta;}
        if(maps.Length==0 || maps.Distinct().Count()!=maps.Length || maps.Any(m=>m!=340&&m!=230&&m!=238&&m!=407&&m!=488&&m!=489&&m!=100&&m!=317&&m!=237&&m!=231&&m!=166&&m!=232&&m!=246&&m!=377&&m!=72))
            throw new InvalidOperationException("Invalid accepted Hydra map ownership.");
        LeafLength=b.Count;Start=c.workingOffset;
        foreach(int map in maps){
            byte[] leaf=b.ToArray();
            var marker=new byte[]{0xAF,0xDC,0,0x7E,0xC9,0x54,1};
            int at=Enumerable.Range(0,leaf.Length-marker.Length+1).Single(i=>leaf.Skip(i).Take(marker.Length).SequenceEqual(marker));
            leaf[at+5]=(byte)map;leaf[at+6]=(byte)(map>>8);
            CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,leaf.Length);
            Leaves.Add(map,c.workingOffset);Array.Copy(leaf,0,r,c.workingOffset,leaf.Length);c.workingOffset+=leaf.Length;
        }
        Start=Leaves[maps[0]];int entry=Start;
        if(maps.Length>1){
            var dispatch=new List<byte>{8,0xAF,0xDC,0,0x7E};
            foreach(int map in maps){int dest=Leaves[map]+0xC00000;dispatch.AddRange(new byte[]{0xC9,(byte)map,(byte)(map>>8),0xD0,5,0x28,0x5C,(byte)dest,(byte)(dest>>8),(byte)(dest>>16)});}
            dispatch.AddRange(new byte[]{0x28,0xA5,0x8D,0x29,3,0,0x6B});
            CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,dispatch.Count);entry=c.workingOffset;
            Array.Copy(dispatch.ToArray(),0,r,entry,dispatch.Count);c.workingOffset+=dispatch.Count;
        }
        End=c.workingOffset;
        int cpu=entry+0xC00000;foreach(int h in Hooks){r[h]=0x22;r[h+1]=(byte)cpu;r[h+2]=(byte)(cpu>>8);r[h+3]=(byte)(cpu>>16);r[h+4]=0xEA;}
    }
    }

    // Exact Round7 accepted native Sandship trio. Selection singleton remains;
    // only this location owns its prefix, completion event and idle dispatcher.
    public static class AcceptedSandshipDoppelgangers
    {
        public static int Start,End,PreviousDispatcher;
        static void Require(bool b,string why){if(!b)throw new InvalidOperationException(why);}
        static int Long(byte[] r,int a){return r[a]|r[a+1]<<8|r[a+2]<<16;}
        static void Word(byte[] r,int a,int v){r[a]=(byte)v;r[a+1]=(byte)(v>>8);}
 public static void Apply(byte[] r,RandoContext c)
 {
  const int gap=0x88FF0,first=0x89000,end=0x8CFF8;
  Require(!c.generatedMaps.ContainsKey(340)&&!c.replacementDoors.ContainsKey(0x193),"Sandship control redirected.");
  int prior=c.workingData.hasSetting("NativeObjectExpansion_407")?16:0;
  Require(VanillaMapUtil.getObjectOffset(r,0)==first-prior&&VanillaMapUtil.getObjectOffset(r,340)==0x8CFE8-prior&&VanillaMapUtil.getObjectOffset(r,341)==end-prior,"Native Sandship allocation differs.");
  Require(r.Skip(gap-prior).Take(16).All(x=>x==255),"Audited native object-prefix gap is occupied.");
  Require(VanillaMapUtil.getObjects(r,340).Single().getSpecies()==0x60,"Sandship control already replaced.");
  BossArenaGeometry.RequireUnusedEvents(c.originalRom,c,0x6D6);
  var floor=new DirectBossFloor(r,340,new Dictionary<byte,byte>{{0x28,14}},0x17);
  var positions=AcceptedDirectBossPlacements.TripleSpawns;
  foreach(var p in positions)floor.RequirePocket(p.X,p.Y,2,0,255);floor.RequireConnected(16,20,positions,0,255);
  for(int map=0;map<=341;map++)Require(VanillaMapUtil.getObjectOffset(r,map)==VanillaMapUtil.getObjectOffset(c.originalRom,map)-prior,"Object pointers already relocated.");
  // The accepted Triple prefix allocation supplies two additional native map
  // records. Only data capacity is reused: no E3 counter or Triple callbacks.
  NativeBossObjectExpansion.Expand(r,c,340);
  var shadows=VanillaMapUtil.getObjects(c.originalRom,72);
  Require(shadows.Count==3,"Native shadow trio missing.");
  for(int i=0;i<3;i++){
   var a=shadows[i];Require(a.getSpecies()==DoppelgangerBossArenaRedirect.SHADOW_SPECIES[i]&&a.getEvent()==0&&a.getSpawnPriority(),"Native shadow actor ordering changed.");
   a.setXpos(positions[i].X);a.setYpos(positions[i].Y);a.setEventVisFlag(0x28);a.setEventVisMinimum(14);a.setEventVisMaximum(14);a.setLayer2Collision(false);VanillaMapUtil.putObject(r,a,340,i);
  }
  var completion=new EventScript();completion.Logic(0x28,15,15,EventScript.GetJumpCmd(0));
  for(byte actor=4;actor<=6;actor++)completion.AddRange(new byte[]{0x4A,actor,0x91,0x7F,0x10,0});
  completion.Jump(0x2A1);completion.End();c.replacementEvents[0x6D6]=completion;
  InstallDispatcher(r,c);
 }
 sealed class Code{
  public List<byte>B=new List<byte>();readonly Dictionary<string,int>L=new Dictionary<string,int>();readonly List<Tuple<int,string>>F=new List<Tuple<int,string>>();
  public void E(params byte[] b){B.AddRange(b);}public void W(byte op,int v){E(op,(byte)v,(byte)(v>>8));}public void Long(byte op,int v){E(op,(byte)v,(byte)(v>>8),(byte)(v>>16));}public void Label(string s){L.Add(s,B.Count);}public void Go(string s){E(0x82,0,0);F.Add(Tuple.Create(B.Count-2,s));}public void If(byte op,string s){E((byte)(op^0x20),3);Go(s);}public byte[] Bytes(){foreach(var f in F){int d=L[f.Item2]-f.Item1-2;B[f.Item1]=(byte)d;B[f.Item1+1]=(byte)(d>>8);}return B.ToArray();}
 }
 static void InstallDispatcher(byte[] r,RandoContext c) { InstallDispatcherFor(r,c,340,0x28,14,true); }
 internal static void InstallDispatcherFor(byte[] r,RandoContext c,int map,int flag,int value,bool exact,int activeFlag=-1,int completionEvent=0x6D6,bool triple=false)
 {
  byte[] previous=r.Skip(0xB6A4).Take(4).ToArray();PreviousDispatcher=-1;
  if(!previous.SequenceEqual(new byte[]{0xA5,0xFF,0x05,0x52})){
   Require(previous[0]==0x22&&(c.workingData.hasSetting("crystalOrbWeaponBreakingDeferredRoutineOffsetHirom")&&Long(r,0xB6A5)==c.workingData.getInt("crystalOrbWeaponBreakingDeferredRoutineOffsetHirom")||RepeatedDoppelgangerEncounters.CanChain(c,Long(r,0xB6A5))||NativeTrioPlacements.CanChain(c,Long(r,0xB6A5))),"Unrecognized idle-hook owner.");PreviousDispatcher=Long(r,0xB6A5);
  }
  var a=new Code();a.E(8,0xC2,0x20,0x48,0xDA,0x5A,0x8B,0x0B,0xC2,0x30);
  a.Long(0xAF,0x7E00DC);a.W(0xC9,map);a.If(0xD0,"done");
  foreach(int at in new[]{0x7E00D0,0x7E00FF,0x7E0052}){a.Long(0xAF,at);a.W(0x29,255);a.If(0xD0,"done");}
  a.Long(0xAF,0x7E00E2);a.W(0x29,1);a.If(0xD0,"done");a.Long(0xAF,0x7E00E8);a.W(0x29,4);a.If(0xD0,"done");
  a.Long(0xAF,0x7ECF00+flag);a.W(0x29,255);a.W(0xC9,value);a.If(exact?(byte)0xD0:(byte)0xB0,"done");
  if(activeFlag>=0){a.Long(0xAF,0x7ECF00+activeFlag);a.W(0x29,255);a.W(0xC9,1);a.If(0xD0,"done");}
  for(int i=0;i<3;i++){
   a.Long(0xAF,0x7EE7E7+i*512);a.W(0x29,255);if(triple){a.W(0xC9,0x71);a.If(0xF0,"tripleSpecies"+i);a.W(0xC9,0x7A);a.If(0xD0,"done");a.Label("tripleSpecies"+i);}else{a.W(0xC9,DoppelgangerBossArenaRedirect.SHADOW_SPECIES[i]);a.If(0xD0,"done");}
   a.Long(0xAF,0x7EE791+i*512);a.W(0x29,128);a.If(0xF0,"done");
   a.Long(0xAF,0x7EE000+i*512);a.W(0x29,255);a.If(0xF0,"quiet"+i);a.W(0xC9,128);a.If(0xB0,"quiet"+i);
   foreach(int at in new[]{0x7EE060+i*512,0x7EE01C+i*512}){a.Long(0xAF,at);a.W(0x29,255);a.If(0xD0,"done");}a.Label("quiet"+i);
  }
  for(int i=0;i<3;i++){
   string next="player"+i;a.Long(0xAF,0x7EE000+i*512);a.W(0x29,255);a.If(0xF0,next);a.W(0xC9,128);a.If(0xB0,next);
   a.Long(0xAF,0x7EE191+i*512);a.W(0x29,128);a.If(0xD0,next);a.Long(0xAF,0x7EE182+i*512);a.If(0xF0,next);
   // Event startup locks only its owner controller. An AI owner leaves input
   // filtering active, consuming the button required by native dialogue WAIT.
   a.Long(0xAF,0x7EE02C+i*512);a.W(0x29,7);a.If(0xF0,next);
   a.W(0xA9,i*512);a.Long(0x8F,0x7E00D4);a.W(0xA9,completionEvent);a.Long(0x22,0xC1E76D);a.Go("done");a.Label(next);
  }
  a.Label("done");a.E(0x2B,0xAB,0xE2,0x10,0x7A,0xFA,0xC2,0x20,0x68,0x28);a.E(previous);a.E(0x6B);
  byte[] b=a.Bytes();CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,b.Length);int start=c.workingOffset;Array.Copy(b,0,r,start,b.Length);c.workingOffset+=b.Length;
  if(triple)NativeTrioPlacements.Claim(c,start+0xC00000);else RepeatedDoppelgangerEncounters.Claim(c,map,start+0xC00000,completionEvent);
  Start=start;End=c.workingOffset;r[0xB6A4]=0x22;Word(r,0xB6A5,start);r[0xB6A7]=(byte)((start>>16)+0xC0);
 }
    }

}
