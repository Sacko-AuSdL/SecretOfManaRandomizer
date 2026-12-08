using System;
using System.Linq;
using SoMRandomizer.processing.common.structure;

namespace SoMRandomizer.processing.common
{
    // Explicit diagnostic call only. No selector registration or public admission.
    // Reuse the existing vanilla importer and bounded C8 padding. Each reviewed
    // installed owner gets one of four empty map/sentinel pairs; no partial FullMapReplacer.
    public static class AuthenticArenaEncounterPrototype
    {
        public sealed class Allocation
        {
            public int Destination {get;} public byte Boss {get;}
            public int Map {get;} public int Bg {get;} public int Fg {get;}
            public int Objects {get;} public int Refs {get;}
            internal Allocation(int destination,byte boss,int map,int bg,int fg,int objects,int refs)
            {Destination=destination;Boss=boss;Map=map;Bg=bg;Fg=fg;Objects=objects;Refs=refs;}
        }
        // Reviewed pairs472/473,474/475,478/479,480/481 lack native headers,
        // pieces, triggers and incoming doors (including their preceding sentinel).
        // Separate sentinel pairs do not alter the existing Shade508 sentinel509.
        // FFDE..FFFD follows the slime refs ending FFDE. E068..E07F precedes
        // Lime objects at E080. Both ranges stay outside native C8 executable.
        static readonly Allocation[] Slots={
            new Allocation(340,0x58,478,0x3ED,0x3F5,0x8FFDE,0x8E068),
            new Allocation(226,0x75,480,0x3E7,0x3E8,0x8FFEE,0x8E074),
            // The first trigger pool ends at 4F7E; Sandship owns its next six
            // bytes. These 56 bytes lie AFTER that insertion and BEFORE the
            // reference table5000. No C8 executable/object-prefix reuse.
            new Allocation(-1,0,472,0x3E9,0x3EA,0x84F84,0x84F94),
            new Allocation(-1,0,474,0x3EB,0x3EC,0x84FA0,0x84FB0)
        };
        const string Owner = "AuthenticArenaPrototypeOwner";
        const string SlotOwner = "AuthenticArenaPrototypeSlot";
        public static int Capacity {get{return Slots.Length;}}
        static readonly int[] Destinations={340,226,317,237};
        static int[] UsedMaps(RandoContext c){return Slots.Where(a=>c.workingData.hasSetting(SlotOwner+a.Map)).Select(a=>a.Map)
            .Concat(Destinations.Where(d=>c.workingData.hasSetting(Owner+d)).Select(d=>c.workingData.getInt(Owner+d))).Distinct().ToArray();}
        public static int RemainingCapacity(RandoContext c){return Slots.Count(a=>!UsedMaps(c).Contains(a.Map));}
        // Pure budget predicate for a FUTURE selector, before events exist.
        // It consumes no RNG and changes no eligibility or singleton policy.
        public static bool CanFitOwners(System.Collections.Generic.IEnumerable<int> owners){return owners.Distinct().Count()<=Capacity;}
        // Preferred reservation only. Context overload resolves installed/spillover ownership.
        public static Allocation For(int destination)
        {
            Check(Destinations.Contains(destination),"Unreviewed authentic-arena destination.");
            var a=Slots[destination==340||destination==317?0:1];
            return new Allocation(destination,destination==317?(byte)0x58:destination==237?(byte)0x75:a.Boss,a.Map,a.Bg,a.Fg,a.Objects,a.Refs);
        }
        // Alternative species reuse a destination's reservation, never a second
        // owner of the same slot. These are explicit diagnostic profiles only.
        public static Allocation For(int destination,byte boss)
        {
            var a=For(destination);
            Check(destination==340&&(boss==0x58||boss==0x61||boss==0x75)
                ||destination==226&&(boss==0x75||boss==0x58||boss==0x73)
                ||destination==317&&boss==0x58||destination==237&&boss==0x75,"Unreviewed authentic-arena prototype.");
            return new Allocation(destination,boss,a.Map,a.Bg,a.Fg,a.Objects,a.Refs);
        }
        public static Allocation For(RandoContext c,int destination,byte boss)
        {
            var preferred=For(destination,boss);
            int[] used=UsedMaps(c);
            if(c.workingData.hasSetting(Owner+destination)){
                var owned=Slots.Single(a=>a.Map==c.workingData.getInt(Owner+destination));
                return new Allocation(destination,boss,owned.Map,owned.Bg,owned.Fg,owned.Objects,owned.Refs);
            }
            var free=Slots.OrderBy(a=>a.Map==preferred.Map?0:1).FirstOrDefault(a=>!used.Contains(a.Map));
            Check(free!=null,"Authentic arena capacity exhausted (four independent owners).");
            return new Allocation(destination,boss,free.Map,free.Bg,free.Fg,free.Objects,free.Refs);
        }
        public static bool HasAny(RandoContext c){return Destinations.Any(d=>c.workingData.hasSetting(Owner+d));}
        static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        static void Word(byte[] r,int at,int v){r[at]=(byte)v;r[at+1]=(byte)(v>>8);}
        static FullMapMapPieceReference Piece(int id,bool fg)
        {return new FullMapMapPieceReference{pieceIndex=id,isForegroundPiece=fg,eventVisibilityValueHigh=15};}

