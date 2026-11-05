using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using SoMRandomizer.processing.common;

public static class BossArenaHelperChecks
{
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    static void Reject(Action action){bool rejected=false;try{action();}catch(InvalidOperationException){rejected=true;}Check(rejected,"Invalid ownership/geometry was accepted.");}
    public static string Run(byte[] original)
    {
        byte[] rom=new byte[0x400000];Array.Copy(original,rom,original.Length);
        var before=(byte[])rom.Clone();var context=new RandoContext();
        int empty=Enumerable.Range(0,0x800).First(id=>VanillaEventUtil.getVanillaEvent(original,id).SequenceEqual(new byte[]{0}));
        BossArenaGeometry.RequireUnusedEvents(original,context,empty);
        context.replacementEvents[empty]=new List<byte>{2};
        Reject(()=>BossArenaGeometry.RequireUnusedEvents(original,context,empty));
        BossArenaGeometry.RequireEvent(context,empty,new byte[]{2});Reject(()=>BossArenaGeometry.RequireEvent(context,empty,new byte[]{0}));
        BossArenaGeometry.RequireNativeDestination(original,rom,377);
        int header=VanillaMapUtil.getObjectOffset(rom,377);rom[header]^=1;
        Reject(()=>BossArenaGeometry.RequireNativeDestination(original,rom,377));rom[header]^=1;
        int boundary=0x87000+378*2;rom[boundary]^=1;
        Reject(()=>BossArenaGeometry.RequireNativeBoundaries(original,rom,377,378,false));rom[boundary]^=1;
        var floor=new DirectBossFloor(rom,377,new Dictionary<byte,byte>{{0x34,0}},4);
        floor.RequirePocket(15,15,1,0,255);Reject(()=>floor.RequirePocket(0,0,0,0,255));
        Check(floor.RequireConnected(15,17,new[]{new DirectBossSpawn(15,15)},0,255)>0,"Connected native floor missing.");
        Reject(()=>floor.RequireConnected(15,17,new[]{new DirectBossSpawn(0,0)},0,255));
        var ctor=typeof(DirectBossJumpPositions).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single();
        var landings=new[]{new DirectBossSpawn(15,15),new DirectBossSpawn(13,16),new DirectBossSpawn(17,16)};
        var jumps=(DirectBossJumpPositions)ctor.Invoke(new object[]{landings,new[]{0x2DCFB,0x2DD0E,0x2DD21},0});
        jumps.RequireGeometry(floor,15,17,0,255);jumps.RequireScriptOwnership(original,rom);
        int corrupt=0x2DD21+18;rom[corrupt]^=1;var bad=(byte[])rom.Clone();
        Reject(()=>jumps.ApplyCoordinates(original,rom));Check(rom.SequenceEqual(bad),"Conflict wrote a partial coordinate set.");rom[corrupt]^=1;
        jumps.ApplyCoordinates(original,rom);
        for(int i=0;i<rom.Length;i++)if(rom[i]!=before[i])
            Check(jumps.ScriptOffsets.Any(p=>i==p+3||i==p+4||i==p+8||i==p+9),"Helper wrote outside coordinate operands.");
        Check(original.SequenceEqual(before.Take(original.Length)),"Original ROM mutated.");
        return "PASS: independent native geometry/connectivity, destination/event/pointer ownership, all-before-write landing rejection and bounded coordinate writes; no prototype/registry/adapter dependencies.";
    }
}
