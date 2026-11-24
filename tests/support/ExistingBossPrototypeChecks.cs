using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;

public sealed class ExistingBossPrototypeGenerator : SpellShuffleTestGenerator
{
    public string Pilot;
    public bool Manual;
    public ExistingBossPrototypeGenerator()
    {
        var modes=(List<RandoProcessor>)typeof(RomGenerator).GetField("modeSpecificHacks",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(this);
        modes.Insert(modes.FindIndex(p=>p is BossSwaps),new EnablePilot(this));
    }
    sealed class EnablePilot:RandoProcessor
    {
        readonly ExistingBossPrototypeGenerator owner;
        public EnablePilot(ExistingBossPrototypeGenerator g){owner=g;}
        protected override string getName(){return "Explicit existing prototype gate";}
        protected override bool process(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
        {if(owner.Pilot!=null)c.workingData.setBool(owner.Pilot,true);return true;}
    }
    protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
    {
        base.generate(o,r,seed,s,c);
        if(!Manual)return;
        var ready=c.replacementEvents[0x103];DoppelgangerManualProfile.AddSupplies(ready,false);
        ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);
        var access=new EventScript();
        if(Pilot==NativeTrioPlacements.IceShadowsPilot){access.SetFlag(0x56,3);access.Door(0x2C0);access.Jsr(0x669);}
        else {access.Door(0x144);access.Jsr(0x232);}
        ready.InsertRange(ready.Count-1,access);
    }
}
public static class ExistingBossPrototypeChecks
{
    static void Check(bool b,string why){if(!b)throw new Exception(why);}
    public static string Undine(byte[] original,byte[] r,ExistingBossPrototypeGenerator g,byte[] reference)
    {
        var c=g.LastContext;var a=VanillaMapUtil.getObjects(r,277).Single();
        Check(a.getSpecies()==0x59&&a.getEvent()==0x233&&a.getEventVisFlag()==0xA0&&a.getXpos()==18&&a.getYpos()==10,"Undine location/actor changed");
        Check(!BossEncounterRegistry.GetRandomPool(VanillaBossMaps.TONPOLE).Contains((byte)0x59),"Unaccepted combat prototype admitted");
        int start=VanillaMapUtil.getObjectOffset(r,277),old=VanillaMapUtil.getObjectOffset(original,277);
        Check(r.Skip(start).Take(8).SequenceEqual(original.Skip(old).Take(8)),"Undine native rendering header changed");
        foreach(int i in Enumerable.Range(0,12)){
            var m=new SpellShuffleMachine(r){P=0,DP=0x200,DB=0x7E,X=4*i};m.Write(0x7E0287,0xE600,2);m.Run(0xC249D9,true);
            Check(m.Read(0x7EE62B,2)==new[]{18,16,20}[i%3]*16&&m.Read(0x7EE632,2)==new[]{10,8,10}[i%3]*16,"Native Tropicallo burrow selection mismatch");
        }
        foreach(int map in new[]{277,488,290})foreach(int parent in new[]{0x59,0x68})foreach(int index in new[]{0,4,8,12})foreach(int axis in new[]{0,1}){
            int at=axis==0?0x24634:0x2463A;var m=new SpellShuffleMachine(r){P=0,DP=0x200,DB=0x7E,X=index,Y=0x1234};m.Write(0x7E0287,0xE600,2);m.Write(0x7EE780,parent,2);m.Write(0x7E00DC,map,2);m.Stops.Add(0xC00000+at+4);m.Run(0xC00000+at,true);
            int expected=map==277&&parent==0x59?(axis==0?new[]{17,19}:new[]{9,12})[(index&4)/4]*16:r[(axis==0?0x24643:0x24645)+index]|r[(axis==0?0x24644:0x24646)+index]<<8;
            Check(m.A==expected&&m.X==index&&m.Y==0x1234&&m.S==0x1FD,"Brambler map="+map+" parent="+parent+" index="+index+" axis="+axis+" expected="+expected+" actual="+m.A+" X="+m.X+" Y="+m.Y+" S="+m.S);
        }
        // Old combat fixture and new body trajectory agree. Global Brambler
        // tables now stay native; the two selected reads are map/parent scoped.
        Check(r.Skip(0x249F3).Take(48).SequenceEqual(reference.Skip(0x249F3).Take(48)),"Existing Round8 body trajectory changed");
        Check(r.Skip(0x24643).Take(8).SequenceEqual(original.Skip(0x24643).Take(8)),"Native Tropicallo/Boreal Brambler data overwritten");
        var m2=new SystematicBossStageBChecks.Machine(r);m2.Map=277;m2.Flags[0xA0]=0;m2.Run(0x233);
        Check(m2.Flags[0xA0]==1&&m2.Orbs==1,"Undine native boss completion/Orb lost");
        m2=m2.Reload(0x147);m2.Run(0x232);Check(m2.Map==277&&m2.Flags[0xA0]==1,"Undine cleared reload changed");
        return "PASS gated Undine Tropicallo: native geometry/header/callback, existing12 body targets,48 scoped Brambler reads including Boreal fallback; fixed Orb and native clear/save return. Manual combat acceptance still required.";
    }
    public static string Ice(byte[] original,byte[] r,ExistingBossPrototypeGenerator g)
    {
        var c=g.LastContext;Check(!BossEncounterRegistry.GetRandomPool(VanillaBossMaps.TRIPLE_TONPOLE).Contains((byte)0x81)&&!NativeTrioPlacements.Supports(361,0x81),"Ice shadows escaped gate");
        var actors=VanillaMapUtil.getObjects(r,361);Check(actors.Count==3&&actors.Select(a=>a.getSpecies()).SequenceEqual(DoppelgangerBossArenaRedirect.SHADOW_SPECIES),"Wrong Ice shadow trio");
        foreach(var a in actors)Check(a.getEvent()==0&&a.getEventVisFlag()==0x26&&a.getEventVisMinimum()==2&&a.getEventVisMaximum()==2,"Ice actor lifecycle not flag26-owned");
        foreach(int table in new[]{0x84000,0x85000,0x87000})Check(r.Skip(table+361*2).Take(4).SequenceEqual(original.Skip(table+361*2).Take(4)),"Ice prototype changed native piece/trigger/object boundaries");
        foreach(int door in new[]{0x2C0,0x2C1,0x2C2,0x2C3})Check(r.Skip(0x83000+4*door).Take(4).SequenceEqual(original.Skip(0x83000+4*door).Take(4)),"Ice native door changed");
        Check(!c.workingData.hasSetting("NativeObjectExpansion_361"),"Ice claimed unnecessary prefix capacity");
        var floor=new DirectBossFloor(r,361,new Dictionary<byte,byte>(),4);var pos=NativeTrioPlacements.IceShadowPositions;var points=Enumerable.Range(0,3).Select(i=>new DirectBossSpawn((byte)pos[2*i],(byte)pos[2*i+1])).ToArray();foreach(var p in points)floor.RequirePocket(p.X,p.Y,1,0,255);floor.RequireConnected(11,19,points,0,255);
        for(int mask=0;mask<8;mask++){
            var e=new SystematicBossStageBChecks.Machine(r);e.Flags[0x56]=3;e.Door(0x2C0);e.Run(0x669);
            Check(e.Map==361&&e.Flags[0x26]==2&&e.Flags[0x25]==0,"Native trap did not initialize Ice shadow state");
            for(int i=0;i<3;i++)e.ActorStatus[i]=(byte)((mask&(1<<i))==0?0:128);
            e.Run(0x6D6);
            if(mask<7){Check(e.PrizeWrites==0&&e.Flags[0x26]==2&&e.Map==361,"Premature Ice group completion");continue;}
            Check(e.PrizeWrites==1&&e.Flags[0x37]==1&&e.Flags[0x25]==3&&e.Flags[0x26]==3&&e.Flags[0x56]==5&&e.Map==360,"Final Ice group lost native prize/flags/return");
            e.Run(0x6D6);Check(e.PrizeWrites==1,"Repeated Ice group reward");e=e.Reload(0x2C1);e.Run(0x669);
            Check(e.Map==359&&e.PrizeWrites==1&&e.Flags[0x26]==3,"Saved cleared Ice entrance respawned/rewarded shadows");
        }
        foreach(int door in new[]{0x2C2,0x2C3,0x2C1}){var saved=DoppelgangerAutosaveChecks.Probe(r,door,100);Check(saved[0]==(door==0x2C1?1:0),"Ice shadow safe-save policy changed");Check(DoppelgangerAutosaveChecks.Probe(r,door,0)[0]==0,"Wiped party saved");}
        // The installed accepted dispatcher must target the controlled party
        // member only after all shadows die. No native Jehk state is borrowed.
        for(int mask=0;mask<8;mask++)foreach(int controller in new[]{0,1})foreach(int hp in new[]{0,100}){
            var m=new SpellShuffleMachine(r){P=0x30,DB=0x7E,DP=0,X=0,Y=0};m.Write(0x7E00DC,361,2);m.Write(0x7ECF26,2,1);
            for(int i=0;i<3;i++){m.Write(0x7EE7E7+i*512,DoppelgangerBossArenaRedirect.SHADOW_SPECIES[i],1);m.Write(0x7EE791+i*512,(mask&(1<<i))!=0?128:0,1);m.Write(0x7EE000+i*512,1,1);m.Write(0x7EE182+i*512,hp,2);m.Write(0x7EE02C+i*512,i==1?controller:0,1);}
            m.Stops.Add(0xC1E76D);m.Run(AcceptedSandshipDoppelgangers.Start+0xC00000);
            Check(m.Visits.Contains(0xC1E76D)==(mask==7&&controller==1&&hp>0),"Ice dispatcher ignored actor deaths/controller/wipe");
            if(m.Visits.Contains(0xC1E76D))Check(m.A==0x6D6&&m.Read(0x7E00D4,2)==0x200,"Ice reward dialogue uses wrong event owner");
        }
        return "PASS gated Ice shadows: native3 records/geometry, all8 death masks, controller-owned dispatcher, exact-once66A prize/return, native SRAM continuation/cleared entry and safe autosave/wipe. Manual integration acceptance still required.";
    }
}