        public static void Install(byte[] r,RandoContext c,int destination,byte boss)
        {
            bool ship=destination==340;
            var slot=For(c,destination,boss);
            int Map=slot.Map,Bg=slot.Bg,Fg=slot.Fg,Objects=slot.Objects,Refs=slot.Refs;
            Check(!c.workingData.hasSetting(Owner+destination),"Authentic arena already owned.");
            if(Objects>=0x84000&&Objects<0x85000){
                Check(VanillaMapUtil.getTriggerOffset(r,298)==0x84F84
                    &&!VanillaMapUtil.getHeader(c.originalRom,298).getWalkonEventEnabled()
                    &&!VanillaMapUtil.getHeader(c.originalRom,298).getSpecialEventEnabled(),"Trigger-padding reservation is not inactive.");
                Check(c.originalRom.Skip(Objects).Take(28).All(b=>b==255)&&Refs==Objects+16&&Refs+12<=0x85000,"Trigger-padding capacity changed.");
            }
            var logical=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==destination);
            var nativeOwner=VanillaMapUtil.getObjects(c.originalRom,destination)[logical.originalObjNum];
            var currentOwner=VanillaMapUtil.getObjects(r,destination)[logical.originalObjNum];
            Check(!c.generatedMaps.ContainsKey(destination)&&currentOwner.getSpecies()==nativeOwner.getSpecies()
                &&currentOwner.getEvent()==nativeOwner.getEvent(),"Logical destination actor/callback already owned.");
            for(int m=Map-1;m<=Map+1;m++){
                Check(!c.generatedMaps.ContainsKey(m),"Authentic arena map/sentinel already owned.");
                Check(VanillaMapUtil.getObjectOffset(c.originalRom,m)==VanillaMapUtil.getObjectOffset(c.originalRom,m+1)
                    &&VanillaMapUtil.getPiecePlacementOffset(c.originalRom,m)==VanillaMapUtil.getPiecePlacementOffset(c.originalRom,m+1)
                    &&VanillaMapUtil.getTriggerOffset(c.originalRom,m)==VanillaMapUtil.getTriggerOffset(c.originalRom,m+1),"Arena reservation is not natively empty.");
            }
            for(int d=0;d<1024;d++){
                int target=VanillaDoorUtil.getDoor(c.originalRom,d).getTargetMap();
                Check(target<Map-1||target>Map+1,"Arena reservation has a native incoming door.");
            }
            Check(!c.replacementDoors.Values.Any(d=>d.getTargetMap()>=Map-1&&d.getTargetMap()<=Map+1),"Arena reservation already has a generated incoming door.");
            BossArenaGeometry.RequireNativeBoundaries(c.originalRom,r,Map,Map+1);
            Check(r.Skip(Objects).Take(16).All(b=>b==255)&&r.Skip(Refs).Take(12).All(b=>b==255),"Authentic arena storage already owned.");
            Check(!c.replacementMapPieces.ContainsKey(Bg)&&!c.replacementMapPieces.ContainsKey(Fg),"Authentic arena pieces already owned.");
            for(int m=0;m<511;m++){
                var pieces=VanillaMapUtil.getMapPieceReference(c.originalRom,m);
                Check(!pieces.bgPieces.Concat(pieces.fgPieces).Any(p=>p.pieceIndex==Bg||p.pieceIndex==Fg),"Arena piece has a native owner.");
            }
            int entryDoor=ship?0x193:destination==226?0xCB:destination==317?0x19F:0x3F6;
            if(ship)BossArenaGeometry.RequireEvent(c,0x28A,new byte[]{0x42,0x28,0xFF,0x12,0xA8,0x19,0x93,0x27,4,0});
            else if(destination==226)ValidateThunder(r,c);
            else ValidateAdditional(c,destination);
            Check(!c.replacementDoors.ContainsKey(entryDoor),"Authentic entry door already owned.");
            var source=VanillaBossMaps.BY_VANILLA_BOSS_ID[boss];
            var arena=GeneratedMapUtil.importVanillaBossArena(c,boss);
            var header=arena.mapData.mapHeader;
            header.setWalkonEventEnabled(false);header.setSpecialEventEnabled(false);
            header.setMagicRopeEnabled(false);header.setFlammieEnabled(false);
            var actor=VanillaMapUtil.getObjects(c.originalRom,source.originalMapNum)[source.originalObjNum];
            // Keep the authentic actor coordinates, collision layer, native
            // helper creation and BG2 display. Only destination ownership changes.
            byte flag=(byte)(ship?0x28:destination==226?0x46:destination==317?0x1B:0x75);
            byte alive=(byte)(ship?14:destination==226?4:destination==317?3:0);
            actor.setEventVisFlag(flag);actor.setEventVisMinimum(alive);actor.setEventVisMaximum((byte)(destination==237?1:alive));
            actor.setEvent((ushort)(ship?0x2A1:destination==226?0x5F5:destination==317?0x36A:0x4A4));
            var piecesOut=new FullMapMapPieces();piecesOut.bgPieces.Add(Piece(Bg,false));piecesOut.fgPieces.Add(Piece(Fg,true));
            byte[] refs=VanillaMapUtil.makeMapPieceReference(piecesOut);Check(refs.Length==12,"Arena reference capacity changed.");
            c.replacementMapPieces[Bg]=SomMapCompressor.EncodeMap(arena.layer1Data).ToList();
            c.replacementMapPieces[Fg]=SomMapCompressor.EncodeMap(arena.layer2Data).ToList();
            header.put(r,Objects);actor.put(r,Objects+8);Array.Copy(refs,0,r,Refs,refs.Length);
            Word(r,0x87000+Map*2,Objects);Word(r,0x87000+(Map+1)*2,Objects+16);
            Word(r,0x85000+Map*2,Refs);Word(r,0x85000+(Map+1)*2,Refs+12);
            int emptyTriggers=VanillaMapUtil.getTriggerOffset(c.originalRom,Map);
            Word(r,0x84000+Map*2,emptyTriggers);Word(r,0x84000+(Map+1)*2,emptyTriggers);
            // The story door requires Pandora's following F7 approach script.
            // Use the importer's combat-ready entrance, as Boss Rush does.
            var door=new Door();door.setTargetMap((ushort)Map);
            door.setXpos((byte)arena.entryPos.xpos);door.setYpos((byte)arena.entryPos.ypos);
            door.setLayer2Collision(arena.layer2Collision);door.setTransitionType(0);
            c.replacementDoors[entryDoor]=door;
            if(destination==226)BindThunder(r,c);
            else if(!ship)BindAdditional(c,destination);
            // Reuse the destination's existing level bounds, never the donor's
            // bounds or the unused map slot's zero default.
            foreach(string key in new[]{"enemyMinLevelOffset","enemyMaxLevelOffset"})if(c.workingData.hasSetting(key)){
                int cpu=c.workingData.getInt(key);
                if(cpu!=0){int at=cpu-0xC00000;Check(at>=0&&at+512<=r.Length,"Level-bound table is invalid.");r[at+Map]=r[at+destination];}
            }
            c.workingData.setInt(Owner+destination,Map);
            c.workingData.setInt(SlotOwner+Map,destination);
        }

