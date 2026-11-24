namespace SoMRandomizer.processing.common {
using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.processing.common;
using SoMRandomizer.util;

// Exact accepted Lime front-contact helper. Native rooms remain excluded.
internal static class AcceptedWallContact
{
    public static int Prediction,Slide,Start,End;
    sealed class Code {
        public List<byte> B=new List<byte>();readonly Dictionary<string,int> labels=new Dictionary<string,int>();readonly List<Tuple<int,string>> jumps=new List<Tuple<int,string>>();
        public void E(params int[] bytes){foreach(int b in bytes)B.Add((byte)b);}
        public void Mark(string name){labels.Add(name,B.Count);}
        public void If(int branch,string name){E(branch^0x20,3,0x82);jumps.Add(Tuple.Create(B.Count,name));E(0,0);}
        public byte[] Finish(){foreach(var p in jumps){int d=labels[p.Item2]-p.Item1-2;B[p.Item1]=(byte)d;B[p.Item1+1]=(byte)(d>>8);}return B.ToArray();}
    }
    static void Save(Code c){c.E(8,0xC2,0x30,0xDA,0x5A,0x48);}
    static void Restore(Code c){c.E(0x68,0x7A,0xFA,0x28);}
    static void Front(Code c,int map){
        c.E(0xAF,0xDC,0,0x7E,0xC9,map,map>>8);c.If(0xD0,"done");
        c.E(0xA4,0x87,0xB9,0x80,1,0x29,0xFF,0,0xC9,0x58,0);c.If(0xF0,"wall");
        c.E(0xC9,0x61,0);c.If(0xD0,"done");c.Mark("wall");
        c.E(0xB9,0x1E,0,0xC9,6,0);c.If(0xD0,"done");
        // Actual native contact center/radius, including A5; only its south
        // face. Never release the side/back of a wall or another actor's flags.
        c.E(0xA5,0x5E,0x38,0xE5,0x4E);c.If(0x30,"done");c.E(0xC5,0x50);c.If(0x90,"done");
    }
    static int Hook(byte[] r,RandoContext context,int offset,byte[] expected,byte[] code){
        if(!r.Skip(offset).Take(expected.Length).SequenceEqual(expected))throw new Exception("Wall contact hook is already owned: "+offset.ToString("X6"));
        CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset,code.Length);int at=context.workingOffset;Array.Copy(code,0,r,at,code.Length);context.workingOffset+=code.Length;
        int cpu=0xC00000+at;r[offset]=0x22;r[offset+1]=(byte)cpu;r[offset+2]=(byte)(cpu>>8);r[offset+3]=(byte)(cpu>>16);for(int n=4;n<expected.Length;n++)r[offset+n]=0xEA;return cpu;
    }
    public static void Install(byte[] r,RandoContext context,int map){
        if(map!=364&&map!=489)throw new Exception("Unreviewed contact diagnostic destination.");Start=context.workingOffset;
        var c=new Code();c.E(0xA5,0x50,0x18,0x65,0x60);Save(c);Front(c,map);
        // Native collision tests CURRENT positions, then moves by the requested
        // step. Test the projected north step too, avoiding the measured 1px
        // entry into the inflated contact box. No permanent extra barrier.
        c.E(0xA5,0x5A,0x89,0,0x80);c.If(0xF0,"done");
        c.E(0xEB,0x29,0x7F,0,0x18,0x63,1,0x83,1);
        c.Mark("done");Restore(c);c.E(0xC5,0x52,0x6B);
        Prediction=Hook(r,context,0x21307,new byte[]{0xA5,0x50,0x18,0x65,0x60,0xC5,0x52},c.Finish());
        c=new Code();c.E(0xA5,0x4A);Save(c);Front(c,map);
        // A saved/contact-overlap position must still permit lateral escape.
        // Mask only THIS actor's new X inhibit, then OR all prior actor flags.
        c.E(0xA3,1,0x29,0xFE,0xFF,0x83,1);c.Mark("done");Restore(c);c.E(0x1D,0x29,0,0x6B);
        Slide=Hook(r,context,0x21334,new byte[]{0xA5,0x4A,0x1D,0x29,0},c.Finish());End=context.workingOffset;
    }
}

}
