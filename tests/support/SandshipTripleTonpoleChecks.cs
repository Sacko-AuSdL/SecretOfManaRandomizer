using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.hacks.openworld;
using SoMRandomizer.processing.openworld;
using SoMRandomizer.processing.openworld.randomization;

// Executes emitted events; native fixed-orb presentation and PPU/combat are
// boundaries, not emulated. Save checks exercise persistent flag round-trips.
public static class SandshipTripleTonpoleChecks
{
    static int checks;
    static void Check(bool yes, string why) { checks++; if (!yes) throw new Exception(why); }
    sealed class Machine
    {
        readonly RandoContext c;
        public byte[] Flags = new byte[256];
        public int[] Writes = new int[256];
        public List<int> Doors = new List<int>(), Items = new List<int>(), Calls = new List<int>();
        public int Orbs, Map;
        public Machine(RandoContext context) { c=context; Flags[0x28]=14; }
        public void Run(int id)
        {
            int pc=0; var stack=new Stack<Tuple<int,int>>();
            for(int steps=0;steps<2000;steps++)
            {
                if(id==0) return;
                var b=c.replacementEvents.ContainsKey(id) ? c.replacementEvents[id]
                    : VanillaEventUtil.getVanillaEvent(c.originalRom,id);
                int op=b[pc++];
                if(op==0) return; // END also terminates a JSR caller.
                if(op==2) { if(stack.Count==0) return; var f=stack.Pop(); id=f.Item1; pc=f.Item2; }
                else if(op==0x42) { int flag=b[pc++], range=b[pc++]; if(Flags[flag]<(range>>4) || Flags[flag]>(range&15)) pc+=2; }
                else if(op>=0x10 && op<=0x17) { id=((op-0x10)<<8)|b[pc]; pc=0; }
                else if(op>=0x18 && op<=0x1B)
                {
                    int door=((op-0x18)<<8)|b[pc++]; Doors.Add(door);
                    Map=(c.replacementDoors.ContainsKey(door) ? c.replacementDoors[door]
                        : VanillaDoorUtil.getDoor(c.outputRom,door)).getTargetMap();
                }
                else if(op>=0x20 && op<=0x27)
                {
                    int call=((op-0x20)<<8)|b[pc++]; Calls.Add(call);
                    if(call==0x504) Orbs++;
                    else { stack.Push(Tuple.Create(id,pc)); id=call; pc=0; }
                }
                else if(op==0x29) { int flag=b[pc++]; Flags[flag]=(byte)((Flags[flag]+1)&15); Writes[flag]++; }
                else if(op==0x30) { int flag=b[pc++]; Flags[flag]=b[pc++]; Writes[flag]++; }
                else if(op==0x1E) Items.Add(b[pc++]);
                else if(op==0x40) pc+=4;
                else if(op==0x28 || op==0x1F || op==0x2F) pc++;
                else if(op==0x50 || op==0x51 || op==0x52 || op>=0x7F) { }
                else throw new Exception("Unsupported Sandship opcode "+op.ToString("X2")+" in "+id.ToString("X3"));
            }
            throw new Exception("Sandship event did not terminate.");
        }
        public Machine Reload()
        {
            var packed=new byte[128];
            for(int i=0;i<128;i++) packed[i]=(byte)((Flags[i*2]&15)|((Flags[i*2+1]&15)<<4));
            var loaded=new Machine(c); loaded.Map=Map; loaded.Orbs=Orbs; loaded.Items.AddRange(Items);
            loaded.Writes=(int[])Writes.Clone();
            for(int i=0;i<128;i++) { loaded.Flags[2*i]=(byte)(packed[i]&15); loaded.Flags[2*i+1]=(byte)(packed[i]>>4); }
            return loaded;
        }
    }
    static PrizeItem GoldKey(RandoContext c, RandoSettings settings)
    {
        foreach(string key in new[] { OpenWorldCharacterSelection.BOY_EXISTS, OpenWorldCharacterSelection.GIRL_EXISTS,
            OpenWorldCharacterSelection.SPRITE_EXISTS, OpenWorldCharacterSelection.START_WITH_BOY,
            OpenWorldCharacterSelection.START_WITH_GIRL, OpenWorldCharacterSelection.START_WITH_SPRITE,
            OpenWorldClassSelection.GIRL_MAGIC_EXISTS, OpenWorldClassSelection.SPRITE_MAGIC_EXISTS }) c.workingData.setBool(key,true);
        foreach(string key in new[] { OpenWorldCharacterSelection.BOY_IN_LOGIC, OpenWorldCharacterSelection.GIRL_IN_LOGIC,
            OpenWorldCharacterSelection.SPRITE_IN_LOGIC, OpenWorldCharacterSelection.START_SOLO }) c.workingData.setBool(key,false);
        c.workingData.set(OpenWorldCharacterSelection.STARTING_CHARACTER,"girl");
        c.workingData.setInt(StartingWeaponRandomizer.BOY_START_WEAPON_INDEX,0);
        c.workingData.setInt(StartingWeaponRandomizer.GIRL_START_WEAPON_INDEX,1);
        c.workingData.setInt(StartingWeaponRandomizer.SPRITE_START_WEAPON_INDEX,2);
        var locations=Enumerable.Range(0,200).Select(i=>new PrizeLocation("fixture "+i,0x2A3,0,new string[0],new string[0],1)).ToList();
        return OpenWorldPrizes.getForSelectedOptions(settings,c,locations).Single(p=>p.prizeName=="gold tower key");
    }
    public static string Run(RandoContext c, RandoSettings settings, RandoContext control)
    {
        Check(c.replacementEvents[0x2A1].SequenceEqual(control.replacementEvents[0x2A1]),"Triple changed Sandship's authoritative completion script.");
        foreach(int id in new[] {0x2A2,0x2A3,0x2A7,0x2A8})
            Check(c.replacementEvents[id].SequenceEqual(control.replacementEvents[id]),"Triple changed crew/reward/re-entry event "+id.ToString("X3"));
        Check(c.replacementEvents[0x28A].SequenceEqual(new byte[] {0x42,0x28,0xFF,0x12,0xA8,0x30,0xE3,0,0x19,0x93,0x27,4,0}),"Entrance reset must follow the clear guard and precede the door.");
        Check(c.replacementEvents[0x6D2].SequenceEqual(new byte[] {0x42,0xE3,0x3F,0x10,0,0x29,0xE3,0x42,0xE3,2,0x10,0,0x12,0xA1,0}),"Third death must jump only to Sandship completion.");
        Check(!c.replacementEvents.ContainsKey(0x6D4),"Sandship allocated Undine's private return event.");
        Check(c.replacementEvents[0x66A].SequenceEqual(control.replacementEvents[0x66A]),"Sandship changed native Ice completion.");
        Check(c.replacementEvents[0x233].SequenceEqual(control.replacementEvents[0x233]),"Sandship changed Undine completion.");
        var prize=GoldKey(c,settings);
        var placements=new Dictionary<PrizeLocation,PrizeItem>();
        placements.Add(new PrizeLocation("sandship captain",0x2A3,0,new string[0],new string[0],1),prize);
        OpenWorldResultInjector.injectRandomization(c.outputRom,placements,settings,c);
        var m=new Machine(c); m.Flags[0xE3]=2;
        m.Run(0x28A); Check(m.Map==500 && m.Flags[0xE3]==0,"Entry relies on walk-on dispatch for count reset.");
        m.Run(0x2A3); Check(m.Items.Count==0 && m.Flags[prize.gotItemEventFlag]==0,"Meria grants before victory.");
        m=m.Reload(); m.Run(0x28A); // Saved pre-completion state starts a fresh encounter.
        for(int death=1;death<=3;death++)
        {
            m.Run(0x6D2);
            Check(m.Flags[0xE3]==death,"Individual final deaths not counted.");
            Check(m.Orbs==(death==3?1:0),"Spear orb granted prematurely or missing.");
            Check(m.Flags[0x28]==(death==3?15:14),"Sandship completed before the third death.");
            Check(m.Items.Count==0 && m.Flags[prize.gotItemEventFlag]==0,"Boss death granted Meria's separate prize.");
            if(death<3) Check(m.Map==500 && m.Doors.Count==1,"Partial victory left the arena.");
        }
        Check(m.Map==91 && m.Doors.Last()==0x1FF && m.Calls.Contains(0x7C2),"Victory did not return to crew with native music.");
        Check(m.Flags[0xA0]==0 && m.Flags[0x25]==0,"Sandship wrote Undine/Ice completion flags.");
        m=m.Reload(); // Persistent completion restored before collecting Meria's reward.
        m.Run(0x6D2); m.Run(0x2A1); m.Run(0x28A); m.Run(0x6D3);
        Check(m.Orbs==1 && m.Map==91 && m.Flags[0xE3]==3,"Saved completion repeated reward or respawned trio.");
        Check(m.Doors.All(d=>d==0x1FF),"Completed entry visited the private arena.");
        m.Run(0x2A3); Check(m.Flags[prize.gotItemEventFlag]==1 && m.Writes[prize.gotItemEventFlag]==1,"Meria's real injected Gold Key was lost.");
        byte[] saved=(byte[])m.Flags.Clone();
        m.Run(0x2A3); m=m.Reload(); m.Run(0x28A); m.Run(0x2A3);
        Check(m.Writes[prize.gotItemEventFlag]==1 && m.Orbs==1 && m.Flags.SequenceEqual(saved),"Re-entry/save-load duplicated a prize.");
        m.Run(0x2A7); Check(m.Map==92 && m.Doors.Last()==0x194,"Crew departure no longer reaches desert.");
        m.Run(0x28A); Check(m.Map==91 && m.Doors.Last()==0x1FF,"Desert re-entry did not bypass completed encounter.");
        return "PASS: "+checks+" Sandship assertions: emitted three-death/crew/prize events, save-flag round-trips, re-entry, and Undine/Ice controls.";
    }
    public static string NativeSafety(byte[] rom)
    {
        // Actual native wipe checker, stopped at its event-dispatch boundary.
        for(int alive=-1;alive<3;alive++)
        {
            var m=new SpellShuffleMachine(rom); m.P=0x20;
            for(int slot=0;slot<3;slot++) { m.Write(0x7EE000+slot*512,1,1); m.Write(0x7EE191+slot*512,slot==alive?0:0x80,1); }
            m.Stops.Add(0x01E76D); m.Run(0xC1942F,true);
            Check(m.Visits.Contains(0x01E76D)==(alive==-1),"Native party-wipe dispatch changed.");
            if(alive==-1) Check(m.A==0x7FF && m.Read(0x7E00D4,2)==0,"Wipe did not dispatch normal Game Over.");
        }
        return "PASS: native party-wipe instructions request $7FF only when all three players are defeated (combat/PPU requires Mesen).";
    }
    public static string RunDirectIntegration(RandoContext c)
    {
        var m=new Machine(c);m.Flags[0xE3]=2;m.Run(0x28A);
        Check(m.Map==340 && m.Flags[0xE3]==0,"Real Sandship entry did not reset three-death state.");
        m=m.Reload();m.Run(0x28A);
        m.Run(0x2A3);Check(m.Flags[0x37]==0,"Captain grants before victory.");
        for(int death=1;death<=3;death++) {
            m.Run(0x6D2);
            Check(m.Flags[0xE3]==death && m.Orbs==(death==3?1:0),"Wrong direct three-death/Orb order.");
            Check(m.Flags[0x28]==(death==3?15:14) && m.Map==(death==3?91:340),"Wrong victory flag or crew transition.");
        }
        m.Run(0x6D2);m.Run(0x2A1);Check(m.Orbs==1,"Direct completion repeated the Orb reward.");
        m=m.Reload();m.Run(0x28A);Check(m.Map==91 && m.Flags[0xE3]==3,"Cleared saved re-entry respawned the encounter.");
        m.Run(0x2A3);Check(m.Flags[0x37]==1 && m.Writes[0x37]==1,"Captain's separate Gold Key missing.");
        m.Run(0x2A7);Check(m.Map==92 && m.Doors.Last()==0x194,"Crew departure is not the native desert door.");
        m=m.Reload();m.Run(0x28A);m.Run(0x2A3);
        Check(m.Map==91 && m.Orbs==1 && m.Writes[0x37]==1,"Saved prize duplicated on completed re-entry.");
        Check(m.Flags[0xA0]==0 && m.Flags[0x25]==0,"Direct Sandship changed Undine/Ice progress.");
        return "PASS: direct Stage B emitted-event entrance, third-death/Orb/crew order, independent Captain prize, cleared re-entry, persistent flag round-trips and native exit. Real SRAM/control/PPU still require Mesen.";
    }
    public static string RunOrdinaryIntegration(RandoContext c)
    {
        var m=new Machine(c);m.Run(0x28A);
        Check(m.Map==340,"Normal Sandship entrance was redirected.");
        m.Run(0x2A3);Check(m.Flags[0x37]==0,"Captain grants before victory.");
        m=m.Reload();m.Run(0x28A);m.Run(0x2A1);
        Check(m.Orbs==1 && m.Flags[0x28]==15 && m.Map==91 && m.Doors.Last()==0x1FF,
            "Native single-boss completion/Orb/crew transition differs.");
        m.Run(0x2A1);m.Run(0x28A);Check(m.Orbs==1 && m.Map==91,"Cleared encounter repeated reward.");
        m.Run(0x2A3);Check(m.Flags[0x37]==1 && m.Writes[0x37]==1,"Captain prize missing.");
        m=m.Reload();m.Run(0x2A7);Check(m.Map==92,"Crew exit failed.");
        m.Run(0x28A);m.Run(0x2A3);
        Check(m.Map==91 && m.Orbs==1 && m.Writes[0x37]==1,"Saved completed re-entry duplicated reward.");
        Check(m.Flags[0xA0]==0 && m.Flags[0x25]==0,"Unrelated Undine/Ice flags changed.");
        foreach(int door in new[]{0x193,0x1FF,0x194})
        {
            var save=Autosave(c.outputRom,door,100);
            Check(save[0]==(door==0x194?1:0),"Sandship autosave policy changed.");
        }
        return "PASS: ordinary Sandship emitted entrance/completion/Orb/crew/Captain, saved re-entry and real autosave instructions; Mesen Stage B pending.";
    }
    public static int[] Autosave(byte[] rom,int door,int hp)
    {
        var m=new SpellShuffleMachine(rom); m.A=door; m.P=0;
        m.Write(0x7EA25A,0x2D0,2);
        for(int i=0;i<3;i++) { m.Write(0x7EE000+i*512,1,1); m.Write(0x7EE182+i*512,hp,2); }
        m.Stops.Add(0xC755D6);
        int at=rom[0x1E7D7]|rom[0x1E7D8]<<8|rom[0x1E7D9]<<16; m.Run(at);
        return new[] {m.Visits.Contains(0xC755D6)?1:0,m.Read(0x7EA25A,2)};
    }
}