        static void ValidateAdditional(RandoContext c,int map)
        {
            if(map==317){
                RequireExistingOrNative(c,0x36B,new byte[]{0x19,0x9F,0x42,0x1B,3,0x13,0x6D,0});
                RequireExistingOrNative(c,0x36C,new byte[]{0x19,0xA0,0x42,0x1B,3,0x13,0x6D,0});
                RequireExistingOrNative(c,0x36E,new byte[]{0x42,0x1B,0x4F,0x19,0xA2,0});
                var death=c.replacementEvents[0x36A];
                Check(death.Skip(death.Count-9).SequenceEqual(new byte[]{0x27,0xCF,0x29,0x1B,0x29,0x1B,0x19,0xC3,0}),"Kilroy native return/flag tail changed.");
            }else{
                var entry=c.replacementEvents[0x4A3];
                Check(entry.Skip(entry.Count-10).SequenceEqual(new byte[]{0x42,0x75,0x2F,0x10,0,0x1B,0xF6,0x27,0xC4,0}),"Mech III native entrance/gate changed.");
                var death=c.replacementEvents[0x4A4];byte[] tail={0x1B,0xF7,0x30,0x75,2};
                Check(Enumerable.Range(0,death.Count-tail.Length+1).Count(i=>death.Skip(i).Take(tail.Length).SequenceEqual(tail))==1,"Mech III native return/progression changed.");
            }
        }
        static void RequireExistingOrNative(RandoContext c,int id,byte[] expected)
        {
            var actual=c.replacementEvents.ContainsKey(id)?c.replacementEvents[id].ToArray():VanillaEventUtil.getVanillaEvent(c.originalRom,id).ToArray();
            Check(actual.SequenceEqual(expected),"Native destination event changed: "+id.ToString("X3")+" "+BitConverter.ToString(actual));
        }
        static void BindAdditional(RandoContext c,int map)
        {
            if(map==317){
                // Keep the original cleared room/walk-on path through 1A0/1A2.
                // Both live approaches use 19F and the unchanged native intro.
                foreach(int id in new[]{0x36B,0x36C}){
                    var e=new EventScript();e.Logic(0x1B,0,2,EventScript.GetJumpCmd(0));
                    e.Logic(0x1B,4,15,new byte[]{0x19,0xA0});e.Logic(0x1B,4,15,EventScript.GetJumpCmd(0));
                    e.Door(0x19F);e.Jsr(0x36D);e.End();c.replacementEvents[id]=e;
                }
            }
            byte flag=(byte)(map==317?0x1B:0x75),cleared=(byte)(map==317?4:2);
            var guard=new EventScript();guard.Logic(flag,cleared,15,EventScript.GetJumpCmd(0));
            c.replacementEvents[map==317?0x36A:0x4A4].InsertRange(0,guard);
        }

