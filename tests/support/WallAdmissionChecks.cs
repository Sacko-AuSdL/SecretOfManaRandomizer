using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.openworld;

public sealed class WallAdmissionGenerator:OpenWorldGenerator
{
    public static RandoContext Context;public static string Error;
    public WallAdmissionGenerator(){((List<RandoProcessor>)typeof(RomGenerator).GetField("commonHacks",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(this)).RemoveAll(p=>p.GetType().Name=="WeaponPowerCalculator");}
    protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
    {try{base.generate(o,r,seed,s,c);Context=c;Error=null;}catch(Exception e){Error=e.ToString();throw;}}
}

// Only context carriers for the reused native pipeline/event checks. No
// historical compatibility selector or removed Swap implementation is loaded.
public static class ArenaSceneRuntime {public static int OwnerFlag,CompletedValue;}
public static class SystematicBossGenerator {public static RandoContext Context;}
public sealed class SystematicBossRecipe {public int Map,Door;public byte Boss;public string Key;}

public static class WallAdmissionChecks
{
    static void Check(bool b,string s){if(!b)throw new Exception(s);}
    static int Long(byte[] r,int p){return r[p]|r[p+1]<<8|r[p+2]<<16;}
    public static string Run(byte[] original,byte[] rom,int map,byte[] accepted,bool coexist)
    {
        var c=WallAdmissionGenerator.Context;byte species=(byte)(map==377?0x61:0x58);
        var binding=c.bossEncounters.Bindings.Single(b=>b.DestinationMap==map);
        Check(binding.Execution==BossExecutionKind.Direct&&binding.PhysicalMap==map&&binding.Capability==BossCapabilityStatus.Implemented,"Placement is not production-native");
        int at=VanillaMapUtil.getObjectOffset(rom,map),old=VanillaMapUtil.getObjectOffset(accepted,map);
        Check(rom.Skip(at).Take(16).SequenceEqual(accepted.Skip(old).Take(16)),"Accepted actor/header differs at map "+map+": "+BitConverter.ToString(rom.Skip(at).Take(16).ToArray())+" vs "+BitConverter.ToString(accepted.Skip(old).Take(16).ToArray()));
        foreach(int table in new[]{0x84000,0x85000,0x87000})Check(rom.Skip(table+map*2).Take(4).SequenceEqual(original.Skip(table+map*2).Take(4)),"Adjacent map pointers changed");
        foreach(int p in new[]{0x27FB5,0x28106})Check(rom.Skip(p).Take(25).SequenceEqual(accepted.Skip(p).Take(25)),"Native wall eye positioning changed");
        int init=0x10000+(original[0x20046+species*2]|original[0x20047+species*2]<<8);
        Check(rom.Skip(init).Take(22).SequenceEqual(accepted.Skip(init).Take(22)),"Accepted native wall controller/resource/death initialization changed");
        if(map==488)Check(rom[0x27DF5]==accepted[0x27DF5]&&rom[0x27DF6]==accepted[0x27DF6],"Accepted stationary threshold changed");
        var closed=ArenaStaticScene.Create(original,map);var actual=NativeSlimeArenaScene.Create(original,map);
        ArenaStaticScene open=null;
        if(map==377){open=ArenaStaticScene.Create(original,map,4);closed.ShareAtlas(original,open);var nopen=NativeSlimeArenaScene.Create(original,map,4);actual.ShareAtlas(original,nopen);}
        foreach(string name in new[]{"Bg","Fg","Ids","Definitions","Collisions","ForegroundCollisions","Graphics","Palettes"})
            Check(((byte[])typeof(ArenaStaticScene).GetField(name).GetValue(closed)).SequenceEqual((byte[])typeof(NativeSlimeArenaScene).GetField(name).GetValue(actual)),"Accepted scene resource changed: "+name);
        var actor=VanillaMapUtil.getObjects(rom,map).Single();ArenaSceneRuntime.OwnerFlag=actor.getEventVisFlag();ArenaSceneRuntime.CompletedValue=actor.getEventVisMaximum()+1;
        Console.WriteLine(ArenaScenePipelineChecks.RunState(rom,map,closed,false,false));
        Console.WriteLine(ArenaScenePipelineChecks.RunState(rom,map,open??closed,false,true));
        if(map==377){
            if(!coexist)foreach(int hook in new[]{0x27E08,0x27EA7,0x21334}){
                int x=Long(rom,hook+1)-0xC00000,y=Long(accepted,hook+1)-0xC00000;
                int size=c.workingData.getInt("MetalWallLength"+hook);
                Check(rom.Skip(x).Take(size).SequenceEqual(accepted.Skip(y).Take(size)),"Accepted Metal hook changed: "+hook.ToString("X6"));
            }
            SystematicBossGenerator.Context=c;
            Console.WriteLine(SystematicBossStageBChecks.RunProduction(new SystematicBossRecipe{Key="DoomsWall-MetalMantis-production",Map=377,Boss=species,Door=0x345},rom));
            // Exercise the bounded descent through both composed owners.
            foreach(int testMap in new[]{377,489,407})foreach(int y in new[]{208,224,240}){
                var m=new SpellShuffleMachine(rom){P=0,DB=0x7E,X=0xE600};m.Write(0x7E00DC,testMap,2);m.Write(0x7EE780,0x61,2);m.Write(0x7EE632,y,2);m.Write(0x7EE63E,0x8000,2);
                m.Stops.Add(0xC27E0F);m.Run(0xC27E08);
                bool limited=testMap==377&&y>=224||coexist&&testMap==489&&y>=224;
                Check(m.Read(0x7EE63E,2)==(limited?0:0x8000),"Descent hook escaped/lost its destination");
            }
            if(coexist){
                var lime=System.IO.File.ReadAllBytes(".codex-build/wall-fix5/roms/DoomsWall-NativeLime-Direct-Fix5b.sfc");
                foreach(int otherMap in new[]{489,260})foreach(int slot in new[]{0,512,1024})foreach(int prior in new[]{0,1,128}){
                    SpellShuffleMachine previous=null;
                    foreach(var data in new[]{lime,rom}){
                        var m=new SpellShuffleMachine(data){P=0x20,DB=0x7E,DP=0x200,S=0x1FF,X=0xE000+slot,Y=1};
                        m.Write(0x7E00DC,otherMap,2);m.Write(0x7E0287,0xE600,2);m.Write(0x7EE780,0x61,2);m.Write(0x7EE61E,6,2);
                        m.Write(0x7E025E,250,2);m.Write(0x7E024E,160,2);m.Write(0x7E0250,72,2);m.Write(0x7E024A,1,1);m.Write(0x7EE029+slot,prior,1);
                        m.Run(0xC21334,true);
                        if(previous!=null)Check(m.A==previous.A&&m.X==previous.X&&m.DP==previous.DP&&m.S==previous.S&&m.Read(0x7EE029+slot,1)==previous.Read(0x7EE029+slot,1),"Metal contact delegation changed accepted Lime/native party state");
                        previous=m;
                    }
                }
            }
        }else{
            foreach(int door in new[]{0xC1,0x152,0xC0}){
                bool safe=door!=0x152;var saved=DoppelgangerAutosaveChecks.Probe(rom,door,100);
                Check(saved[0]==(safe?1:0)&&DoppelgangerAutosaveChecks.Probe(rom,door,0)[0]==0,"Native Dread save/wipe policy changed");
            }
            foreach(bool reload in new[]{false,true}){
                var m=new SystematicBossStageBChecks.Machine(rom);m.Flags[0x4E]=2;m.Flags[0x95]=1;m.Door(0xC1);if(reload)m=m.Reload(0xC1);
                Check(m.Map==249,"Dread saved approach changed");m.Run(0x423);
                Check(m.Map==488&&m.Flags[0x4E]==3&&m.Flags[0x0B]==2&&actor.getEvent()==0x425,"Dread normal-death entry contract changed");m.Run(0x425);
                Check(m.Map==250&&m.Flags[0x4E]==4&&m.PrizeWrites==1&&m.Orbs==0,"Wall death lost Dread prize/clear/return");
                Check(m.Doors.Skip(m.Doors.Count-2).SequenceEqual(new[]{0xC0,0xC0})&&m.Calls.Contains(0x42C),"Dread return/prize/return/continuation ordering changed");
                m=m.Reload(0xC0);m.Run(0x423);m.Door(0xC1);m.Run(0x423);
                Check(m.Map==250&&m.PrizeWrites==1&&m.Flags[0x4E]>actor.getEventVisMaximum(),"Saved cleared Dread re-entry revived wall/reward");
            }
            SandshipTripleTonpoleChecks.NativeSafety(rom);
        }
        return "PASS accepted wall combat/scene resources; native header/cache/row/DMA pixels before and after defeat; location-owned completion, exact-once prizes, native doors, cleared save continuation and wipe.";
    }
}
