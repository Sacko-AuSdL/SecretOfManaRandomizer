using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.hacks.common.util;
using SoMRandomizer.processing.hacks.openworld;
using SoMRandomizer.processing.openworld;
using SoMRandomizer.processing.openworld.randomization;
using SoMRandomizer.util.rng;

public static class CrystalOrbAnalyzeTests
{
    private static int count;
    private static readonly string[] Actors = {"boy","girl","sprite"};
    private static void Check(bool value,string message) { count++; if(!value) throw new Exception(message); }
    private static bool Apply(RandoProcessor p,byte[] native,byte[] rom,OpenWorldSettings s,RandoContext c)
    { return (bool)p.GetType().GetMethod("process",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(p,new object[] {native,rom,"analyze-test",s,c}); }
    private static byte[] Copy(byte[] native) { var rom=new byte[0x400000]; Array.Copy(native,rom,native.Length); return rom; }
    private static OpenWorldSettings Settings(string shuffle,string orb)
    {
        var common=new CommonSettings(); common.set("mode","open");
        var s=new OpenWorldSettings(common); s.set("spellShuffle",shuffle); s.set("crystalOrbWeaponBreaking",orb);
        s.set("opFlammieDrumInLogic","yes"); return s;
    }
    private static RandoContext Context()
    {
        var c=new RandoContext(); c.randomFunctional=new DotNet110Random(34567);
        for(int i=0;i<3;i++) { c.workingData.set(Actors[i]+"Class",i==0?"OGboy":i==1?"OGgirl":"OGsprite"); c.workingData.setBool(Actors[i]+"Exists",true); }
        c.workingData.setBool("girlMagicExists",true); c.workingData.setBool("spriteMagicExists",true);
        return c;
    }
    private static void Move(RandoContext c,int slot,int destination,int actual)
    {
        var row=SpellShuffleAssignments.getRow(c,slot);
        if(row[destination]==actual) return;
        for(int owner=0;owner<3;owner++)
        {
            var other=owner==slot ? row : SpellShuffleAssignments.getRow(c,owner); if(other==null) continue;
            foreach(int at in SpellShuffleAssignments.getShuffleableSpellIds(c.workingData.get(Actors[owner]+"Class")))
                if(other[at]==actual) {
                    // Per Character may only move instances within the requested owner.
                    if(owner!=slot && !party) continue;
                    other[at]=row[destination]; row[destination]=actual;
                    c.workingData.setIntArray(SpellShuffleAssignments.ROW_PREFIX+owner,other);
                    c.workingData.setIntArray(SpellShuffleAssignments.ROW_PREFIX+slot,row); return;
                }
        }
        throw new Exception("Missing actual spell instance "+actual);
    }
    private static bool party;
    private static SpellShuffleMachine Machine(byte[] rom)
    {
        var m=new SpellShuffleMachine(rom); m.ExecuteSpecialEventDispatch=true;
        for(int actor=0;actor<3;actor++) for(int spirit=0;spirit<8;spirit++) m.Write(0x7EE1C8+actor*512+spirit,0x3F,1);
        return m;
    }
    private static void Notify(SpellShuffleMachine m,int target,int slot,int actual,int map,int ev,int spirit)
    {
        // Execute the real native special-target caller, capture, and event dispatcher.
        m.S=0x1FF; m.X=target; m.Y=slot*512; m.P=0x21; m.DP=0x120; m.DB=0xC8;
        m.Write(0x7EE1FB+target,0x10,1); m.Write(0x7EE000+target,2,1);
        m.Write(0x7EE1E7+target,0x55,1); m.Write(0x7EE170+slot*512,actual,1);
        m.Write(0x7EE177+slot*512,spirit,1); m.Write(0x7EE03E+target,ev,2);
        m.Write(0x7E00DC,map,2); m.Write(0x7E00D0,0,1); m.Writes.Clear();
        m.Run(0xC03F94);
    }
    private static void Text(SpellShuffleMachine m,int command,string expected)
    {
        // Native $57 text substitution, including CustomEventManager and its terminator.
        m.S=0x1FF; m.P=0x20; m.DB=0x7E; m.DP=0; m.Y=0x1000;
        m.Write(0x7EA23C,0xCD,1);
        m.Write(0x7E1000,command,1); m.Run(0xC0182B,true);
        var encoded=VanillaEventUtil.getBytes(expected);
        Check(encoded.Select((b,i)=>m.Read(0x7EA22F+i,1)==b).All(x=>x) &&
            m.Read(0x7EA22F+encoded.Count,1)==0,"Actual Analyze text substitution mismatch: "+expected);
        Check(m.S==0x1FF,"Text substitution unbalanced stack.");
        Check(m.Read(0x7EA23C,1)==0xCD,"Analyze text exceeded the native substitution area.");
    }
    private static int EventAt(byte[] rom,int id)
    {
        int table=(rom[0x1E7A3]|rom[0x1E7A4]<<8|rom[0x1E7A5]<<16)-0xC00000, p=table+id*3;
        return rom[p]|rom[p+1]<<8|rom[p+2]<<16;
    }
    private static int Cursor(SpellShuffleMachine m) { return m.Read(0x7E00D1,2)|m.Read(0x7E00D3,1)<<16; }
    private static void Point(SpellShuffleMachine m,int at) { m.Write(0x7E00D1,at&65535,2); m.Write(0x7E00D3,at>>16,1); }
    private static void Command(SpellShuffleMachine m)
    {
        m.S=0x1FF; m.P=0x10; m.DB=0x7E; m.DP=0; m.Stops.Add(0xC1E8D3); m.Run(0xC1E8F1);
        Check(m.PC==0xC1E8D3 || m.PC==0xFFFFFF,"Native event command did not continue/return.");
    }
    private static int OrbEvent(int map)
    {
        if(map>=420 && map<=426) return 0x570+map-420;
        return new Dictionary<int,int>{{291,0x239},{307,0x27E},{348,0x2C8},{345,0x6CB},{240,0x6CE},{41,0x25A},{35,0x2C4}}[map];
    }
    private static void Resume(SpellShuffleMachine m,byte[] rom,int position)
    { Point(m,EventAt(rom,CrystalOrbAnalyze.RESUME_EVENT)); Command(m); }

    private static void DialogueLifecycle(byte[] rom,RandoContext c,bool broken,bool direct)
    {
        var m=Machine(rom);
        Notify(m,0x600,1,0x17,291,0x239,0);
        // Force the historical broken identification event only in the negative
        // control, including when the current dispatcher correctly avoids it.
        if(broken) Point(m,EventAt(rom,CrystalOrbAnalyze.IDENTIFICATION_EVENT));
        // Published UI callback object ($48) and completed DMA are explicit
        // boundaries. The event interpreter AND dialogue command/window state
        // machines below execute actual ROM instructions, including $51 closure.
        m.Write(0x7E1D14,0x48,2);
        m.Stops.Add(c.workingData.getInt(CrystalOrbAnalyze.RESUME_ROUTINE));
        bool observedClose=false;
        for(int frame=0;frame<180;frame++)
        {
            m.S=0x1FF; m.P=0x20; m.DB=0x7E; m.DP=0;
            m.Run(0xC1E8C7);
            if(m.PC==c.workingData.getInt(CrystalOrbAnalyze.RESUME_ROUTINE)) {
                Check(!broken && (direct ? !observedClose && !m.Visits.Contains(0xC1F27A) : observedClose),
                    "Analyze chose the wrong direct/dialogue lifecycle.");
                Check(m.Read(0x7E0048,1)==0 && m.Read(0x7EA170,1)==0 && m.Read(0x7E1D00,1)==0,
                    "Analyze resumed while the dialogue window was still active.");
                Check(m.Read(0x7E00D0,1)==1,"Event interpreter did not leave dialogue-wait state.");
                m.Stops.Clear(); Resume(m,rom,0);
                if(m.Read(Cursor(m),1)==0) {
                    Command(m); // actual END restores native control/menu/door state
                    Check(m.Read(0x7E00D0,1)==0 && m.Read(0x7E00F1,1)==0 && m.Read(0x7E0048,1)==0,
                        "Identification-only Analyze left event/control locks active.");
                }
                return;
            }
            m.S=0x1FF; m.P=0x20; m.DB=0x7E; m.DP=0;
            m.Write(0x7E00CC,0x80,1);
            m.Write(0x7E1D04,m.Read(0x7E1D04,1)&~2,1); // acknowledge PPU transfer only
            m.Run(0xC0012C);
            // Native UI object completion clears its callback when the dialogue
            // driver drops active bit 0. Never force $48 clear while it is active.
            if((m.Read(0x7E1D04,1)&1)==0) m.Write(0x7E0048,0,1);
            if(m.Read(0x7E1D00,1)==0x80) observedClose=true;
            if(m.Read(0x7E1D00,1)==0x11 && m.Read(0x7EA170,1)==0x5A) {
                Check(broken && m.Read(0x7E00D0,1)==0x81 && m.Read(0x7E0048,1)==1,
                    "Analyze reproduced the stuck Mesen close/text state.");
                return;
            }
        }
        throw new Exception("Analyze dialogue did not finish its native close/resume handoff.");
    }
    private static void AssignedElement(byte[] native)
    {
        foreach (string shuffle in new[] { "perCharacter", "party" })
        foreach (byte family in Enumerable.Range(0x81, 8).Select(i => (byte)i))
        {
            var settings = Settings(shuffle, "on");
            var context = Context();
            var rom = Copy(native);
            party = shuffle == "party";
            SpellShuffleAssignments.resolveAndStore(settings, context, rom);
            int actor=1;
            var choices=SpellShuffleAssignments.getShuffleableSpellIds("OGgirl")
                .Where(id => SpellShuffleAssignments.getSpiritFamily(id)==family).ToArray();
            if (choices.Length==0)
            {
                if (!party) continue; // Per Character cannot move Analyze to an exclusive Sprite ring.
                actor=2;
                choices=SpellShuffleAssignments.getShuffleableSpellIds("OGsprite")
                    .Where(id => SpellShuffleAssignments.getSpiritFamily(id)==family).ToArray();
            }
            int destination=choices[0];
            Move(context,actor,destination,CrystalOrbAnalyze.ANALYZE_SPELL_ID);
            context.workingData.setBool(SpellAvailability.Resolved, true);
            for (int slot = 0; slot < Actors.Length; slot++)
                context.workingData.setIntArray(SpellAvailability.RemovedPrefix + slot,
                    SpellShuffleAssignments.getRoleSpellIds(context.workingData.get(Actors[slot] + "Class"))
                        .Where(id => slot != actor || id != destination).ToArray());
            Check(SpellShuffleAssignments.getOrbAccessPaths(context, family).Single().Key == Actors[actor],
                "Solver rejected matching Analyze as the only surviving cast");
            byte other = family == 0x81 ? (byte)0x82 : (byte)0x81;
            Check(SpellShuffleAssignments.getOrbAccessPaths(context, other).Count == 0,
                "Solver credited Analyze for an unrelated element");
            int match = ElementSwaps.ORBMAP_EARTHPALACE, mismatch = ElementSwaps.ORBMAP_LUNAPALACE;
            context.workingData.setInt(ElementSwaps.ORBELEMENT_PREFIX + match, family);
            context.workingData.setInt(ElementSwaps.ORBELEMENT_PREFIX + mismatch, other);
            Apply(new SpellShuffle(), native, rom, settings, context);
            Apply(new CrystalOrbAnalyze(), native, rom, settings, context);
            int offset=context.workingOffset;
            new EventExpander().process(rom,context.replacementEvents,ref offset);
            context.eventHackMgr.process(rom,ref offset);

            int spirit = SpellShuffleAssignments.getSpiritIndex(destination);
            var machine = Machine(rom);
            Notify(machine,0x600,actor,CrystalOrbAnalyze.ANALYZE_SPELL_ID,match,0x239,spirit);
            int record = CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT + 24;
            Check(machine.LastSpecialEvent==0x239 && machine.Read(record,1)==1 &&
                machine.Read(record+1,1)==family, "Matching Analyze lost the native Orb dispatch");
            machine.Run(context.workingData.getInt(SpellShuffle.CHECKER_PREFIX + family));
            int flag = 0x98 + Array.IndexOf(new byte[]{0x81,0x82,0x85,0x83,0x84,0x86,0x87,0x88},family);
            Check(machine.Read(0x7ECF00+flag,1)==1 && machine.Read(record,1)==0,
                "Matching Analyze failed its normal one-shot element checker");

            machine = Machine(rom);
            Notify(machine,0x600,actor,CrystalOrbAnalyze.ANALYZE_SPELL_ID,mismatch,0x2C4,spirit);
            Check(machine.LastSpecialEvent==CrystalOrbAnalyze.IDENTIFICATION_EVENT &&
                machine.Read(record,1)==CrystalOrbAnalyze.PENDING_IDENTIFICATION,
                "Mismatched Analyze did not preserve identification");
            machine.Run(context.workingData.getInt(CrystalOrbAnalyze.RESUME_ROUTINE));
            Check(machine.Read(record,1)==0, "Mismatched Analyze armed an activation");

            context.workingData.setIntArray(SpellAvailability.RemovedPrefix + actor,
                SpellShuffleAssignments.getRoleSpellIds(context.workingData.get(Actors[actor] + "Class")));
            Check(SpellShuffleAssignments.getOrbAccessPaths(context, family).Count == 0,
                "Solver retained an Analyze activation route after the spell was removed");
        }
    }

    public static string Run(byte[] native)
    {
        count=0;
        foreach(string shuffle in new[] {"off"})
        foreach(string orb in new[] {"off","on","weaponOnly"})
        foreach(bool weapon in orb=="on" ? new[] {false,true} : new[] {orb=="weaponOnly"})
        foreach(int family in new[] {0x81,0x85})
        {
            var s=Settings(shuffle,orb); var c=Context(); var rom=Copy(native); party=shuffle=="party";
            Apply(new SpellShuffleAssignments(),native,rom,s,c);
            if(shuffle!="off") {
                Move(c,2,family==0x85?18:0,12); // ordinary magic in the required destination ring
                Move(c,party?2:1,party?1:3,CrystalOrbAnalyze.ANALYZE_SPELL_ID);
            }
            var elements=new Dictionary<int,byte>();
            var plando=new Dictionary<string,List<string>> {
                {PlandoProperties.KEY_EARTH_PALACE_ORB_ELEMENT,new List<string> {family==0x85?"Sylphid":"Gnome"}},
                {PlandoProperties.KEY_GRAND_PALACE_ORB_1_ELEMENT,new List<string> {family==0x85?"Sylphid":"Gnome"}} };
            new ElementSwaps().processOpenWorld(rom,new DotNet110Random(7),elements,c.replacementEvents,true,true,true,plando,true,false);
            foreach(var p in elements) c.workingData.setInt(ElementSwaps.ORBELEMENT_PREFIX+p.Key,p.Value);
            if(orb!="off") {
                c.workingData.setInt("crystalOrbRequirementsResolved",1);
                foreach(var p in elements.Where(p=>p.Value!=0xFF)) {
                    c.workingData.setInt("crystalOrbRequirementType"+p.Key,weapon?1:0);
                    c.workingData.setInt("crystalOrbRequirementValue"+p.Key,weapon?4:p.Value);
                }
            }
            Apply(new CrystalOrbWeaponBreaking(),native,rom,s,c);
            Apply(new CharacterClasses(),native,rom,s,c); Apply(new SpellShuffle(),native,rom,s,c);
            var oldEvents=c.replacementEvents.ToDictionary(p=>p.Key,p=>p.Value.ToArray());
            var before=(byte[])rom.Clone(); int start=c.workingOffset;
            var rng=(DotNet110Random)c.randomFunctional;
            var state=typeof(DotNet110Random).GetFields(BindingFlags.NonPublic|BindingFlags.Instance)
                .ToDictionary(f=>f.Name,f=>f.GetValue(rng) is int[] ? (object)((int[])f.GetValue(rng)).Clone() : f.GetValue(rng));
            Check(Apply(new CrystalOrbAnalyze(),native,rom,s,c),"Analyze not installed.");
            foreach(var f in typeof(DotNet110Random).GetFields(BindingFlags.NonPublic|BindingFlags.Instance))
                Check(state[f.Name] is int[] ? ((int[])state[f.Name]).SequenceEqual((int[])f.GetValue(rng)) : state[f.Name].Equals(f.GetValue(rng)),"Analyze consumes RNG.");
            Check(oldEvents.Where(p=>p.Key!=0x352).All(p=>c.replacementEvents[p.Key].SequenceEqual(p.Value)),"Analyze changed a destination progression event.");
            Check(c.replacementEvents.Count==oldEvents.Count+2,"Unexpected identification events.");
            Check(Enumerable.Range(0,rom.Length).Where(i=>rom[i]!=before[i]).All(i=>i>=start && i<c.workingOffset || i>=0x3FB8 && i<0x3FBC || shuffle=="off" && i>=0xBC14 && i<0xBC18),"Unrelated ROM write.");
            Check(start>>16==(c.workingOffset-1)>>16,"Analyze code crossed bank.");
            var identify=c.replacementEvents[CrystalOrbAnalyze.IDENTIFICATION_EVENT];
            var prefix=new List<byte> {0x50}; prefix.AddRange(VanillaEventUtil.getBytes("Crystal Orb requires:\n"));
            int resumePosition=prefix.Count+5;
            Check(identify.Take(prefix.Count).SequenceEqual(prefix) && identify.Skip(prefix.Count).SequenceEqual(new byte[] {0x57,identify[prefix.Count+1],0x28,0,0x51,0x13,0x59,0}),
                "Analyze activation must follow framed text, button confirmation and close.");
            var resumeEvent=c.replacementEvents[CrystalOrbAnalyze.RESUME_EVENT];
            var expectedJumps=elements.Where(p=>!weapon && p.Value==0x85).SelectMany(p=>SoMRandomizer.processing.common.structure.EventScript.GetJumpCmd(OrbEvent(p.Key))).Concat(new byte[]{0});
            Check(resumeEvent[0]==0x57 && resumeEvent[2]==0 && resumeEvent.Skip(3).SequenceEqual(expectedJumps),"Analyze continuations do not match resolved Sylphid requirements.");
            int command=identify[prefix.Count+1];
            int offset=c.workingOffset; new EventExpander().process(rom,c.replacementEvents,ref offset); c.eventHackMgr.process(rom,ref offset);
            bool direct=!weapon && family==0x85;
            DialogueLifecycle(rom,c,false,direct);
            // Recreate the exact former $51 $57 adjacency in memory only. The
            // same native driver must reach the runtime-reported $81/$11 lock.
            var bad=(byte[])rom.Clone(); int afterClose=EventAt(bad,0x358)-0xC00000+resumePosition;
            bad[afterClose]=0x57; bad[afterClose+1]=resumeEvent[1];
            DialogueLifecycle(bad,c,true,false);
            foreach(int target in new[] {0x600,0x800,0x1600})
            foreach(int map in new[] {ElementSwaps.ORBMAP_EARTHPALACE,ElementSwaps.ORBMAP_GRANDPALACE1})
            {
                int ev=map==291?0x239:0x570; var m=Machine(rom);
                // Canary all progression/checker bytes, including Grand Palace E8..EE.
                for(int i=0;i<256;i++) m.Write(0x7ECF00+i,(i*7+3)&15,1);
                if(map==291) m.Write(0x7ECF18,1,1);
                if(map==420) m.Write(0x7ECFE8,0,1);
                for(int i=0;i<96;i++) m.Write(CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT+i,1,1);
                m.Write(CustomRamOffsets.CRYSTAL_ORB_PENDING_STATE,2,1);
                m.Write(CustomRamOffsets.CRYSTAL_ORB_PENDING_TARGET_16BIT,target,2);
                m.Write(CustomRamOffsets.CRYSTAL_ORB_PENDING_MAP_16BIT,map,2);
                Notify(m,target,party?2:1,0x17,map,ev,shuffle=="off"?3:0);
                Check(m.LastSpecialEvent==(direct?CrystalOrbAnalyze.RESUME_EVENT:CrystalOrbAnalyze.IDENTIFICATION_EVENT) && m.EventStarts==1,
                    "Analyze did not select the correct direct/identification event.");
                Check(m.S==0x1FF && m.DP==0x120 && m.DB==0xC8 && m.P==0x21,"Analyze damaged native notification caller state.");
                Check(!m.Writes.Any(a=>a>=0x7ECF00 && a<0x7ED000),"Analyze changed progression/checker flags or counters.");
                Check(m.Read(CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT+(target>>6),1)==CrystalOrbAnalyze.PENDING_IDENTIFICATION,"Analyze was not queued for validation.");
                Check(m.Read(CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT+(target==0x600?32:24),1)==1,"Analyze consumed another target's source.");
                Check(m.Read(CustomRamOffsets.CRYSTAL_ORB_PENDING_STATE,1)==0,"Analyze left a delayed physical pass for this Orb.");
                Check(m.Read(0x7EE03E+target,2)==ev,"Analyze rewrote the Orb actor's event.");
                if(!direct) Text(m,command,weapon?"Whip":"Gnome");
                Check(!m.Writes.Any(a=>a>=0x7ECF00 && a<0x7ED000),"Identification text changed progression flags.");

                Resume(m,rom,resumePosition);
                bool activates=!weapon && family==0x85;
                int record=CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT+(target>>6);
                Check(m.Read(record,1)==(activates?CrystalOrbAnalyze.ARMED_ACTIVATION:0),"Wrong post-dialogue pass state.");
                int continuation=Cursor(m);
                Check(m.Read(continuation,1)==(activates?(0x10+(ev>>8)):0) && (!activates || m.Read(continuation+1,1)==(ev&255)),"Wrong post-dialogue continuation.");
                Check(!m.Writes.Any(a=>a>=0x7ECF00 && a<0x7ED000),"Resume itself changed progression flags.");
                if(activates)
                {
                    Command(m); // real inline JUMP -> individual Orb event
                    Check(Cursor(m)==EventAt(rom,ev),"Analyze bypassed the individual Orb event.");
                    Command(m); // real JSR -> shared Sylphid checker
                    Check(Cursor(m)==EventAt(rom,0x352),"Original Orb checker call lost.");
                    Check(c.replacementEvents[0x352].Take(4).SequenceEqual(new byte[]{0x34,4,0x80,8}),"Normal Orb animation removed.");
                    Command(m); // native $34 starts this Orb's animation
                    Command(m); // native $08 enters animation-wait state
                    Check(m.Read(0x7E00D0,1)==0x85,"Orb animation wait was skipped.");
                    // Completed actor animations are an explicit frame boundary;
                    // execute the actual native wait exit instead of skipping it.
                    m.S=0x1FF; m.P=0x30; m.DB=0x7E; m.DP=0;
                    m.Run(0xC1F348,true);
                    Check(m.Read(0x7E00D0,1)==1 && Cursor(m)==EventAt(rom,0x352)+4,
                        "Analyze remained locked in the native Orb animation wait.");
                    Command(m); // actual non-text dispatch -> one-shot checker
                    Check(m.Read(0x7ECF9A,1)==1 && m.Read(record,1)==0,"Sylphid Analyze pass was not accepted/consumed.");
                    Command(m); // actual EVENT_LOGIC selects its RETURN command
                    Check(m.Read(Cursor(m),1)==2,"Analyze checker did not select its native RETURN.");
                    Command(m); // actual RETURN -> individual event
                    Check(Cursor(m)==EventAt(rom,ev)+2,"Analyze did not return through the native checker call: expected "+(EventAt(rom,ev)+2).ToString("X6")+" got "+Cursor(m).ToString("X6"));
                    // Execute the ORIGINAL destination tail with the supplied checker
                    // result. Animation is an explicit boundary, not reimplemented here.
                    int success=EventAt(rom,map==420?0x578:0x038);
                    for(int i=0;i<8 && Cursor(m)!=success;i++) Command(m);
                    Check(Cursor(m)==success,"Analyze did not follow the destination-owned success transfer.");
                    if(map==420) Check(m.Read(0x7ECFE8,1)==1,"Grand Palace counter did not increment exactly once.");
                    m.S=0x1FF; m.P=0x20; m.Run(c.workingData.getInt(CrystalOrbAnalyze.CHECKER_ROUTINE));
                    Check(m.Read(0x7ECF9A,1)==0,"Analyze pass was reusable.");
                    Resume(m,rom,resumePosition);
                    Check(m.Read(Cursor(m),1)==0,"Consumed Analyze context resumed twice.");
                    if(map==420) {
                        Notify(m,target,party?2:1,0x17,map,ev,0); Resume(m,rom,resumePosition);
                        Check(m.Read(record,1)==0 && m.Read(Cursor(m),1)==0 && m.Read(0x7ECFE8,1)==1,"Repeated Analyze advanced a completed Grand Palace Orb.");
                    }
                }

                if(shuffle!="off") {
                    // Even if an alternative caller reaches a checker directly,
                    // a valid matching-spirit Analyze context must fail and be consumed.
                    int contextAt=CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT+(target>>6);
                    m.Write(contextAt,1,1); m.Write(contextAt+1,family,1);
                    m.Write(contextAt+2,0x17,1); m.Write(contextAt+3,party?2:1,1);
                    m.Write(contextAt+4,map,2); m.Write(0x7E00D4,target,2);
                    m.S=0x1FF; m.DB=0x7E; m.DP=0; m.P=0x20;
                    m.Run(c.workingData.getInt(SpellShuffle.CHECKER_PREFIX+family));
                    Check(m.Read(0x7ECF00+(family==0x85?0x9A:0x98),1)==0 && m.Read(contextAt,1)==0,
                        "Direct checker accepted Analyze or retained it for delayed activation.");
                }

                // A later valid cast/hit must still select the original destination event.
                Notify(m,target,2,shuffle=="off"?(family==0x85?18:0):12,map,ev,family==0x85?3:0);
                Check(m.LastSpecialEvent==ev,"Analyze hijacked subsequent ordinary magic.");
                if(shuffle!="off" && !weapon) {
                    m.S=0x1FF; m.DB=0x7E; m.DP=0; m.P=0x20;
                    m.Run(c.workingData.getInt(SpellShuffle.CHECKER_PREFIX+family));
                    Check(m.Read(0x7ECF00+(family==0x85?0x9A:0x98),1)==1,"Correct spell fails after Analyze.");
                }
                if(weapon) {
                    m.Write(0x7E00D4,target,2);
                    m.Write(CustomRamOffsets.CRYSTAL_ORB_PENDING_STATE,2,1);
                    m.S=0x1FF; m.DB=0x7E; m.DP=0; m.P=0x20;
                    m.Run(c.workingData.getInt(CrystalOrbWeaponBreaking.PHYSICAL_PASS_COMMAND_OFFSET_HIROM));
                    Check(m.Read(0x7ECF00+(family==0x85?0x9A:0x98),1)==2,"Correct weapon cannot activate after Analyze.");
                }
            }
            // Every actual player slot can be the caster; source role is not a restriction.
            for(int slot=0;slot<3;slot++) {
                var m=Machine(rom); Notify(m,0x600,slot,0x17,291,0x239,0);
                Check(m.LastSpecialEvent==(direct?CrystalOrbAnalyze.RESUME_EVENT:CrystalOrbAnalyze.IDENTIFICATION_EVENT),"Analyze caster-slot-dependent.");
            }
            foreach(var entry in elements) {
                var m=Machine(rom); m.Write(0x7E00DC,entry.Key,2);
                Text(m,command,weapon?"Whip":SomVanillaValues.elementOrbByteToName(entry.Value,true).Trim());
            }
            foreach(Action<SpellShuffleMachine> stale in new Action<SpellShuffleMachine>[] {
                m=>m.Write(0x7E00DC,999,2), m=>m.Write(0x7EE1E7+0x600,0x54,1),
                m=>m.Write(0x7EE000+0x600,0,1), m=>m.Write(0x7EE181+0x600,12,1),
                m=>m.Write(0x7EE03E+0x600,0x27E,2) })
            {
                var m=Machine(rom); Notify(m,0x600,1,0x17,291,0x239,0); stale(m); Resume(m,rom,resumePosition);
                Check(m.Read(Cursor(m),1)==0 && m.Read(CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT+24,1)==0,"Stale Analyze pass resumed.");
            }
            var cleared=Machine(rom); Notify(cleared,0x600,1,0x17,291,0x239,0);
            cleared.Run(c.workingData.getInt(shuffle=="off"?CrystalOrbAnalyze.CLEAR_ROUTINE:SpellShuffle.CLEAR_ROUTINE));
            Check(cleared.MapLoads==1 && Enumerable.Range(0,96).All(i=>cleared.Read(CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT+i,1)==0),"Map/save-load retained pending Analyze.");
            if(!weapon && family==0x85)
            {
                var early=Machine(rom); Notify(early,0x600,1,0x17,291,0x239,0);
                early.Run(c.workingData.getInt(CrystalOrbAnalyze.CHECKER_ROUTINE));
                Check(early.Read(0x7ECF9A,1)==0 && early.Read(CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT+24,1)==2,"Analyze passed before target-bound validation.");
                Resume(early,rom,resumePosition); early.Write(0x7E00DC,999,2);
                early.Run(c.workingData.getInt(CrystalOrbAnalyze.CHECKER_ROUTINE));
                Check(early.Read(0x7ECF9A,1)==0 && early.Read(CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT+24,1)==0,"Armed Analyze survived a stale map.");
            }
            // Native busy rejection still owns the running event, while stale
            // Analyze data is cleared only for its target. Other physical hits survive.
            var busy=Machine(rom); busy.A=0x239; busy.X=0x200; busy.Y=0x600; busy.P=0; busy.DB=0x7E;
            busy.Write(0x7E00D0,1,1); busy.Write(0x7E00D4,0x800,2);
            busy.Write(0x7EE000+0x600,2,1); busy.Write(0x7EE1E7+0x600,0x55,1);
            busy.Write(0x7EE170+0x200,0x17,1); busy.Write(0x7EE181+0x600,0x17,1);
            busy.Write(CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT+24,1,1);
            busy.Write(CustomRamOffsets.CRYSTAL_ORB_PENDING_STATE,1,1);
            busy.Write(CustomRamOffsets.CRYSTAL_ORB_PENDING_TARGET_16BIT,0x800,2);
            busy.Run(c.workingData.getInt(CrystalOrbAnalyze.DISPATCH_ROUTINE));
            Check(busy.EventStarts==0 && busy.LastSpecialEvent==0x358 && busy.Read(0x7E00D4,2)==0x800 && busy.Read(0x7E00D0,1)==1,
                "Analyze bypassed busy guard or stole another running event.");
            Check(busy.Read(CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT+24,1)==0 && busy.Read(CustomRamOffsets.CRYSTAL_ORB_PENDING_STATE,1)==1,
                "Busy Analyze retained context or canceled another target's physical hit.");
            // Enemy Analyze is not diverted, and non-Analyze spells retain native dispatch.
            foreach(int actual in new[] {0x17,12}) {
                // Keep expanded event tables/other hooks identical in the control;
                // compare only the new call wrapper against the native JSL.
                var a=Machine(rom); var b=Machine(rom);
                foreach(var m in new[] {a,b}) {
                    m.A=0x239; m.X=0x200; m.Y=0x600; m.P=0; m.DB=0x7E;
                    m.Write(0x7EE000+0x600,2,1); m.Write(0x7EE1E7+0x600,actual==0x17?0x54:0x55,1);
                    m.Write(0x7EE170+0x200,actual,1); m.Write(0x7EE181+0x600,actual,1);
                    m.Run(m==a?0x018000:c.workingData.getInt(CrystalOrbAnalyze.DISPATCH_ROUTINE));
                }
                Check(a.LastSpecialEvent==b.LastSpecialEvent && a.A==b.A && a.X==b.X && a.Y==b.Y && a.P==b.P && a.S==b.S && a.DB==b.DB && a.DP==b.DP,
                    "Ordinary enemy Analyze/non-Analyze dispatch changed.");
            }
            foreach(int i in Enumerable.Range(0,8)) {
                var ev=c.replacementEvents[0x350+i];
                Check(!Enumerable.Range(0,Math.Max(0,ev.Count-3)).Any(at=>ev[at]==0x4E && ev[at+2]==0x81 && ev[at+3]==0x17),"Native checker accepts Analyze.");
            }
        }
        AssignedElement(native);
        var outside=Settings("off","off"); outside.set("mode","rando"); var untouched=Copy(native); var context=Context();
        Check(!Apply(new CrystalOrbAnalyze(),native,untouched,outside,context) && untouched.SequenceEqual(Copy(native)) && context.workingOffset==0x200000,
            "Non-Open-World mode changed.");
        // Inactive/unknown fallbacks must also fit the native 12-byte substitution
        // area, not the larger targeting-name buffer. Guard adjacent WRAM.
        var fallback=Copy(native); var fc=Context(); var fs=Settings("off","off");
        fc.workingData.setInt("orbElement41",0xFF);
        Apply(new CrystalOrbAnalyze(),native,fallback,fs,fc);
        foreach(int map in new[] {41,999}) {
            var m=Machine(fallback); m.Write(0x7E00DC,map,2); m.Write(0x7EA23C,0xAB,1);
            m.Run(fc.workingData.getInt(CrystalOrbAnalyze.TEXT_ROUTINE));
            string expected=map==41?"Inactive":"Unknown";
            var text=VanillaEventUtil.getBytes(expected);
            Check(text.Select((b,i)=>m.Read(0x7EA22F+i,1)==b).All(x=>x) && m.Read(0x7EA22F+text.Count,1)==0 && m.Read(0x7EA23C,1)==0xAB,
                "Inactive/unknown text overwrote the substitution buffer.");
        }
        return "PASS: "+count+" Crystal Orb Analyze native-notification/dispatch/text/one-shot/progression assertions.";
    }
}