        static void ValidateThunder(byte[] r,RandoContext c)
        {
            BossArenaGeometry.RequireUnusedEvents(c.originalRom,c,0x6AA,0x6AB);
            var death=c.replacementEvents[0x5F5];
            Check(death.Skip(death.Count-3).SequenceEqual(new byte[]{0x16,0x2A,0}),"Pure Lands reward continuation changed.");
            for(int side=0;side<2;side++){
                int nativeDoor=side==0?0x3A5:0x3A8,found=0;
                for(int map=0;map<500;map++){
                    if(map==298)continue;
                    var triggers=VanillaMapUtil.getTriggers(c.originalRom,map);
                    for(int i=0;i<triggers.Count;i++)if(triggers[i]==0x800+nativeDoor){
                        int at=VanillaMapUtil.getTriggerOffset(r,map)+2*i;
                        Check((r[at]|r[at+1]<<8)==triggers[i],"Thunder approach portal already owned.");found++;
                    }
                }
                Check(found==2,"Native Thunder approach portal count changed.");
            }
        }

        static void BindThunder(byte[] r,RandoContext c)
        {
            // Keep both native entrance doors targeting the real cleared room.
            // Only the four approach portals dispatch these guarded events.
            BossArenaGeometry.RequireUnusedEvents(c.originalRom,c,0x6AA,0x6AB);
            int changed=0;
            for(int side=0;side<2;side++){
                int nativeDoor=side==0?0x3A5:0x3A8,eventId=0x6AA+side;
                var e=new EventScript();
                e.Logic(0x46,5,15,new byte[]{(byte)(0x18+(nativeDoor>>8)),(byte)nativeDoor});
                e.Logic(0x46,5,15,EventScript.GetJumpCmd(0x62A));
                e.Logic(0x46,0,3,EventScript.GetJumpCmd(0));
                e.Door(0xCB);e.Jsr(0x7C4);e.End();c.replacementEvents[eventId]=e;
                int found=0;
                for(int map=0;map<500;map++){
                    if(map==298)continue; // unused trigger-pool sentinel
                    var triggers=VanillaMapUtil.getTriggers(c.originalRom,map);
                    for(int i=0;i<triggers.Count;i++)if(triggers[i]==0x800+nativeDoor){
                        int at=VanillaMapUtil.getTriggerOffset(r,map)+2*i;
                        Check((r[at]|r[at+1]<<8)==triggers[i],"Thunder approach portal already owned.");
                        Word(r,at,eventId);found++;
                    }
                }
                Check(found==2,"Native Thunder approach portal count changed.");changed+=found;
            }
            Check(changed==4,"Thunder approach binding incomplete.");
            var death=c.replacementEvents[0x5F5];
            Check(death.Skip(death.Count-3).SequenceEqual(new byte[]{0x16,0x2A,0}),"Pure Lands reward continuation changed.");
            // Existing native rewards/flag/refresh stay in order. Return to the
            // real cleared Thunder room before its existing62A/music/MTR tail.
            death.InsertRange(death.Count-3,new byte[]{0x1B,0xA5});
            var guard=new EventScript();guard.Logic(0x46,5,15,EventScript.GetJumpCmd(0));death.InsertRange(0,guard);
        }
    }
}
