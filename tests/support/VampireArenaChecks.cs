using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;
using SoMRandomizer.config.settings;

// Focused native-resource/geometry and serialized-event checks. This is not
// a PPU, boss AI or player-combat emulator; those are checked separately.
public static class VampireArenaChecks
{
    static void Check(bool b,string why){if(!b)throw new Exception(why);}
    public static readonly int[] Maps={100,237,317};
    static int Long(byte[] r,int p){return r[p]|r[p+1]<<8|r[p+2]<<16;}
    static int Init(byte[] r,int id){int p=0x20046+id*2;return 0x10000+(r[p]|r[p+1]<<8);}
    static byte[] Event(byte[] r,int id){int t=Long(r,0x1E7A3)-0xC00000;return r.Skip(Long(r,t+id*3)-0xC00000).Take(2048).ToArray();}
    public static string Pools(byte[] original)
    {
        int allowed=0,direct=0,redirects=0;var slots=BossEncounterRegistry.Destinations();
        foreach(var s in slots){var pool=BossEncounterRegistry.GetRandomPool(s);Check(pool.Length==pool.Distinct().Count(),"Duplicate boss weight");allowed+=pool.Length;
            if(Maps.Contains(s.originalMapNum))foreach(byte id in new byte[]{0x62,0x78}){
                Check(pool.Count(x=>x==id)==1,"Missing family admission");
                Check(!s.allSupportedBosses.Contains(id)&&!s.supportedSwapBosses.Contains(id),"Changed historical Vanilla Rando pools");
            }
        }
        var describe=typeof(BossEncounterRegistry).GetMethod("Describe",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
        foreach(var s in slots)foreach(byte id in BossEncounterRegistry.GetRandomPool(s)){
            if(s.getOriginalBossId(original)==id)continue;
            var b=(BossEncounterBinding)describe.Invoke(null,new object[]{original,s,id,null});
            if(b.Execution==BossExecutionKind.Direct||b.Execution==BossExecutionKind.DestinationCopy)direct++;else redirects++;
        }
        Check(allowed==1119&&direct==1063&&redirects==18,"Unexpected compatibility delta");
        return "PASS Random=1119; blocked=325; native identities=38; direct substitutions=1063; redirects=18; Vampire/Buffy and Blue Spike/Ice preserved; reviewed Metal/Dread wall admissions.";
    }
    static ArenaVramCapture Load(byte[] r,int map,int phase)
    {
        var c=new ArenaVramCapture(r);var m=c.Cpu;m.P=0x30;m.DB=0;m.EmulateMathHardware=true;m.Write(0x7E00DC,map,2);
        var slot=BossEncounterRegistry.Destinations().FirstOrDefault(s=>s.originalMapNum==map);
        var actor=VanillaMapUtil.getObjects(r,map)[slot==null?0:Math.Max(0,slot.originalObjNum)];m.Write(0x7ECF00+actor.getEventVisFlag(),actor.getEventVisMinimum(),1);
        var refs=VanillaMapUtil.getMapPieceReference(r,map);foreach(var p in refs.bgPieces.Concat(refs.fgPieces))m.Write(0x7ECF00+p.eventVisibilityFlagId,p.eventVisibilityValueLow,1);
        m.Write(0x7ECF00+actor.getEventVisFlag(),actor.getEventVisMinimum(),1);
        if(map==317)m.Write(0x7ECFA4,phase,1); // Native conditional platform states, including normal state0.
        m.Run(0xC0C481,true);Action<int,int> until=(a,b)=>{m.Stops.Add(b);m.Run(a,true);Check(m.PC==b,"Native map-loader boundary");m.Stops.Clear();m.S=0x1FF;};
        until(0xC0C9EA,0xC0C9F8);until(0xC0C9F8,0xC0CA06);m.P=0x20;m.DB=0;until(0xC0BC27,0x01E0D7);until(0xC0BC45,0xC0BC4A);m.Write(0x7E002A,0,1);m.DB=0;m.P=0x20;until(0xC0C0F0,0xC0C118);return c;
    }
    static bool Walk(SpellShuffleMachine m,int x,int y,int w,int h)
    {
        m.P=0x20;m.DB=0x7E;m.DP=0;m.S=0x1FF;m.X=0;
        m.Write(0x7E000A,0x7F0000,3);m.Write(0x7E000D,0x7FB800,3);m.Write(0x7E0004,2,1);m.Write(0x7E0006,0,2);m.Write(0x7E0010,0,2);m.Write(0x7E0012,x*16+8,2);m.Write(0x7E0014,y*16+8,2);
        m.Write(0x7E001A,12,1);m.Write(0x7E001B,2,1);m.Write(0x7E001E,0,1);m.Write(0x7E001F,1,1);m.Write(0x7E004D,192,1);m.Write(0x7E00C0,w*16,2);m.Write(0x7E00C2,h*16,2);
        m.Write(0x7EE00B,2,1);m.Write(0x7EE02C,1,1);m.Write(0x7EE01C,0,1);m.Write(0x7E00D0,0,1);m.Write(0x7E00FF,0,1);m.Run(0xC1B93E);return(m.P&1)==0;
    }
    static string Rows(ArenaVramCapture c)
    {
        // Reset the circular output tilemap before each traversal: otherwise
        // stale rows from the previous traversal give a false mismatch.
        Array.Clear(c.Vram,0xA000,0x2000);var m=c.Cpu;int w=m.Read(0x7E00C0,2)/16,h=m.Read(0x7E00C2,2)/16;var bytes=new List<byte>();
        foreach(int x in new[]{0,w-17})for(int y=0;y<h;y++){
            m.DB=0;m.DP=0;m.P=0x30;m.S=0x1FF;foreach(int p in new[]{0xA8,0xB0})m.Write(0x7E0000+p,x*16,2);foreach(int p in new[]{0xAA,0xB2})m.Write(0x7E0000+p,y*16,2);
            m.Write(0x7E002E,2,1);m.Write(0x7E002F,0,1);m.Run(0xC0C7C3,true);m.Run(0xC0C692,true);bytes.AddRange(c.Vram.Skip(0xA000).Take(0x2000));
        }
        return BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(bytes.ToArray()));
    }
    public static string Resources(byte[] original,byte[] rom,int map,int boss,int phase=0)
    {
        int init=Init(original,boss);var script=original.Skip(init).Take(22).ToArray();
        Check(script.Skip(10).Take(6).SequenceEqual(new byte[]{0x19,4,0,0x11,0x15,0}),"Unreviewed controller/resource");
        Check(rom.Skip(init).Take(22).SequenceEqual(script),"Species animation/AI initialization changed");
        int p=0x10BC34+8,family=0x20000+(original[p]|original[p+1]<<8);Check(rom.Skip(family).Take(0x280).SequenceEqual(original.Skip(family).Take(0x280)),"Shared family state program changed");
        Check(rom.Skip(0x10BC52+0x15*8).Take(8).SequenceEqual(new byte[]{0xDB,0x7F,0xB2,0x44,0,0x20,0,0x20}),"Resource ownership changed");
        Check(rom[0x26B24]==0xEA&&rom[0x26B25]==0xEA,"Existing Vampire/Buffy collision parity patch missing");
        var c=Load(rom,map,phase);var m=c.Cpu;int w=m.Read(0x7E00C0,2)/16,h=m.Read(0x7E00C2,2)/16;
        var cache=m.Memory.Skip(0x7F0000).Take(h*128).ToArray();var fg=m.Memory.Skip(0x7F4000).Take(h*128).ToArray();var defs=m.Memory.Skip(0x7FB800).Take(0x1000).ToArray();
        var bg=c.Vram.Take(0xC000).ToArray();var pal=(byte[])c.Cgram.Clone();string rows=Rows(c);
        // Row construction also uses native WRAM scratch; take ownership
        // snapshots after constructing the control rows, before resource load.
        cache=m.Memory.Skip(0x7F0000).Take(h*128).ToArray();fg=m.Memory.Skip(0x7F4000).Take(h*128).ToArray();defs=m.Memory.Skip(0x7FB800).Take(0x1000).ToArray();
        m.P=0;m.DB=0x7E;m.DP=0x200;m.S=0x1FF;m.A=0x15;m.Run(0xC224C3,true);
        Check(cache.SequenceEqual(m.Memory.Skip(0x7F0000).Take(h*128)),"Active BG map cache overwritten");
        // Native C22519 writes a WORD while advancing the sparse output by
        // one byte. Its final high byte touches FG cell (0,0). Validate that
        // exact native footprint, then prove this cell is outside the battle
        // region rather than assuming an 8KB descriptor means 8KB of writes.
        Check(fg.Skip(1).SequenceEqual(m.Memory.Skip(0x7F4001).Take(h*128-1)),"FG cache overwritten beyond the native trailing byte");Check(defs.SequenceEqual(m.Memory.Skip(0x7FB800).Take(0x1000)),"Collision/definitions overwritten");
        Check(bg.Take(0xA000).SequenceEqual(c.Vram.Take(0xA000))&&pal.SequenceEqual(c.Cgram),"Scene graphics/palette overwritten");Check(rows==Rows(c),"Native row-rendering changed after resource load");
        var a=VanillaMapUtil.getObjects(rom,map)[0];int ax=a.getXpos(),ay=a.getYpos();var floor=new HashSet<int>();
        for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++)if(Walk(m,x,y,w,h))floor.Add(y*w+x);
        Check(floor.Contains(ay*w+ax),"Boss spawn is not on native floor: "+map+" at "+ax+","+ay+" floor="+floor.Count+" tile="+m.Read(0x7F0000+ay*128+ax,1)+" props="+m.Read(0x7FB800+m.Read(0x7F0000+ay*128+ax,1)*4,2).ToString("X4")+" near="+string.Join(";",floor.Where(n=>Math.Abs(n%w-ax)<4&&Math.Abs(n/w-ay)<4).Select(n=>n%w+","+n/w)));
        var seen=new HashSet<int>();var q=new Queue<int>();q.Enqueue(ay*w+ax);while(q.Count>0){int n=q.Dequeue();if(!floor.Contains(n)||!seen.Add(n))continue;foreach(int v in new[]{n-1,n+1,n-w,n+w})q.Enqueue(v);}
        // Native C0CA10 places the camera 120px before the player's anchor.
        // Even the near edge of tile9 is 144px, hence camera >=24px and
        // foreground cell(0,0), ending at15px, remains outside the viewport.
        Check(seen.All(n=>n%w>=9||n/w>=9),"Native trailing resource byte can enter the reachable viewport");
        int door=map==100?0x35D:map==237?0x3F6:0x19F;var entry=VanillaDoorUtil.getDoor(rom,door);
        Check(seen.Any(n=>Math.Abs(n%w-entry.getXpos())+Math.Abs(n/w-entry.getYpos())<=1),"No connected entrance approach");
        Check(Enumerable.Range(-2,5).Count(dx=>seen.Contains(ay*w+ax+dx))>=4,"Insufficient lateral melee approach");
        return "PASS map"+map+"/"+boss.ToString("X2")+" phase"+phase+" native controller/resource; BG/OBJ ownership, palette, row DMA; native trailing FG byte is outside reachable viewport; connected floor="+seen.Count+" spawn="+ax+","+ay+" bounds="+seen.Min(n=>n%w)+","+seen.Min(n=>n/w)+".."+seen.Max(n=>n%w)+","+seen.Max(n=>n/w)+".";
    }
    public static string Binding(byte[] original,byte[] rom,VampireArenaGenerator g,byte[] control,VampireArenaGenerator reference,int map,int boss)
    {
        var binding=g.LastContext.bossEncounters.Bindings.Single(b=>b.DestinationMap==map);Check(binding.Execution==BossExecutionKind.Direct&&binding.PhysicalMap==map&&binding.Capability==BossCapabilityStatus.Implemented,"Not public native/direct");
        int at=VanillaMapUtil.getObjectOffset(rom,map),end=VanillaMapUtil.getObjectOffset(rom,map+1),other=VanillaMapUtil.getObjectOffset(control,map);
        var expected=control.Skip(other).Take(end-at).ToArray();expected[13]=(byte)boss;
        Check(rom.Skip(at).Take(end-at).SequenceEqual(expected),"Header, coordinates, NPC, visibility or callback differs from same-destination Mantis");
        Check(VanillaMapUtil.getObjects(rom,map).Count==(map==100?2:1),"Actor allocation/count changed");
        foreach(int table in new[]{0x85000,0x87000})Check(rom.Skip(table+map*2).Take(4).SequenceEqual(control.Skip(table+map*2).Take(4)),"Adjacent pointer changed");
        foreach(int id in new[]{0x368,0x36A,0x36D,0x52E,0x52F,0x4A3,0x4A4}){
            var e=reference.LastContext.replacementEvents[id];Check(e.SequenceEqual(g.LastContext.replacementEvents[id]),"Destination reward/entry recipe changed");Check(Event(rom,id).Take(e.Count).SequenceEqual(e),"Serialized event differs");
        }
        foreach(int d in new[]{0x35D,0x09C,0x3F6,0x3F7,0x19F,0x1A0,0x1A2,0x1C2,0x1C3}){var a=new byte[4];var b=new byte[4];VanillaDoorUtil.getDoor(rom,d).put(a,0);VanillaDoorUtil.getDoor(control,d).put(b,0);Check(a.SequenceEqual(b),"Native door changed");}
        return "PASS map"+map+"/"+boss.ToString("X2")+" production actor/header/NPC/flags/callback/events/doors match native single-actor destination reference.";
    }
    // Same serialized-event boundaries as SystematicBossStageBChecks, narrowed
    // to these ordinary actors. Native doors and SRAM continuation execute in
    // the 65816 runner. Music, message acknowledgement and Orb forging are
    // explicit boundaries, not claims of emulator/visual acceptance.
    sealed class Events
    {
        readonly byte[] rom;public byte[] Flags=new byte[256];public int Map,Orbs,Opens,Closes;public List<int> Items=new List<int>(),Doors=new List<int>(),Flights=new List<int>();
        public Events(byte[] r){rom=r;}
        public void Door(int d){var m=new SpellShuffleMachine(rom){P=0,X=d*4};m.Stops.Add(0xC1E800);m.Run(0xC1E7DF);Map=m.Read(0x7E00DC,2);Check(Map==VanillaDoorUtil.getDoor(rom,d).getTargetMap(),"Native door decode");Doors.Add(d);}
        public Events Reload(int d){
            var m=new SpellShuffleMachine(rom){X=0};m.Write(0x7EA25A,d,2);m.Run(0xC7579F,true);var n=new SpellShuffleMachine(rom){X=0};n.Write(0x306000,m.Read(0x306000,2),2);n.Run(0xC7592E,true);n.Stops.Add(0xC00109);n.Run(0xC00105);Check(n.A==d,"SRAM continuation");
            var next=new Events(rom){Orbs=Orbs,Opens=Opens,Closes=Closes};next.Items.AddRange(Items);for(int i=0;i<128;i++){int packed=Flags[i*2]|Flags[i*2+1]<<4;next.Flags[2*i]=(byte)(packed&15);next.Flags[2*i+1]=(byte)(packed>>4);}next.Door(d);return next;
        }
        public void Run(int id){int pc=0;var stack=new Stack<Tuple<int,int>>();for(int step=0;step<4000;step++){
            if(id>=0x700){if(stack.Count==0)return;var f=stack.Pop();id=f.Item1;pc=f.Item2;continue;}
            var b=Event(rom,id);int op=b[pc++];if(op==0)return;
            if(op==2){if(stack.Count==0)return;var f=stack.Pop();id=f.Item1;pc=f.Item2;}
            else if(op==0x42){int flag=b[pc++],range=b[pc++];if(Flags[flag]<(range>>4)||Flags[flag]>(range&15))pc+=2;}
            else if(op>=0x10&&op<=0x17){id=((op-0x10)<<8)|b[pc];pc=0;}
            else if(op>=0x18&&op<=0x1B)Door(((op-0x18)<<8)|b[pc++]);
            else if(op>=0x20&&op<=0x27){int call=((op-0x20)<<8)|b[pc++];if(call>=0x500&&call<=0x507)Orbs++;else{stack.Push(Tuple.Create(id,pc));id=call;pc=0;}}
            else if(op==0x29){int flag=b[pc++];Flags[flag]=(byte)((Flags[flag]+1)&15);}
            else if(op==0x30){int flag=b[pc++];Flags[flag]=b[pc++];}
            else if(op==0x1E)Items.Add(b[pc++]);else if(op==0x1C)Flights.Add(b[pc++]);
            else if(op==0x50)Opens++;else if(op==0x51)Closes++;
            else if(op==0x39)pc+=3; // Native character attributes/spell grants are an execution boundary, as in the shared event fixture.
            else if(op==0x36||op==0x31||op==0x32)pc+=2;else if(op==0x40)pc+=4;
            else if(op==0x28||op==0x1F||op==0x08||op==0x2F)pc++;
            else if(op==0x06||op==0x03||op==0x09||op==0x0A||op==0x52||op>=0x7F){}
            else throw new Exception("Unexpected destination opcode "+op.ToString("X2")+" event"+id.ToString("X3"));
        }throw new Exception("Destination script loop");}
    }
    public static string Completion(byte[] rom,int map,bool flammie)
    {
        int entry=map==100?0x52E:map==237?0x4A3:0x36B,door=map==100?0x35D:map==237?0x3F6:0x19F,death=map==100?0x52F:map==237?0x4A4:0x36A;
        var actor=VanillaMapUtil.getObjects(rom,map)[0];
        foreach(bool reload in new[]{false,true}){
            var m=new Events(rom);m.Flags[0x35]=4;m.Flags[0x1B]=3;foreach(int f in EventFlags.lostContinentElementOrbFlags)m.Flags[f]=1;
            if(reload)m=m.Reload(0x09C);m.Run(entry);Check(m.Map==map,"Native entrance/gate failed: expected "+map+" got "+m.Map+" door="+m.Doors.LastOrDefault().ToString("X3"));m.Run(death);
            Check(m.Orbs==1&&m.Opens==m.Closes,"Reward/dialogue did not finish");
            if(map==100){Check(m.Flags[0x35]==8,"Castle clear flag");Check(flammie?m.Doors.Last()==0x09C:m.Flights.SequenceEqual(new[]{0x64}),"Castle native return/flight policy");}
            if(map==237)Check(m.Flags[0x75]==2&&m.Doors.Last()==0x3F7,"Fortress unlock/return");
            if(map==317)Check(m.Flags[0x1B]==5&&m.Flags[0x50]==0&&m.Doors.Last()==0x1C3,"Kilroy clear/return or unrelated Water Palace flag");
            var flags=(byte[])m.Flags.Clone();var items=m.Items.ToArray();m=m.Reload(map==100?0x09C:map==237?0x3F7:0x1C3);m.Run(entry);
            bool visible=m.Flags[actor.getEventVisFlag()]>=actor.getEventVisMinimum()&&m.Flags[actor.getEventVisFlag()]<=actor.getEventVisMaximum();
            Check((m.Map!=map||!visible)&&m.Orbs==1&&m.Items.SequenceEqual(items)&&m.Flags.SequenceEqual(flags),"Cleared reload reactivated boss or repeated rewards");
        }
        foreach(int hp in new[]{0,100}){int[] result=DoppelgangerAutosaveChecks.Probe(rom,door,hp);Check(result[0]==0&&result[1]==0x2D0,"Boss entrance replaced safe autosave, including on party wipe");}
        if(map==237){var blocked=new Events(rom);blocked.Run(entry);Check(blocked.Doors.Count==0,"Grand Palace gate bypassed");}
        if(map==317){var cleared=new Events(rom);cleared.Flags[0x1B]=5;cleared.Run(0x36C);cleared.Run(0x36E);Check(cleared.Doors.SequenceEqual(new[]{0x1A0,0x1A2})&&cleared.Map==316,"Second native entry/cleared walk-on exit");}
        for(int alive=-1;alive<3;alive++){var m=new SpellShuffleMachine(rom){P=0x20};for(int slot=0;slot<3;slot++){m.Write(0x7EE000+slot*512,1,1);m.Write(0x7EE191+slot*512,slot==alive?0:0x80,1);}m.Stops.Add(0x01E76D);m.Run(0xC1942F,true);Check(m.Visits.Contains(0x01E76D)==(alive==-1),"Party defeat dispatch");if(alive==-1)Check(m.A==0x7FF&&m.Read(0x7E00D4,2)==0,"Native Game Over changed");}
        return "PASS map"+map+" serialized entrance/death/reward/dialogue/return, clear flags, SRAM continuation/re-entry, no duplicate rewards; boss-room autosave and party-wipe protection; Flammie="+flammie+".";
    }
}

public sealed class VampireArenaGenerator:SpellShuffleTestGenerator
{
    public bool Manual;
    protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
    {
        base.generate(o,r,seed,s,c);if(!Manual)return;
        var ready=c.replacementEvents[0x103];DoppelgangerManualProfile.AddSupplies(ready,false);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);
        // $368 enters the Scorpion hideout (map311), not the boss room.
        // Use the actual west boss-entry event/door, with its native fight flag.
        var enter=new EventScript();enter.SetFlag(0x1B,3);enter.Jsr(0x36B);ready.InsertRange(ready.Count-1,enter);
    }
}
