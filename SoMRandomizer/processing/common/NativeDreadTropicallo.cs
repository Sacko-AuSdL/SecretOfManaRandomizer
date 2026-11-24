using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.common
{
    // One singleton Tropicallo owns its body table. Its Brambler positions are
    // map/parent-species scoped, so a simultaneous Boreal retains native reads.
    public static class NativeDreadTropicallo
    {
        public static int XHook,YHook;
        static void Word(byte[] r,int at,int n){r[at]=(byte)n;r[at+1]=(byte)(n>>8);}
        public static void Apply(byte[] rom,RandoContext context)
        {
            Apply(rom,context,488,new[]{12,9,15},new[]{12,11,11},new[]{160,224},new[]{224,224});
        }
        internal static void Apply(byte[] rom,RandoContext context,int map,int[] xs,int[] ys,int[] bramblerX,int[] bramblerY)
        {
            if(map!=488&&map!=277)throw new InvalidOperationException("Unreviewed Tropicallo destination.");
            for(int i=0;i<12;i++){Word(rom,0x249F3+i*4,xs[i%3]*16);Word(rom,0x249F5+i*4,ys[i%3]*16);}
            XHook=Hook(rom,context,0x24634,0xC24643,bramblerX,map);
            YHook=Hook(rom,context,0x2463A,0xC24645,bramblerY,map);
        }
        static int Hook(byte[] rom,RandoContext context,int site,int original,int[] values,int map)
        {
            byte[] expected={0xBF,(byte)original,(byte)(original>>8),(byte)(original>>16)};
            if(!rom.Skip(site).Take(4).SequenceEqual(expected))throw new InvalidOperationException("Brambler read already owned.");
            CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset,128);
            int at=context.workingOffset,address=at+0xC00000;
            var b=new List<byte>();Action<int[]> emit=v=>{foreach(int n in v)b.Add((byte)n);};
            emit(new[]{8,0xC2,0x30,0xDA,0x5A,0xAF,0xDC,0,0x7E,0xC9,map,map>>8,0xD0,0});int mapBranch=b.Count-1;
            emit(new[]{0xA4,0x87,0xB9,0x80,1,0x29,255,0,0xC9,0x59,0,0xD0,0});int speciesBranch=b.Count-1;
            emit(new[]{0x8A,0x29,4,0,0xAA,0xBF,0,0,0});int tablePointer=b.Count-3;
            emit(new[]{0x7A,0xFA,0x28,0x09,0,0,0x6B});int normal=b.Count;
            emit(new[]{0x7A,0xFA,0x28,0xBF,original,original>>8,original>>16,0x6B});
            b[mapBranch]=(byte)(normal-mapBranch-1);b[speciesBranch]=(byte)(normal-speciesBranch-1);
            int table=address+b.Count;b[tablePointer]=(byte)table;b[tablePointer+1]=(byte)(table>>8);b[tablePointer+2]=(byte)(table>>16);
            foreach(int n in values)emit(new[]{n,n>>8,0,0});
            Array.Copy(b.ToArray(),0,rom,at,b.Count);context.workingOffset+=b.Count;
            rom[site]=0x22;rom[site+1]=(byte)address;rom[site+2]=(byte)(address>>8);rom[site+3]=(byte)(address>>16);return address;
        }
    }
}
