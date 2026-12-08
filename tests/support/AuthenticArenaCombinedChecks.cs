using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;

public sealed class AuthenticArenaCombinedGenerator:SpellShuffleTestGenerator
{
    public bool QuickStart,ReverseInstall;
    public byte ShipBoss=0x58,ThunderBoss=0x75;
    public byte[] Before;public Dictionary<int,byte[]> EventsBefore;
    protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
    {
        base.generate(o,r,seed,s,c);Before=(byte[])r.Clone();
        EventsBefore=c.replacementEvents.ToDictionary(p=>p.Key,p=>p.Value.ToArray());
        foreach(int destination in ReverseInstall?new[]{226,340}:new[]{340,226})
            AuthenticArenaEncounterPrototype.Install(r,c,destination,destination==340?ShipBoss:ThunderBoss);
        if(!QuickStart)return;
        BossArenaGeometry.RequireUnusedEvents(o,c,0x6AC,0x6AD);
        var thunder=new EventScript();thunder.Door(0x3A6);thunder.End();c.replacementEvents[0x6AC]=thunder;
        var ship=new EventScript();ship.Door(0x194);ship.End();c.replacementEvents[0x6AD]=ship;
        // Replace hidden ordinary enemies only. Arrival-facing directions are
        // orthogonal to the next guide, avoiding held-button teleport loops.
        var guide=VanillaMapUtil.getObjects(o,91)[0];guide.setAlwaysVisible();guide.setLayer2Collision(false);
        guide.setXpos(21);guide.setYpos(38);guide.setEvent(0x6AC);VanillaMapUtil.putObject(r,guide,92,0);
        guide=VanillaMapUtil.getObjects(o,91)[0];guide.setAlwaysVisible();guide.setLayer2Collision(false);
        guide.setXpos(19);guide.setYpos(15);guide.setEvent(0x6AD);VanillaMapUtil.putObject(r,guide,225,1);
        var ready=c.replacementEvents[0x103];DoppelgangerManualProfile.AddSupplies(ready,false);
        ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);
        var access=new EventScript();access.SetFlag(0x28,14);access.SetFlag(0x46,4);access.Door(0x194);
        ready.InsertRange(ready.Count-1,access);
    }
}
public static class AuthenticArenaCombinedChecks
{
    static void Check(bool b,string why){if(!b)throw new Exception(why);}
    public static string Run(byte[] o,byte[] r,AuthenticArenaCombinedGenerator g)
    {
        var c=g.LastContext;var a=AuthenticArenaEncounterPrototype.For(340,g.ShipBoss);var b=AuthenticArenaEncounterPrototype.For(226,g.ThunderBoss);
        Check(a.Map!=b.Map&&new[]{a.Bg,a.Fg,b.Bg,b.Fg}.Distinct().Count()==4,"Shared map/piece ownership.");
        var ranges=new[]{new[]{a.Objects,16},new[]{b.Objects,16},new[]{a.Refs,12},new[]{b.Refs,12}};
        for(int i=0;i<ranges.Length;i++)for(int j=i+1;j<ranges.Length;j++)
            Check(ranges[i][0]+ranges[i][1]<=ranges[j][0]||ranges[j][0]+ranges[j][1]<=ranges[i][0],"C8 allocations overlap.");
        Check(a.Refs+12<=LimeSlimeBossArenaRedirect.LIME_OBJECT_DATA_OFFSET
            &&b.Refs+12<=LimeSlimeBossArenaRedirect.LIME_OBJECT_DATA_OFFSET
            &&a.Objects>=LimeSlimeBossArenaRedirect.SHADE_PIECE_DATA_OFFSET+12
            &&b.Objects+16<=0x90000,"Imported allocations overlap existing slime/code resources.");
        foreach(var slot in new[]{a,b}){
            Check(VanillaMapUtil.getObjectOffset(r,slot.Map+1)-VanillaMapUtil.getObjectOffset(r,slot.Map)==16,"Native object count is not one parent.");
            var proxy=new AuthenticArenaPrototypeGenerator{Combined=true,Destination=slot.Destination,Boss=slot.Boss,
                Before=g.Before,EventsBefore=g.EventsBefore,LastContext=c};
            AuthenticArenaPrototypeChecks.Run(o,r,proxy);
        }
        foreach(bool reverse in new[]{false,true}){
            var m=new SystematicBossStageBChecks.Machine(r);m.Flags[0x28]=14;m.Flags[0x46]=4;m.Flags[0x1A]=2;
            int done=0;
            foreach(int destination in reverse?new[]{226,340}:new[]{340,226}){
                byte other=m.Flags[destination==340?0x46:0x28];
                if(destination==340){
                    m.Run(0x28A);Check(m.Map==a.Map,"Ship dispatch entered the other imported arena.");
                    m.Run(0x2A1);m.Run(0x2A3);Check(m.Map==91&&m.Flags[0x28]==15&&m.Flags[0x37]==1,"Ship ownership/rewards failed.");
                    m.Run(0x2A7);m=m.Reload(0x194);
                }else{
                    m.Run(0x6AA);Check(m.Map==b.Map,"Thunder dispatch entered the other imported arena.");
                    m.Run(0x5F5);Check(m.Map==226&&m.Flags[0x46]==5&&m.Flags[0x5C]==1,"Thunder ownership/Midge Mallet failed.");
                    m.Door(0x3A6);m=m.Reload(0x3A6);
                }
                done++;Check(m.Orbs==done&&m.Flags[0x1A]==2&&m.Flags[destination==340?0x46:0x28]==other,"One encounter changed another completion or duplicated its Orb.");
            }
            int writes=m.PrizeWrites,items=m.Items.Count;
            m.Run(0x28A);Check(m.Map==91,"Cleared ship reentry restarted combat.");m.Run(0x2A3);m.Run(0x2A1);
            foreach(int entry in new[]{0x6AA,0x6AB}){m.Run(entry);Check(m.Map==226,"Cleared Thunder approach restarted combat.");m.Run(0x5F5);}
            Check(m.Orbs==2&&m.Items.Count==items&&m.PrizeWrites==writes&&m.Flags[0x28]==15&&m.Flags[0x46]==5
                &&m.Flags[0x37]==1&&m.Flags[0x5C]==1&&!m.Calls.Contains(0x16E)&&!m.Calls.Contains(0x5F3),"Saved completed rewards/progression were not independent.");
        }
        return "PASS two independent imported arenas; both completion orders and saved continuations; native scene/AI/actor/header parity, destination-owned Orbs/Gold Key/Midge Mallet, native doors/reentry and autosave/wipe guards; disjoint map/piece/event/C8 allocations; both public gates retained.";
    }
    public static string ManualAccess(byte[] r,AuthenticArenaCombinedGenerator g)
    {
        var c=g.LastContext;
        Check(c.replacementEvents[0x6AC].SequenceEqual(new byte[]{0x1B,0xA6,0})
            &&c.replacementEvents[0x6AD].SequenceEqual(new byte[]{0x19,0x94,0}),"Guide reset flags or ran rewards.");
        var ship=VanillaMapUtil.getObjects(r,92)[0];var thunder=VanillaMapUtil.getObjects(r,225)[1];
        Check(ship.getEvent()==0x6AC&&ship.getXpos()==21&&ship.getYpos()==38
            &&thunder.getEvent()==0x6AD&&thunder.getXpos()==19&&thunder.getYpos()==15,"Missing nearby diagnostic guides.");
        Check(VanillaMapUtil.getObjects(r,91)[1].getEvent()==0x2A3,"Diagnostic replaced Meria.");
        foreach(int map in new[]{92,225}){
            var current=VanillaMapUtil.getObjects(r,map);var before=VanillaMapUtil.getObjects(g.Before,map);
            Check(current.Count==before.Count,"Guide expanded a native map.");
            for(int i=0;i<current.Count;i++)if(i!=(map==92?0:1))
                Check(current[i].ToString()==before[i].ToString(),"Guide changed another NPC/enemy.");
        }
        var m=new SystematicBossStageBChecks.Machine(r);m.Flags[0x28]=15;m.Flags[0x46]=5;m.Flags[0x37]=1;m.Flags[0x5C]=1;
        m.Run(0x6AC);Check(m.Map==225,"Thunder guide destination wrong.");m.Run(0x6AD);Check(m.Map==92,"Ship guide destination wrong.");
        Check(m.Flags[0x28]==15&&m.Flags[0x46]==5&&m.Flags[0x37]==1&&m.Flags[0x5C]==1,"Transport reset saved progression.");
        return "PASS two simple guide events use real approach doors without selector branches, flag resets, reward grants or replaced NPCs; actual boss entrances and completed guards retained.";
    }
}
