using System;
using System.Linq;
using System.Reflection;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.hacks.openworld;
using SoMRandomizer.processing.openworld;
using SoMRandomizer.util.rng;

public static class SpellAnimationSynchronizationChecks
{
    static int checks;
    static void Check(bool value,string message){checks++;if(!value)throw new Exception(message);}
    static int Word(byte[] r,int at){return r[at]|r[at+1]<<8;}
    static void Apply(RandoProcessor p,byte[] native,byte[] rom,OpenWorldSettings settings,RandoContext context)
    {p.GetType().GetMethod("process",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(p,new object[]{native,rom,"spell-animation-check",settings,context});}
    public static string Run(byte[] native)
    {
        int[] canonical={0,6,12,18,24,30,36,39};
        for(int spell=0;spell<42;spell++)
            Check(Word(native,0x102AA0+spell*64)==Word(native,0x102AA0+canonical[SpellShuffleAssignments.getSpiritIndex(spell)]*64),"Native family does not share its summon driver");
        foreach(string mode in new[]{"off","perCharacter","party"})
        foreach(string[] roles in new[]{new[]{"OGsprite","OGgirl","OGgirl"},new[]{"OGgirl","OGsprite","OGsprite"},new[]{"OGboy","OGgirl","OGsprite"}})
        {
            var common=new CommonSettings();common.set("mode","open");var settings=new OpenWorldSettings(common);settings.set("spellShuffle",mode);
            var context=new RandoContext();context.randomFunctional=new DotNet110Random(761421);context.workingOffset=0x300000;
            for(int i=0;i<3;i++){context.workingData.set(new[]{"boyClass","girlClass","spriteClass"}[i],roles[i]);context.workingData.setBool(new[]{"boyExists","girlExists","spriteExists"}[i],true);}
            byte[] rom=new byte[0x400000];Array.Copy(native,rom,native.Length);
            Apply(new SpellShuffleAssignments(),native,rom,settings,context);Apply(new SpellShuffle(),native,rom,settings,context);
            if(mode=="off")
            {
                Check(!context.workingData.hasSetting(SpellShuffle.SYNCHRONIZATION_ROUTINE)&&rom.Take(native.Length).SequenceEqual(native)&&rom.Skip(native.Length).All(v=>v==0),"Off changed native ROM");continue;
            }
            Check(context.workingData.hasSetting(SpellShuffle.SYNCHRONIZATION_ROUTINE),"Missing synchronization hook");
            int routine=context.workingData.getInt(SpellShuffle.SYNCHRONIZATION_ROUTINE);
            Check(rom[0x18741]==0x22&&(rom[0x18742]|rom[0x18743]<<8|rom[0x18744]<<16)==routine,"Wrong final hook");
            for(int slot=0;slot<3;slot++)
            {
                int[] row=SpellShuffleAssignments.getRow(context,slot);if(row==null)continue;
                foreach(int destination in SpellShuffleAssignments.getRoleSpellIds(roles[slot]))
                foreach(int level in new[]{0,4,0x88})
                {
                    int actual=row[destination],spirit=SpellShuffleAssignments.getSpiritIndex(destination);
                    var m=new SpellShuffleMachine(rom){P=1,X=actual*64,Y=slot*512,DB=0x7E,DP=0x120,A=0x1234};
                    for(int e=0;e<8;e++)m.Write(0x7EE1C8+slot*512+e,63,1);
                    m.Write(0x7EE170+slot*512,actual,1);m.Write(0x7EE177+slot*512,spirit,1);m.Write(0x7EE111+slot*512,level,1);
                    m.Writes.Clear();m.Run(routine);
                    Check(m.A==Word(native,0x102AA0+canonical[spirit]*64),"Driver does not match queued spirit");
                    Check(m.X==actual*64&&m.Y==slot*512&&m.DB==0x7E&&m.DP==0x120&&m.S==0x1FF&&m.P==0x81,"Native summon ABI changed");
                    Check(m.Read(0x7EE170+slot*512,1)==actual&&m.Read(0x7EE177+slot*512,1)==spirit&&m.Read(0x7EE111+slot*512,1)==level,"Effect, spirit or level changed");
                    Check(m.Writes.All(a=>a>=0x7E0100&&a<0x7E0200),"Synchronization wrote gameplay/actor state");
                    // Enemy, malformed, unlearned and unassigned contexts must
                    // use the actual native prelude, never another menu owner.
                    foreach(int bad in new[]{0,1,2})
                    {
                        if(bad==0)m.Y=0x600;
                        if(bad==1){m.Y=slot*512;m.Write(0x7EE177+slot*512,8,1);}
                        if(bad==2){m.Write(0x7EE177+slot*512,spirit,1);for(int e=0;e<8;e++)m.Write(0x7EE1C8+slot*512+e,0,1);}
                        m.S=0x1FF;m.P=0;m.X=actual*64;m.Run(routine);
                        Check(m.A==Word(native,0x102AA0+actual*64),"Invalid/scripted context retimed");
                    }
                }
            }
            foreach(int at in new[]{0x18775,0x186D1,0x18800})
                Check(rom.Skip(at).Take(32).SequenceEqual(native.Skip(at).Take(32)),"Native effect/level handoff changed");
        }
        return "PASS native spirit-driver synchronization: "+checks+" assertions; all eight spirits, Off/Per Character/Party, duplicate roles, levels0/4/8.8, native effect handoff and guarded fallback.";
    }
}
