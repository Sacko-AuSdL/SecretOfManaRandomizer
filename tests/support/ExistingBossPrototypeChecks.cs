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
        if(Pilot=="NativeIceShadowsPilot"){access.SetFlag(0x56,3);access.Door(0x2C0);access.Jsr(0x669);}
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
}
