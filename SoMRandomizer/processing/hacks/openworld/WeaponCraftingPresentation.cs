using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.openworld;

namespace SoMRandomizer.processing.hacks.openworld
{
 public sealed partial class WeaponCraftingNative
 {
  // The save-entry hook replaces this transient menu byte before writing a slot.
  // It shares the already-owned slot-selection scratch, never the saved payload.
  const int Detail=Slot;

  int[] BuildInfoStreams(int[] fields)
  {
   var result=new List<int>();
   for(int mode=0;mode<3;mode++){
    var text=new List<byte>{0x7F,0x52};
    Action<string> literal=t=>text.AddRange(VanillaEventUtil.getBytes(t));
    Action<int> field=f=>text.AddRange(new byte[]{0x57,(byte)fields[f]});
    field(0);literal(" R");field(1);
    if(mode!=0){literal(" ");field(12);if(mode==1){literal(":");field(13);}}
    literal(mode==0?"\nCraft ":"\n");field(7);literal("/");field(8);literal(" Free");field(9);
    if(mode!=0){literal(" ");field(14);literal(" G");}else literal(" GP ");field(15);text.Add(0);result.Add(Data(text.ToArray()));
   }
   return result.ToArray();
  }
  int PrepareInfo()
  {
   var c=new Code();c.Push();c.L(0xAF,RingMode);c.W(0x29,255);c.If(0xD0,"detail");
   c.L(0x22,0xC07C4C);c.B(0xC2,0x20);c.L(0xAF,0x7E1843);c.B(0xE2,0x20);c.L(0x8F,Selected);c.Jump("done");
   c.Label("detail");c.L(0x22,0xC06BE2);c.B(0xC2,0x30);if(crystalPurchases)c.L(0xAF,0x7E1835);c.W(0x29,255);c.B(0x0A,0xAA);c.L(0xBF,0x7E18A0);c.W(0x29,255);c.B(0x4A,0x4A,0x3A,0xE2,0x20);c.L(0x8F,Detail);
   c.Label("done");c.Pop();c.B(0x6B);return Emit(c,"PrepareInfo");
  }
  void ElementText(Code c)
  {
   c.L(0xBF,Payload+5);c.W(0x29,255);c.L(0x8F,Scratch+2);c.W(0xA2,0);c.B(0xE2,0x20);
   for(int n=0;n<8;n++){c.L(0xAF,Scratch+2);c.B(0xC9,0x81+n);c.If(0xD0,"element"+n);Text(c,SomVanillaValues.elementOrbByteToName((byte)(0x81+n),true));c.Jump("done");c.Label("element"+n);}Text(c,"None");
  }
  int PanelField(int field)
  {
   var c=new Code();c.Push();Selection(c);
   if(field==12){
    c.W(0xA2,0);c.L(0xAF,RingMode);c.W(0x29,255);c.W(0xC9,2);c.If(0xF0,"spirits");c.B(0xE2,0x20);
    for(int n=0;n<6;n++){c.L(0xAF,Detail);c.B(0xC9,n);c.If(0xD0,"a"+n);Text(c,n<5?Abbreviations[n]:"ELM");c.Jump("done");c.Label("a"+n);}c.Jump("done");
    c.Label("spirits");c.B(0xE2,0x20);for(int n=0;n<8;n++){c.L(0xAF,Detail);c.B(0xC9,n);c.If(0xD0,"s"+n);Text(c,SomVanillaValues.elementOrbByteToName((byte)(0x81+n),true));c.Jump("done");c.Label("s"+n);}
   }else if(field==13){
    c.L(0xAF,RingMode);c.W(0x29,255);c.W(0xC9,1);c.If(0xD0,"element");c.L(0xAF,Detail);c.W(0x29,255);c.W(0xC9,5);c.If(0xB0,"element");c.B(0x8A,0x18);c.L(0x6F,Detail);c.W(0x29,255);c.B(0xAA);c.L(0xBF,Payload);c.W(0xA2,0);c.B(0xE2,0x20);Digit(c);c.Jump("done");
    c.Label("element");ElementText(c);
   }else if(field==14){
    c.L(0xAF,RingMode);c.W(0x29,255);c.W(0xC9,2);c.If(0xF0,"infusion");c.L(0xAF,Detail);c.W(0x29,255);c.W(0xC9,5);c.If(0xF0,"infusion");
    c.L(0xAF,Sum);c.W(0xC9,5);c.If(0xB0,"full");c.L(0xCF,Live+74);c.If(0xB0,"full");c.W(0xA2,0);c.B(0xE2,0x20);
    for(int n=0;n<5;n++){c.L(0xAF,Sum);c.B(0xC9,n);c.If(0xD0,"p"+n);Text(c,WeaponCraftingRules.AttributePrice(n)+"GP");c.Jump("done");c.Label("p"+n);}
    c.Label("full");c.W(0xA2,0);c.B(0xE2,0x20);Text(c,"FULL");c.Jump("done");c.Label("infusion");c.W(0xA2,0);c.B(0xE2,0x20);Text(c,WeaponCraftingRules.InfusionPrice+"GP");
   }else{
    c.L(0xAF,0x7ECC6A);c.L(0x8F,Scratch);c.L(0xAF,0x7ECC6C);c.W(0x29,255);c.L(0x8F,Scratch+2);c.W(0xA2,0);
    int[] places={100000,10000,1000,100,10,1};
    for(int n=0;n<places.Length;n++){
     int number=places[n];c.W(0xA0,0);c.Label("digit"+n);c.L(0xAF,Scratch+2);c.W(0xC9,number>>16);c.If(0x90,"write"+n);c.If(0xD0,"subtract"+n);c.L(0xAF,Scratch);c.W(0xC9,number&65535);c.If(0x90,"write"+n);
     c.Label("subtract"+n);c.L(0xAF,Scratch);c.B(0x38);c.W(0xE9,number&65535);c.L(0x8F,Scratch);c.L(0xAF,Scratch+2);c.W(0xE9,number>>16);c.L(0x8F,Scratch+2);c.B(0xC8);c.Jump("digit"+n);
     c.Label("write"+n);c.B(0x98,0xE2,0x20);Digit(c);c.B(0xC2,0x20);
    }
   }
   c.Jump("done");c.Label("invalid");c.W(0xA2,0);c.B(0xE2,0x20);Text(c,"?");c.Label("done");c.B(0xE2,0x20,0xA9,0);c.L(0x9F,0x7EA22F);c.Pop();c.B(0x6B);return Emit(c,"Info"+field);
  }

