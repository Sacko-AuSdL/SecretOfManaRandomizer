using System;
using System.Linq;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;
using SoMRandomizer.config.settings;

public sealed class BossEntryDelayProbeGenerator:SpellShuffleTestGenerator
{
    public string Case,Error;
    protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
    {
        try{
            base.generate(o,r,seed,s,c);
            if(Case=="ice-tiger"&&VanillaMapUtil.getObjects(r,361)[0].getSpecies()!=0x6B){
                // Exact manually accepted Blue Spike/Ice combat operands.
                var target=VanillaMapUtil.getObjects(r,361)[0];var cat=VanillaMapUtil.getObjects(o,VanillaBossMaps.BLUESPIKE.originalMapNum)[VanillaBossMaps.BLUESPIKE.originalObjNum];
                if(cat.getSpecies()!=0x6B)throw new Exception("Wrong native Blue Spike source");
                cat.setXpos(11);cat.setYpos(16);cat.setEvent(target.getEvent());cat.setEventVisFlag(target.getEventVisFlag());cat.setEventVisMinimum(target.getEventVisMinimum());cat.setEventVisMaximum(target.getEventVisMaximum());cat.setLayer2Collision(target.getLayer2Collision());VanillaMapUtil.putObject(r,cat,361,0);
                int[] xs={0x2DD24,0x2DCFE,0x2DD11},ys={0x2DD29,0x2DD03,0x2DD16},x={11,8,15};
                for(int i=0;i<3;i++){r[xs[i]]=(byte)(x[i]*16);r[xs[i]+1]=0;r[ys[i]]=0;r[ys[i]+1]=1;}
            }
            if(Case=="ice-shadows"){
                // Startup-only gated fixture. Ice has no public shadow
                // completion adapter: do not imply full integration acceptance.
                var shadows=VanillaMapUtil.getObjects(o,72);int[] xs={8,11,14};
                for(int i=0;i<3;i++){var a=shadows[i];a.setXpos((byte)xs[i]);a.setYpos(15);a.setEventVisFlag(0x25);a.setEventVisMinimum(0);a.setEventVisMaximum(0);a.setEvent(0);VanillaMapUtil.putObject(r,a,361,i);}
            }
            var ready=c.replacementEvents[0x103];DoppelgangerManualProfile.AddSupplies(ready,false);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);
            var e=new EventScript();
            // Enter the native trap room, then execute its actual trap event.
            // Do not rely on walking from the distant west entrance in an
            // automated fixture, or on a walk-on suppressed by startup103.
            if(Case.StartsWith("ice-")){e.SetFlag(0x56,3);e.Door(0x2C0);e.Jsr(0x669);}
            else if(Case=="ship-shadows"){e.SetFlag(0x28,14);e.Jsr(0x28A);}
            else if(Case=="native-mantis")e.Jsr(0x10C);
            else {e.SetFlag(0x1B,3);e.Jsr(0x36B);}
            ready.InsertRange(ready.Count-1,e);
        }catch(Exception e){Error=e.ToString();throw;}
    }
}

