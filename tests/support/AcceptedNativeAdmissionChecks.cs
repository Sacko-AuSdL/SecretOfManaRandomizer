using System;
using System.Linq;
using System.Reflection;
using SoMRandomizer.processing.common;

// Normal production generation, with no prototype installer or pilot flags.
public static class AcceptedNativeAdmissionChecks
{
    static void Check(bool b,string message){if(!b)throw new Exception(message);}
    static readonly BindingFlags Any=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
    public static readonly int[] JabberMaps={317,237,100,238,230,231};
    public static string Pools()
    {
        var slots=BossEncounterRegistry.Destinations();int count=0;
        foreach(var s in slots){var p=BossEncounterRegistry.GetRandomPool(s);Check(p.Length==p.Distinct().Count(),"Duplicate candidate weight");count+=p.Length;}
        foreach(int map in JabberMaps)Check(BossEncounterRegistry.GetRandomPool(slots.Single(s=>s.originalMapNum==map)).Count(b=>b==0x5C)==1,"Missing native Jabber admission");
        bool undine=BossEncounterRegistry.GetRandomPool(VanillaBossMaps.TONPOLE).Contains((byte)0x59);
        int hydras=new[]{100,317,237,231,166,232,246,377}.Count(map=>BossEncounterRegistry.GetRandomPool(slots.Single(s=>s.originalMapNum==map)).Contains((byte)0x6D));
        int worm=BossEncounterRegistry.GetRandomPool(VanillaBossMaps.DOPPELGANGERS).Contains((byte)0x7B)?1:0;
        Check(count==1126+(undine?1:0)+hydras+worm+(NativeReptilePlacements.Admits(377,0x5C)?1:0)+(DoppelgangerEncounterExpansion.JehkBosses.Contains((byte)0x6D)?1:0)+(DoppelgangerEncounterExpansion.JehkBosses.Contains((byte)0x68)?1:0)+NativeAdditionalBurrowPlacements.Candidates(277).Length+NativeAdditionalBurrowPlacements.Candidates(361).Length+2+NativeAdditionalLandingPlacements.Candidates(72).Length+NativeAdditionalLandingPlacements.Candidates(277).Length+NativeAdditionalLandingPlacements.Candidates(361).Length+2+12,"Unexpected production admission delta");
        foreach(var p in new[]{new[]{317,0x58},new[]{237,0x75},new[]{340,0x58},new[]{340,0x61},new[]{340,0x75},new[]{226,0x58},new[]{226,0x73},new[]{226,0x75}})
            Check(!BossEncounterRegistry.GetRandomPool(slots.Single(s=>s.originalMapNum==p[0])).Contains((byte)p[1]),"Authentic prototype publicly enabled");
        return "PASS production Random "+count+" allowed / "+(1444-count)+" blocked; accepted direct additions occur once; all eight authentic imports remain gated.";
    }
    public static string Jabber(byte[] original,byte[] rom,SpellShuffleTestGenerator g,byte[] control,int map,byte[] accepted)
    { return Multipart(original,rom,g,control,map,accepted,0x5C); }
    public static string Hydra(byte[] original,byte[] rom,SpellShuffleTestGenerator g,byte[] control,int map,byte[] accepted)
    { return Multipart(original,rom,g,control,map,accepted,0x6D); }
    static string Multipart(byte[] original,byte[] rom,SpellShuffleTestGenerator g,byte[] control,int map,byte[] accepted,byte boss)
    {
        var slot=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map);int index=slot.originalObjNum;
        var binding=g.LastContext.bossEncounters.Bindings.Single(b=>b.DestinationMap==map);
        Check(binding.SelectedEncounter==boss&&binding.Execution==BossExecutionKind.Direct&&binding.PhysicalMap==map&&!g.LastContext.generatedMaps.ContainsKey(map),"Not production native multipart boss");
        var objects=VanillaMapUtil.getObjects(rom,map);var a=objects[index];var refActor=VanillaMapUtil.getObjects(accepted,map)[index];
        Check(a.ToString()==refActor.ToString(),"Accepted combat actor differs: "+map+" production="+a+" accepted="+refActor);
        int at=VanillaMapUtil.getObjectOffset(rom,map),prior=VanillaMapUtil.getObjectOffset(accepted,map);
        Check(rom.Skip(at).Take(8).SequenceEqual(accepted.Skip(prior).Take(8)),"Accepted display/header differs: "+map+" production="+BitConverter.ToString(rom.Skip(at).Take(8).ToArray())+" accepted="+BitConverter.ToString(accepted.Skip(prior).Take(8).ToArray()));
        var old=VanillaMapUtil.getObjects(control,map);Check(objects.Count==old.Count,"Object count changed");
        for(int i=0;i<objects.Count;i++)if(i!=index)Check(objects[i].ToString()==old[i].ToString(),"Other destination NPC changed");
        foreach(int table in new[]{0x84000,0x85000})Check(rom.Skip(table+map*2).Take(4).SequenceEqual(control.Skip(table+map*2).Take(4)),"Native scenery/trigger boundary changed");
        var cap=(ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",Any).Invoke(null,new object[]{rom,map,0});var cpu=cap.Cpu;
        var bg=cap.Vram.Take(0xC000).ToArray();var defs=cpu.Memory.Skip(0x7FB800).Take(0x1000).ToArray();
        cpu.P=0;cpu.DB=0x7E;cpu.DP=0x200;cpu.S=0x1FF;cpu.A=6;cap.Written.Clear();cpu.Run(0xC22614,true);
        Check(cap.Written.Count>0&&cap.Written.All(x=>x>=0xC000)&&bg.SequenceEqual(cap.Vram.Take(0xC000))&&defs.SequenceEqual(cpu.Memory.Skip(0x7FB800).Take(0x1000)),"Multipart OBJ loader changed native scene/collision");
        for(int p=0x20000;p<0x30000;p++)if((boss!=0x6D||!AcceptedSandshipHydraFrame.Hooks.Any(h=>p>=h&&p<h+5))
            &&(!AcceptedJehkFix3.Has(g.LastContext)||!AcceptedJehkFix3.Hooks.Any(h=>p>=h&&p<h+5)))Check(rom[p]==control[p],"Native AI/hitbox/resource code changed: "+p.ToString("X6"));
        Completion(rom,control,map);
        return "PASS production multipart "+boss.ToString("X2")+" map"+map+": accepted actor/header, native multipart CHR/AI, NPCs, completion/rewards/returns and saved clear state.";
    }
    // Reuse the tracked serialized event and native SRAM/door fixture, including
    // older revisions where this helper is private; no experimental test API needed.
    sealed class Replay
    {
        static readonly Type T=typeof(VampireArenaChecks).GetNestedType("Events",BindingFlags.Public|BindingFlags.NonPublic);
        readonly object value;
        public Replay(byte[] rom){value=Activator.CreateInstance(T,new object[]{rom});}
        Replay(object v){value=v;}
        public byte[] Flags{get{return (byte[])T.GetField("Flags").GetValue(value);}}
        public int Map{get{return (int)T.GetField("Map").GetValue(value);}}
        public int Orbs{get{return (int)T.GetField("Orbs").GetValue(value);}}
        public string State{get{return string.Join(",",Flags)+"|"+Map+"|"+Orbs+"|"+string.Join(",",(System.Collections.Generic.List<int>)T.GetField("Items").GetValue(value));}}
        public void Run(int e){T.GetMethod("Run").Invoke(value,new object[]{e});}
        public void Door(int d){T.GetMethod("Door").Invoke(value,new object[]{d});}
        public Replay Reload(int d){return new Replay(T.GetMethod("Reload").Invoke(value,new object[]{d}));}
    }
    static void Completion(byte[] rom,byte[] control,int map)
    {
        int flag=map==166?0x1A:map==246?0x4E:map==317?0x1B:map==237?0x75:map==100?0x35:map==238?0x45:0x46;
        int start=map==166?7:map==246?6:map==232?5:map==317?3:map==237||map==238?0:map==100?4:map==230?1:3;
        int clear=map==166||map==246?8:map==232?6:map==317?5:map==237||map==238||map==230?2:map==100?8:4;
        int entry=map==317?0x36B:map==237?0x4A3:map==100?0x52E:map==238?0x4B3:0;
        int door=map==166?0x32:map==246?0x2F:map==232?0x3AD:map==230?0x37F:0x395;
        int death=map==166?0x16E:map==246?0x42D:map==232?0x5F7:map==317?0x36A:map==237?0x4A4:map==100?0x52F:map==238?0x4B4:map==230?0x5EF:0x5F3;
        int back=map==166?0x25:map==246?0x2F:map==232?0x3A7:map==317?0x1C3:map==237?0x3F7:map==100?0x09C:map==238?0x348:map==230?0x380:0x396;
        var a=new Replay(rom);var b=new Replay(control);
        foreach(var m in new[]{a,b}){m.Flags[flag]=(byte)start;m.Flags[0x44]=5;foreach(byte f in EventFlags.lostContinentElementOrbFlags)m.Flags[f]=1;if(entry!=0)m.Run(entry);else m.Door(door);m.Run(death);if(map==230||map==231||map==232)m.Run(map==230?0x5E1:map==232?0x5E7:0x5E5);}
        Check(a.Flags[flag]==clear&&a.Orbs==(map==246?0:1)&&a.State==b.State,"Location-owned reward/completion differs from native reference");
        a=a.Reload(back);b=b.Reload(back);Check(a.State==b.State&&a.Flags[flag]==clear,"Native SRAM continuation differs");
        int count=a.Orbs;if(map!=238){if(entry!=0)a.Run(entry);else a.Door(door);}
        var slot=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map);var actor=VanillaMapUtil.getObjects(rom,map)[Math.Max(0,slot.originalObjNum)];bool visible=a.Flags[actor.getEventVisFlag()]>=actor.getEventVisMinimum()&&a.Flags[actor.getEventVisFlag()]<=actor.getEventVisMaximum();
        // Pandora's native room is gated by the vanished entry NPC, rather
        // than an actor visibility flag. Do not invent a boss-clear rewrite.
        if(map==166){var npcs=VanillaMapUtil.getObjects(rom,164).Where(n=>n.getEvent()==0x16D).ToArray();Check(npcs.Length>0&&npcs.All(n=>a.Flags[n.getEventVisFlag()]<n.getEventVisMinimum()||a.Flags[n.getEventVisFlag()]>n.getEventVisMaximum()),"Cleared Pandora entrance NPC remains");}
        else Check((a.Map!=map||!visible)&&a.Orbs==count,"Cleared actor/reward reactivated");
    }
    public static string Undine(byte[] original,byte[] rom,SpellShuffleTestGenerator g,byte[] accepted)
    {
        var c=g.LastContext;Check(c.bossEncounters.Bindings.Single(b=>b.DestinationMap==277).SelectedEncounter==0x59&&!c.generatedMaps.ContainsKey(277),"Undine not public/native");
        var a=VanillaMapUtil.getObjects(rom,277).Single();var old=VanillaMapUtil.getObjects(accepted,277).Single();Check(a.ToString()==old.ToString(),"Accepted Undine Tropicallo actor changed");
        int at=VanillaMapUtil.getObjectOffset(rom,277),p=VanillaMapUtil.getObjectOffset(accepted,277);Check(rom.Skip(at).Take(8).SequenceEqual(accepted.Skip(p).Take(8)),"Accepted Undine geometry/header changed");
        Check(rom.Skip(0x249F3).Take(48).SequenceEqual(accepted.Skip(0x249F3).Take(48)),"Accepted burrow trajectory changed");
        Check(rom.Skip(0x24643).Take(8).SequenceEqual(accepted.Skip(0x24643).Take(8)),"Scoped hook overwrote native Tropicallo table");
        foreach(int map in new[]{277,488,290})foreach(int species in new[]{0x59,0x68})foreach(int index in new[]{0,4,8,12})foreach(int axis in new[]{0,1}){
            int site=axis==0?0x24634:0x2463A;var m=new SpellShuffleMachine(rom){P=0,DP=0x200,DB=0x7E,X=index,Y=0x1234};m.Write(0x7E0287,0xE600,2);m.Write(0x7EE780,species,2);m.Write(0x7E00DC,map,2);m.Stops.Add(0xC00000+site+4);m.Run(0xC00000+site,true);
            // Off-owner reads must retain the current seed's native tables:
            // indexes8/12 belong to Boreal's existing destination operands.
            int expected=map==277&&species==0x59?(axis==0?new[]{17,19}:new[]{9,12})[(index&4)/4]*16:rom[(axis==0?0x24643:0x24645)+index]|rom[(axis==0?0x24644:0x24646)+index]<<8;
            Check(m.A==expected&&m.X==index&&m.Y==0x1234,"Scoped Brambler native fallback changed: map="+map+" species="+species.ToString("X2")+" index="+index+" axis="+axis+" expected="+expected+" actual="+m.A);
        }
        var replay=new Replay(rom);replay.Run(0x233);Check(replay.Flags[0xA0]==1&&replay.Orbs==1,"Undine Orb/clear callback");
        replay=replay.Reload(0x147);replay.Run(0x232);Check(replay.Map==277&&replay.Flags[0xA0]==1,"Undine cleared reload");
        return "PASS public Undine Tropicallo matches accepted actor/header/body positions, scoped Brambler reads and Boreal fallback; original Orb/clear/save continuation.";
    }
}
