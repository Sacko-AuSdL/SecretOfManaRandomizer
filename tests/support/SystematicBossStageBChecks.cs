using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.processing.common;

// Runs final serialized destination events, native door decoding, continuation
// writer/reader and autosave policy. Animation, PPU and combat are boundaries.
public static class SystematicBossStageBChecks
{
    static void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    public static int ApproachDoor(SystematicBossRecipe p)
    {
        switch(p.Map){case 340:return 0x194;case 364:return 0x2C9;case 361:return 0x2C1;case 72:return 0x305;case 204:return 0x376;case 377:return 0x33A;default:throw new Exception("No accepted combat recipe for Stage B.");}
    }
    static int Long(byte[] r,int at){return r[at]|r[at+1]<<8|r[at+2]<<16;}
    static byte[] Event(byte[] r,int id)
    {
        int table=Long(r,0x1E7A3)-0xC00000,at=Long(r,table+id*3)-0xC00000;
        return r.Skip(at).Take(2048).ToArray();
    }
    public sealed class Machine
    {
        public byte[] Flags=new byte[256];
        public byte[] ActorStatus=new byte[3];
        public int Map,Orbs,HPHeals,MPHeals,PrizeWrites;
        public List<int> Doors=new List<int>(),Calls=new List<int>(),Items=new List<int>(),FlammieDepartures=new List<int>();
        readonly byte[] rom;
        public Machine(byte[] r){rom=r;Flags[0x3F]=4;Flags[0x0B]=2;}
        public void Door(int d)
        {
            var native=new SpellShuffleMachine(rom){P=0,X=d*4};
            native.Stops.Add(0xC1E800);native.Run(0xC1E7DF);
            int map=native.Read(0x7E00DC,2);
            Check(map==VanillaDoorUtil.getDoor(rom,d).getTargetMap(),"Native door decode differs.");
            Map=map;Doors.Add(d);
        }
        public Machine Reload(int d)
        {
            var m=new SpellShuffleMachine(rom){X=0};m.Write(0x7EA25A,d,2);m.Run(0xC7579F,true);
            int stored=m.Read(0x306000,2);
            var n=new SpellShuffleMachine(rom){X=0};n.Write(0x306000,stored,2);n.Run(0xC7592E,true);
            n.Stops.Add(0xC00109);n.Run(0xC00105);
            Check(n.A==d,"Native save/load continuation changed.");
            var saved=new byte[128];for(int i=0;i<128;i++)saved[i]=(byte)(Flags[2*i]|Flags[2*i+1]<<4);
            var loaded=new Machine(rom){Orbs=Orbs,HPHeals=HPHeals,MPHeals=MPHeals,PrizeWrites=PrizeWrites};
            loaded.Items.AddRange(Items);loaded.FlammieDepartures.AddRange(FlammieDepartures);
            for(int i=0;i<128;i++){loaded.Flags[2*i]=(byte)(saved[i]&15);loaded.Flags[2*i+1]=(byte)(saved[i]>>4);}
            loaded.Door(n.A);return loaded;
        }
        public void Run(int id) { RunFrom(id,0,false); }
        // Explicit bytecode entry point for checking a verified unchanged visual prefix's reset/door tail.
        public void RunFrom(int id,int offset,bool stopAfterDoor)
        {
            int pc=offset;var stack=new Stack<Tuple<int,int>>();
            for(int steps=0;steps<8000;steps++)
            {
                // Existing music and visual/party initialization subroutines
                // are explicit boundaries. Their requested IDs are recorded.
                if(id>=0x700 || id==0x410 || id==0x0F7 || id==0x41B) {
                    if(id==0x41B)HPHeals++;
                    if(stack.Count==0)return;var f=stack.Pop();id=f.Item1;pc=f.Item2;continue;
                }
                var b=Event(rom,id);int op=b[pc++];
                if(op==0)return;
                if(op==2){if(stack.Count==0)return;var f=stack.Pop();id=f.Item1;pc=f.Item2;}
                else if(op==0x42){int flag=b[pc++],range=b[pc++];if(Flags[flag]<(range>>4)||Flags[flag]>(range&15))pc+=2;}
                else if(op>=0x10&&op<=0x17){id=((op-0x10)<<8)|b[pc];pc=0;Calls.Add(id);}
                else if(op>=0x18&&op<=0x1B){Door(((op-0x18)<<8)|b[pc++]);if(stopAfterDoor)return;}
                else if(op>=0x20&&op<=0x27){int call=((op-0x20)<<8)|b[pc++];Calls.Add(call);
                    if(call>=0x500&&call<=0x507)Orbs++;
                    else{stack.Push(Tuple.Create(id,pc));id=call;pc=0;}}
                else if(op==0x29){int flag=b[pc++];Flags[flag]=(byte)((Flags[flag]+1)&15);if(flag==0x37)PrizeWrites++;}
                else if(op==0x30){int flag=b[pc++];Flags[flag]=b[pc++];if(flag==0x37)PrizeWrites++;}
                // Native flight animation/world-map loading is a boundary, recorded separately from doors.
                else if(op==0x1C)FlammieDepartures.Add(b[pc++]);
                else if(op==0x1E)Items.Add(b[pc++]);
                else if(op==0x4A){pc--;pc+=DoppelgangerEventMachine.NativeActorAdvance(rom,b.Skip(pc).Take(6).ToArray(),ActorStatus);}
                else if(op==0x36)pc+=2;
                else if(op==0x40)pc+=4;
                else if(op==0x31||op==0x32)pc+=2;
                else if(op==0x28||op==0x1F||op==0x08)pc++;
                else if(op==0x2F){if(b[pc++]==0x84)MPHeals++;}
                else if(op==0x06||op==0x03||op==0x09||op==0x0A||op==0x50||op==0x51||op==0x52||op>=0x7F){}
                else throw new Exception("Unmodelled opcode "+op.ToString("X2")+" event "+id.ToString("X3")+" pc "+(pc-1));
            }
            throw new Exception("Destination event did not finish.");
        }
    }
    static void Trigger(byte[] r,int map,int request){Check(VanillaMapUtil.getTriggers(r,map).Contains((ushort)request),"Missing native entrance/exit trigger.");}
    static void Enter(SystematicBossRecipe p,Machine m,byte[] r)
    {
        if(p.Map==364){Trigger(r,365,0xAC8);m.Door(0x2C8);Trigger(r,363,0x66B);m.Run(0x66B);}
        if(p.Map==361){Trigger(r,359,0xAC0);m.Door(0x2C0);m.Run(0x668);Trigger(r,360,0x669);m.Run(0x669);}
        if(p.Map==72){Trigger(r,17,0xB04);m.Door(0x304);m.Run(0x3DB);}
        if(p.Map==204){Trigger(r,203,0xB75);m.Door(0x375);m.Run(0x5EC);}
        if(p.Map==377){Check(VanillaMapUtil.getObjects(r,387)[2].getEvent()==0x51D,"Native Metal entrance NPC missing.");m.Run(0x51D);}
    }
    static bool Alive(SystematicBossRecipe p,Machine m,byte[] rom)
    {
        var a=VanillaMapUtil.getObjects(rom,p.Map)[0];int f=m.Flags[a.getEventVisFlag()];
        return f>=a.getEventVisMinimum()&&f<=a.getEventVisMaximum();
    }
    static void Kill(SystematicBossRecipe p,Machine m,byte[] r){if(m.Map==p.Map&&Alive(p,m,r)){if(p.Boss==0x81){for(int i=0;i<3;i++)m.ActorStatus[i]=128;m.Run(0x6D6);}else m.Run(VanillaMapUtil.getObjects(r,p.Map)[0].getEvent());}}
    static void SavePolicy(byte[] r,int door,bool allowed)
    {
        int[] s=SandshipTripleTonpoleChecks.Autosave(r,door,100);
        Check(s[0]==(allowed?1:0)&&s[1]==(allowed?door:0x2D0),"Autosave policy differs for "+door.ToString("X3"));
        Check(SandshipTripleTonpoleChecks.Autosave(r,door,0)[0]==0,"Party defeat overwrote safe save.");
    }
    public static string WallDiagnostic(byte[] original,byte[] rom)
    {
        var floor=new DirectBossFloor(rom,377,new Dictionary<byte,byte>{{0x34,3}},4);
        foreach(int y in new[]{14,18})foreach(bool left in new[]{true,false}){
            var m=new SpellShuffleMachine(rom){P=0,DP=0,DB=0x7E};
            m.Write(0x7E0087,0xE800,2);m.Write(0x7EE8B0,0xE600,2);
            m.Write(0x7EE62B,15*16,2);m.Write(0x7EE632,y*16,2);
            m.Stops.Add(left?0xC27FCE:0xC2811F);m.Run(left?0xC27FB5:0xC28106);
            int x=m.Read(0x7EE82B,2)/16,ey=m.Read(0x7EE832,2)/16;
            Check(x==(left?11:19)&&ey==y+1,"Native wall eye offsets differ.");
            Check(floor.IsFloor(x,ey,0,255)==(y==14),"Metal Mantis tapered-floor incompatibility evidence changed.");
        }
        foreach(var span in new[]{new[]{0x27FB5,25},new[]{0x28106,25},new[]{0x2102B,80}})
            Check(rom.Skip(span[0]).Take(span[1]).SequenceEqual(original.Skip(span[0]).Take(span[1])),"Native wall eye/BG2 routine changed.");
        Check(NativeSlimeArenaRendering.Supports(377,0x61)&&!BossEncounterRegistry.GetRandomPool(VanillaBossMaps.METALMANTIS).Contains((byte)0x58),"Only the reviewed constrained Doom wall recipe may be admitted.");
        return "PASS: native eyes are +/-4 tiles and Y+1; Metal floor admits both at parent Y14 but excludes both at Y18. Production requires the accepted bounded-descent compositor; unconstrained Wall Face remains excluded.";
    }
    public static string Run(SystematicBossRecipe p,byte[] rom) { return RunCore(p,rom,true); }
    public static string RunProduction(SystematicBossRecipe p,byte[] rom) { return RunCore(p,rom,false); }
    static string Sandship(SystematicBossRecipe p,byte[] r,bool shortcut)
    {
        var c=SystematicBossGenerator.Context;
        if(shortcut)Check(c.replacementEvents[0x103].Skip(c.replacementEvents[0x103].Count-5).SequenceEqual(new byte[]{0x19,0x94,0x27,0xC2,0}),"Ship shortcut bypasses the real desert entrance.");
        Trigger(r,92,0x28A);SavePolicy(r,0x194,true);SavePolicy(r,0x193,false);SavePolicy(r,0x1FF,false);
        foreach(bool reload in new[]{false,true}){
            var m=new Machine(r);m.Flags[0x28]=14;m.Door(0x194);if(reload)m=m.Reload(0x194);
            Check(m.Map==92,"Ship approach is not the native desert.");m.Run(0x28A);
            Check(m.Map==340&&Alive(p,m,r)&&m.Calls.Contains(0x704)&&m.Flags[0x0B]==2,"Native ship entrance/music/death contract failed.");
            m.Run(0x2A3);Check(m.PrizeWrites==0,"Meria grants before victory.");Kill(p,m,r);
            Check(m.Orbs==1&&m.Flags[0x28]==15&&m.Map==91&&m.Doors.Last()==0x1FF&&m.Calls.Contains(0x7C2),"Ship Orb/crew/music completion failed.");
            Check(m.PrizeWrites==0,"Boss death grants Captain's independent prize.");
            m.Run(0x2A1);m.Run(0x28A);Check(m.Orbs==1&&m.Map==91&&!Alive(p,m,r),"Cleared ship repeated boss/Orb.");
            m.Run(0x2A3);m.Run(0x2A3);Check(m.Flags[0x37]==1&&m.PrizeWrites==1,"Meria prize not exact-once.");
            m.Run(0x2A7);Check(m.Map==92&&m.Doors.Last()==0x194,"Crew departure changed.");
            m=m.Reload(0x194);m.Run(0x28A);Kill(p,m,r);m.Run(0x2A3);
            Check(m.Map==91&&m.Orbs==1&&m.PrizeWrites==1&&!Alive(p,m,r),"Saved clear flags/re-entry/rewards failed.");
            Check(m.Flags[0xA0]==0&&m.Flags[0x25]==0,"Ship wrote unrelated Undine/Ice flags.");
        }
        SandshipTripleTonpoleChecks.NativeSafety(r);
        return "PASS: serialized native Sandship entrance, single Spear Orb, separate Captain prize, crew/departure, cleared re-entry, native save continuation and wipe; manual Stage B still required.";
    }
    static string RunCore(SystematicBossRecipe p,byte[] rom,bool testShortcut)
    {
        var c=SystematicBossGenerator.Context;int approach=ApproachDoor(p);
        if(p.Map==340)return Sandship(p,rom,testShortcut);
        var expected=new byte[]{(byte)(0x18+(approach>>8)),(byte)approach,(byte)(p.Map==72?0x26:0x27),(byte)(p.Map==72?0x26:p.Map==204?0x27:p.Map==377?0x26:0x15),0};
        if(testShortcut)Check(c.replacementEvents[0x103].Skip(c.replacementEvents[0x103].Count-5).SequenceEqual(expected),"Startup bypasses real entrance.");
        if(p.Map==364){
            var prefix=new byte[]{0x42,0x26,0x4F,0x10,0};
            Check(VanillaEventUtil.getVanillaEvent(c.originalRom,0x66B).Take(5).SequenceEqual(prefix),"Native Frost guard changed.");
            Check(Event(rom,0x66B).Take(10).SequenceEqual(prefix.Concat(new byte[]{0x1A,0xCA,0x17,4,0})),"Frost guard or boss music differs.");
            for(int flag=4;flag<=15;flag++){
                var loaded=new Machine(rom);loaded.Flags[0x26]=(byte)flag;loaded=loaded.Reload(0x2CB);loaded.Run(0x66B);
                Check(loaded.Map==363&&loaded.Doors.SequenceEqual(new[]{0x2CB}),"Saved Santa return re-entered empty boss room.");
                Trigger(rom,363,0xAC9);loaded.Door(0x2C9);Check(loaded.Map==365,"Cleared Santa room has no native exit.");
            }
        }
        SavePolicy(rom,approach,true);SavePolicy(rom,p.Door,false);
        if(p.Map==361)SavePolicy(rom,0x2C3,false);
        foreach(bool reload in new[]{false,true}){
            var m=new Machine(rom);m.Door(approach);if(reload)m=m.Reload(approach);
            m.Run(p.Map==72?0x626:p.Map==204?0x727:p.Map==377?0x726:0x715);
            Enter(p,m,rom);Check(m.Flags[0x0B]==2,"Destination entry suppressed normal Game Over.");Check(m.Map==p.Map&&Alive(p,m,rom)&&m.Flags[0x37]==0,"Real entrance does not reach live unrewarded actor.");
            Check(m.Calls.Contains(p.Map==204?0x7C4:0x704),"Native destination boss music missing.");
            Kill(p,m,rom);
            Check(m.Flags[0x37]==1&&m.PrizeWrites==1&&!Alive(p,m,rom),"Location reward/visibility did not complete once.");
            int expectedOrbs=p.Map==361||p.Map==72?0:1;
            Check(m.Orbs==expectedOrbs,"Wrong destination fixed Orb count.");
            if(p.Map==364)Check(m.Flags[0x26]==6&&m.Flags[0x56]==6&&m.Doors.Contains(0x2CB)&&m.Doors.Last()==0x200,"Frost destination Santa return changed.");
            if(p.Map==361)Check(m.Flags[0x26]==3&&m.Flags[0x56]==5&&m.Doors.Last()==0x2C3,"Ice Palace completion changed.");
            if(p.Map==377){Check(m.Flags[0x58]==1&&m.Map==377&&m.Calls.Contains(0x726),"Metal fixed Orb/prize/clear flag or return music changed.");Trigger(rom,377,0xB46);m.Door(0x346);Check(m.Map==378,"Metal native exit failed.");}
            if(p.Map==72)Check(m.Flags[0x3F]==6&&m.Doors.Last()==0x38&&m.HPHeals==1&&m.MPHeals==1,"Jehk return or HP/MP restoration changed.");
            if(p.Map==204){
                Check(m.Flags[0x46]==1&&m.Map==204,"Dragon Worm progression changed.");
                Trigger(rom,204,0x5DF);m.Run(0x5DF);Check(m.Map==205,"Upper Pure Lands exit failed.");
                m.Door(0x378);m.Run(0x5EC);Check(m.Map==204&&!Alive(p,m,rom),"Upper cleared re-entry failed.");
                Trigger(rom,204,0x5DE);m.Run(0x5DE);Check(m.Map==203,"Lower Pure Lands exit failed.");
                SavePolicy(rom,0x377,true);
            }
            // Save outside, load, and traverse the ACTUAL native entry again.
            // Death callbacks cannot run for invisible completed actors.
            m.Door(approach);m=m.Reload(approach);Enter(p,m,rom);Kill(p,m,rom);
            Check(m.PrizeWrites==1&&m.Orbs==expectedOrbs&&!Alive(p,m,rom),"Saved cleared re-entry repeated boss/prize.");
            Check(m.Map==(p.Map==364?363:p.Map==361?360:p.Map==72?18:p.Map==377?377:204),"Completed native re-entry destination changed.");
            if(p.Map==361)Check(m.Flags[0x56]==5,"Completed Ice entry reset progress.");
            if(p.Map==377){Trigger(rom,377,0xB46);m.Door(0x346);Check(m.Map==378&&m.Flags[0x58]==1,"Metal saved re-entry/exit changed.");}
            if(p.Map==72)Check(m.HPHeals==1&&m.MPHeals==1,"Completed Jehk return heals/rewards again.");
        }
        SandshipTripleTonpoleChecks.NativeSafety(rom);
        return "PASS: "+p.Key+" final serialized native entry/completion/prizes/clear guards; saved continuation/door decoder; HP+MP where native; autosave policy and normal wipe. Combat/PPU/frame scheduling still require manual Stage B.";
    }
}
