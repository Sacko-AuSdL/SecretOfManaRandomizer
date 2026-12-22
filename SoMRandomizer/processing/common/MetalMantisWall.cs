using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.common
{
// Exact accepted Metal Mantis Fix3 contact/descent leaves. The common scene
// compositor owns graphics and completed refresh; these hooks own no rewards.
internal static class MetalMantisWall
{
    public static int ContactHook,PushHook,DescentHook;
    public static void Install(byte[] rom,RandoContext context)
    { InstallDescent(rom,context);InstallPush(rom,context);InstallContact(rom,context); }
    sealed class Code
    {
        public List<byte>B=new List<byte>();
        readonly Dictionary<string,int>labels=new Dictionary<string,int>();readonly List<Tuple<int,string>>branches=new List<Tuple<int,string>>();
        public void E(params int[] b){foreach(int n in b)B.Add((byte)n);}
        public void L(int op,int a){E(op,a,a>>8,a>>16);}
        public void Mark(string s){labels.Add(s,B.Count);}
        public void If(int inverse,string s){E(inverse,3,0x82);branches.Add(Tuple.Create(B.Count,s));E(0,0);}
        public void Jump(string s){E(0x82);branches.Add(Tuple.Create(B.Count,s));E(0,0);}
        public byte[] Finish(){foreach(var b in branches){int n=labels[b.Item2]-b.Item1-2;B[b.Item1]=(byte)n;B[b.Item1+1]=(byte)(n>>8);}return B.ToArray();}
    }
    static void Save(Code c){c.E(8,0xC2,0x30,0x48,0xDA,0x5A);}
    static void Restore(Code c){c.E(0x7A,0xFA,0x68,0x28);}
    static int Blob(byte[] r,RandoContext c,byte[] b){CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,b.Length);int at=c.workingOffset;Array.Copy(b,0,r,at,b.Length);c.workingOffset+=b.Length;return at+0xC00000;}
    static int InstallHook(byte[] r,RandoContext c,int offset,byte[] expected,byte[] routine){
        if(!r.Skip(offset).Take(expected.Length).SequenceEqual(expected)){
            int prior=r[offset+1]|r[offset+2]<<8|r[offset+3]<<16;
            bool known=r[offset]==0x22&&r.Skip(offset+4).Take(expected.Length-4).All(b=>b==0xEA)
                &&(offset==0x21334&&c.workingData.hasSetting(AcceptedWallContact.SlideAddress)&&prior==c.workingData.getInt(AcceptedWallContact.SlideAddress)
                    ||offset==0x27E08&&c.workingData.hasSetting("AcceptedLimeWallDescent")&&prior==c.workingData.getInt("AcceptedLimeWallDescent"));
            if(!known||!routine.Skip(routine.Length-expected.Length-1).Take(expected.Length).SequenceEqual(expected)||routine.Last()!=0x6B)
                throw new Exception("Unreviewed wall hook ownership conflict "+offset.ToString("X6"));
            // Only the fallback native tail is delegated. Metal's map/species
            // branch remains local; accepted Lime contact/descent executes once.
            routine=routine.Take(routine.Length-expected.Length-1).Concat(new byte[]{0x22,(byte)prior,(byte)(prior>>8),(byte)(prior>>16),0x6B}).ToArray();
        }
        c.workingData.setInt("MetalWallLength"+offset,routine.Length);
        int at=Blob(r,c,routine);r[offset]=0x22;r[offset+1]=(byte)at;r[offset+2]=(byte)(at>>8);r[offset+3]=(byte)(at>>16);for(int n=4;n<expected.Length;n++)r[offset+n]=0xEA;return at;
    }
    static void InstallContact(byte[] r,RandoContext context){
        // C20363 runs BEFORE D5ED movement and independently inhibits X via
        // C21334. Fix2's later wall-push hook cannot prevent that inhibition.
        // Discard only THIS wall's new X inhibition when native terrain rejects
        // its downward push. Existing flags from other actors remain intact.
        var c=new Code();Save(c);c.E(0x0B);c.L(0xAF,0x7E00DC);c.E(0xC9,0x79,1);c.If(0xF0,"normal");
        c.E(0xDA,0x9B,0xA6,0x87,0xBD,0x80,1,0x29,0xFF,0,0xC9,0x61,0);c.If(0xF0,"wrongSpecies");
        // Only the party below the wall front can sidestep; never permit
        // crossing the boss from above or through its sides.
        c.E(0xBD,0x32,0,0x18,0x7D,0xA5,0,0xD9,4,0);c.If(0x90,"wrongSpecies");
        c.E(0xFA,0xA5,0x4A,0x89,1,0);c.If(0xD0,"normal");
        c.E(0x9B,0xA2,0,0);c.Mark("pushScratch");c.L(0xBF,0x7E0000);c.E(0x48,0xE8,0xE8,0xE0,0x20,0);c.If(0xB0,"pushScratch");
        c.E(0xA9,0,0,0x5B,0x98,0x29,0xFF,0x1F,0xAA,0xDA,0x86,0x10);
        c.E(0xA9,0,0,0x85,0x0A,0xA9,0,0xB8,0x85,0x0D,0xA9,12,0,0x85,0x1A,0xA9,0,5,0x85,0x1E);
        c.E(0xBD,2,0xE0,0x85,0x12,0xBD,4,0xE0,0x85,0x14,0xE2,0x20,0xA9,0x7F,0x85,0x0C,0x85,0x0F,0xBD,0x0B,0xE0,0x85,0x1B);
        c.If(0x10,"bg2");c.Jump("test");c.Mark("bg2");c.E(0xC2,0x20,0xA9,0,0x40,0x85,0x0A,0xA9,0,0xBC,0x85,0x0D);
        c.Mark("test");c.E(0xE2,0x20);c.L(0x22,0xC1B93E);c.E(0xC2,0x30,0xFA,0x9B,0xA2,0x1E,0);
        c.Mark("popScratch");c.E(0x68);c.L(0x9F,0x7E0000);c.E(0xCA,0xCA);c.If(0x30,"popScratch");
        c.If(0xB0,"normal");
        c.E(0x2B);Restore(c);c.E(0xA5,0x4A,0x29,0xFE,0x1D,0x29,0,0x6B);
        c.Mark("wrongSpecies");c.E(0xFA);c.Mark("normal");c.E(0x2B);Restore(c);c.E(0xA5,0x4A,0x1D,0x29,0,0x6B);
        ContactHook=InstallHook(r,context,0x21334,new byte[]{0xA5,0x4A,0x1D,0x29,0},c.Finish());
    }
    static void InstallPush(byte[] r,RandoContext context){
        var c=new Code();Save(c);c.E(0x0B);c.L(0xAF,0x7E00DC);c.E(0xC9,0x79,1);c.If(0xF0,"normal");
        c.E(0xDA,0xA6,0x87,0xBD,0x80,1,0x29,0xFF,0,0xC9,0x61,0);c.If(0xF0,"wrongSpecies");c.E(0xFA);c.Jump("matched");
        c.Mark("wrongSpecies");c.E(0xFA);c.Jump("normal");c.Mark("matched");
        // Preserve the global collision scratch while the wall uses DP0200.
        c.E(0x9B,0xA2,0,0);c.Mark("pushScratch");c.L(0xBF,0x7E0000);c.E(0x48,0xE8,0xE8,0xE0,0x20,0);c.If(0xB0,"pushScratch");
        c.E(0xA9,0,0,0x5B,0x98,0x29,0xFF,0x1F,0xAA,0xDA,0x86,0x10);
        c.E(0xA9,0,0,0x85,0x0A,0xA9,0,0xB8,0x85,0x0D,0xA9,12,0,0x85,0x1A,0xA9,0,5,0x85,0x1E);
        c.E(0xBD,2,0xE0,0x85,0x12,0xBD,4,0xE0,0x85,0x14,0xE2,0x20,0xA9,0x7F,0x85,0x0C,0x85,0x0F,0xBD,0x0B,0xE0,0x85,0x1B);
        c.If(0x10,"bg2");c.Jump("test");c.Mark("bg2");c.E(0xC2,0x20,0xA9,0,0x40,0x85,0x0A,0xA9,0,0xBC,0x85,0x0D);
        c.Mark("test");c.E(0xE2,0x20);c.L(0x22,0xC1B93E);c.E(0xC2,0x30,0xFA,0x9B,0xA2,0x1E,0);
        c.Mark("popScratch");c.E(0x68);c.L(0x9F,0x7E0000);c.E(0xCA,0xCA);c.If(0x30,"popScratch");c.E(0x98,0x09,0,0xE0,0xAA);
        c.If(0xB0,"allowed"); // native C=1 rejects the down-push
        c.E(0xE2,0x20,0x9E,7,0,0x9E,0x0A,0,0xBD,0x29,0,0x29,0xF7,0x09,2,0x9D,0x29,0);c.Jump("blockedEnd");
        c.Mark("allowed");c.E(0xE2,0x20,0xA9,5,0x9D,7,0,0x9D,0x0A,0);c.Mark("blockedEnd");c.E(0xC2,0x30,0x2B);Restore(c);c.E(0xA9,5,0x6B);
        c.Mark("normal");c.E(0x2B);Restore(c);c.E(0xA9,5,0x9D,7,0,0x9D,0x0A,0,0x6B);
        PushHook=InstallHook(r,context,0x27EA7,new byte[]{0xA9,5,0x9D,7,0,0x9D,0x0A,0},c.Finish());
    }
    static void InstallDescent(byte[] r,RandoContext c){
        byte[] code={8,0xC2,0x20,0x48,0xAF,0xDC,0,0x7E,0xC9,0x79,1,0xD0,0x19,
            0xBD,0x80,1,0x29,0xFF,0,0xC9,0x61,0,0xD0,0x0E,0xBD,0x32,0,0xC9,0xE0,0,0x90,6,0x9E,0x3E,0,0x9E,0x40,0,
            0x68,0x28,0xBD,0x30,0,0x18,0x7D,0x3E,0,0x6B};
        DescentHook=InstallHook(r,c,0x27E08,new byte[]{0xBD,0x30,0,0x18,0x7D,0x3E,0},code);
    }
}
}
