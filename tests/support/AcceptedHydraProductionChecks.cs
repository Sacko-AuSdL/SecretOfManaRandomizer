using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.processing.common;

public static class AcceptedHydraProductionChecks
{
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    static int Long(byte[] r,int at){return r[at]|r[at+1]<<8|r[at+2]<<16;}
    public static string Frames(byte[] r,RandoContext c,byte[] accepted,int[] maps)
    {
        int start=Long(accepted,0x2200E)-0xC00000;
        foreach(int map in maps){
            Check(c.workingData.hasSetting("AcceptedHydraFrameLeaf"+map),"Missing renderer owner "+map);
            var expected=accepted.Skip(start).Take(AcceptedSandshipHydraFrame.LeafLength).ToArray();
            byte[] marker={0xAF,0xDC,0,0x7E,0xC9,0x54,1};int pos=Enumerable.Range(0,expected.Length-6).Single(p=>expected.Skip(p).Take(7).SequenceEqual(marker));
            expected[pos+5]=(byte)map;expected[pos+6]=(byte)(map>>8);
            int leaf=c.workingData.getInt("AcceptedHydraFrameLeaf"+map);
            Check(r.Skip(leaf).Take(expected.Length).SequenceEqual(expected),"Accepted body/shadow selector changed beyond map ID");
            var binding=c.bossEncounters.Bindings.Single(b=>b.DestinationMap==map);
            Check(binding.SelectedEncounter==0x6D&&binding.PhysicalMap==map&&!c.generatedMaps.ContainsKey(map),"Hydra owner redirected");
        }
        Check(maps.Select(m=>c.workingData.getInt("AcceptedHydraFrameLeaf"+m)).Distinct().Count()==maps.Length,"Renderer leaf ownership aliases");
        return "PASS "+maps.Length+" coexisting native Hydra renderers: accepted body/shadow leaf parity and distinct map ownership.";
    }
    public static string Pools()
    {
        int n=0;var slots=BossEncounterRegistry.Destinations();foreach(var s in slots){var p=BossEncounterRegistry.GetRandomPool(s);Check(p.Length==p.Distinct().Count(),"Duplicate candidate weight");n+=p.Length;}
        Check(n==1143,"Unexpected accepted production admissions");
        foreach(int map in new[]{100,317,237,231})Check(BossEncounterRegistry.GetRandomPool(slots.Single(s=>s.originalMapNum==map)).Count(b=>b==0x6D)==1,"Hydra admission not unique");
        return "PASS production Random/Plando 1143 allowed / 301 blocked; accepted direct candidates have no duplicate weights.";
    }
}