public static class BossEntryDelayChecks
{
    static void Check(bool b,string s){if(!b)throw new Exception(s);}
    const int Timer=CustomRamOffsets.BOSS_ENTRY_DELAY;
    static SpellShuffleMachine Ready(byte[] r){var m=new SpellShuffleMachine(r){P=0x30,DB=0x7E,DP=0};for(int i=0;i<3;i++){m.Write(0x7EE000+512*i,1,1);m.Write(0x7EE182+512*i,100,2);}m.Write(0x7EE02C,1,1);return m;}
    static void Call(SpellShuffleMachine m,int at){m.S=0x1FF;m.Run(at);Check(m.S==0x1FF,"Unbalanced delay stack");}
    public static string Run(byte[] original,byte[] r,RandoContext c,bool scopedIce)
    {
        int tick=c.workingData.getInt(BossEntryDelay.TickRoutine),gate=c.workingData.getInt(BossEntryDelay.GateRoutine);
        foreach(int at in new[]{0xF4CB,0xFD12,0xC481,0xB6A4})Check(r[at]==0x22,"Missing startup hook");
        foreach(int lockAt in new[]{0x7E00D0,0x7E00FF,0x7E0052,0x7E00F1,0x7E00E2,0x7E00E8,0x7EE01C,0x7EE242,0x7EE442}){
            var m=Ready(r);m.Write(Timer,255,1);m.Write(lockAt,lockAt==0x7E00F1?128:lockAt==0x7E00E8?4:lockAt==0x7EE01C?64:1,1);Call(m,tick);Check(m.Read(Timer,1)==255,"Entry lock ignored at "+lockAt.ToString("X6"));
        }
        var ready=Ready(r);ready.Write(Timer,255,1);Call(ready,tick);Check(ready.Read(Timer,1)==60,"Reaction starts before/after control readiness");
        ready.Write(0x7EE21C,64,1); // attacks/healing after the latch must not restart it.
        for(int f=1;f<=60;f++){Call(ready,tick);Check(ready.Read(Timer,1)==60-f,"Timer restarted/accelerated");}
        for(int f=0;f<5;f++){Call(ready,tick);Check(ready.Read(Timer,1)==0,"Repeated grace period");}
        foreach(int counter in new[]{0,1,60,255})foreach(int slot in new[]{0,0x200,0x400,0x600,0x800,0xA00})foreach(int actor in new[]{0,1,128})foreach(int species in new[]{0,0x62,0x9E}){
            var m=Ready(r);m.P=0x21;m.X=slot;m.A=0xAB55;m.Write(Timer,counter,1);m.Write(0x7EE000+slot,actor,1);m.Write(0x7EE1E7+slot,species,1);Call(m,gate);
            Check(((m.P&2)!=0)==(counter!=0&&slot>=0x600&&actor!=0&&species<128),"Gate classified player/NPC/empty/enemy incorrectly");Check(m.A==0xAB55&&m.X==slot&&(m.P&1)==1,"Gate clobbered native registers/carry");
        }
        foreach(int slot in new[]{0,0x600,0x800,0xA00}){
            var m=Ready(r);m.X=slot;m.Write(Timer,60,1);m.Write(0x7EE000+slot,128,1);m.Stops.Add(0xC0F4D1);m.Stops.Add(0xC0F4E2);m.Run(0xC0F4CB,true);Check(m.PC==(slot<0x600?0xC0F4D1:0xC0F4E2),"Ordinary/shadow actor gating failed");
        }
        foreach(int counter in new[]{0,60})foreach(int slot in new[]{0x600,0x800,0xA00}){
            var m=Ready(r);m.P=0;m.X=slot;m.Write(Timer,counter,1);m.Write(0x7EE600,1,1);m.Stops.Add(0xC20003);m.Stops.Add(0xC0FD16);m.Run(0xC0FD12,true);Check(m.PC==(counter==0?0xC20003:0xC0FD16),"Native group controller escaped through an empty/helper slot");
        }
        // Native header execution resets every visit, including same-map reload.
        bool nativeShadows=c.bossEncounters.Bindings.Any(b=>b.DestinationMap==72&&b.SelectedEncounter==0x81);
        foreach(int map in new[]{361,260,317,72}){var m=Ready(r);m.P=0x30;m.Write(Timer,0,1);m.Write(0x7E00DC,map,2);m.Stops.Add(0xC0C486);m.Run(0xC0C481,true);Check(m.Read(Timer,1)==(map==361&&scopedIce||map==72&&nativeShadows?255:0),"Map/reset scope wrong");Check(m.A==map*2&&m.X==0,"Native header lookup inputs changed");}
        foreach(int id in new[]{0x669,0x0F7}){var expected=VanillaEventUtil.getVanillaEvent(original,id);if(c.replacementEvents.ContainsKey(id))Check(c.replacementEvents[id].SequenceEqual(expected),"Native falling/formation changed");}
        Check(!BossEncounterRegistry.GetRandomPool(VanillaBossMaps.TRIPLE_TONPOLE).Contains((byte)0x81),"Ungated Ice shadows admitted");
        return "PASS startup scope, all entry locks, exact60-frame one-shot countdown, party/NPC/empty exclusions, boss+shadow update gates, map/reload reset and native fall/formation preservation.";
    }
    public static string Tiger(byte[] original,byte[] r,RandoContext c,byte[] accepted,byte[] control)
    {
        Check(BossEncounterRegistry.GetRandomPool(VanillaBossMaps.TRIPLE_TONPOLE).Count(id=>id==0x6B)==1,"Blue Spike admission missing or duplicated");
        var b=c.bossEncounters.Bindings.Single(x=>x.DestinationMap==361);Check(b.Execution==BossExecutionKind.Direct&&b.PhysicalMap==361&&b.Capability==BossCapabilityStatus.Implemented,"Tiger still gated/redirected");
        Check(AcceptedDirectBossPlacements.IceSingle(c)==0x6B&&!c.generatedMaps.ContainsKey(361)&&!c.replacementDoors.ContainsKey(0x2C2),"Production did not install the native recipe");
        int at=VanillaMapUtil.getObjectOffset(r,361),old=VanillaMapUtil.getObjectOffset(accepted,361);
        Check(r.Skip(at).Take(32).SequenceEqual(accepted.Skip(old).Take(32)),"Production actor/header/hidden records differ from accepted combat/StageB");
        foreach(int p in NativeArenaLandings.X(0x6B).Concat(NativeArenaLandings.Y(0x6B)))Check(r.Skip(p).Take(2).SequenceEqual(accepted.Skip(p).Take(2)),"Accepted landing operand changed");
        var floor=new DirectBossFloor(r,361,new System.Collections.Generic.Dictionary<byte,byte>(),4);var points=NativeArenaLandings.Targets(361,0x6B);foreach(var p in points)floor.RequirePocket(p.X,p.Y,1,0,255);floor.RequireConnected(11,19,points,0,255);
        // Source init/state selectors and native room's completion tail remain
        // independent of the new startup gate. Prize661 stays destination-owned.
        int ptr=0x20046+0x6B*2,script=0x10000+(original[ptr]|original[ptr+1]<<8);Check(r.Skip(script).Take(22).SequenceEqual(original.Skip(script).Take(22)),"Native tiger init/AI changed");
        var death=c.replacementEvents[0x66A];
        Func<int,int> readLong=p=>control[p]|control[p+1]<<8|control[p+2]<<16;
        int table=readLong(0x1E7A3)-0xC00000,entry=readLong(table+0x66A*3)-0xC00000;
        Check(death.SequenceEqual(control.Skip(entry).Take(death.Count)),"Single-boss Ice completion/prize differs from unchanged destination reference");
        Check(death.Take(12).SequenceEqual(new byte[]{0x29,0x25,0x29,0x25,0x29,0x25,0x30,0x56,5,0x30,0x26,3})||death.Take(12).SequenceEqual(new byte[]{0x29,0x25,0x29,0x25,0x29,0x25,0x30,0x26,5,0x30,0x56,3}),"Native Ice completion flag ownership changed");
        Check(death.Skip(death.Count-5).SequenceEqual(new byte[]{0x1A,0xC3,0x17,0x15,0}),"Native Ice return/music tail changed");
        foreach(int hp in new[]{0,100}){var boss=DoppelgangerAutosaveChecks.Probe(r,0x2C2,hp);Check(boss[0]==0&&boss[1]==0x2D0,"Boss entry overwrote safe save");var approach=DoppelgangerAutosaveChecks.Probe(r,0x2C1,hp);Check(approach[0]==(hp==0?0:1),"Native approach autosave/wipe policy changed");}
        Check(DoppelgangerAutosaveChecks.LoadDoor(r,0x2C1,0x2C2)==0x2C1,"Reload resumes inside uncleared boss room");
        return "PASS production Blue Spike/Ice matches accepted StageB actor/header and three landing setters; native scenery/floor, single-death completion/return and safe-save policy; startup delay installed. No new manual acceptance claimed.";
    }
}
