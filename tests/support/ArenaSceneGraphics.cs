using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;

// Static port/DMA capture, NOT a frame, scanline, audio or PPU emulator.
// It lets tests audit the actual native graphics loaders and exact VRAM spans.
public sealed class ArenaVramCapture
{
    public readonly SpellShuffleMachine Cpu;
    public readonly byte[] Vram=new byte[65536];
    public readonly byte[] Cgram=new byte[512];
    public readonly HashSet<int> Written=new HashSet<int>();
    int address,main,wram,cgram;
    public ArenaVramCapture(byte[] rom){Cpu=new SpellShuffleMachine(rom){P=0x20,DB=0,DP=0,InstructionLimit=2000000};Cpu.ObserveWrite=Observe;}
    void Observe(int a,int value,int n){
        int bank=a>>16,lo=a&65535;
        if(bank>=0x40&&bank<0x80||bank>=0xC0)return;
        for(int i=0;i<n;i++){
            int port=lo+i,v=value>>(8*i)&255;
            if(port==0x420B){for(int ch=0;ch<8;ch++)if((v&(1<<ch))!=0)Dma(ch);}
            else Port(port,v);
        }
    }
    void Port(int p,int value){
        if(p==0x2115){if((value&12)!=0)throw new Exception("Unsupported VRAM remapping in capture.");main=value;}
        else if(p==0x2121)cgram=value*2;
        else if(p==0x2122){Cgram[cgram]=(byte)value;cgram=(cgram+1)&511;}
        else if(p==0x2116)address=(address&0xFF00)|value;
        else if(p==0x2117)address=(address&255)|(value<<8);
        else if(p==0x2118||p==0x2119){int at=((address&0x7FFF)*2+(p==0x2119?1:0));Vram[at]=(byte)value;Written.Add(at);if(((main&128)!=0)==(p==0x2119))address=(address+((main&3)==0?1:(main&3)==1?32:128))&65535;}
        else if(p==0x2181)wram=(wram&0x1FF00)|value;
        else if(p==0x2182)wram=(wram&0x100FF)|(value<<8);
        else if(p==0x2183)wram=(wram&65535)|((value&1)<<16);
        else if(p==0x2180){Cpu.Memory[0x7E0000+wram]=(byte)value;wram=(wram+1)&0x1FFFF;}
    }
    void Dma(int channel){
        int b=0x4300+16*channel,control=Cpu.Read(b,1),mode=control&7,port=0x2100+Cpu.Read(b+1,1),low=Cpu.Read(b+2,2),bank=Cpu.Read(b+4,1),count=Cpu.Read(b+5,2);
        if(mode>2||((control&128)!=0&&(port!=0x2139||mode!=1)))throw new Exception("Unsupported DMA mode in static capture: "+control.ToString("X2")+"/"+port.ToString("X4"));if(count==0)count=65536;
        for(int n=0;n<count;n++){
            if((control&128)!=0){int hi=n&1;Cpu.Memory[bank*65536+low]=Vram[(address&0x7FFF)*2+hi];if(((main&128)!=0)==(hi==1))address=(address+((main&3)==0?1:(main&3)==1?32:128))&65535;}
            else{int v=Cpu.Read(bank*65536+low,1);Port(port+(mode==1?n&1:0),v);}
            if((control&8)==0)low=(low+((control&16)==0?1:-1))&65535;
        }
        Cpu.Memory[b+2]=(byte)low;Cpu.Memory[b+3]=(byte)(low>>8);Cpu.Memory[b+5]=Cpu.Memory[b+6]=0;
    }
    public static byte[] NativeBackground(byte[] rom,int map){
        var p=new ArenaVramCapture(rom);int at=VanillaMapUtil.getObjectOffset(rom,map);
        p.Cpu.Write(0x7E001C,rom[at]&63,1);p.Cpu.Write(0x2115,0x80,1);p.Cpu.Run(0xC1F413,true);return p.Vram;
    }
    public static byte[] Resource(byte[] rom,int id){
        // Native sparse-byte decoder writes into the resource's own WRAM span.
        var p=new ArenaVramCapture(rom);p.Cpu.P=0;p.Cpu.DB=0x7E;p.Cpu.DP=0x200;p.Cpu.A=id;p.Cpu.Run(0xC224C3,true);
        int at=0x10BC52+id*8,dest=rom[at+1]*65536+(rom[at+4]|rom[at+5]<<8),len=rom[at+6]|rom[at+7]<<8;
        return p.Cpu.Memory.Skip(dest).Take(len).ToArray();
    }
}
