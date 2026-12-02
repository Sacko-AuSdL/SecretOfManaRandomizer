using System;using System.Linq;using SoMRandomizer.processing.common;
public static class FrostReference{
 static int Word(byte[] b,int at){return b[at]|b[at+1]<<8;}
 static int Pixel(byte[] b,int w,int x,int y){if((w&0x4000)!=0)x=7-x;if((w&0x8000)!=0)y=7-y;int a=(w&1023)*32+y*2,n=0;for(int bit=0;bit<4;bit++)n|=((b[a+bit/2*16+bit%2]>>(7-x))&1)<<bit;return n;}
 public static void Check(byte[] rom,byte[] vram,byte[] wram){
  // The runtime capture is after native fog animation starts. Rewind only
  // the eight C1F5D0 transfers independently recorded in Dma.log; keep all
  // other live VRAM and map definitions from Mesen. Unreferenced VRAM (font,
  // old tiles, etc.) is intentionally irrelevant to the full pixel comparison.
  if(vram.Length!=65536||wram.Length!=131072||Word(wram,0xDC)!=364||wram[0xE7E7]!=0x5E)throw new Exception("Wrong native Frost Mesen fixture");
  foreach(var d in new[]{new[]{0x6C00,0x1C8400},new[]{0x6C80,0x1C8400},new[]{0x6D00,0x1C9200},new[]{0x6D80,0x1C9400},new[]{0x6E00,0x1C8400},new[]{0x6E80,0x1C8400},new[]{0x6F00,0x1C8400},new[]{0x6F80,0x1C8000}})Array.Copy(rom,d[1],vram,d[0],128);
  var s=NativeSlimeArenaScene.Create(rom,364,3,true);s.ValidatePixels(rom);var raw=NativeSlimeArenaScene.DecodeNativeBackground(rom,364,true);
  var pal=VanillaPaletteUtil.getMapPaletteSet(rom,VanillaMapUtil.getHeader(rom,364).getPaletteSet());var colors=new ushort[128];for(int p=1;p<8;p++)for(int n=1;n<16;n++){var c=pal.getColor(p-1,n-1);colors[p*16+n]=(ushort)(c.getRed()/8|c.getGreen()/8<<5|c.getBlue()/8<<10);}
  int diff=0,mode1=0;for(int y=0;y<s.Height*16;y++)for(int x=0;x<s.Width*16;x++){int cell=y/16*128+x/16,n=(y%16/8*2+x%16/8)*2,a=Word(wram,0x1C000+wram[0x10000+cell]*8+n),b=Word(wram,0x1C800+wram[0x14000+cell]*8+n),ac=Pixel(vram,a,x%8,y%8),bc=Pixel(vram,b,x%8,y%8);ushort fg=bc!=0?colors[((b>>10)&7)*16+bc]:ac!=0?colors[((a>>10)&7)*16+ac]:(ushort)0;bool front=bc!=0&&(ac==0||((b&0x2000)!=0&&(a&0x2000)==0));ushort native=front?colors[((b>>10)&7)*16+bc]:ac!=0?colors[((a>>10)&7)*16+ac]:(ushort)0;
   if(s.Pixels[y*s.Width*16+x]!=fg)diff++;if(s.Pixels[y*s.Width*16+x]!=native){mode1++;if(mode1<4)Console.WriteLine("Pixel mode1 mismatch "+x+","+y+" words="+a.ToString("X4")+","+b.ToString("X4"));}
  }Console.WriteLine("Frost scene banks="+s.PaletteCount+" glyphs="+s.GlyphCount+" Mode1 source-pixel differences="+mode1);if(mode1!=0)throw new Exception("Live native pixel reference differs");
 }
}