  static byte[] AttributeGlyph(byte[] original,string label,int bonus,bool centered=false)
  {
   var pixels=new byte[16,16];int[] columns={1,3,4,5,6};
   for(int ch=0;ch<label.Length;ch++){
    int font=0x12DC00+(VanillaEventUtil.getByte(label[ch])-0x80)*12;
    for(int y=0;y<9;y++)for(int x=0;x<5;x++)if((original[font+y]&(128>>columns[x]))!=0)pixels[ch*5+x+(centered?(16-label.Length*5)/2:0),y+(centered?3:0)]=15;
   }
   if(bonus>=0){int font=0x12DC00+(VanillaEventUtil.getByte((char)('0'+bonus))-0x80)*12;int[] rows={0,1,3,5,7,8};for(int y=0;y<6;y++)for(int x=0;x<5;x++)if((original[font+rows[y]]&(128>>columns[x]))!=0)pixels[x+5,y+10]=15;}
   var outlined=(byte[,])pixels.Clone();for(int y=0;y<16;y++)for(int x=0;x<16;x++)if(pixels[x,y]==15)for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)if(x+dx>=0&&x+dx<16&&y+dy>=0&&y+dy<16&&outlined[x+dx,y+dy]==0)outlined[x+dx,y+dy]=1;
   var chr=new byte[128];for(int y=0;y<16;y++)for(int x=0;x<16;x++)for(int plane=0;plane<4;plane++)if((outlined[x,y]&(1<<plane))!=0)chr[(y/8*2+x/8)*32+y%8*2+plane/2*16+plane%2]|=(byte)(128>>(x%8));return chr;
  }
  void InstallPresentationHooks(byte[] original)
  {
   // Native forge shading and equipment-owner arrows do not describe crafting.
   Require(0x19FCC1,0xC2,0x30,0xE2,0x20);var c=new Code();ActiveGuard(c);c.Pop();c.L(0x5C,0xD9FCF1);c.Label("native");c.Pop();c.B(0xC2,0x30,0xE2,0x20);c.L(0x5C,0xD9FCC5);Hook(0x19FCC1,Emit(c,"RingAvailability"),0x5C);
   // Reuse the native 16x16 icon buffer and its existing VBlank DMA. Only the
   // attribute ring substitutes compact native-font labels; spirit icons stay native.
   int glyphs=Data(Enumerable.Range(0,6).SelectMany(n=>Enumerable.Range(0,6).SelectMany(v=>AttributeGlyph(original,n<5?Abbreviations[n]:"ELM",n<5?v:-1))).ToArray());
   Require(0x10CA6E,0xC2,0x30,0x29,0xFF,0);c=new Code();ActiveGuard(c);c.L(0xAF,RingMode);c.W(0x29,255);c.W(0xC9,1);c.If(0xD0,"native");c.B(0x8A,0x38);c.W(0xE9,0x1880);c.W(0xC9,12);c.If(0xB0,"native");c.B(0xAA);c.L(0xBF,0x7E18A0);c.W(0x29,255);c.B(0x4A,0x4A,0x3A);
   for(int n=0;n<6;n++){
    c.W(0xC9,n);c.If(0xD0,"g"+n);c.L(0xAF,Selected);c.W(0x29,255);c.B(0x0A);c.L(0x8F,Scratch);c.B(0x0A,0x18);c.L(0x6F,Scratch);c.B(0xAA);c.L(0xBF,Payload+n);c.W(0x29,255);c.W(0xC9,6);c.If(0x90,"cap"+n);c.W(0xA9,0);c.Label("cap"+n);for(int b=0;b<7;b++)c.B(0x0A);c.B(0x18);c.W(0x69,n*768);c.B(0xAA);c.W(0xA0,0);c.Label("copy"+n);c.L(0xBF,glyphs);c.B(0x99,0,0x19,0xE8,0xE8,0xC8,0xC8);c.W(0xC0,128);c.If(0x90,"copy"+n);c.Pop();c.L(0x5C,0xD0D318);c.Label("g"+n);
   }
   c.Label("native");c.Pop();c.B(0xC2,0x30);c.W(0x29,255);c.L(0x5C,0xD0CA73);Hook(0x10CA6E,Emit(c,"AttributeGlyph"),0x5C,5);
   // Attribute labels require no native weapon palette borrowing. Restore the
   // pre-workshop actor colours; weapon/spirit icons keep their native loaders.
   Require(0x10CD8E,0xC2,0x30,0xAD,0x47,0x18);c=new Code();ActiveGuard(c,true);c.L(0xAF,RingMode);c.W(0x29,255);c.W(0xC9,1);c.If(0xD0,"native");c.L(0x22,menuPaletteRestore);c.Pop();c.L(0x5C,0xD0CDF8);c.Label("native");c.Pop();c.B(0xC2,0x30,0xAD,0x47,0x18);c.L(0x5C,0xD0CD93);Hook(0x10CD8E,Emit(c,"AttributeActorPalette"),0x5C,5);
   Require(0x10CB1F,0xC2,0x30,0xA2,0x02,0x07);c=new Code();ActiveGuard(c,true);c.L(0xAF,RingMode);c.W(0x29,255);c.W(0xC9,1);c.If(0xD0,"native");c.L(0x22,menuPaletteRestore);c.Pop();c.B(0x6B);c.Label("native");c.Pop();c.B(0xC2,0x30,0xA2,0x02,0x07);c.L(0x5C,0xD0CB24);Hook(0x10CB1F,Emit(c,"AttributeRefreshPalette"),0x5C,5);
   // The native menu reserves eleven leading (hidden) OBJ slots before its
   // selection marker. Use six of them for attribute labels, so field actors
   // cannot win same-priority OAM ties. No additional sprites are allocated.
   Require(0x6C81,0xA9,0x48,0x08,0x8D,0x32,0x18);c=new Code();c.W(0xA9,0x0848);ActiveGuard(c,true);c.L(0xAF,RingMode);c.W(0x29,255);c.W(0xC9,1);c.If(0xD0,"native");c.W(0xA9,0x0800);c.B(0x83,5);c.Label("native");c.Pop();c.B(0x8D,0x32,0x18);c.L(0x5C,0xC06C87);Hook(0x6C81,Emit(c,"AttributeOamStart"),0x5C,6);
   // Attribute glyphs read the existing party white/dark ramp; never rewrite
   // party/NPC palettes. Native OAM priority and selection marker are retained.
   Require(0x7069,0x95,0x06,0xAD,0x10,0x18);c=new Code();ActiveGuard(c,true);c.L(0xAF,RingMode);c.W(0x29,255);c.W(0xC9,1);c.If(0xD0,"native");c.B(0xA3,5);c.W(0x29,0xF1FF);c.W(0x09,0x0200);c.B(0x83,5);c.Label("native");c.Pop();c.B(0x95,0x06,0xAD,0x10,0x18);c.L(0x5C,0xC0706E);Hook(0x7069,Emit(c,"AttributeOam"),0x5C,5);
   InstallRingPanel();
  }
  void InstallRingPanel()
  {
   Code c;
   // Use the native framed two-line information panel. The native Okay?
   // path retains its separate one-line mode, dimensions and incremental
   // update entry; never reset that active confirmation to the panel mode.
   Require(0xD99,0xBD,0x47,0x71,0xEB);c=new Code();c.B(0xBD,0x47,0x71);ActiveGuard(c);c.W(0xE0,0);c.If(0xD0,"native");c.L(0xAF,0x7E1803);c.W(0x29,0x40);c.If(0xF0,"panel");c.L(0xAF,0x7EA170);c.W(0x29,255);c.W(0xC9,0x51);c.If(0xD0,"native");c.L(0xAF,0x7EA16B);c.W(0x29,255);c.W(0xC9,4);c.If(0xD0,"native");c.Label("panel");c.W(0xA9,4);c.B(0x83,5);c.Label("native");c.Pop();c.B(0xEB,0x6B);Hook(0xD99,Emit(c,"PanelOuterSize"));
   Require(0xDCC,0xBD,0x4D,0x71,0x8F,0x69,0xA1,0x7E);c=new Code();c.B(0xBD,0x4D,0x71);ActiveGuard(c);c.W(0xE0,0);c.If(0xD0,"native");c.L(0xAF,0x7E1803);c.W(0x29,0x40);c.If(0xF0,"panel");c.L(0xAF,0x7EA170);c.W(0x29,255);c.W(0xC9,0x51);c.If(0xD0,"native");c.L(0xAF,0x7EA16B);c.W(0x29,255);c.W(0xC9,4);c.If(0xD0,"native");c.Label("panel");c.W(0xA9,0x1C02);c.B(0x83,5);c.Label("native");c.Pop();c.L(0x8F,0x7EA169);c.B(0x6B);Hook(0xDCC,Emit(c,"PanelInnerSize"),0x22,7);
   Require(0xDDC,0xBD,0x35,0x71,0xEB);c=new Code();c.B(0xBD,0x35,0x71);ActiveGuard(c);c.W(0xE0,0);c.If(0xD0,"native");c.L(0xAF,0x7E1803);c.W(0x29,0x40);c.If(0xF0,"panel");c.L(0xAF,0x7EA170);c.W(0x29,255);c.W(0xC9,0x51);c.If(0xD0,"native");c.L(0xAF,0x7EA16B);c.W(0x29,255);c.W(0xC9,4);c.If(0xD0,"native");c.Label("panel");c.W(0xA9,3);c.B(0x83,5);c.Label("native");c.Pop();c.B(0xEB,0x6B);Hook(0xDDC,Emit(c,"PanelCenter"));
   Require(0x10D3E8,0x22,0x92,0,0xC0);c=new Code();ActiveGuard(c);c.L(0xAF,0x7E1803);c.W(0x29,0x40);c.If(0xD0,"native");c.Pop();c.L(0x22,0xC0012C);c.B(0x6B);c.Label("native");c.Pop();c.L(0x22,0xC00092);c.B(0x6B);Hook(0x10D3E8,Emit(c,"RingInfoWindow"));
   // The existing menu text driver accepts a bank/address stream. Its ordinary
   // field substitutions provide prices and counts without another event/dialogue.
   Require(0x10D3CD,0xC2,0x30,0xA2,0xD0,0x19);c=new Code();ActiveGuard(c);
   if(crystalPurchases)
   {
    void Stream(int address){c.Pop();c.B(0xC2,0x30);c.W(0xA2,address&65535);c.W(0xA9,address>>16);c.L(0x5C,0xD0D3D5);}
    c.L(0xAF,CrystalPending);c.W(0x29,255);c.If(0xF0,"notice");Stream(crystalQuoteStream);
    c.Label("notice");c.L(0xAF,CrystalNotice);c.W(0x29,255);c.If(0xF0,"regular");
    c.W(0xC9,CrystalNoSeeds);c.If(0xD0,"checkInfusion");Stream(crystalNoSeedsStream);
    c.Label("checkInfusion");c.W(0xC9,CrystalInfused);c.If(0xD0,"otherNotice");Stream(crystalInfusedStream);
    c.Label("otherNotice");Stream(crystalNoticeStream);
    c.Label("regular");c.L(0xAF,RingMode);c.W(0x29,255);
    c.W(0xC9,CrystalFirstBonusRing+(int)CraftingCategory.Element);c.If(0xD0,"ordinary");
    c.L(0xAF,Selected);c.W(0x29,7);c.B(0x0A,0x0A,0xAA);
    ReadCrystalField(c,CrystalCraftingState.Describe(CraftingCategory.Element));
    c.If(0xF0,"ordinary");Stream(crystalInfusedStream);c.Label("ordinary");
   }
   for(int mode=0;mode<infoStreams.Length;mode++){c.L(0xAF,RingMode);c.W(0x29,255);c.W(0xC9,mode);c.If(0xD0,"m"+mode);c.Pop();c.B(0xC2,0x30);c.W(0xA2,infoStreams[mode]&65535);c.W(0xA9,infoStreams[mode]>>16);c.L(0x5C,0xD0D3D5);c.Label("m"+mode);}
   c.Label("native");c.Pop();c.B(0xC2,0x30);c.W(0xA2,0x19D0);c.L(0x5C,0xD0D3D2);Hook(0x10D3CD,Emit(c,"RingInfoStream"),0x5C,5);
  }
 }
}
