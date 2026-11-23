using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.config.settings;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.common
{
    // Delay enemies, not the entry script or player. No damage/stat changes,
    // persistent state, RNG, or per-species AI edits. Reset only on map load.
    public sealed class BossEntryDelay : RandoProcessor
    {
        public const int ReactionFrames = 60;
        const int Counter = CustomRamOffsets.BOSS_ENTRY_DELAY;
        public const string ResetRoutine = "BossEntryDelayReset", TickRoutine = "BossEntryDelayTick";
        public const string GateRoutine = "BossEntryDelayGate";
        const string MapsKey = "BossEntryDelayMaps";
        // Keep the machine-code patch independent of the optional encounter
        // registry. Bindings supply physical maps, never completion/event data.
        public static void Prepare(RandoContext c,IEnumerable<int> maps)
        {
            int[] selected=maps.Distinct().OrderBy(m=>m).ToArray();
            if(selected.Any(m=>m<0||m>511))throw new ArgumentOutOfRangeException("maps");
            c.workingData.set(MapsKey,String.Join(",",selected));
        }
        protected override string getName(){return "Encounter-local enemy startup delay";}
        sealed class Code
        {
            public readonly List<byte> B=new List<byte>();
            readonly Dictionary<string,int> labels=new Dictionary<string,int>();
            readonly List<Tuple<int,string>> branches=new List<Tuple<int,string>>();
            public void E(params int[] b){foreach(int v in b)B.Add((byte)v);}
            public void L(int op,int p){E(op,p,p>>8,p>>16);}
            public void W(int op,int v){E(op,v,v>>8);}
            public void Label(string s){labels.Add(s,B.Count);}
            public void If(int op,string s){E(op^0x20,3,0x82);branches.Add(Tuple.Create(B.Count,s));E(0,0);}
            public void Go(string s){E(0x82);branches.Add(Tuple.Create(B.Count,s));E(0,0);}
            public int Save(byte[] r,RandoContext c){foreach(var p in branches){int d=labels[p.Item2]-p.Item1-2;B[p.Item1]=(byte)d;B[p.Item1+1]=(byte)(d>>8);}CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,B.Count);int at=c.workingOffset;B.CopyTo(r,at);c.workingOffset+=B.Count;return at+0xC00000;}
        }
        static void Hook(byte[] r,int at,int target,params byte[] expected)
        {
            if(!r.Skip(at).Take(expected.Length).SequenceEqual(expected))throw new InvalidOperationException("Enemy startup hook conflict at "+at.ToString("X6"));
            r[at]=0x22;r[at+1]=(byte)target;r[at+2]=(byte)(target>>8);r[at+3]=(byte)(target>>16);for(int i=4;i<expected.Length;i++)r[at+i]=0xEA;
        }
        static void Save(Code a){a.E(8,0xC2,0x30,0x48,0xDA,0x5A);}
        static void Restore(Code a){a.E(0xC2,0x30,0x7A,0xFA,0x68,0x28);}
        protected override bool process(byte[] original,byte[] r,string seed,RandoSettings s,RandoContext c)
        {
            if(s.get(OpenWorldSettings.PROPERTYNAME_RANDOMIZE_BOSSES)!="random")return false;
            int[] maps;
            if(c.workingData.hasSetting(MapsKey))
                maps=c.workingData.get(MapsKey).Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(Int32.Parse).ToArray();
            else // Existing Ice-only selector, before encounter-registry integration.
                maps=c.workingData.hasSetting(TripleTonpoleBossArenaRedirect.PROPERTY_ICE_BOSS)
                    &&c.workingData.getInt(TripleTonpoleBossArenaRedirect.PROPERTY_ICE_BOSS)!=0x80?new[]{361}:new int[0];
            if(maps.Length==0)return false;
            var reset=new Code();Save(reset);reset.L(0xAF,0x7E00DC);
            foreach(int map in maps){reset.W(0xC9,map);reset.If(0xF0,"arm");}
            reset.W(0xA9,0);reset.Go("store");reset.Label("arm");reset.W(0xA9,255);reset.Label("store");reset.E(0xE2,0x20);reset.L(0x8F,Counter);Restore(reset);
            // Displaced native C481: REP30 / LDA map / ASL (including flags).
            reset.E(0xC2,0x30,0xA5,0xDC,0x0A,0x6B);int init=reset.Save(r,c);
            Hook(r,0xC481,init,0xC2,0x30,0xA5,0xDC,0x0A);
            c.workingData.setInt(ResetRoutine,init);

            var gate=new Code();gate.E(8,0xC2,0x20,0x48);gate.W(0xE0,0x600);gate.If(0x90,"allow");
            gate.L(0xAF,Counter);gate.W(0x29,255);gate.If(0xF0,"allow");
            // Empty slots still initialize; NPCs/players retain native updates.
            gate.E(0xBD,0,0xE0);gate.W(0x29,255);gate.If(0xF0,"allow");
            gate.E(0xBD,0xE7,0xE1);gate.W(0x29,255);gate.W(0xC9,128);gate.If(0xB0,"allow");
            gate.E(0x68,0x28,0xE2,2,0x6B); // Z=1: hold, preserving A/C/V/N.
            gate.Label("allow");gate.E(0x68,0x28,0xC2,2,0x6B);int test=gate.Save(r,c);c.workingData.setInt(GateRoutine,test);
            var ordinary=new Code();ordinary.E(0xC2,0x10,0x86,0x14,0xE2,0x20);ordinary.L(0x22,test);ordinary.E(0x6B);
            Hook(r,0xF4CB,ordinary.Save(r,c),0xC2,0x10,0x86,0x14,0xE2,0x20);
            // BEQ to native RTS F4E2. Native BIT F1 immediately replaces Z
            // on the allowed path; the original carry contract is unchanged.
            r[0xF4CF]=0xF0;r[0xF4D0]=0x11;
            // C20003 advances the entire native boss group, NOT only caller X.
            // Empty/helper caller slots must not bypass the encounter's hold.
            var boss=new Code();boss.E(8,0xC2,0x20,0x48);boss.L(0xAF,Counter);boss.W(0x29,255);boss.If(0xF0,"run");boss.E(0x68,0x28,0x6B);
            boss.Label("run");boss.E(0x68,0x28);boss.L(0x22,0xC20003);boss.E(0x6B);
            Hook(r,0xFD12,boss.Save(r,c),0x22,3,0,0xC2);

            byte[] previous=r.Skip(0xB6A4).Take(4).ToArray();
            if(previous[0]!=0x22&&!previous.SequenceEqual(new byte[]{0xA5,0xFF,5,0x52}))throw new InvalidOperationException("Unknown deferred-input hook owner");
            var tick=new Code();Save(tick);tick.L(0xAF,Counter);tick.W(0x29,255);tick.If(0xF0,"done");tick.W(0xC9,255);tick.If(0xF0,"waiting");
            tick.E(0x3A,0xE2,0x20);tick.L(0x8F,Counter);tick.Go("done");tick.Label("waiting");
            foreach(int p in new[]{0xD0,0xFF,0x52}){tick.L(0xAF,0x7E0000+p);tick.W(0x29,255);tick.If(0xD0,"done");}
            foreach(var p in new[]{new[]{0xF1,0xC0},new[]{0xE2,1},new[]{0xE8,4}}){tick.L(0xAF,0x7E0000+p[0]);tick.W(0x29,p[1]);tick.If(0xD0,"done");}
            tick.W(0xA0,0);
            for(int slot=0;slot<3;slot++){
                int at=0x7EE000+slot*512;string next="next"+slot;
                tick.L(0xAF,at);tick.W(0x29,255);tick.If(0xF0,next);tick.W(0xC9,128);tick.If(0xB0,next);
                tick.L(0xAF,at+0x191);tick.W(0x29,128);tick.If(0xD0,next);
                tick.L(0xAF,at+0x1C);tick.W(0x29,0x40);tick.If(0xD0,"done");
                tick.L(0xAF,at+0x42);tick.W(0x29,255);tick.If(0xD0,"done");
                tick.L(0xAF,at+0x2C);tick.W(0x29,7);tick.If(0xF0,next);tick.E(0xC8);tick.Label(next);
            }
            tick.W(0xC0,0);tick.If(0xF0,"done");tick.W(0xA9,ReactionFrames);tick.E(0xE2,0x20);tick.L(0x8F,Counter);
            tick.Label("done");Restore(tick);tick.E(previous.Select(b=>(int)b).ToArray());tick.E(0x6B);
            int update=tick.Save(r,c);Hook(r,0xB6A4,update,previous);c.workingData.setInt(TickRoutine,update);
            return true;
        }
    }
}
