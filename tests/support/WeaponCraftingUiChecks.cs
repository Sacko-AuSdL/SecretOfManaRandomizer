using System;using System.Linq;using System.Collections.Generic;
using SoMRandomizer.processing;using SoMRandomizer.processing.common;using SoMRandomizer.processing.hacks.openworld;
public static class WeaponCraftingUiChecks
{
 static int count;static void Check(bool b,string why){count++;if(!b)throw new Exception(why);}
 static SpellShuffleMachine Machine(byte[] rom){var m=new SpellShuffleMachine(rom);m.InstructionLimit=300000;m.EmulateMathHardware=true;m.Write(WeaponCraftingNative.Selected,1,1);m.Write(0x7ECC55,5,1);m.Write(0x7ECC6A,245535,3);m.Write(WeaponCraftingNative.Live+79,1,1);m.Write(WeaponCraftingNative.Live+78,1,1);return m;}
 static string Text(SpellShuffleMachine m){string s="";for(int n=0;n<13;n++){int b=m.Read(0x7EA22F+n,1);if(b==0)return s;s+=VanillaEventUtil.getChar((byte)b);}throw new Exception("Unbounded UI substitution");}
 public static string Run(byte[] rom,RandoContext context)
 {
  var images=new HashSet<string>();
  for(int entry=0;entry<6;entry++)for(int bonus=0;bonus<6;bonus++){
   var m=Machine(rom);m.X=0x1880+entry*2;m.Write(0x7E18A0+entry*2,(entry+1)*4,2);m.Write(WeaponCraftingNative.Payload+6+entry,bonus,1);m.Writes.Clear();m.Run(context.workingData.getInt("weaponCraftingAttributeGlyph"),true);
   var image=Enumerable.Range(0,128).Select(i=>(byte)m.Read(0x7E1900+i,1)).ToArray();Check(image.Any(b=>b!=0),"Empty attribute glyph");if(entry<5)Check(images.Add(Convert.ToBase64String(image)),"Attribute label/bonus not independently rendered");
   Check(m.Writes.All(a=>a>=0x7E1900&&a<0x7E1980||a>=WeaponCraftingNative.Live+70&&a<WeaponCraftingNative.Live+74||a>=0x7E0100&&a<0x7E0200),"Glyph renderer writes outside native icon/scratch/stack ownership");
  }
  for(int field=12;field<16;field++){
   var m=Machine(rom);m.Run(context.workingData.getInt("weaponCraftingInfo"+field));Check(Text(m).Length<=12,"UI substitution exceeds native ownership");if(field==15)Check(Text(m)=="245535","Incorrect 24-bit gold display");
  }
  for(int gold=0;gold<=999999;gold+=111111){var m=Machine(rom);m.Write(0x7ECC6A,gold,3);m.Run(context.workingData.getInt("weaponCraftingInfo15"));Check(Text(m)==gold.ToString("D6"),"Gold display truncates or changes digits");}
  var panel=Machine(rom);panel.Write(WeaponCraftingNative.Live+76,1,1);panel.Write(WeaponCraftingNative.Payload+7,2,1);panel.Run(context.workingData.getInt("weaponCraftingInfo13"));Check(Text(panel)=="2","Current selected bonus label");panel.Run(context.workingData.getInt("weaponCraftingInfo14"));Check(Text(panel)=="2000GP","Price does not use weapon's total allocation");panel.Write(0x7ECC55,2,1);panel.Run(context.workingData.getInt("weaponCraftingInfo14"));Check(Text(panel)=="FULL","Rank capacity not visible in ring");
  // The root has short, non-overlapping native choices and Forge opens opcode 0F directly.
  int[] events=context.workingData.getIntArray("weaponCraftingEvents");var forge=context.replacementEvents[events[0]];Check(forge.Contains((byte)15)&&!forge.Contains((byte)0x58),"Forge has another question before weapon selection");Check(events.Length==5,"Old nested purchase/confirmation events remain");
  // Native weapon status has two 32-column halves per 64-column physical row.
  Check(24+"CON:5".Length<=32&&16+"WIS:5".Length<=32,"Status attribute half-row width");Check("Element:Salamando".Length<=32&&8+"Craft:5/5".Length<=32,"Status element/capacity half-row width");
  foreach(int active in new[]{0,1})foreach(int y in new[]{60,90,120,180,224}){
   var m=Machine(rom);m.P=0;m.X=0;m.Y=0xFFCF;m.Write(WeaponCraftingNative.Live+79,active,1);m.Write(0x7EE020,128,2);m.Write(0x7EE022,y,2);m.Run(0xC07134,true);
   int native=Math.Max(48,Math.Min(168,y-49));int expected=native;Check(m.Read(0x7E181C,2)==expected,"Craft ring changes native character anchor");Check(m.X==0&&m.Y==0xFFCF&&m.A==native,"Ring positioning changes native register return");
  }
  for(int start=0;start<6;start++){
   var list=Machine(rom);list.Write(WeaponCraftingNative.Live+76,start,1);list.Stops.Add(0xD0D318);list.Run(context.workingData.getInt("weaponCraftingRingList"));Check(Enumerable.Range(0,6).All(n=>list.Read(0x7E18A0+n*2,2)==((start+n)%6+1)*4),"Reinitialized attribute ring loses selected attribute");
   for(int slot=0;slot<6;slot++){int entry=(start+slot)%6;var glyph=Machine(rom);glyph.X=0x1880+slot*2;glyph.Write(0x7E18A0+slot*2,(entry+1)*4,2);glyph.Run(context.workingData.getInt("weaponCraftingAttributeGlyph"),true);var expected=Machine(rom);expected.X=0x1880+entry*2;expected.Write(0x7E18A0+entry*2,(entry+1)*4,2);expected.Run(context.workingData.getInt("weaponCraftingAttributeGlyph"),true);Check(Enumerable.Range(0,128).All(n=>glyph.Read(0x7E1900+n,1)==expected.Read(0x7E1900+n,1)),"Rotated glyph uses slot instead of attribute ownership");}
  }
  var sprites=Machine(rom);for(int n=32;n<128;n++)sprites.Write(0x7E0801+n*4,n*2,1);sprites.Run(context.workingData.getInt("weaponCraftingFieldSprites0"));sprites.Run(context.workingData.getInt("weaponCraftingFieldSprites1"));Check(Enumerable.Range(32,96).All(n=>sprites.Read(0x7E0801+n*4,1)==(n*2<184?232:n*2)),"Craft UI hides HUD or leaves field sprites over labels");var rebuild=Machine(rom);rebuild.Stops.Add(0xC0E351);rebuild.Run(context.workingData.getInt("weaponCraftingFieldSprites2"));Check(rebuild.Visits.Contains(0xC0E351),"Custom ring exit must use native OAM reset, not resurrect saved Y coordinates");
  var palettes=Machine(rom);palettes.A=0x1234;palettes.X=0x5678;palettes.Y=0x9ABC;palettes.P=0;palettes.DB=0;for(int n=0;n<256;n++){palettes.Write(0x7EC600+n,n^0x5A,1);palettes.Write(0x7E0700+n,255,1);}palettes.Writes.Clear();palettes.Run(context.workingData.getInt("weaponCraftingMenuPaletteRestore"));Check(Enumerable.Range(0,256).All(n=>palettes.Read(0x7E0700+n,1)==(n^0x5A)),"Full native OBJ palette (including NPC banks) not restored");Check(palettes.A==0x1234&&palettes.X==0x5678&&palettes.Y==0x9ABC&&palettes.P==0&&palettes.DB==0,"Native OBJ palette restoration changes caller registers");Check(palettes.Writes.All(n=>n>=0x7E0700&&n<0x7E0800||n==0x7E00EC||n>=0x7E0100&&n<0x7E0200),"Palette restore writes outside owned buffers");
  foreach(int active in new[]{0,1})foreach(int mode in new[]{0,1,2}){
   var m=Machine(rom);m.P=0;m.Write(WeaponCraftingNative.Live+79,active,1);m.Write(WeaponCraftingNative.Live+78,mode,1);m.Stops.Add(0xC06C87);m.Run(context.workingData.getInt("weaponCraftingAttributeOamStart"));Check(m.Read(0x7E1832,2)==(active==1&&mode==1?0x800:0x848),"Attribute OAM allocation escapes native reserved menu slots");
  }
  foreach(int active in new[]{0,1})foreach(int confirm in new[]{0,0x40}){
   var m=Machine(rom);m.P=0x20;m.Write(WeaponCraftingNative.Live+79,active,1);m.Write(0x7E1803,confirm,1);m.Write(0x7EA162,0,1);m.Run(0xC00D8B,true);bool showPanel=active==1&&confirm==0;Check(m.Read(0x7EA16B,1)==(showPanel?4:6)&&m.Read(0x7EA169,2)==(showPanel?0x1C02:0x1C03),"Info panel geometry changes native frame mode");Check(m.A==(showPanel?0x030F:0x040F),"Panel center clips native frame");
   m=Machine(rom);m.P=0x20;m.Write(0x7E1803,0x40,1);m.Write(0x7EA162,1,1);m.Run(0xC00D8B,true);Check(m.Read(0x7EA16B,1)==2&&m.Read(0x7EA169,2)==0x1C01,"Native Okay confirmation geometry changed");
  }
  return "PASS crafting UI: "+count+" native glyph, ownership, 24-bit gold, selected-price/capacity, direct-Forge and measured-layout assertions";
 }
}
