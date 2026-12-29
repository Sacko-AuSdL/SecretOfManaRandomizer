using System;using System.Collections.Generic;using System.Linq;
using SoMRandomizer.processing.common;using SoMRandomizer.processing.openworld;using SoMRandomizer.processing.hacks.common.enhancement;using SoMRandomizer.util;
namespace SoMRandomizer.processing.hacks.openworld
{
 // Accepted Fix6 implementation shared by production and diagnostic generators.
 // The production processor installs it only when Weapon Crafting is enabled.
 public sealed partial class WeaponCraftingNative
 {
  public const int Live=0x306380,Payload=Live+4,Selected=Live+64,Result=Live+65,Sum=Live+66,Attribute=Live+67,Price=Live+68,Scratch=Live+70,Slot=Live+76;
  public const string Prefix="weaponCrafting";
  byte[] rom;RandoContext ctx;uint seedTag;
  public static void Install(byte[] original,byte[] output,string seed,RandoContext context){new WeaponCraftingNative().Apply(original,output,seed,context);}
  void Apply(byte[] original,byte[] output,string seed,RandoContext context)
  {
   if(context.workingData.hasSetting(Prefix+"Installed"))throw new InvalidOperationException("Crafting already installed");
   rom=output;ctx=context;seedTag=SeedTag(seed);
   WeaponCraftingRules.PrepareNativeTables(output,context.workingData.hasSetting(WeaponRandomizer.ELEMENTS_TABLE_OFFSET_HIROM)?context.workingData.getInt(WeaponRandomizer.ELEMENTS_TABLE_OFFSET_HIROM):-1);
   InstallPersistence();InstallEquipment();InstallWatts(original);InstallStatusDescription();context.workingData.setBool(Prefix+"Installed",true);
  }
  internal sealed class Code
  {
   readonly List<byte> bytes=new List<byte>();readonly Dictionary<string,int> labels=new Dictionary<string,int>();readonly List<Tuple<int,string>> jumps=new List<Tuple<int,string>>();
   public void B(params int[] v){foreach(int n in v)bytes.Add((byte)n);}public void W(int op,int v){B(op,v,v>>8);}public void L(int op,int a){B(op,a,a>>8,a>>16);}public void Label(string s){labels.Add(s,bytes.Count);}public void Jump(string s){B(0x82,0,0);jumps.Add(Tuple.Create(bytes.Count-2,s));}public void If(int op,string s){B(op^0x20,3);Jump(s);}public void Push(){B(0x08,0xC2,0x30,0x48,0xDA,0x5A);}public void Pop(){B(0xC2,0x30,0x7A,0xFA,0x68,0x28);}
   public byte[] Finish(){foreach(var j in jumps){int d=labels[j.Item2]-j.Item1-2;if(d<short.MinValue||d>short.MaxValue)throw new Exception("Crafting branch range");bytes[j.Item1]=(byte)d;bytes[j.Item1+1]=(byte)(d>>8);}return bytes.ToArray();}
  }
  int Emit(Code c,string name=null){byte[] b=c.Finish();CodeGenerationUtils.ensureSpaceInBank(ref ctx.workingOffset,b.Length);int a=ctx.workingOffset+0xC00000;Array.Copy(b,0,rom,ctx.workingOffset,b.Length);ctx.workingOffset+=b.Length;if(name!=null)ctx.workingData.setInt(Prefix+name,a);return a;}
  int Data(byte[] b){CodeGenerationUtils.ensureSpaceInBank(ref ctx.workingOffset,b.Length);int a=ctx.workingOffset+0xC00000;Array.Copy(b,0,rom,ctx.workingOffset,b.Length);ctx.workingOffset+=b.Length;return a;}
  int Address(int at){return rom[at]|rom[at+1]<<8|rom[at+2]<<16;}
  void Require(int at,params byte[] b){if(!rom.Skip(at).Take(b.Length).SequenceEqual(b))throw new InvalidOperationException("Crafting hook ownership conflict $"+at.ToString("X6"));}
  void Hook(int at,int pc,int opcode=0x22,int length=4){rom[at]=(byte)opcode;for(int n=0;n<3;n++)rom[at+n+1]=(byte)(pc>>(8*n));for(int n=4;n<length;n++)rom[at+n]=0xEA;}
  void Zero(Code c,int at,int count){c.B(0xE2,0x20,0xA9,0);for(int i=0;i<count;i++)c.L(0x8F,at+i);}
  void Fingerprint(Code c,int adjustment){c.B(0xC2,0x20);c.L(0xBF,0x3062B7+adjustment);c.W(0x29,255);c.L(0x8F,Scratch);c.L(0xBF,0x3062B8+adjustment);c.W(0x29,255);c.B(0x18);c.L(0x6F,Scratch);c.L(0x8F,Scratch);c.L(0xBF,0x306001+adjustment);c.B(0x38);c.L(0xEF,Scratch);}
  int CrcRoutine()
  {
   var c=new Code();c.Push();c.W(0xA9,0xFFFF);c.L(0x8F,Live+58);c.W(0xA2,0);c.Label("byte");c.L(0xBF,Live);c.W(0x29,255);c.B(0xEB);c.L(0x4F,Live+58);c.W(0xA0,8);c.Label("bit");c.B(0x0A);c.If(0x90,"plain");c.W(0x49,0x1021);c.Label("plain");c.B(0x88);c.If(0xD0,"bit");c.L(0x8F,Live+58);c.B(0xE8);c.W(0xE0,58);c.If(0x90,"byte");c.Pop();c.B(0x6B);return Emit(c,"Crc");
  }
  void InstallPersistence()
  {
   Require(0x10010,0x5C);Require(0x755C7,0x22);bool music=rom[0x755D6]==0x5C;
   if(!music)Require(0x755D6,0x20,0xC6,0x57,0xDA);
   int reset=Address(0x10011),load=Address(0x755C8),entry=music?Address(0x755D7):0,save=rom[0x756C5]==0x22?Address(0x756C6):0;
   if(save==0)Require(0x756C5,0x9F,0x01,0x60,0x30);
   int crc=CrcRoutine();var c=new Code();c.Push();Zero(c,Live,80);c.Pop();c.L(0x5C,reset);Hook(0x10010,Emit(c,"Reset"),0x5C);
   c=new Code();c.Push();c.L(0xAF,0x7EA211);c.W(0x29,255);c.B(0xEB,0x0A,0x0A);c.L(0x8F,Slot);c.Pop();
   if(music)c.L(0x5C,entry);else{c.B(0xC2,0x20,0xAD,0x11,0xA2,0x29,255,0,0xEB,0x0A,0x0A,0xAA,0xE2,0x20,0xDA);c.L(0x5C,0xC755DA);}Hook(0x755D6,Emit(c,"SaveEntry"),0x5C);
   c=new Code();if(save!=0)c.L(0x22,save);else c.L(0x9F,0x306001);c.Push();c.B(0x8A);c.L(0xCF,Slot);c.If(0xD0,"done");
   Zero(c,Live,4);c.B(0xA9,0x57);c.L(0x8F,Live);c.B(0xA9,0x43);c.L(0x8F,Live+1);c.B(0xA9,SaveVersion);c.L(0x8F,Live+2);Fingerprint(c,0);c.L(0x8F,Live+52);c.B(0xE2,0x20);
   for(int n=0;n<4;n++){c.B(0xA9,(byte)(seedTag>>(n*8)));c.L(0x8F,Live+54+n);}Zero(c,Live+62,2);c.L(0x22,crc);c.B(0xC2,0x20);c.L(0xAF,Live+58);c.W(0x49,65535);c.L(0x8F,Live+60);c.B(0xE2,0x20,0xA9,0);c.L(0x9F,0x3062D0);c.L(0x9F,0x3072D0);
   for(int n=1;n<64;n++){c.L(0xAF,Live+n);c.L(0x9F,0x3062D0+n);c.L(0x9F,0x3072D0+n);}c.L(0xAF,Live);c.L(0x9F,0x3062D0);c.L(0x9F,0x3072D0);c.Label("done");c.Pop();c.B(0x6B);Hook(0x756C5,Emit(c,"Save"));
   c=new Code();c.Push();Zero(c,Live,80);for(int n=0;n<64;n++){c.L(0xBF,0x3062CF+n);c.L(0x8F,Live+n);}c.B(0xC2,0x20);c.L(0xAF,Live);c.W(0xC9,0x4357);c.If(0xD0,"invalid");c.L(0xAF,Live+2);c.W(0xC9,SaveVersion);c.If(0xD0,"invalid");c.L(0xAF,Live+62);c.If(0xD0,"invalid");Fingerprint(c,-1);c.L(0xCF,Live+52);c.If(0xD0,"invalid");
   for(int n=0;n<2;n++){c.L(0xAF,Live+54+n*2);c.W(0xC9,(int)(seedTag>>(n*16))&65535);c.If(0xD0,"invalid");}c.L(0xAF,Live+58);c.L(0x8F,Scratch+2);c.L(0x4F,Live+60);c.W(0xC9,65535);c.If(0xD0,"invalid");c.L(0x22,crc);c.L(0xAF,Live+58);c.L(0xCF,Scratch+2);c.If(0xD0,"invalid");
   if(crystalClaims>=0)ValidateCrystalPayload(c);
   else for(int w=0;w<8;w++){c.W(0xA9,0);c.L(0x8F,Sum);for(int a=0;a<5;a++){c.L(0xAF,Payload+w*6+a);c.W(0x29,255);c.W(0xC9,6);c.If(0xB0,"invalid");c.B(0x18);c.L(0x6F,Sum);c.L(0x8F,Sum);}c.L(0xAF,Sum);c.W(0xC9,6);c.If(0xB0,"invalid");c.L(0xAF,Payload+w*6+5);c.W(0x29,255);c.If(0xF0,"element"+w);c.W(0xC9,0x81);c.If(0x90,"invalid");c.W(0xC9,0x89);c.If(0xB0,"invalid");c.Label("element"+w);}
   c.Jump("done");c.Label("invalid");Zero(c,Live,64);c.Label("done");c.Pop();c.L(0x22,load);c.B(0x6B);Hook(0x755C7,Emit(c,"Load"));
   // Starting a fresh game after Game Over/title must never inherit live SRAM.
   c=new Code();c.Push();Zero(c,Live,80);c.Pop();c.B(0x6B);int clear=Emit(c,"NewGame"),cmd=ctx.eventHackMgr.registerNewEvent("crafting new game",clear-0xC00000,false);
   var intro=ctx.replacementEvents.ContainsKey(0x103)?ctx.replacementEvents[0x103]:VanillaEventUtil.getVanillaEvent(ctx.originalRom,0x103);ctx.replacementEvents[0x103]=new List<byte>{0x57,(byte)cmd}.Concat(intro).ToList();
  }
  void InstallEquipment()
  {
   Require(0x4AFF,0xA9,0,0xEB,0x9B);int offsets=Data(Enumerable.Range(0,72).Select(i=>(byte)(i/9*6)).ToArray());var c=new Code();c.Push();c.B(0x8A);c.W(0xC9,0x600);c.If(0xB0,"native");c.W(0x29,0x1FF);c.If(0xD0,"native");c.B(0x9B);c.L(0xBF,0x7EE1E8);c.W(0x29,255);c.W(0xC9,72);c.If(0xB0,"native");c.B(0xAA);c.L(0xBF,offsets);c.W(0x29,255);c.B(0xAA);
   c.B(0xE2,0x20);for(int a=0;a<5;a++){c.L(0xBF,Payload+a);c.B(0x18,0x79,0x88+a,0xE1,0x99,0x88+a,0xE1);}// Match the native leaf ABI: Y=actor, A=final Wisdom, and the
   // last addition's flags. Preserve the caller stack while replacing its saved values.
   c.B(0x08,0x68,0x83,7,0xC2,0x20,0xB9,0x8C,0xE1);c.W(0x29,255);c.B(0x83,5,0x98,0x83,1);c.Pop();c.L(0x5C,0xC04B76);c.Label("native");c.Pop();c.B(0xA9,0,0xEB,0x9B);c.L(0x5C,0xC04B03);Hook(0x4AFF,Emit(c,"Stats"),0x5C);
   // Respect ElementalDamage Off. Native Saber remains the first owner; expose
   // crafted affinity only to the existing affinity calculation, then restore.
   if(rom[0x51FC]!=0x22)return;int previous=Address(0x51FD),bits=Data(new byte[]{1,4,8,32,2,16,64,128});c=new Code();c.Push();c.B(0x98);c.W(0xC9,0x600);c.If(0xB0,"native");c.W(0x29,0x1FF);c.If(0xD0,"native");c.B(0xB9,0x95,0xE1);c.W(0x29,255);c.If(0xD0,"native");c.B(0xB9,0xE3,0xE1);c.W(0x29,255);c.W(0xC9,72);c.If(0xB0,"native");c.B(0xAA);c.L(0xBF,offsets);c.W(0x29,255);c.B(0xAA);c.L(0xBF,Payload+5);c.W(0x29,255);c.W(0xC9,0x81);c.If(0x90,"native");c.W(0xC9,0x89);c.If(0xB0,"native");c.B(0x38);c.W(0xE9,0x81);c.B(0xAA,0xE2,0x20);c.L(0xBF,bits);c.B(0x99,0x95,0xE1);c.Pop();c.L(0x22,previous);c.Push();c.B(0xE2,0x20,0xA9,0,0x99,0x95,0xE1);c.Pop();c.B(0x6B);c.Label("native");c.Pop();c.L(0x22,previous);c.B(0x6B);Hook(0x51FC,Emit(c,"Affinity"));
  }
 }
}
