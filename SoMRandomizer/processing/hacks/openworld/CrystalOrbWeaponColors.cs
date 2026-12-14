using SoMRandomizer.config.settings;
using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.processing.common;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.hacks.openworld
{
    // Accepted visual installer. No RNG, requirement, activation or save changes.
    // The explicit Install gate is retained for reproducing historical diagnostics.
    public sealed class CrystalOrbWeaponColors : RandoProcessor
    {
        public const string Gate = "crystalOrbWeaponColorsPrototype";
        public const string OrbHook = "crystalOrbWeaponColorsOrbHook";
        public const string RoomHook = "crystalOrbWeaponColorsRoomHook";
        public const string RoomTable = "crystalOrbWeaponColorsRoomTable";
        public const string OrbTable = "crystalOrbWeaponColorsOrbTable";
        public static readonly string[] Names = { "Rose quartz", "Steel", "Copper", "Crimson", "Indigo", "Turquoise", "Cobalt", "Orchid" };
        // BGR555 control ramp, darkest to brightest. Native fifteen-colour
        // Orb shading and the room shading are interpolated through this ramp.
        // Mineral/metal identities were accepted through representative manual
        // visual/gameplay testing; keep these ramps and native shading unchanged.
        static readonly int[,] Rgb = {
            {9,2,7, 18,5,12, 27,11,19, 31,21,24, 31,30,27},
            {3,6,9, 8,12,15, 15,20,23, 24,28,30, 31,31,31},
            {9,3,1, 18,7,2, 28,13,4, 31,22,12, 31,30,25},
            {9,0,1, 19,1,3, 30,3,5, 31,13,12, 31,27,23},
            {3,1,10, 7,3,20, 13,8,30, 21,18,31, 29,30,31},
            {0,7,6, 0,15,13, 2,26,22, 14,31,27, 29,31,28},
            {0,2,11, 1,6,23, 5,13,31, 15,23,31, 28,31,31},
            {8,0,9, 17,1,19, 28,4,29, 31,16,30, 31,28,31}
        };
        public static ushort Color(int weapon,int step)
        {
            if(weapon<0||weapon>7||step<0||step>4)throw new ArgumentOutOfRangeException();
            return (ushort)(Rgb[weapon,step*3]|Rgb[weapon,step*3+1]<<5|Rgb[weapon,step*3+2]<<10);
        }
        // Neutral native Shade-room luminance is mapped through the SAME ramp,
        // preserving black, white highlights and every native shading step.
        public static ushort Tint(ushort source,int weapon)
        {
            int r=source&31,g=(source>>5)&31,b=(source>>10)&31;
            int light=(r*3+g*6+b+5)/10;
            if(light==0)return 0;
            if(light>=30)return source;
            int scaled=Math.Min(4*31,light*4);int lo=scaled/31,part=scaled%31;
            ushort a=Color(weapon,lo),z=Color(weapon,Math.Min(4,lo+1));
            int result=0;
            for(int c=0;c<3;c++)result|=((((a>>(c*5))&31)*(31-part)+((z>>(c*5))&31)*part+15)/31)<<(c*5);
            return (ushort)result;
        }
        protected override string getName(){return "Crystal Orb weapon colors";}
        protected override bool process(byte[] original,byte[] output,string seed,RandoSettings settings,RandoContext context)
        {
            if(!CrystalOrbRequirements.isEnabled(settings))return false;
            return InstallResolved(output,context,false);
        }
        // Historical diagnostic entry point, including its eighth test-only room.
        public static bool Install(byte[] rom,RandoContext c)
        {
            if(!c.workingData.hasSetting(Gate)||!c.workingData.getBool(Gate))return false;
            return InstallResolved(rom,c,true);
        }
        private static bool InstallResolved(byte[] rom,RandoContext c,bool diagnosticRooms)
        {
            if(c.workingData.hasSetting(OrbHook))throw new InvalidOperationException("Orb colors already installed");
            var requirements=CrystalOrbRequirements.getResolvedRequirements(c).Values
                .Where(x=>x.Type==CrystalOrbRequirementType.SpecificWeapon).OrderBy(x=>x.MapNumber).ToArray();
            if(requirements.Length==0)return false;
            CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,4096);
            int table=c.workingOffset;
            // The Orb's visible crystal uses the native FIFTEEN-colour sprite
            // palette (species $55), not the separate five-colour spell ramp.
            // Its native pulse rotates these entries in place. Tint the source
            // before BOTH the live and DF00 restore-copy writes; leave rotation,
            // elemental Analyzer effects and every spell palette hook untouched.
            for(int weapon=0;weapon<8;weapon++)for(int n=0;n<30;n+=2){int at=0x81000+0x55*30+n;ushort v=Tint((ushort)(rom[at]|rom[at+1]<<8),weapon);rom[c.workingOffset++]=(byte)v;rom[c.workingOffset++]=(byte)(v>>8);}
            c.workingData.setInt(OrbTable,table);
            if(!rom.Skip(0x1E05A).Take(4).SequenceEqual(new byte[]{0xBF,0,0x10,0xC8}))throw new InvalidOperationException("Orb sprite palette source ownership");
            int orb=Emit(rom,c,w=>{
                // Native PHX at E054 saved the actor. Preserve indices/flags;
                // only the displaced LDA's result and N/Z flags may change.
                w.B(0x08,0xC2,0x30,0xDA,0x5A,0xA3,6,0xAA);
                w.W(0xC9,0x600);w.If(0x90,"native");w.W(0xC9,0x1800);w.If(0xB0,"native");
                w.W(0x29,0x1FF);w.If(0xD0,"native");
                w.B(0xBD,0x80,0xE1);w.W(0x29,255);w.W(0xC9,0x55);w.If(0xD0,"native");
                w.B(0xA3,3);w.W(0xC9,0x55*30);w.If(0x90,"native");w.W(0xC9,0x56*30);w.If(0xB0,"native");
                w.L(0xAF,0x7E00DC);
                foreach(var req in requirements){string next="map"+req.MapNumber;w.W(0xC9,req.MapNumber);w.If(0xD0,next);
                    w.B(0xA3,3,0x38);w.W(0xE9,0x55*30);w.B(0xAA);w.L(0xBF,table+0xC00000+req.Value*30);w.Jump("value");w.Label(next);}
                w.Label("native");w.B(0xA3,3,0xAA);w.L(0xBF,0xC81000);
                w.Label("value");w.B(0x7A,0xFA,0x28);w.W(0x09,0);w.L(0x5C,0xC1E05E);
            });
            Hook(rom,0x1E05A,0x5C,orb);c.workingData.setInt(OrbHook,orb);
            var rooms=requirements.Where(x=>x.MapNumber>=420&&x.MapNumber<=426||(diagnosticRooms&&c.workingData.hasSetting("crystalOrbWeaponRoom"+x.MapNumber))).ToArray();
            if(rooms.Length==0)return true;
            int palettes=c.workingOffset;
            for(int weapon=0;weapon<8;weapon++)for(int n=0;n<210;n+=2){int at=0xC8000+92*210+n;ushort v=Tint((ushort)(rom[at]|rom[at+1]<<8),weapon);rom[c.workingOffset++]=(byte)v;rom[c.workingOffset++]=(byte)(v>>8);}
            c.workingData.setInt(RoomTable,palettes);
            if(!rom.Skip(0x1F657).Take(4).SequenceEqual(new byte[]{0xBF,0,0x80,0xCC}))throw new InvalidOperationException("Room palette loader ownership");
            int room=Emit(rom,c,w=>{
                w.B(0x08,0xDA); // native caller has 16-bit A/X/Y; return LDA flags
                w.L(0xAF,0x7E00DC);
                foreach(var req in rooms){string next="map"+req.MapNumber;w.W(0xC9,req.MapNumber);w.If(0xD0,next);
                    int header=VanillaMapUtil.getObjectOffset(rom,req.MapNumber);int baseIndex=rom[header+1]&127;
                    // Scope animation disable to these weapon rooms, never change a shared set.
                    rom[header+1]&=127;
                    w.B(0x8A,0x38);w.W(0xE9,baseIndex*210);w.B(0xAA);w.L(0xBF,palettes+0xC00000+req.Value*210);w.B(0xFA,0x28);w.W(0x09,0);w.B(0x6B);w.Label(next);}
                w.Label("native");w.B(0xFA,0x28);w.L(0xBF,0xCC8000);w.B(0x6B);
            });
            Hook(rom,0x1F657,0x22,room);c.workingData.setInt(RoomHook,room);return true;
        }
        static int Read24(byte[] r,int a){return r[a]|r[a+1]<<8|r[a+2]<<16;}
        static void Hook(byte[] r,int a,byte op,int target){r[a]=op;r[a+1]=(byte)target;r[a+2]=(byte)(target>>8);r[a+3]=(byte)(target>>16);}
        static int Emit(byte[] r,RandoContext c,Action<Writer> emit){var w=new Writer(r,c.workingOffset);emit(w);w.Finish();c.workingOffset=w.Position;return w.Start+0xC00000;}
        sealed class Writer
        {
            readonly byte[] r;readonly Dictionary<string,int> labels=new Dictionary<string,int>();readonly List<KeyValuePair<int,string>> branches=new List<KeyValuePair<int,string>>();public int Start,Position;
            public Writer(byte[] rom,int p){r=rom;Start=Position=p;}
            public void B(params byte[] b){foreach(byte v in b)r[Position++]=v;}
            public void W(byte op,int v){B(op,(byte)v,(byte)(v>>8));}public void L(byte op,int v){B(op,(byte)v,(byte)(v>>8),(byte)(v>>16));}
            public void Label(string s){labels.Add(s,Position);}public void Jump(string name){B(0x82,0,0);branches.Add(new KeyValuePair<int,string>(Position-2,name));}public void If(byte op,string name){B((byte)(op^0x20),3,0x82,0,0);branches.Add(new KeyValuePair<int,string>(Position-2,name));}
            public void Finish(){foreach(var b in branches){int d=labels[b.Value]-b.Key-2;r[b.Key]=(byte)d;r[b.Key+1]=(byte)(d>>8);}}
        }
    }
}
