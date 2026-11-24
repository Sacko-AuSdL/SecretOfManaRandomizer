using System;
using System.Linq;
using SoMRandomizer.processing.common;

// Executes native header graphics/palette/tileset initialization, native map
// piece decompression, actual row construction and its DMA. Not a PPU emulator.
public static class ArenaScenePipelineChecks
{
    static void Check(bool b,string why){if(!b)throw new Exception(why);}
    static ushort Word(byte[] b,int at){return (ushort)(b[at]|b[at+1]<<8);}
    static void Until(SpellShuffleMachine m,int at,int end){m.Stops.Add(end);m.Run(at,true);Check(m.PC==end,"Native pipeline did not reach "+end.ToString("X6"));m.Stops.Clear();m.S=0x1FF;}
    public static string Run(byte[] rom,int map,ArenaStaticScene expected,bool transpose=false)
    {return RunState(rom,map,expected,transpose,false);}
    public static string RunState(byte[] rom,int map,ArenaStaticScene expected,bool transpose,bool completed,Action<ArenaVramCapture> afterInitialization=null)
    {
        var p=new ArenaVramCapture(rom);var m=p.Cpu;m.P=0x30;m.DB=0;m.EmulateMathHardware=true;
        m.Write(0x7E00DC,map,2);m.Write(0x7ECF00+ArenaSceneRuntime.OwnerFlag,ArenaSceneRuntime.CompletedValue-(completed?0:1),1);
        m.Run(0xC0C481,true);Check(m.S==0x1FF,"Header loader did not return.");
        Until(m,0xC0C9EA,0xC0C9F8);Until(m,0xC0C9F8,0xC0CA06);
        Check(m.Read(0x7E00C8,2)==0&&m.Read(0x7E00CA,2)==0x4000,"Native map-cache bases changed.");
        m.P=0x20;m.DB=0;Until(m,0xC0BC27,0x01E0D7);Until(m,0xC0BC45,0xC0BC4A);
        if(transpose)for(int id=0;id<expected.TileCount;id++){
            int a=0x7FC000+id*8,b=m.Read(a+2,2);m.Write(a+2,m.Read(a+4,2),2);m.Write(a+4,b,2);
        }
        m.Write(0x7E002A,0,1);m.DB=0;m.P=0x20;Until(m,0xC0C0F0,0xC0C118);
        if(afterInitialization!=null)afterInitialization(p);
        int mismatches=0,colors=0;
        foreach(int start in new[]{0,expected.Width-17})for(int y=0;y<expected.Height;y++){
            m.DB=0;m.DP=0;m.P=0x30;m.Write(0x7E00A8,start*16,2);m.Write(0x7E00AA,y*16,2);
            m.Write(0x7E00B0,start*16,2);m.Write(0x7E00B2,y*16,2);m.Write(0x7E00C0,expected.Width*16,2);m.Write(0x7E00C2,expected.Height*16,2);
            m.Write(0x7E002E,2,1);m.Write(0x7E002F,0,1);m.Run(0xC0C7C3,true);m.Run(0xC0C692,true);
            for(int x=start*16;x<(start+17)*16;x++)for(int yy=0;yy<16;yy++){
                int tx=x/8,ty=(y*2+yy/8)&31;
                int a=0x5000+ty*32+(tx&31)+((tx&32)!=0?0x400:0);
                ushort tile=Word(p.Vram,a*2);int px=x&7,py=yy&7;
                if((tile&0x4000)!=0)px=7-px;if((tile&0x8000)!=0)py=7-py;
                int v=0,g=(tile&1023)*32+py*2;
                for(int bit=0;bit<4;bit++)v|=((p.Vram[g+bit/2*16+bit%2]>>(7-px))&1)<<bit;
                ushort color=v==0?(ushort)0:Word(p.Cgram,(((tile>>10)&7)*16+v)*2);
                if(color!=expected.Pixels[(y*16+yy)*expected.Width*16+x])mismatches++;
                if(color!=0)colors++;
            }
        }
        if(transpose)Check(mismatches>0,"The native DMA check missed the actual Fix1 quadrant transposition.");
        else Check(mismatches==0&&colors>0,"Native header->cache->row builder->DMA/CGRAM pixel mismatch: "+mismatches+" colors="+colors);
        return "PASS: native map-header/piece loading, row construction, VRAM/CGRAM DMA "+(transpose?"rejects Fix1 quadrant transposition":"reproduces exact scenery pixels")+" for map"+map;
    }
}
