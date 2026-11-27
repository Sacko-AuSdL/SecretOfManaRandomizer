using System;
using System.Linq;
using System.Reflection;
using SoMRandomizer.processing.common;

public static class AcceptedNativeRoundChecks
{
    static void Check(bool b,string s){if(!b)throw new Exception(s);}
    static int Long(byte[] r,int at){return r[at]|r[at+1]<<8|r[at+2]<<16;}
    public static string Worm(byte[] o,byte[] r,SpellShuffleTestGenerator g,byte[] accepted)
    {
        var c=g.LastContext;var binding=c.bossEncounters.Bindings.Single(b=>b.DestinationMap==72);
        Check(binding.SelectedEncounter==0x7B&&binding.PhysicalMap==72&&binding.Execution==BossExecutionKind.Direct&&!c.generatedMaps.ContainsKey(72),"Worm not production-native");
        var actors=VanillaMapUtil.getObjects(r,72);Check(actors[0].ToString()==VanillaMapUtil.getObjects(accepted,72)[0].ToString(),"Accepted Worm actor differs");
        Check(actors.Count==3&&actors.Skip(1).All(a=>a.getEventVisFlag()==0&&a.getEventVisMinimum()==15),"Native shadow records reactivated");
        int at=VanillaMapUtil.getObjectOffset(r,72),old=VanillaMapUtil.getObjectOffset(accepted,72);Check(r.Skip(at).Take(8).SequenceEqual(accepted.Skip(old).Take(8)),"Accepted native header changed");
        foreach(int table in new[]{0x84000,0x85000})Check(r.Skip(table+144).Take(4).SequenceEqual(accepted.Skip(table+144).Take(4)),"Jehk scenery/pointers changed");
        int start=Long(r,0x220FC)-0xC00000,prior=Long(accepted,0x220FC)-0xC00000;
        Check(r.Skip(start).Take(AcceptedJehkFix3.End-AcceptedJehkFix3.Start).SequenceEqual(accepted.Skip(prior).Take(AcceptedJehkFix3.End-AcceptedJehkFix3.Start)),"Accepted owned-segment priority differs");
        int init=0x10000+(o[0x20046+0x7B*2]|o[0x20047+0x7B*2]<<8);Check(r.Skip(init).Take(15).SequenceEqual(o.Skip(init).Take(15)),"Native Worm subtype/action/graphics initialization changed");
        var spawn=new SpellShuffleMachine(r){P=0,DP=0x200,DB=0x7E,X=0xE600};spawn.Write(0x7E0287,0xE600,2);spawn.Write(0x7EE600,1,2);spawn.Write(0x7E0E60,1,1);spawn.Write(0x7EE672,0x6BB,2);spawn.Write(0x7EE62B,224,2);spawn.Write(0x7EE632,256,2);spawn.Run(0xC274F9,true);
        Check(Enumerable.Range(1,8).All(i=>spawn.Read(0x7EE68E+i*512,2)==(i<7?0x77A7:0x77BF)&&spawn.Read(0x7EE672+i*512,2)==0),"Native eight-helper lifecycle/child callback differs");
        var cap=(ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,new object[]{r,72,0});var m=cap.Cpu;var bg=cap.Vram.Take(0xC000).ToArray();
        m.P=0;m.DB=0x7E;m.DP=0x200;m.S=0x1FF;m.A=0x14;cap.Written.Clear();m.Run(0xC22614,true);Check(cap.Written.Count>0&&cap.Written.All(p=>p>=0xC000)&&bg.SequenceEqual(cap.Vram.Take(0xC000)),"Worm CHR overwrites native scenery");
        var e=new SystematicBossStageBChecks.Machine(r);e.Flags[0x3F]=4;e.Door(0x304);e.Run(0x3DB);Check(e.Map==72,"Native entry lost");e.Run(0x6BB);
        Check(e.Map==18&&e.Flags[0x3F]==6&&e.Orbs==0,"Jehk native prize/return contract");int writes=e.PrizeWrites,items=e.Items.Count;e=e.Reload(0x38);e.Run(0x3DB);e.Run(0x6BB);Check(e.Map==18,"Saved native entry return changed");e.Run(0x4E5);Check(e.Map==17&&e.Calls.Contains(0x460)&&e.PrizeWrites==writes&&e.Items.Count==items&&e.Flags[0x3F]==6,"Saved clear state/reward duplication map="+e.Map+" writes="+e.PrizeWrites+"/"+writes+" items="+e.Items.Count+"/"+items+" flag="+e.Flags[0x3F]);
        foreach(int hp in new[]{0,100})Check(DoppelgangerAutosaveChecks.Probe(r,0x304,hp)[0]==0,"Boss entry overwrote safe autosave");
        return "PASS production Worm/Jehk: accepted actor/header/segment-priority parity, eight native helpers and subtype, destination-only prize/no Orb, exactly-once return/reload, native autosave/wipe guards.";
    }
}
