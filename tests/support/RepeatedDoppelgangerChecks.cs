using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;

public sealed class RepeatedShadowGenerator:SpellShuffleTestGenerator
{
    public bool Pilot=true,Manual,StartIce;
    public string Error;
    protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
    {
        try{
            c.workingData.setBool(RepeatedDoppelgangerEncounters.Pilot,Pilot);
            c.workingData.setBool(NativeTrioPlacements.IceShadowsPilot,Pilot);
            base.generate(o,r,seed,s,c);
            if(!Manual)return;
            var ready=c.replacementEvents[0x103];DoppelgangerManualProfile.AddSupplies(ready,false);
            ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);
            var access=new EventScript();access.Door(0x8E);access.SetFlag(0x28,14);access.Jsr(StartIce?0x6AC:0x28A);ready.InsertRange(ready.Count-1,access);
            BossArenaGeometry.RequireUnusedEvents(o,c,0x6AA,0x6AB,0x6AC,0x6AD);
            var menu=new EventScript();menu.AddDialogueBoxWithChoices("Shadow encounter tests\n",new byte[]{2,12},new[]{"Sandship","Ice"},new[]{EventScript.GetJumpCmd(0x6AB),EventScript.GetJumpCmd(0x6AC)},EventScript.GetJumpCmd(0));menu.End();c.replacementEvents[0x6AA]=menu;
            var ship=new EventScript();ship.Jump(0x28A);ship.End();c.replacementEvents[0x6AB]=ship;
            var ice=new EventScript();ice.Logic(0x26,0,2,EventScript.GetJumpCmd(0x6AD));ice.Door(0x2C1);ice.End();c.replacementEvents[0x6AC]=ice;
            // Native667 leaves56=2. Setting3 here skips668's automatic walk
            // and switch animation in the next room, although669 remains usable.
            var prepare=new EventScript();prepare.SetFlag(0x56,2);prepare.Door(0x2C1);prepare.End();c.replacementEvents[0x6AD]=prepare;
            // Diagnostic guides only: Captain Meria remains event2A3. The Ice
            // guide replaces one ordinary enemy outside the actual boss room.
            var guide=VanillaMapUtil.getObjects(r,91)[0];guide.setAlwaysVisible();guide.setEvent(0x6AA);VanillaMapUtil.putObject(r,guide,91,0);
            var target=VanillaMapUtil.getObjects(r,359)[1];guide.setXpos(target.getXpos());guide.setYpos(target.getYpos());guide.setLayer2Collision(target.getLayer2Collision());VanillaMapUtil.putObject(r,guide,359,1);
        }catch(Exception e){Error=e.ToString();throw;}
    }
}
public static class RepeatedDoppelgangerChecks
{
    static void Check(bool b,string why){if(!b)throw new Exception(why);}
    static int Long(byte[] r,int at){return r[at]|r[at+1]<<8|r[at+2]<<16;}
    public static string Run(byte[] o,byte[] r,RepeatedShadowGenerator g)
    {
        var c=g.LastContext;Check(RepeatedDoppelgangerEncounters.Enabled(c),"Missing explicit pilot");
        foreach(int map in new[]{72,340,361}){
            var actors=VanillaMapUtil.getObjects(r,map);Check(actors.Count==3&&actors.Select(a=>a.getSpecies()).SequenceEqual(DoppelgangerBossArenaRedirect.SHADOW_SPECIES),"Missing real shadow trio");
            Check(!c.generatedMaps.ContainsKey(map),"Repeated shadows silently redirected");
        }
        int a=VanillaMapUtil.getObjectOffset(o,72),b=VanillaMapUtil.getObjectOffset(r,72);
        Check(o.Skip(a).Take(32).SequenceEqual(r.Skip(b).Take(32)),"Native Jehk actor/header records changed");
        Check(!c.workingData.hasSetting("NativeObjectExpansion_361")&&c.workingData.getInt("NativeObjectExpansion_340")==16,"Wrong native capacity ownership");
        Check(c.replacementEvents.ContainsKey(0x6D6)&&c.replacementEvents.ContainsKey(0x6A9)&&!c.replacementEvents[0x6D6].SequenceEqual(c.replacementEvents[0x6A9]),"Group completion event aliases");
        int ship=c.workingData.getInt("RepeatedShadowOwner_340"),ice=c.workingData.getInt("RepeatedShadowOwner_361");
        int tick=c.workingData.getInt(BossEntryDelay.TickRoutine);
        Check(Long(r,0xB6A5)==tick&&ship!=ice&&Enumerable.Range(tick-0xC00000,768).Any(i=>r[i]==0x22&&Long(r,i+1)==ice),"Entry delay chain site="+Long(r,0xB6A5).ToString("X6")+" tick="+tick.ToString("X6")+" ship="+ship.ToString("X6")+" ice="+ice.ToString("X6"));
        for(int mapIndex=0;mapIndex<3;mapIndex++)foreach(int mask in Enumerable.Range(0,8))foreach(int hp in new[]{0,100})foreach(int owner in new[]{0,1}){
            int map=new[]{340,361,72}[mapIndex];var m=new SpellShuffleMachine(r){P=0x30,DB=0x7E,DP=0};
            m.Write(0x7E00DC,map,2);m.Write(0x7ECF28,14,1);m.Write(0x7ECF26,2,1);m.Write(0x7ECF3F,4,1);
            for(int i=0;i<3;i++){m.Write(0x7EE7E7+i*512,DoppelgangerBossArenaRedirect.SHADOW_SPECIES[i],1);m.Write(0x7EE791+i*512,(mask&(1<<i))!=0?128:0,1);m.Write(0x7EE000+i*512,1,1);m.Write(0x7EE182+i*512,hp,2);m.Write(0x7EE02C+i*512,i==1?owner:0,1);}
            m.Stops.Add(0xC1E76D);m.Run(tick);
            bool dispatch=map!=72&&mask==7&&hp>0&&owner==1;Check(m.Visits.Contains(0xC1E76D)==dispatch,"Repeated dispatcher ignored location/deaths/wipe/controller");
            if(dispatch)Check(m.A==(map==340?0x6D6:0x6A9)&&m.Read(0x7E00D4,2)==0x200,"Repeated dispatcher selected wrong callback/controller");
            Check(m.Read(0x7ECF3F,1)==4,"Foreign dispatcher changed native Jehk flags");
        }
        foreach(bool reverse in new[]{false,true}){
            var e=new SystematicBossStageBChecks.Machine(r);e.Flags[0x28]=14;e.Flags[0x26]=2;e.Flags[0x56]=4;
            for(int i=0;i<3;i++)e.ActorStatus[i]=128;
            foreach(int map in reverse?new[]{361,340}:new[]{340,361}){
                int ev=map==340?0x6D6:0x6A9;e.Map=map;for(int i=0;i<3;i++)e.ActorStatus[i]=128;int orbs=e.Orbs;e.Run(ev);
                if(map==340){Check(e.Flags[0x28]==15&&e.Orbs==orbs+1&&e.Map==91,"Ship completion lost its shuffled boss Orb/crew return");e.Run(0x2A3);Check(e.Flags[0x37]==1,"Meria independent prize lost");}
                else Check(e.Flags[0x26]==3&&e.Flags[0x56]==5&&e.Flags[0x5C]==1&&e.Map==360&&e.Orbs==orbs,"Ice completion26="+e.Flags[0x26]+" progress56="+e.Flags[0x56]+" item5C="+e.Flags[0x5C]+" item29="+e.Flags[0x29]+" map="+e.Map);
                int writes=e.PrizeWrites,items=e.Items.Count;e.Run(ev);Check(e.PrizeWrites==writes&&e.Items.Count==items&&e.Orbs==(map==340?orbs+1:orbs),"Repeated group rewarded twice");
                e=e.Reload(map==340?0x8E:0x2C1);
            }
            Check(e.Flags[0x28]==15&&e.Flags[0x26]==3&&e.Flags[0x37]==1&&e.Flags[0x5C]==1,"Second encounter overwrote first");
            e=e.Reload(0x2C1);e.Door(0x2C0);e.Run(0x668);e.Run(0x669);Check(e.Map==360&&e.Flags[0x26]==3,"Cleared Ice replay restarted shadows");
            e.Run(0x28A);Check(e.Map!=340,"Cleared ship replay restarted shadows");
        }
        foreach(int door in new[]{0x193,0x2C2,0x1FF,0x2C1,0x8E}){
            Check(DoppelgangerAutosaveChecks.Probe(r,door,100)[0]==(door==0x193||door==0x2C2||door==0x1FF?0:1),"Repeated save door="+door.ToString("X3")+" result="+DoppelgangerAutosaveChecks.Probe(r,door,100)[0]);
            Check(DoppelgangerAutosaveChecks.Probe(r,door,0)[0]==0,"Repeated shadow wipe overwrote save");
        }
        Check(BossEncounterRegistry.GetRandomPool(VanillaBossMaps.TRIPLE_TONPOLE).Count(b=>b==0x81)==1,"Accepted Ice admission missing or duplicated");
        return "PASS two foreign native shadow trios plus intact native Jehk;96 dispatcher cases, independent6D6/6A9 events, both completion orders, shuffled Orb/Meria/Ice prizes, native SRAM returns/reentry, safe autosave and wipe; bounded acceptance policy.";
    }
    public static string SelectionPolicy()
    {
        var c=new RandoContext();var type=typeof(RepeatedDoppelgangerEncounters);var flags=BindingFlags.Static|BindingFlags.NonPublic;
        type.GetMethod("Configure",flags).Invoke(null,new object[]{c});
        var selected=new Dictionary<VanillaBossMaps.VanillaBossMap,byte>{{VanillaBossMaps.DOPPELGANGERS,0x81},{VanillaBossMaps.MECHRIDER1,0x81},{VanillaBossMaps.TRIPLE_TONPOLE,0x81},{VanillaBossMaps.MANTISANT,0x81}};
        Func<VanillaBossMaps.VanillaBossMap,VanillaBossMaps.VanillaBossMap[],bool> allowed=(slot,assigned)=>(bool)type.GetMethod("CanSelect",flags).Invoke(null,new object[]{c,slot,assigned,selected});
        var jehk=VanillaBossMaps.DOPPELGANGERS;var ship=VanillaBossMaps.MECHRIDER1;var ice=VanillaBossMaps.TRIPLE_TONPOLE;var mantis=VanillaBossMaps.MANTISANT;
        Check(allowed(ship,new[]{jehk})&&allowed(ice,new[]{jehk,ship})&&allowed(ship,new[]{jehk,ice})&&allowed(jehk,new[]{ship}),"Accepted bounded selection depends on foreign encounter order");
        Check(!allowed(ice,new[]{ship})&&!allowed(mantis,new[]{jehk})&&!allowed(jehk,new[]{mantis})&&!allowed(ice,new[]{jehk,mantis}),"Unreviewed foreign repetition allowed");
        return "PASS bounded selector: retained native Jehk plus Sandship/Ice only; no forced boss, no duplicate weights, no unrelated singleton relaxation.";
    }
    public static string ManualAccess(byte[] o,byte[] r,RepeatedShadowGenerator g)
    {
        var c=g.LastContext;
        Check(c.replacementEvents[0x6AD].SequenceEqual(new byte[]{0x30,0x56,2,0x1A,0xC1,0}),"Ice shortcut must enter before native668's walk/switch");
        Check(!c.replacementEvents.ContainsKey(0x668)&&!c.replacementEvents.ContainsKey(0x669),"Diagnostic replaced native Ice approach scripts");
        foreach(int map in new[]{359,360}){
            Check(o.Skip(VanillaMapUtil.getObjectOffset(o,map)).Take(8).SequenceEqual(r.Skip(VanillaMapUtil.getObjectOffset(r,map)).Take(8)),"Ice approach header changed");
            Check(VanillaMapUtil.getTriggers(o,map).SequenceEqual(VanillaMapUtil.getTriggers(r,map)),"Ice approach triggers changed");
        }
        var e=new SystematicBossStageBChecks.Machine(r);e.Run(0x6AC);
        Check(e.Map==359&&e.Flags[0x56]==2,"Ice access skipped actual preceding room");
        e.Door(0x2C0);e.Run(0x668);Check(e.Map==360&&e.Flags[0x56]==3&&e.Calls.Contains(0x783),"Native walking/switch event skipped");
        e.Run(0x669);Check(e.Map==361&&e.Flags[0x26]==2&&e.Flags[0x56]==4,"Native trap entry did not activate group");
        for(int i=0;i<3;i++)e.ActorStatus[i]=128;e.Run(0x6A9);
        Check(e.Orbs==0&&e.Flags[0x5C]==1&&e.Flags[0x26]==3&&e.Flags[0x56]==5,"Ice destination owns one Midge Mallet, no fixed Weapon Orb");
        e=e.Reload(0x2C1);e.Run(0x6AC);Check(e.Flags[0x56]==5,"Cleared shortcut reset switch progression");
        e.Door(0x2C0);e.Run(0x668);e.Run(0x669);Check(e.Map==360&&e.Orbs==0,"Saved cleared Ice reentry restarted group");
        return "PASS actual359/360 approach, native668 walking/switch and669 trap bytes retained;56 advances2/3/4/5; Midge Mallet exactly once with no invented Orb; saved cleared access preserved. Native movement execution is a separate Mesen check.";
    }
}
