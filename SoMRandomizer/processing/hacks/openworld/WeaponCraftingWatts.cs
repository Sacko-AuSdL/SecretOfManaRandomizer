using System;using System.Linq;using System.Collections.Generic;
using SoMRandomizer.processing.common;using SoMRandomizer.processing.common.structure;using SoMRandomizer.processing.openworld;
namespace SoMRandomizer.processing.hacks.openworld
{
 public sealed partial class WeaponCraftingNative
 {
  readonly string[] Weapons={"Glove","Sword","Axe","Spear","Whip","Bow","Boomerang","Javelin"};
  void Selection(Code c){c.B(0xC2,0x30);c.L(0xAF,Selected);c.W(0x29,255);c.W(0xC9,8);c.If(0xB0,"invalid");c.B(0xA8,0x0A);c.L(0x8F,Scratch);c.B(0x0A,0x18);c.L(0x6F,Scratch);c.B(0xAA);c.B(0xDA,0xBB);c.L(0xBF,0x7ECC54);c.B(0xFA);c.W(0x29,63);c.W(0xC9,9);c.If(0xB0,"invalid");c.L(0x8F,Live+74);c.W(0xA9,0);c.L(0x8F,Sum);for(int a=0;a<5;a++){c.L(0xBF,Payload+a);c.W(0x29,255);c.B(0x18);c.L(0x6F,Sum);c.L(0x8F,Sum);}}
  void Charge(Code c){c.B(0xE2,0x20);c.L(0xAF,0x7ECC6C);c.If(0xD0,"pay");c.B(0xC2,0x20);c.L(0xAF,0x7ECC6A);c.L(0xCF,Price);c.If(0x90,"poor");c.Label("pay");c.B(0xC2,0x20);c.L(0xAF,0x7ECC6A);c.B(0x38);c.L(0xEF,Price);c.L(0x8F,0x7ECC6A);c.B(0xE2,0x20);c.L(0xAF,0x7ECC6C);c.B(0xE9,0);c.L(0x8F,0x7ECC6C);}
  void Refresh(Code c){for(int slot=0;slot<3;slot++){c.B(0xE2,0x20);c.L(0xAF,0x7EE000+slot*512);c.If(0xF0,"absent"+slot);c.W(0xA2,slot*512);c.L(0x22,0xC00036);c.Label("absent"+slot);}}
  int Transaction(int attribute,byte element=0)
  {
   var c=new Code();c.Push();Selection(c);
   if(element!=0){c.L(0xBF,Payload+5);c.W(0x29,255);c.W(0xC9,element);c.If(0xF0,"same");c.L(0x22,eligibility[element]);c.B(0xC2,0x20);c.W(0x29,255);c.W(0xC9,4);c.If(0xF0,"seed");c.W(0xC9,0);c.If(0xD0,"spell");c.W(0xA9,WeaponCraftingRules.InfusionPrice);c.L(0x8F,Price);Charge(c);c.B(0xA9,element);c.L(0x9F,Payload+5);
   }   else{c.L(0xAF,Sum);c.W(0xC9,5);c.If(0xB0,"points");c.L(0xCF,Live+74);c.If(0xB0,"points");int prices=Data(Enumerable.Range(0,5).SelectMany(n=>new[]{(byte)WeaponCraftingRules.AttributePrice(n),(byte)(WeaponCraftingRules.AttributePrice(n)>>8)}).ToArray());c.B(0xDA,0x0A,0xAA);c.L(0xBF,prices);c.L(0x8F,Price);c.B(0xFA);Charge(c);c.L(0xBF,Payload+attribute);c.B(0x1A);c.L(0x9F,Payload+attribute);}
   c.B(0xE2,0x20,0xA9,0);c.L(0x8F,Result);Refresh(c);c.Jump("done");
   foreach(var pair in new[]{new[]{"invalid","1"},new[]{"points","2"},new[]{"poor","3"},new[]{"seed","4"},new[]{"spell","5"},new[]{"empty","6"},new[]{"same","7"}}){c.Label(pair[0]);c.B(0xE2,0x20,0xA9,Int32.Parse(pair[1]));c.L(0x8F,Result);c.Jump("done");}c.Label("done");c.B(0xE2,0x20);c.L(0xAF,Result);c.L(0x8F,0x7ECF0F);c.Pop();c.B(0x6B);return Emit(c,element!=0?"Infuse"+element.ToString("X2"):"Add"+attribute);
  }
  void Text(Code c,string s,int buffer=0x7EA22F){foreach(byte b in VanillaEventUtil.getBytes(s)){c.B(0xA9,b);c.L(0x9F,buffer);c.B(0xE8);}}
  void Digit(Code c,int buffer=0x7EA22F){c.B(0x18,0x69,VanillaEventUtil.getBytes("0")[0]);c.L(0x9F,buffer);c.B(0xE8);}
  void Number(Code c,int value){Text(c,value.ToString());}
  int FieldText(int field)
  {
   if(field>=12)return PanelField(field);
   var c=new Code();c.Push();Selection(c);
   if(field==0){c.W(0xA2,0);c.B(0xE2,0x20);for(int w=0;w<8;w++){c.L(0xAF,Selected);c.B(0xC9,w);c.If(0xD0,"name"+w);Text(c,Weapons[w]);c.Jump("done");c.Label("name"+w);}}
   else if(field==11){c.L(0xBF,Payload+5);c.W(0x29,255);c.L(0x8F,Scratch+2);c.W(0xA2,0);c.B(0xE2,0x20);for(int e=0x81;e<=0x88;e++){c.L(0xAF,Scratch+2);c.B(0xC9,e);c.If(0xD0,"element"+e);Text(c,SomVanillaValues.elementOrbByteToName((byte)e,true));c.Jump("done");c.Label("element"+e);}Text(c,"None");}
   else if(field==10){c.W(0xA2,0);c.B(0xE2,0x20);for(int n=0;n<5;n++){c.L(0xAF,Sum);c.B(0xC9,n);c.If(0xD0,"p"+n);Text(c,WeaponCraftingRules.AttributePrice(n).ToString());c.Jump("done");c.Label("p"+n);}Text(c,"MAX");}
   else{
    if(field==1)c.L(0xAF,Live+74);else if(field>=2&&field<=6){c.L(0xBF,Payload+field-2);c.W(0x29,255);}else if(field==7)c.L(0xAF,Sum);else{c.L(0xAF,Live+74);c.W(0xC9,6);c.If(0x90,"cap");c.W(0xA9,5);c.Label("cap");if(field==9){c.B(0x38);c.L(0xEF,Sum);c.If(0xB0,"positive");c.W(0xA9,0);c.Label("positive");}}
    c.W(0xA2,0);c.B(0xE2,0x20);Digit(c);
   }
   c.Jump("done");c.Label("invalid");c.W(0xA2,0);c.B(0xE2,0x20);Text(c,"?");c.Label("done");c.B(0xA9,0);c.L(0x9F,0x7EA22F);c.Pop();c.B(0x6B);int at=Emit(c,"Info"+field);if(field==0)ctx.workingData.setInt(Prefix+"StatusText",at);return at;
  }
  int ResultText(){var c=new Code();c.Push();c.W(0xA2,0);c.B(0xE2,0x20);string[] texts={"Done","Unowned","No points","Need GP","Seal Seed","Need spell","No reset","Already set"};for(int n=0;n<texts.Length;n++){c.L(0xAF,Result);c.B(0xC9,n);c.If(0xD0,"r"+n);Text(c,texts[n]);c.Jump("done");c.Label("r"+n);}Text(c,"Invalid");c.Label("done");c.B(0xA9,0);c.L(0x9F,0x7EA22F);c.Pop();c.B(0x6B);return Emit(c,"ResultText");}
  void InstallStatusDescription()
  {
   var c=new Code();c.B(0x08,0xC2,0x20,0x48,0x8A);c.L(0x8F,Scratch);c.B(0x68,0x28);if(rom[0x76495]==0x22){c.L(0x22,Address(0x76496));}else{Require(0x76495,0xE2,0x20,0x20,0xB7,0x6A);c.B(0xE2,0x20,0x8B,0xA9,0xCA,0x48,0xAB);c.Label("copy");c.B(0xB9,0,0);c.If(0xF0,"copied");c.L(0x9F,0x7E9C00);c.B(0xE8,0xC8);c.Jump("copy");c.Label("copied");c.B(0xAB);}
   c.Push();c.W(0xE0,0x300);c.If(0xB0,"done");c.B(0x8A,0x38);c.L(0xEF,Scratch);c.If(0xF0,"noProperties");c.W(0x29,32);c.If(0xD0,"rightProperties");c.B(0xE2,0x20);Text(c,"\n",0x7E9C00);c.Label("rightProperties");c.B(0xE2,0x20);Text(c,"\n",0x7E9C00);c.Label("noProperties");c.B(0xE2,0x20);
   // Native high-resolution rows have two 32-column halves. $7F advances
   // a half-row; $5C sets its column. Explicit positions avoid inheriting the
   // header's Energy Orb alignment and keeps both summary rows left-aligned.
   c.B(0xA9,0x5C);c.L(0x9F,0x7E9C00);c.B(0xE8,0xA9,0);c.L(0x9F,0x7E9C00);c.B(0xE8);
   for(int w=0;w<8;w++){c.L(0xAF,0x7EA211);c.B(0xC9,w);c.If(0xD0,"w"+w);
    for(int a=0;a<5;a++){if(a==3)Text(c,"\n",0x7E9C00);int col=new[]{0,12,24,4,16}[a];c.B(0xA9,0x5C);c.L(0x9F,0x7E9C00);c.B(0xE8,0xA9,col);c.L(0x9F,0x7E9C00);c.B(0xE8);Text(c,Abbreviations[a]+":",0x7E9C00);c.L(0xAF,Payload+w*6+a);Digit(c,0x7E9C00);}
    Text(c,"\n",0x7E9C00);c.B(0xA9,0x5C);c.L(0x9F,0x7E9C00);c.B(0xE8,0xA9,0);c.L(0x9F,0x7E9C00);c.B(0xE8);Text(c,"Element:",0x7E9C00);
    for(int e=0x81;e<=0x88;e++){c.L(0xAF,Payload+w*6+5);c.B(0xC9,e);c.If(0xD0,"e"+w+e);Text(c,SomVanillaValues.elementOrbByteToName((byte)e,true),0x7E9C00);c.Jump("named"+w);c.Label("e"+w+e);}Text(c,"None",0x7E9C00);c.Label("named"+w);Text(c,"\n",0x7E9C00);c.B(0xA9,0x5C);c.L(0x9F,0x7E9C00);c.B(0xE8,0xA9,8);c.L(0x9F,0x7E9C00);c.B(0xE8);Text(c,"Craft:",0x7E9C00);
    c.B(0xC2,0x20);c.W(0xA9,0);c.L(0x8F,Sum);for(int a=0;a<5;a++){c.L(0xAF,Payload+w*6+a);c.W(0x29,255);c.B(0x18);c.L(0x6F,Sum);c.L(0x8F,Sum);}c.B(0xE2,0x20);c.L(0xAF,Sum);Digit(c,0x7E9C00);Text(c,"/",0x7E9C00);c.L(0xAF,0x7ECC54+w);c.B(0x29,63,0xC9,6);c.If(0x90,"rank"+w);c.B(0xA9,5);c.Label("rank"+w);Digit(c,0x7E9C00);c.Jump("done");c.Label("w"+w);
   }
   c.Label("done");c.B(0xA9,0);c.L(0x9F,0x7E9C00);c.B(0xC2,0x20,0x8A,0x83,3);c.Pop();c.B(0x6B);Hook(0x76495,Emit(c,"WeaponStatus"),0x22,5);
  }
  void InstallWatts(byte[] original){InstallRingWorkshop(original);}
 }
}
