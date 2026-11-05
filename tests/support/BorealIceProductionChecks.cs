using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.openworld;

public sealed class BorealIceProductionGenerator : OpenWorldGenerator
{
    public static RandoContext Context;
    public static byte[] Before,After;
    public static bool SameRng;
    sealed class Observe : RandoProcessor
    {
        protected override string getName(){return "Observe Boreal Ice production";}
        static string State(Random r){return String.Join(";",r.GetType().GetFields(BindingFlags.Instance|BindingFlags.NonPublic).OrderBy(f=>f.Name).Select(f=>f.GetValue(r) is int[]?String.Join(",",(int[])f.GetValue(r)):Convert.ToString(f.GetValue(r))).ToArray());}
        protected override bool process(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
        {
            Before=(byte[])r.Clone();string rng=State(c.randomFunctional);
            new AcceptedDirectBossPlacements().add(o,r,seed,s,c);
            After=(byte[])r.Clone();SameRng=rng==State(c.randomFunctional);return true;
        }
    }
    public BorealIceProductionGenerator()
    {
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var common=(List<RandoProcessor>)typeof(RomGenerator).GetField("commonHacks",flags).GetValue(this);
        common.RemoveAll(p=>p.GetType().Name=="WeaponPowerCalculator");
        var mode=(List<RandoProcessor>)typeof(RomGenerator).GetField("modeSpecificHacks",flags).GetValue(this);
        int index=mode.FindIndex(p=>p is AcceptedDirectBossPlacements);
        if(index<0)throw new Exception("Production writer not registered.");mode[index]=new Observe();
    }
    protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c){base.generate(o,r,seed,s,c);Context=c;}
}

public static class BorealIceProductionChecks
{
    static void Check(bool b,string s){if(!b)throw new Exception(s);}
    static byte[] Span(byte[] r,int a,int n){return r.Skip(a).Take(n).ToArray();}
    static void Reject(byte[] original,byte[] before,RandoContext c,int at)
    {
        var r=(byte[])before.Clone();r[at]^=1;var expected=(byte[])r.Clone();bool fail=false;
        try{typeof(AcceptedDirectBossPlacements).GetMethod("ApplyBorealIce",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{original,r,c});}
        catch(TargetInvocationException e){fail=e.InnerException is InvalidOperationException;}
        Check(fail&&r.SequenceEqual(expected),"Ownership conflict was not rejected before all writes.");
    }
    public static string Run(byte[] final,bool selected)
    {
        var c=BorealIceProductionGenerator.Context;var before=BorealIceProductionGenerator.Before;var after=BorealIceProductionGenerator.After;
        Check(AcceptedDirectBossPlacements.HasBorealIce(c)==selected&&BorealIceProductionGenerator.SameRng,"Selection or RNG changed.");
        if(!selected){Check(before.SequenceEqual(after),"Inactive binding changed ROM.");return "PASS: inactive Boreal writer is byte-identical.";}
        int header=VanillaMapUtil.getObjectOffset(final,361);
        var expected=new byte[]{0xCE,0x54,0x8E,0,0x20,2,0,0xFF,0x25,0,0x8B,0x10,0x40,0x68,0x6A,0x46,
            0,0xFF,0x86,0x11,0x40,0x71,0x6A,0x46,0,0xFF,0x91,0x11,0x40,0x71,0x6A,0x46};
        Check(Span(final,header,32).SequenceEqual(expected),"Production actors/header differ from manually accepted Stage B fixture.");
        var words=Enumerable.Range(0,12).SelectMany(i=>new[]{0x24A33+4*i,0x24A35+4*i}).Concat(new[]{0x2464B,0x2464D,0x2464F,0x24651}).ToArray();
        for(int i=0;i<12;i++){
            int[] x={160,224,192},y={224,224,272};
            Check(BitConverter.ToUInt16(final,0x24A33+4*i)==x[i%3]&&BitConverter.ToUInt16(final,0x24A35+4*i)==y[i%3],"Accepted burrows changed.");
        }
        Check(Span(final,0x2464B,8).SequenceEqual(new byte[]{128,0,0,1,0,1,0,1}),"Accepted helper coordinates changed.");
        for(int i=0;i<after.Length;i++)if(before[i]!=after[i])
            Check(i>=header+8&&i<header+16||words.Any(w=>i==w||i==w+1),"Unrelated production write at "+i.ToString("X6"));
        BossArenaGeometry.RequireNativeDestination(c.originalRom,final,361);
        foreach(int table in new[]{0x84000,0x85000,0x87000})Check(Span(before,table,0x400).SequenceEqual(Span(after,table,0x400)),"Native pointer table changed.");
        foreach(var s in new[]{new[]{0x88FA8,0x48},new[]{0x8E0B0,0x1E30},new[]{0x24596,0xAD},new[]{0x24AFB,0x7F},new[]{0x24643,8}})
            Check(Span(before,s[0],s[1]).SequenceEqual(Span(final,s[0],s[1])),"Shared allocation/native Brambler code changed.");
        foreach(int door in new[]{0x2C0,0x2C1,0x2C2,0x2C3})Check(Span(final,0x83000+4*door,4).SequenceEqual(Span(c.originalRom,0x83000+4*door,4)),"Ice door changed.");
        var death=c.replacementEvents[0x66A].ToArray();
        Check(death.Take(12).SequenceEqual(new byte[]{0x29,0x25,0x29,0x25,0x29,0x25,0x30,0x56,5,0x30,0x26,3})
            &&death.Skip(death.Length-5).SequenceEqual(new byte[]{0x1A,0xC3,0x17,0x15,0}),"Location-owned completion/reward order changed.");
        // Native visibility/collection flags already persist in the save file.
        // Reconstruct the native packed nibbles after death; no new save field.
        foreach(bool reload in new[]{false,true}){
            byte[] flags=new byte[256];flags[0x25]=3;flags[0x26]=3;flags[0x56]=5;
            if(reload){var packed=new byte[128];for(int i=0;i<128;i++)packed[i]=(byte)(flags[2*i]|flags[2*i+1]<<4);for(int i=0;i<128;i++){flags[2*i]=(byte)(packed[i]&15);flags[2*i+1]=(byte)(packed[i]>>4);}}
            var a=VanillaMapUtil.getObjects(final,361)[0];Check(flags[a.getEventVisFlag()]>a.getEventVisMaximum(),"Cleared actor reappeared after reload.");
            Check(VanillaDoorUtil.getDoor(final,0x2C3).getTargetMap()==360&&flags[0x56]==5,"Cleared return/re-entry state changed.");
        }
        foreach(var s in new[]{new[]{0x3CD9,7},new[]{0x18089,0x85},new[]{0x1942F,0x34},new[]{0x7579F,0x20},new[]{0x7592E,0x20}})
            Check(Span(before,s[0],s[1]).SequenceEqual(Span(final,s[0],s[1])),"Save/load or native defeat path changed.");
        var sword=c.replacementEvents[0x103];Check(!sword.Skip(Math.Max(0,sword.Count-5)).SequenceEqual(new byte[]{0x1A,0xC2,0x27,4,0}),"Manual shortcut leaked into production.");
        Reject(c.originalRom,before,c,0x24A33);Reject(c.originalRom,before,c,header);
        return "PASS: accepted Boreal Ice fixture, exact coordinates, bounded writes/RNG, native maps/C8/allocations, unchanged helper AI, destination completion, packed saved clear-state/re-entry and native defeat paths.";
    }
}
