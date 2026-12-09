using System;
using System.Linq;
using System.Reflection;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.hacks.openworld;
using SoMRandomizer.processing.openworld;
using SoMRandomizer.util.rng;
using SoMRandomizer.util;

public static class SpellPalettePrototypeChecks
{
    static int checks;
    static void Check(bool value,string message){checks++;if(!value)throw new Exception(message);}
    static int Word(byte[] r,int a){return r[a]|r[a+1]<<8;}
    static int Maximum(int c){return Math.Max(c&31,Math.Max(c>>5&31,c>>10&31));}
    static void Apply(RandoProcessor p,byte[] native,byte[] rom,OpenWorldSettings settings,RandoContext context)
    {p.GetType().GetMethod("process",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(p,new object[]{native,rom,"spell-palette-check",settings,context});}
    static void Queue(SpellShuffleMachine m,int caster,int target)
    {
        m.S=0x1FF;m.P=0x20;m.X=caster;m.Y=target;m.Stops.Clear();m.Stops.Add(0xC18D4E);m.Run(0xC18D48);m.Stops.Clear();m.S=0x1FF;
    }
    static void TargetStart(SpellShuffleMachine m,int target)
    {
        m.S=0x1FF;m.P=0x20;m.Y=target;m.Stops.Clear();m.Stops.Add(0xC187C9);m.Run(0xC187C4);m.Stops.Clear();m.S=0x1FF;
    }
    static void CasterStart(SpellShuffleMachine m,int caster)
    {
        m.S=0x1FF;m.P=0x20;m.Y=caster;m.Stops.Clear();m.Stops.Add(0xC187A6);m.Run(0xC187A1);m.Stops.Clear();m.S=0x1FF;
    }
    static void CheckCycle(SpellShuffleMachine m,byte[] rom,int actor,int palette,int expectedSource,int state)
    {
        m.Write(0x7EE060+actor,state,1);int dest=m.Read(0x7EE0FA+actor,2);
        for(int n=0;n<10;n+=2)
        {
            m.X=actor;m.Y=dest+n;m.A=0x5A5A;m.P=1;m.S=0x1FF;m.DP=0;m.DB=0x7E;m.Write(0x7E000D,0xF600+palette*10+n,2);m.Write(0x7E000F,0xD1,1);m.Writes.Clear();m.Stops.Add(0xC0EE7F);m.Run(0xC0EE7A,true);m.Stops.Clear();
            int expected=Word(rom,expectedSource+n);Check(m.Read(0x7E0700+dest+n,2)==expected,"Visible native animation ramp overwritten");
            Check(m.A==expected&&m.X==actor&&m.Y==dest+n&&m.S==0x1FD&&m.DB==0x7E&&m.DP==0&&(m.P&0x7D)==1,"Native cycling ABI changed");
            Check(m.Read(0x7E000D,2)==0xF600+palette*10+n,"Native animation sequence changed");
            Check(m.Writes.Where(a=>a>=0x7E0600&&a<0x7E0800).All(a=>a==0x7E0700+dest+n||a==0x7E0701+dest+n),"Cycle changed another palette owner");
        }
        m.S=0x1FF;
    }
    public static string Run(byte[] native)
    {
        foreach(string mode in new[]{"perCharacter","party"})
        {
            var common=new CommonSettings();common.set("mode","open");var settings=new OpenWorldSettings(common);settings.set("spellShuffle",mode);
            var c=new RandoContext();c.randomFunctional=new DotNet110Random(761421);c.workingOffset=0x300000;
            string[] roles={"OGgirl","OGsprite","OGgirl"};
            for(int i=0;i<3;i++){c.workingData.set(new[]{"boyClass","girlClass","spriteClass"}[i],roles[i]);c.workingData.setBool(new[]{"boyExists","girlExists","spriteExists"}[i],true);}
            byte[] r=new byte[0x400000];Array.Copy(native,r,native.Length);Apply(new SpellShuffleAssignments(),native,r,settings,c);
            byte[] before=(byte[])r.Clone();Apply(new SpellShuffle(),native,r,settings,c);
            Check(c.workingData.hasSetting(SpellShuffle.PALETTE_ROUTINE),"Active mode omitted production palettes");
            int installedEnd=c.workingOffset;SpellShuffle.InstallElementPalettePrototype(r,c);
            Check(c.workingOffset==installedEnd,"Diagnostic caller installed palettes twice");
            int table=c.workingData.getInt(SpellShuffle.PALETTE_TABLE),capture=c.workingData.getInt(SpellShuffle.PALETTE_CAPTURE);
            Check(table>>16==(c.workingOffset-1)>>16,"Palette allocation crossed a bank");
            for(int f=0;f<8;f++)for(int p=0;p<256;p++)for(int n=0;n<5;n++)
            {
                int old=Word(native,0x11F600+p*10+n*2),color=Word(r,table+f*2560+p*10+n*2);
                Check(Maximum(old)==Maximum(color),"Brightness peak changed");Check((old&0x8000)==(color&0x8000),"Non-colour bit changed");
                if((old&31)==(old>>5&31)&&(old&31)==(old>>10&31))Check(old==color,"Grayscale highlight/black changed");
            }
            // The eight accepted spells occupy other element tables. Their
            // complete native ramp banks must stay byte-for-byte identical.
            double[] hues={40,220,20,250,80,280,60,150};double[] sats={150d/255,150d/255,250d/255,150d/250,230d/255,200d/255,250d/255,200d/255};
            for(int family=0;family<8;family++)for(int palette=0;palette<256;palette++)
            {
                var ramp=Enumerable.Range(0,5).Select(n=>(ushort)Word(native,0x11F600+palette*10+n*2)).ToArray();
                var expected=SpellShuffle.TransformRamp(ramp,hues[family],sats[family],family==0);
                for(int n=0;n<5;n++)Check(Word(r,table+family*2560+palette*10+n*2)==expected[n],"Element bank changed unexpectedly");
                if(family==0)foreach(var raw in expected){double hue,sat,value;ColorUtil.rgbToHsv((raw&31)*8,(raw>>5&31)*8,(raw>>10&31)*8,out hue,out sat,out value);if(sat>0.15&&value>0.3)Check(hue>=30&&hue<=50,"Earth ramp retains red/orange phase instead of brown/gold");}
            }
            for(int slot=0;slot<3;slot++)foreach(int destination in SpellShuffleAssignments.getRoleSpellIds(roles[slot]))
            {
                int actual=SpellShuffleAssignments.getRow(c,slot)[destination],spirit=SpellShuffleAssignments.getSpiritIndex(destination),family=SpellShuffleAssignments.getSpiritFamily(destination)-0x81;
                foreach(int palette in new[]{0x80,0x89,0xA8,0xBE,0xCC})
                {
                    int actor=slot*512;var m=new SpellShuffleMachine(r){P=0x20,DB=0x7E,DP=0,X=actor,Y=0x1234,A=palette,EmulateMathHardware=true};
                    m.Write(0x7EE0FA+actor,2+slot*10,2);m.Write(0x7EE060+actor,0xE0,1);m.Write(0x7EE170+actor,actual,1);m.Write(0x7EE177+actor,spirit,1);
                    for(int e=0;e<8;e++)m.Write(0x7EE1C8+actor+e,63,1);
                    CasterStart(m,actor);m.Write(0x7EE170+actor,41,1);m.Write(0x7EE177+actor,(spirit+3)%8,1);m.A=palette;m.X=actor;m.Y=0x1234;m.P=0x20;m.Writes.Clear();m.Run(0xC1859B,true);
                    int source=SpellShuffleAssignments.getSpiritFamily(actual)==0x81+family?0x11F600+palette*10:table+family*2560+palette*10;
                    for(int n=0;n<10;n++)Check(m.Read(0x7E0702+slot*10+n,1)==r[source+n],"Caster ramp mismatch");
                    Check(m.X==actor&&m.Y==2+slot*10&&m.S==0x1FF&&m.DB==0x7E&&m.DP==0&&(m.P&0x30)==0x20,"Palette copy ABI changed");
                    Check(m.Writes.Where(a=>a>=0x7E0600&&a<0x7E0800).All(a=>a>=0x7E0702+slot*10&&a<0x7E070C+slot*10),"Changed another palette owner");
                    CheckCycle(m,r,actor,palette,source,0xE0);
                    // Same routine must replay native party, boss and summon
                    // colours exactly when no shuffled effect owns the draw.
                    foreach(int state in new[]{0,0x20,0x40,0x80})
                    {
                        m.Write(0x7EE060+actor,state,1);m.A=palette;m.X=actor;m.P=0x20;m.Run(0xC1859B,true);
                        for(int n=0;n<10;n++)Check(m.Read(0x7E0702+slot*10+n,1)==native[0x11F600+palette*10+n],"Native body/summon palette changed");
                    }
                }
                foreach(int target in new[]{0,0x200,0x600,0x1600})
                {
                    var m=new SpellShuffleMachine(r){P=0,DB=0x7E,X=slot*512,Y=target,EmulateMathHardware=true};
                    // Native parent stores remain byte-identical on both immediate and deferred paths.
                    m.Write(0x7EE170+slot*512,actual,1);m.Write(0x7EE177+slot*512,spirit,1);m.Write(0x7EE10A+target,actual,1);
                    for(int e=0;e<8;e++)m.Write(0x7EE1C8+slot*512+e,63,1);
                    Queue(m,slot*512,target);
                    int at=CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT+(target>>8);
                    Check(m.Read(CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT+24+(target>>9),1)==family,"Queued target lost pending family");
                    m.Write(0x7EE170+slot*512,41,1);m.Write(0x7EE177+slot*512,(spirit+3)%8,1);
                    TargetStart(m,target);
                    Check(m.Read(at,2)==family*64+actual,"Active target lost assigned family");
                    Check(m.Read(CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT+24+(target>>9),1)==255,"Pending family not consumed");
                    m.Stops.Clear();m.S=0x1FF;m.Write(0x7EE170+slot*512,41,1);m.Write(0x7EE177+slot*512,(spirit+3)%8,1);
                    m.Write(0x7EE060+target,0xC0,1);m.Write(0x7EE0FA+target,0x82,2);m.A=0x89;m.P=0x20;m.X=target;m.Run(0xC1859B,true);
                    int source=SpellShuffleAssignments.getSpiritFamily(actual)==0x81+family?0x11F600+0x89*10:table+family*2560+0x89*10;
                    CheckCycle(m,r,target,0x89,source,0xC0);
                    for(int n=0;n<10;n++)Check(m.Read(0x7E0782+n,1)==r[source+n],"Target effect followed mutable parent/menu state: "+mode+" slot="+slot+" dest="+destination+" actual="+actual+" target="+target+" combo="+m.Read(at,2)+" byte="+n+" got="+m.Read(0x7E0782+n,1)+" expected="+r[source+n]);
                }
            }
            // Real deferred-path regression: same actual effect, different
            // assigned spirits. A new queue must not retint the running FX;
            // its own immutable element becomes active only at native startup.
            var positions=Enumerable.Range(0,3).SelectMany(slot=>SpellShuffleAssignments.getRoleSpellIds(roles[slot]).Select(dest=>new[]{slot,dest,SpellShuffleAssignments.getRow(c,slot)[dest],SpellShuffleAssignments.getSpiritFamily(dest)-0x81})).ToArray();
            var first=positions.First(a=>positions.Any(b=>a[0]!=b[0]&&a[2]==b[2]&&a[3]!=b[3]));var second=positions.First(b=>first[0]!=b[0]&&first[2]==b[2]&&first[3]!=b[3]);
            var concurrent=new SpellShuffleMachine(r){DB=0x7E,EmulateMathHardware=true};int targetActor=first[0]*512,active=CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT+(targetActor>>8);
            foreach(var pos in new[]{first,second})for(int e=0;e<8;e++)concurrent.Write(0x7EE1C8+pos[0]*512+e,63,1);
            foreach(var pos in new[]{first,second}){concurrent.Write(0x7EE170+pos[0]*512,pos[2],1);concurrent.Write(0x7EE177+pos[0]*512,SpellShuffleAssignments.getSpiritIndex(pos[1]),1);}
            CasterStart(concurrent,targetActor);
            Check(concurrent.Read(active,2)==first[3]*64+first[2],"Caster startup lost its immutable active element");
            // Execute the REAL native busy-target branch, not just its hook.
            concurrent.P=0x20;concurrent.X=second[0]*512;concurrent.Y=targetActor;concurrent.Run(0xC18D41,true);
            Check(concurrent.Visits.Contains(0xC18D6F)&&concurrent.Read(0x7EE10C+targetActor,2)==second[0]*512,"Native deferred target path was not exercised");
            Check(concurrent.Read(active,2)==first[3]*64+first[2],"Deferred queue changed the running caster effect's colours");
            Check(concurrent.Read(CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT+24+(targetActor>>9),1)==second[3],"Deferred queue lost its independent pending element");
            concurrent.Write(0x7EE170+second[0]*512,41,1);concurrent.Write(0x7EE177+second[0]*512,7,1);
            TargetStart(concurrent,targetActor);Check(concurrent.Read(active,2)==second[3]*64+second[2],"Deferred effect inherited the previous effect or later caster selection");
            TargetStart(concurrent,targetActor);Check(concurrent.Read(active,2)==65535,"Unowned target startup reused consumed pending context");
            Check(r.Skip(0x18D6F).Take(12).SequenceEqual(native.Skip(0x18D6F).Take(12)),"Native immediate/deferred parent handling changed");
            // Exact reported elements: player Fireball/Gnome and native enemy
            // Freeze/Undine. Exercise native busy-target queue ordering rather
            // than sharing a last-selected menu element with the enemy.
            var overlap=new SpellShuffleMachine(r){DB=0x7E,EmulateMathHardware=true};int girl=0x200,enemy=0x600;
            overlap.Write(CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT+2,12,2);overlap.Write(0x7EE060+girl,0xE0,1);overlap.Write(0x7EE0FA+girl,12,2);
            overlap.Write(0x7EE170+enemy,6,1);overlap.Write(0x7EE177+enemy,1,1);overlap.Write(CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT+6,12,2);
            CasterStart(overlap,enemy);Check(overlap.Read(CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT+6,2)==65535,"Enemy caster inherited player element");
            CheckCycle(overlap,r,girl,0x89,table+0x89*10,0xE0);
            overlap.P=0x20;overlap.X=enemy;overlap.Y=girl;overlap.Run(0xC18D41,true);
            Check(overlap.Visits.Contains(0xC18D6F),"Enemy Freeze busy-target deferred path missing");
            Check(overlap.Read(CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT+2,2)==12,"Enemy pending effect overwrote active Fireball owner");
            CheckCycle(overlap,r,girl,0x8A,table+0x8A*10,0xE0);
            TargetStart(overlap,girl);Check(overlap.Read(CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT+2,2)==65535,"Native enemy Freeze became shuffled");
            CheckCycle(overlap,r,girl,0x89,0x11F600+0x89*10,0xC0);
            // Two different physical targets can animate concurrently without
            // changing the other party member's five-colour slot.
            overlap.Write(CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT+2,12,2);overlap.Write(0x7EE0FA,2,2);overlap.Write(CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT,65535,2);
            CheckCycle(overlap,r,girl,0x88,table+0x88*10,0xE0);CheckCycle(overlap,r,0,0x88,0x11F600+0x88*10,0xC0);CheckCycle(overlap,r,girl,0x88,table+0x88*10,0xE0);
            // These gameplay tables are immutable. Optional prototype cannot
            // change effective affinity, spell targets, damage, AI or Orb data.
            Check(r.Skip(0x102AA0).Take(42*64+56).SequenceEqual(before.Skip(0x102AA0).Take(42*64+56)),"Spell gameplay data changed");
            Check(r.Skip(0x11F600).Take(2560).SequenceEqual(native.Skip(0x11F600).Take(2560)),"Native shared ramps overwritten");
            var clear=new SpellShuffleMachine(r){P=0x20,DB=0x7E,X=0x1234,Y=0x2345,A=0x3456};
            for(int n=0;n<0x100;n++)clear.Write(0x7E0400+n,0x55,1);
            clear.Run(c.workingData.getInt(SpellShuffle.CLEAR_ROUTINE));
            Check(clear.MapLoads==1&&clear.X==0x1234&&clear.Y==0x2345&&clear.S==0x1FF,"Map clear/continuation ABI changed");
            for(int n=0;n<36;n++)Check(clear.Read(CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT+n,1)==255,"Stale palette context after map load");
            for(int n=0;n<96;n++)Check(clear.Read(CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT+n,1)==0,"Orb context clear changed");
            foreach(int a in new[]{CustomRamOffsets.CHARACTER_RING_STATE,CustomRamOffsets.BOSS_ENTRY_DELAY,0x7E04F9,0x7E04FF})
                Check(clear.Read(a,1)==0x55,"Palette map clear touched another owner");
            Check(CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT>=CustomRamOffsets.BOSS_ENTRY_DELAY+1&&CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT+36<0x7E0500,"Palette context overlaps native object lists");
        }
        return "PASS guarded spell palette prototype: "+checks+" assertions; initial and native cycling five-colour ownership, brightness/grayscale, native fallbacks, duplicate roles and immutable target snapshots.";
    }
}
