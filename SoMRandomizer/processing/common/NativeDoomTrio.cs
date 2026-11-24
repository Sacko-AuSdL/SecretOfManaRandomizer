using System;using System.Linq;using System.Collections.Generic;using SoMRandomizer.config.settings;using SoMRandomizer.util;using SoMRandomizer.processing.common.structure;
namespace SoMRandomizer.processing.common {
public static class NativeDoomTrio {
static readonly DirectBossSpawn[] Spawns={new DirectBossSpawn(10,16),new DirectBossSpawn(18,16),new DirectBossSpawn(14,12)};
static void Check(bool b,string s){if(!b)throw new InvalidOperationException(s);}
public static void Apply(byte[] r,RandoSettings settings,RandoContext c){int selected=AcceptedNativeDoomArena.Boss(c);if(selected!=0x80&&selected!=0x81)return;byte boss=(byte)selected;
        Check(boss==0x80||boss==0x81,"Unknown trio.");
        Check(AcceptedNativeDoomArena.Boss(c)==boss,"Trio requires the accepted native Mantis destination shell.");
        Check(!c.generatedMaps.ContainsKey(407)&&!c.replacementDoors.ContainsKey(0x14F)&&!c.replacementDoors.ContainsKey(0x150),"Doom destination redirected.");
        int first=VanillaMapUtil.getObjectOffset(r,0),start=VanillaMapUtil.getObjectOffset(r,407),end=VanillaMapUtil.getObjectOffset(r,408);
        Check((first==0x89000||first==0x88FF0&&c.workingData.hasSetting("NativeObjectExpansion_340"))&&end-start==16,"Native prefix owner not recognized.");
        // Native Doom uses special header F0 and the foreground collision
        // half. DirectBossFloor deliberately rejects that contract. Use the
        // same decoded 26B/four-byte floor predicate as the accepted singles;
        // never clear the real header just to satisfy a generic validator.
        var grid=VanillaMapUtil.loadVanillaMapPiece(c.originalRom,0x26B);
        Func<int,int,bool> floor=(x,y)=>{
            if(x<0||y<0||x>=grid.GetLength(0)||y>=grid.GetLength(1))return false;
            int type=c.originalRom[0xB0400+9*384+192+grid[x,y]],a=0xB0000+type*4;
            return c.originalRom[a]==0x12&&(c.originalRom[a+1]&0xFE)==6&&c.originalRom[a+2]==0&&c.originalRom[a+3]==0;
        };
        foreach(var p in Spawns)for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++)Check(floor(p.X+x,p.Y+y),"Trio spawn pocket leaves native walkable floor.");
        var seen=new HashSet<int>();var queue=new Queue<int>();queue.Enqueue(21*128+14);
        while(queue.Count>0){int p=queue.Dequeue(),x=p%128,y=p/128;if(!floor(x,y)||!seen.Add(p))continue;foreach(int next in new[]{p-1,p+1,p-128,p+128})queue.Enqueue(next);}
        foreach(var p in Spawns)Check(seen.Contains(p.Y*128+p.X),"Trio cannot be approached from native entrance.");
        NativeBossObjectExpansion.Expand(r,c,407);
        var actors=VanillaMapUtil.getObjects(c.originalRom,boss==0x80?361:72);Check(actors.Count==3,"Native trio missing.");
        for(int i=0;i<3;i++){
            var a=actors[i];Check(a.getSpecies()==(boss==0x80?0x71:DoppelgangerBossArenaRedirect.SHADOW_SPECIES[i]),"Trio species/order changed.");
            a.setXpos(Spawns[i].X);a.setYpos(Spawns[i].Y);a.setLayer2Collision(false);
            a.setEventVisFlag((byte)(boss==0x80?0xE3:0x2D));a.setEventVisMinimum(0);a.setEventVisMaximum((byte)(boss==0x80?2:3));a.setEvent((ushort)(boss==0x80?0x6D2:0));
            VanillaMapUtil.putObject(r,a,407,i);
        }
        if(boss==0x80)Triple(r,c);else Shadows(r,c,settings);
    }
    static void Triple(byte[] r,RandoContext c)
    {
        BossArenaGeometry.RequireUnusedEvents(c.originalRom,c,0x6D2);
        var death=new EventScript();death.Logic(0x2D,4,15,EventScript.GetJumpCmd(0));death.Logic(0xE3,3,15,EventScript.GetJumpCmd(0));death.IncrFlag(0xE3);death.Logic(0xE3,0,2,EventScript.GetJumpCmd(0));death.Jump(0x553);death.End();c.replacementEvents[0x6D2]=death;
        foreach(int id in new[]{0x54D,0x54E}){
            byte[] expected={(byte)0x42,0x2D,0x4F,0x15,(byte)(id==0x54D?0x4B:0x4C),0x19,(byte)(id==0x54D?0x4F:0x50),0x15,0x52,0};
            var e=c.replacementEvents.ContainsKey(id)?c.replacementEvents[id]:VanillaEventUtil.getVanillaEvent(c.originalRom,id).ToList();
            Check(e.SequenceEqual(expected),"Native guarded entrance changed.");e.InsertRange(5,new byte[]{0x30,0xE3,0});c.replacementEvents[id]=e;
        }
    }
    static void Shadows(byte[] r,RandoContext c,RandoSettings settings) {
        if(settings.getBool(OpenWorldSettings.PROPERTYNAME_AUTOSAVE)) ProtectShadowAutosave(r,c);
        BossArenaGeometry.RequireUnusedEvents(c.originalRom,c,0x6D6);
        var death=new EventScript();death.Logic(0x2D,4,15,EventScript.GetJumpCmd(0));
        for(byte actor=4;actor<=6;actor++)death.AddRange(new byte[]{0x4A,actor,0x91,0x7F,0x10,0});
        death.Jump(0x553);death.End();c.replacementEvents[0x6D6]=death;
        AcceptedSandshipDoppelgangers.InstallDispatcherFor(r,c,407,0x2D,4,false);
    }
    public static void ProtectShadowAutosave(byte[] r,RandoContext c,int map=407)
    { ProtectShadowAutosave(r,c,new[]{map}); }
    internal static void ProtectShadowAutosave(byte[] r,RandoContext c,IEnumerable<int> maps)
    {
        Check(r[0x1E7D6]==0x22,"Native door autosave hook missing.");
        int entry=(r[0x1E7D7]|r[0x1E7D8]<<8|r[0x1E7D9]<<16)-0xC00000;
        byte[] marker={0x0A,0xAA,0xBF,0,0x40,0xC8};
        int[] hits=Enumerable.Range(entry,800).Where(i=>r.Skip(i).Take(marker.Length).SequenceEqual(marker)).ToArray();
        Check(hits.Length==1,"Autosave map-filter boundary changed.");int at=hits[0];
        // Here A=destination map; PHX/PHA belong to the existing map filter.
        // Match its normal excluded-map epilogue exactly. Other maps replay
        // displaced instructions and continue the unchanged boss scan.
        int start=c.workingOffset;
        var filter=new List<byte>();
        foreach(int map in maps.Distinct())filter.AddRange(new byte[]{0xC9,(byte)map,(byte)(map>>8),0xD0,3,0xFA,0x68,0x6B});
        filter.AddRange(new byte[]{0x0A,0xAA,0xBF,0,0x40,0xC8,0x5C,(byte)(at+6),(byte)((at+6)>>8),(byte)(((at+6)>>16)+0xC0)});
        byte[] code=filter.ToArray();
        CodeGenerationUtils.ensureSpaceInBank(ref start,code.Length);
        Array.Copy(code,0,r,start,code.Length);c.workingOffset=start+code.Length;
        r[at]=0x5C;r[at+1]=(byte)start;r[at+2]=(byte)(start>>8);r[at+3]=(byte)((start>>16)+0xC0);r[at+4]=r[at+5]=0xEA;
    }
}}
