using System;
using System.Linq;
using System.Reflection;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;

// Dependency-complete hook checks: no experimental registry, arena generator
// or diagnostic ROM is needed to execute the emitted native instructions.
public static class BossEntryDelayCoreChecks
{
    const int Timer=CustomRamOffsets.BOSS_ENTRY_DELAY;
    static void Check(bool b,string why){if(!b)throw new Exception(why);}
    static bool Install(byte[] original,byte[] r,RandoContext c,string mode="random")
    {
        var s=new OpenWorldSettings(new CommonSettings());s.set("opBosses",mode);
        return (bool)typeof(BossEntryDelay).GetMethod("process",BindingFlags.Instance|BindingFlags.NonPublic)
            .Invoke(new BossEntryDelay(),new object[]{original,r,"delay",s,c});
    }
    static byte[] Rom(byte[] original){var r=new byte[0x400000];Array.Copy(original,r,original.Length);return r;}
    static RandoContext Context(byte[] original,byte[] r){return new RandoContext{originalRom=original,outputRom=r,workingOffset=0x300000};}
    static SpellShuffleMachine Ready(byte[] r)
    {
        var m=new SpellShuffleMachine(r){P=0x30,DB=0x7E};
        for(int i=0;i<3;i++){m.Write(0x7EE000+512*i,1,1);m.Write(0x7EE182+512*i,100,2);}
        m.Write(0x7EE22C,1,1);return m;
    }
    static void Call(SpellShuffleMachine m,int at){m.S=0x1FF;m.Run(at);Check(m.S==0x1FF,"Delay unbalanced the native stack");}
    public static string Run(byte[] original)
    {
        foreach(int boss in new[]{0x80,0x62}){
            var rom=Rom(original);var context=Context(original,rom);
            context.workingData.setInt(TripleTonpoleBossArenaRedirect.PROPERTY_ICE_BOSS,boss);
            Check(Install(original,rom,context)==(boss!=0x80),"Existing Ice selector/native Triple scope changed");
        }
        foreach(string mode in new[]{"vanilla","random"}){
            var rom=Rom(original);var context=Context(original,rom);BossEntryDelay.Prepare(context,new int[0]);
            Check(!Install(original,rom,context,mode)&&rom.SequenceEqual(Rom(original)),"Empty/vanilla plan modified the ROM");
        }
        var r=Rom(original);var c=Context(original,r);
        BossEntryDelay.Prepare(c,new[]{361,340,72,340});Check(Install(original,r,c),"Missing delay hooks");
        int tick=c.workingData.getInt(BossEntryDelay.TickRoutine),gate=c.workingData.getInt(BossEntryDelay.GateRoutine);
        foreach(int map in new[]{361,340,72,260,317}){
            var m=Ready(r);m.Write(Timer,17,1);m.Write(0x7E00DC,map,2);m.Stops.Add(0xC0C486);m.Run(0xC0C481,true);
            Check(m.Read(Timer,1)==(map==361||map==340||map==72?255:0)&&m.A==map*2,"Map load/reload or native lookup contract changed");
        }
        foreach(int address in new[]{0x7E00D0,0x7E00FF,0x7E0052,0x7E00F1,0x7E00E2,0x7E00E8,0x7EE01C,0x7EE242,0x7EE442}){
            var m=Ready(r);m.Write(Timer,255,1);m.Write(address,address==0x7E00F1?128:address==0x7E00E8?4:address==0x7EE01C?64:1,1);
            Call(m,tick);Check(m.Read(Timer,1)==255,"Entry/control lock ignored");
        }
        var ready=Ready(r);ready.Write(Timer,255,1);Call(ready,tick);Check(ready.Read(Timer,1)==60,"Reaction delay is not 60 active updates");
        ready.Write(0x7EE21C,64,1);
        for(int n=1;n<=65;n++){Call(ready,tick);Check(ready.Read(Timer,1)==Math.Max(0,60-n),"Countdown restarted or froze during later actions");}
        foreach(int timer in new[]{0,1,60,255})foreach(int slot in new[]{0,512,1024,1536,2048,2560})foreach(int actor in new[]{0,1,128})foreach(int species in new[]{0x62,0x2E,0x9E}){
            var m=Ready(r);m.P=0x21;m.X=slot;m.A=0xAB55;m.Write(Timer,timer,1);m.Write(0x7EE000+slot,actor,1);m.Write(0x7EE1E7+slot,species,1);Call(m,gate);
            Check(((m.P&2)!=0)==(timer>0&&slot>=1536&&actor!=0&&species<128)&&m.A==0xAB55&&m.X==slot&&(m.P&1)==1,"Player/NPC/ordinary enemy gate contract changed");
        }
        foreach(int timer in new[]{0,60})foreach(int caller in new[]{1536,2048,2560}){
            var m=Ready(r);m.P=0;m.X=caller;m.Write(Timer,timer,1);m.Write(0x7EE600,1,1);
            m.Stops.Add(0xC20003);m.Stops.Add(0xC0FD16);m.Run(0xC0FD12,true);
            Check(m.PC==(timer==0?0xC20003:0xC0FD16),"An empty helper caller bypassed the boss GROUP hold");
        }
        // Preserve and invoke a pre-existing deferred-event owner exactly once.
        var chained=Rom(original);int prior=0x2F0000;chained[prior]=0xEE;chained[prior+1]=0;chained[prior+2]=5;chained[prior+3]=0x6B;
        chained[0xB6A4]=0x22;chained[0xB6A5]=0;chained[0xB6A6]=0;chained[0xB6A7]=0xEF;
        var cc=Context(original,chained);BossEntryDelay.Prepare(cc,new[]{72});Install(original,chained,cc);
        var cm=Ready(chained);cm.Write(Timer,0,1);Call(cm,cc.workingData.getInt(BossEntryDelay.TickRoutine));Check(cm.Read(0x7E0500,2)==1,"Existing deferred dispatcher was lost or duplicated");
        return "PASS dependency-isolated startup hooks: native Triple exclusion; explicit physical maps; load/reload; all entry locks; exact60 updates; party/NPC exclusions; boss GROUP/empty caller gate; deferred-hook chaining.";
    }
}
