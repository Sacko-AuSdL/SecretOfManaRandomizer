using System;
using System.Linq;
using System.Reflection;
using SoMRandomizer.processing.common;

public static class NativeFamilyAcceptanceChecks
{
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    public static string Run(byte[] original,byte[] rom,SpellShuffleTestGenerator generator,byte[] reference,SpellShuffleTestGenerator referenceGenerator)
    {
        var c=generator.LastContext;
        foreach(int map in new[]{277,361})
        {
            byte boss=(byte)(map==277?0x68:0x59);var binding=c.bossEncounters.Bindings.Single(b=>b.DestinationMap==map);
            Check(binding.SelectedEncounter==boss&&binding.PhysicalMap==map&&binding.Execution==BossExecutionKind.Direct&&!c.generatedMaps.ContainsKey(map),"Not a production-native burrow owner");
            int at=VanillaMapUtil.getObjectOffset(rom,map),prior=VanillaMapUtil.getObjectOffset(reference,map);
            Check(rom.Skip(at).Take(8).SequenceEqual(reference.Skip(prior).Take(8)),"Native arena header/scenery changed");
            foreach(int table in new[]{0x84000,0x85000,0x87000})Check(rom.Skip(table+map*2).Take(4).SequenceEqual(reference.Skip(table+map*2).Take(4)),"Native allocation/pointers changed");
            var actor=VanillaMapUtil.getObjects(rom,map)[0];var old=VanillaMapUtil.getObjects(reference,map)[0];
            Check(actor.getSpecies()==boss&&actor.getEvent()==old.getEvent()&&actor.getEventVisFlag()==old.getEventVisFlag()&&actor.getEventVisMinimum()==old.getEventVisMinimum()&&actor.getEventVisMaximum()==old.getEventVisMaximum()&&actor.getLayer2Collision()==old.getLayer2Collision(),"Location actor contract differs");
            var cap=(ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,new object[]{rom,map,0});var cpu=cap.Cpu;var bg=cap.Vram.Take(0xC000).ToArray();var collision=cpu.Memory.Skip(0x7FB800).Take(0x1000).ToArray();
            foreach(int id in new[]{0x1D,0x1E,0x27}){cpu.P=0;cpu.DB=0x7E;cpu.DP=0x200;cpu.S=0x1FF;cpu.A=id;cpu.Run(id==0x1D?0xC22614:0xC224C3,true);}
            Check(bg.SequenceEqual(cap.Vram.Take(0xC000))&&collision.SequenceEqual(cpu.Memory.Skip(0x7FB800).Take(0x1000)),"Native body/helpers overwrite scenery/collision");
            int tableBase=boss==0x59?0x249F3:0x24A33;int[] xs=map==277?new[]{18,16,20}:new[]{10,14,12},ys=map==277?new[]{10,8,10}:new[]{14,14,17};
            for(int i=0;i<12;i++)Check((rom[tableBase+4*i]|rom[tableBase+4*i+1]<<8)==xs[i%3]*16&&(rom[tableBase+4*i+2]|rom[tableBase+4*i+3]<<8)==ys[i%3]*16,"Native body target differs from accepted same-destination family");
            var walk=typeof(VampireArenaChecks).GetMethod("Walk",BindingFlags.Static|BindingFlags.NonPublic);
            for(int i=0;i<3;i++)for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)Check((bool)walk.Invoke(null,new object[]{cpu,xs[i]+dx,ys[i]+dy,cpu.Read(0x7E00C0,2)/16,cpu.Read(0x7E00C2,2)/16}),"Native body/attack approach is not walkable");
            var spawn=new SpellShuffleMachine(rom){P=0,DP=0x200,DB=0x7E,X=0xE600};spawn.Write(0x7E0287,0xE600,2);spawn.Write(0x7E00DC,map,2);spawn.Write(0x7EE600,1,2);spawn.Write(0x7E0E60,1,1);spawn.Write(0x7EE780,boss,2);spawn.Write(0x7EE642,boss==0x68?1:0,2);spawn.Run(0xC24596,true);
            for(int i=0;i<2;i++){int child=0x7EE800+512*i;int x=map==277?new[]{272,304}[i]:new[]{128,256}[i],y=map==277?new[]{144,192}[i]:256;Check(spawn.Read(child+0x2B,2)==x&&spawn.Read(child+0x32,2)==y&&spawn.Read(child+0xB0,2)==0xE600&&spawn.Read(child+0x72,2)==0,"Native helper spawn/parent/callback differs");}
            int init=0x10000+(original[0x20046+boss*2]|original[0x20047+boss*2]<<8);Check(rom.Skip(init).Take(35).SequenceEqual(original.Skip(init).Take(35)),"Native subtype/AI/palette initialization changed");
            foreach(int ev in map==277?new[]{0x230,0x232,0x233,0x581}:new[]{0x668,0x669,0x66A})if(c.replacementEvents.ContainsKey(ev))Check(c.replacementEvents[ev].SequenceEqual(referenceGenerator.LastContext.replacementEvents[ev]),"Destination event differs from accepted reference");
            var a=new SystematicBossStageBChecks.Machine(rom);var b=new SystematicBossStageBChecks.Machine(reference);
            foreach(var machine in new[]{a,b}){machine.Flags[0xA0]=0;machine.Flags[0x26]=0;machine.Flags[0x56]=0;if(map==277){machine.Door(0x144);machine.Run(0x232);}else{machine.Door(0x2C0);machine.Run(0x668);machine.Run(0x669);}Check(machine.Map==map,"Native entrance does not reach arena "+map+" actual="+machine.Map);machine.Run(actor.getEvent());}
            Check(a.Flags[0x0B]==2&&b.Flags[0x0B]==2,"Native Game Over eligibility changed");
            foreach(int hp in new[]{0,100})Check(DoppelgangerAutosaveChecks.Probe(rom,map==277?0x144:0x2C2,hp)[0]==0,"Boss entry overwrote safe autosave");
            Check(a.Flags.SequenceEqual(b.Flags)&&a.Items.SequenceEqual(b.Items)&&a.Orbs==b.Orbs&&a.Map==b.Map,"Native rewards/flags/exit differ from accepted reference");int flag=map==277?0xA0:0x26;Check(a.Flags[flag]==(map==277?1:3)&&a.Orbs==(map==277?1:0),"Incorrect destination completion/reward");
            var saved=a.Reload(map==277?0x146:0x2C3);Check(saved.Flags.SequenceEqual(a.Flags),"Saved clear state lost");int orbs=saved.Orbs,items=saved.Items.Count;if(map==277){saved.Door(0x147);saved.Run(0x232);}else{saved.Door(0x2C0);saved.Run(0x668);saved.Run(0x669);}Check(saved.Orbs==orbs&&saved.Items.Count==items,"Cleared re-entry duplicates reward");
        }
        // Only the two native coordinate banks and accepted scoped read sites
        // may differ from the opposite-species reference. All shared AI,
        // attacks, hitboxes and movement instructions remain byte-identical.
        for(int i=0x20000;i<0x30000;i++){
            bool owned=i>=0x249F3&&i<0x24A23||i>=0x24A33&&i<0x24A63||i>=0x24643&&i<0x24653||i>=0x24634&&i<0x24638||i>=0x2463A&&i<0x2463E;
            if(!owned)Check(rom[i]==reference[i],"Unowned native AI/hitbox change "+i.ToString("X6"));
        }
        Check(rom.Skip(0x24643).Take(16).SequenceEqual(original.Skip(0x24643).Take(16)),"Shared native helper table modified");
        // A missing allocation claim must not be mistaken for a native room.
        var corrupt=(byte[])rom.Clone();corrupt[0x87000+277*2]^=8;bool rejected=false;
        try{typeof(NativeAdditionalBurrowPlacements).GetMethod("RequireScene",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{original,corrupt,c,277});}
        catch(TargetInvocationException ex){rejected=ex.InnerException is InvalidOperationException;}
        Check(rejected,"Unowned object-pointer corruption was accepted");
        Check(rom.Skip(0x83000).Take(0x1000).SequenceEqual(reference.Skip(0x83000).Take(0x1000)),"Native doors changed");
        return "PASS two native burrow admissions: accepted opposite-species arena geometry, native resources/subtypes/AI, all body/approach targets, two scoped helpers each, location events/rewards/returns and saved clear state.";
    }
}
