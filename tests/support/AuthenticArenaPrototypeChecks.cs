using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;

public sealed class AuthenticArenaPrototypeGenerator:SpellShuffleTestGenerator
{
    public bool Pilot=true,QuickStart,Combined;
    public byte Boss=0x58;public int Destination=340;
    public byte[] Before;public Dictionary<int,byte[]> EventsBefore;
    protected override void generate(byte[] o,byte[] r,string seed,RandoSettings settings,RandoContext c)
    {
        base.generate(o,r,seed,settings,c);Before=(byte[])r.Clone();
        EventsBefore=c.replacementEvents.ToDictionary(p=>p.Key,p=>p.Value.ToArray());
        if(!Pilot)return;
        AuthenticArenaEncounterPrototype.Install(r,c,Destination,Boss);
        if(!QuickStart)return;
        var ready=c.replacementEvents[0x103];DoppelgangerManualProfile.AddSupplies(ready,false);
        ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);
        var access=new EventScript();
        if(Destination==340){access.SetFlag(0x28,14);access.Door(0x194);}
        else{access.SetFlag(0x46,4);access.Door(0x3A6);}
        ready.InsertRange(ready.Count-1,access);
    }
}
public static class AuthenticArenaPrototypeChecks
{
    static void Check(bool b,string why){if(!b)throw new Exception(why);}
    public static string Run(byte[] original,byte[] r,AuthenticArenaPrototypeGenerator g)
    {
        var c=g.LastContext;var allocation=AuthenticArenaEncounterPrototype.For(g.Destination);int map=allocation.Map;
        bool ship=g.Destination==340;
        Check(!BossEncounterRegistry.GetRandomPool(VanillaBossMaps.MECHRIDER1).Contains((byte)0x58),"Prototype leaked into production pool.");
        Check(!BossEncounterRegistry.GetRandomPool(VanillaBossMaps.THUNDERGIGAS).Contains((byte)0x75),"Dragon prototype leaked into production pool.");
        Check(!BossEncounterRegistry.GetRandomPool(ship?VanillaBossMaps.MECHRIDER1:VanillaBossMaps.THUNDERGIGAS).Contains(g.Boss),"Diagnostic profile leaked into production pool.");
        Check(c.generatedMaps.Count==0,"Partial Open World map set handed to FullMapReplacer.");
        foreach(string key in new[]{"enemyMinLevelOffset","enemyMaxLevelOffset"})if(c.workingData.hasSetting(key)){
            int cpu=c.workingData.getInt(key);if(cpu!=0)Check(r[cpu-0xC00000+map]==r[cpu-0xC00000+g.Destination],"Location level bounds lost.");
        }
        var source=VanillaBossMaps.BY_VANILLA_BOSS_ID[g.Boss];
        var a=VanillaMapUtil.getObjects(r,map).Single();var native=VanillaMapUtil.getObjects(original,source.originalMapNum)[0];
        Check(a.getSpecies()==g.Boss&&a.getXpos()==native.getXpos()&&a.getYpos()==native.getYpos()
            &&a.getLayer2Collision()==native.getLayer2Collision()&&a.getEvent()==(ship?0x2A1:0x5F5)
            &&a.getEventVisFlag()==(ship?0x28:0x46)&&a.getEventVisMinimum()==(ship?14:4)&&a.getEventVisMaximum()==(ship?14:4),"Authentic actor or location owner changed.");
        var imported=GeneratedMapUtil.importVanillaBossArena(c,g.Boss);
        Check(SomMapCompressor.DecodeMap(c.replacementMapPieces[allocation.Bg].ToArray()).Cast<byte>().SequenceEqual(imported.layer1Data.Cast<byte>())
            &&SomMapCompressor.DecodeMap(c.replacementMapPieces[allocation.Fg].ToArray()).Cast<byte>().SequenceEqual(imported.layer2Data.Cast<byte>()),"Imported native scenery/collision changed.");
        Check(VanillaMapUtil.getTriggers(r,map).Count==0,"Donor progression/exit events copied.");
        byte[] expectedHeader=original.Skip(VanillaMapUtil.getObjectOffset(original,source.originalMapNum)).Take(8).ToArray();
        expectedHeader[3]&=0xFA;expectedHeader[4]&=0x3F;
        Check(r.Skip(VanillaMapUtil.getObjectOffset(r,map)).Take(8).SequenceEqual(expectedHeader),"Native palette/display/BG2 header changed.");
        foreach(int id in new[]{0x16D,0x16E,0x2A1,0x2A3,0x2A8,0x5F3})
            Check(c.replacementEvents.ContainsKey(id)==g.EventsBefore.ContainsKey(id)&&(!c.replacementEvents.ContainsKey(id)||c.replacementEvents[id].SequenceEqual(g.EventsBefore[id])),"Native or destination progression changed: "+id.ToString("X3"));
        for(int m=0;m<500;m++){
            int before=VanillaMapUtil.getObjectOffset(g.Before,m),after=VanillaMapUtil.getObjectOffset(r,m);
            int count=VanillaMapUtil.getObjectOffset(g.Before,m+1)-before;
            Check(g.Before.Skip(before).Take(count).SequenceEqual(r.Skip(after).Take(count)),"Unrelated map objects changed: "+m);
            // Same terminal first-pool boundary excluded by Sandship.Tests:
            // its raw span runs through unrelated bank8 data, not live scripts.
            if(m==298)Check(!VanillaMapUtil.getHeader(original,m).getWalkonEventEnabled()
                &&!VanillaMapUtil.getHeader(original,m).getSpecialEventEnabled(),"Unused trigger sentinel became live.");
            else{
                var expected=VanillaMapUtil.getTriggers(g.Before,m);
                if(!ship||g.Combined)for(int i=0;i<expected.Count;i++)if(expected[i]==0xBA5||expected[i]==0xBA8)expected[i]=(ushort)(expected[i]==0xBA5?0x6AA:0x6AB);
                Check(expected.SequenceEqual(VanillaMapUtil.getTriggers(r,m)),"Unrelated native triggers changed: "+m);
            }
        }
        Check(g.Before.Skip(0x8E0B0).Take(0x1E30).SequenceEqual(r.Skip(0x8E0B0).Take(0x1E30)),"Native C8 executable overwritten.");
        Check(g.Before.Skip(0x20000).Take(0x10000).SequenceEqual(r.Skip(0x20000).Take(0x10000)),"Native AI/collision/graphics hooks changed.");
        var door=VanillaDoorUtil.getDoor(r,ship?0x193:0xCB);
        Check(door.getTargetMap()==map&&door.getXpos()==imported.entryPos.xpos&&door.getYpos()==imported.entryPos.ypos
            &&door.getLayer2Collision()==imported.layer2Collision&&door.getTransitionType()==0,"Importer combat entrance contract changed.");
        if(!ship)return Thunder(r,g);
        Check(DoppelgangerAutosaveChecks.Probe(r,0x193,100)[0]==0&&DoppelgangerAutosaveChecks.Probe(r,0x194,100)[0]==1
            &&DoppelgangerAutosaveChecks.Probe(r,0x1FF,100)[0]==DoppelgangerAutosaveChecks.Probe(g.Before,0x1FF,100)[0]
            &&DoppelgangerAutosaveChecks.Probe(r,0x1FF,0)[0]==0,"Native save/wipe policy changed.");
        var mstate=new SystematicBossStageBChecks.Machine(r);mstate.Flags[0x28]=14;mstate.Run(0x28A);
        Check(mstate.Map==map,"Native Sandship entrance missed authentic fight.");
        mstate.Run(a.getEvent());Check(mstate.Flags[0x28]==15&&mstate.Map==91&&mstate.Orbs==1,"Sandship Orb/crew completion lost.");
        Check(mstate.Flags[0x1A]==0,"Wall Face location completed accidentally.");
        mstate.Run(0x2A3);Check(mstate.Flags[0x37]==1&&mstate.PrizeWrites==1,"Independent Meria prize lost.");
        int writes=mstate.PrizeWrites;mstate.Run(a.getEvent());mstate.Run(0x2A3);
        Check(mstate.Orbs==1&&mstate.PrizeWrites==writes,"Destination rewarded twice.");
        // Native crew arrival is not an autosave boundary (its object scan
        // contains a boss-range record). Departure194 is the accepted save.
        mstate.Run(0x2A7);Check(mstate.Map==92,"Crew departure lost.");
        mstate=mstate.Reload(0x194);mstate.Run(0x28A);mstate.Run(0x2A3);
        Check(mstate.Map==91&&mstate.Flags[0x37]==1&&mstate.PrizeWrites==writes&&mstate.Orbs==1,"Cleared reload/reentry repeated boss or rewards.");
        return "PASS authentic Wall Face importer/actor/header and native entry; Sandship-owned Orb/Meria/clear/crew flow; saved reentry, no duplicate reward, native autosave/wipe policy; original locations/AI/C8 code unchanged; public pool gated. Combat/PPU remain manual acceptance.";
    }
    static string Thunder(byte[] r,AuthenticArenaPrototypeGenerator g)
    {
        var c=g.LastContext;
        foreach(int d in new[]{0x3A5,0x3A8})Check(g.Before.Skip(0x83000+4*d).Take(4).SequenceEqual(r.Skip(0x83000+4*d).Take(4)),"Native Thunder arrival door changed.");
        var expected=new List<byte>(g.EventsBefore[0x5F5]);expected.InsertRange(expected.Count-3,new byte[]{0x1B,0xA5});expected.InsertRange(0,new byte[]{0x42,0x46,0x5F,0x10,0});
        Check(c.replacementEvents[0x5F5].SequenceEqual(expected),"Thunder native Orb/prize/flag/refresh/music order changed.");
        Check(VanillaMapUtil.getTriggers(r,225).Take(2).All(t=>t==0x6AA)&&VanillaMapUtil.getTriggers(r,227).Skip(2).Take(2).All(t=>t==0x6AB),"Both real Thunder approaches not bound.");
        foreach(int entry in new[]{0x6AA,0x6AB}){
            var m=new SystematicBossStageBChecks.Machine(r);m.Flags[0x46]=4;m.Run(entry);
            Check(m.Map==AuthenticArenaEncounterPrototype.For(226).Map,"Thunder approach did not enter authentic Red arena.");
            int prizeFlag=g.Combined?0x5C:0x37,prizeWrites=g.Combined?0:1;
            m.Run(0x5F5);Check(m.Map==226&&m.Flags[0x46]==5&&m.Orbs==1&&m.Flags[prizeFlag]==1&&m.PrizeWrites==prizeWrites,"Thunder completion/return/reward lost.");
            Check(!m.Calls.Contains(0x5F3),"Native Red Dragon reward event executed.");
            int writes=m.PrizeWrites,items=m.Items.Count;m.Run(0x5F5);Check(m.Orbs==1&&m.PrizeWrites==writes&&m.Items.Count==items&&m.Flags[0x46]==5,"Thunder rewarded or advanced twice.");
            m.Door(0x3A6);m=m.Reload(0x3A6);m.Run(entry);
            Check(m.Map==226&&m.Flags[0x46]==5&&m.PrizeWrites==prizeWrites&&m.Items.Count==items&&m.Orbs==1,"Thunder cleared continuation restarted or rewarded encounter.");
            var originalBoss=VanillaMapUtil.getObjects(r,226)[0];Check(m.Flags[originalBoss.getEventVisFlag()]>originalBoss.getEventVisMaximum(),"Cleared original Thunder boss respawned.");
        }
        Check(DoppelgangerAutosaveChecks.Probe(r,0xCB,100)[0]==0&&DoppelgangerAutosaveChecks.Probe(r,0x3A6,100)[0]==1
            &&DoppelgangerAutosaveChecks.Probe(r,0x3A6,0)[0]==0,"Thunder autosave/wipe policy changed.");
        return "PASS authentic Red Dragon importer/native graphics/actor; both native Thunder approaches; exact native5F5 reward/flag/refresh recipe plus original-room return; saved cleared reentry, no duplicate reward or Red death event, native autosave/wipe policy; public pool gated. Combat/PPU remain manual acceptance.";
    }
}
