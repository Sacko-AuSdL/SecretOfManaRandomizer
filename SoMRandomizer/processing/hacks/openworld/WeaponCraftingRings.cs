using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;
using SoMRandomizer.processing.openworld;

namespace SoMRandomizer.processing.hacks.openworld
{
 public sealed partial class WeaponCraftingNative
 {
  const int RingMode=Live+78, RingActive=Live+79, RingChoice=Live+77;
  int ringInput,ringConfirm,ringPrepare;
  const int MenuPaletteBackup=0x306780; // unused slot-one padding, beyond native payload and crafting/music sidecars
  int menuPaletteSave,menuPaletteRestore,fieldSpriteSave,fieldSpriteHide,fieldSpriteRestore;
  const int MenuSpriteBackup=0x306B80; // unused slot-two padding; 96 transient Y coordinates
  int[] purchases,infoStreams;
  readonly Dictionary<byte,int> eligibility=new Dictionary<byte,int>();
  readonly string[] Attributes={"Strength","Agility","Constitution","Intelligence","Wisdom","Elemental Infusion"};
  readonly string[] Abbreviations={"STR","AGI","CON","INT","WIS"};

  int Eligibility(byte element)
  {
   var c=new Code();c.Push();
   c.L(0xAF,0x7ECF00+WeaponCraftingRules.SeedFlag(element));c.W(0x29,15);c.W(0xC9,2);c.If(0x90,"seed");
   var entries=SpellAvailability.Entries(ctx).Where(e=>e.Element==element).ToArray();
   for(int slot=0;slot<3;slot++){
    var row=entries.Where(e=>e.CharacterSlot==slot).ToArray();if(row.Length==0)continue;
    c.L(0xAF,0x7EE000+slot*512);c.W(0x29,255);c.If(0xF0,"caster"+slot);
    int index=0;
    foreach(var e in row){string skip="mana"+slot+"_"+(index++);
     if(e.RequiresManaMagicUnlock){c.L(0xAF,0x7ECF4E);c.W(0x29,15);c.W(0xC9,2);c.If(0x90,skip);}
     c.L(0xAF,0x7EE1C8+slot*512+SpellShuffleAssignments.getSpiritIndex(e.DestinationId));
     c.W(0x29,SpellShuffleAssignments.getLearnedMask(e.DestinationId));c.If(0xD0,"yes");
     if(e.RequiresManaMagicUnlock)c.Label(skip);
    }c.Label("caster"+slot);
   }
   c.W(0xA9,5);c.Jump("done");c.Label("seed");c.W(0xA9,4);c.Jump("done");c.Label("yes");c.W(0xA9,0);
   c.Label("done");c.B(0x83,5);c.Pop();c.B(0x6B);return Emit(c,"Eligible"+element.ToString("X2"));
  }

  // The native menu routines use short calls within C0/D0. These bridges put
  // a native RTL on their RTS return stack, without occupying either ROM bank.
  int ShortBridge(int address,int rtl){var c=new Code();c.W(0xF4,(rtl-1)&65535);c.L(0x5C,address);return Emit(c);}
  void ActiveGuard(Code c,bool customOnly=false)
  {
   c.Push();c.L(0xAF,RingActive);c.W(0x29,255);c.If(0xF0,"native");
   if(customOnly){c.L(0xAF,RingMode);c.W(0x29,255);c.If(0xF0,"native");}
  }
  void InstallRingHooks(byte[] original)
  {
   Require(0x2AB30,0xC2,0x30,0x5A);Require(0xE351,0x20,0x55,0xE3,0x6B);
   var palette=new Code();palette.Push();palette.W(0xA2,0);palette.Label("copy");palette.L(0xBF,0x7E0700);palette.L(0x9F,MenuPaletteBackup);palette.B(0xE8,0xE8);palette.W(0xE0,128);palette.If(0x90,"copy");palette.Pop();palette.B(0x6B);menuPaletteSave=Emit(palette,"MenuPaletteSave");
   // C1:F3F3 saves the complete native OBJ palette at C600. Restore it
   // through the matching native routine, including NPC banks 4..7.
   palette=new Code();palette.Push();palette.B(0x8B,0xE2,0x20,0xA9,0x7E,0x48,0xAB);palette.L(0x22,0xC2AB30);palette.B(0xE2,0x20,0xA9,4);palette.L(0x0F,0x7E00EC);palette.L(0x8F,0x7E00EC);palette.B(0xAB);palette.Pop();palette.B(0x6B);menuPaletteRestore=Emit(palette,"MenuPaletteRestore");
   for(int operation=0;operation<3;operation++){
    var f=new Code();f.Push();f.W(0xA2,128);f.W(0xA0,0);f.Label("sprite");f.B(0xE2,0x20);
    // Native OAM reset discards the menu copy; normal field rendering rebuilds it.
    if(operation==2){f.L(0x22,0xC0E351);f.Pop();f.B(0x6B);fieldSpriteRestore=Emit(f,"FieldSprites2");continue;}
    else{f.L(0xBF,0x7E0801);if(operation==0){f.B(0xDA,0xBB);f.L(0x9F,MenuSpriteBackup);f.B(0xFA);}else{f.B(0xC9,184);f.If(0xB0,"next");f.B(0xA9,0xE8);f.L(0x9F,0x7E0801);}}
    f.Label("next");f.B(0xC2,0x30,0xE8,0xE8,0xE8,0xE8,0xC8);f.W(0xE0,512);f.If(0x90,"sprite");f.Pop();f.B(0x6B);
    int address=Emit(f,"FieldSprites"+operation);if(operation==0)fieldSpriteSave=address;else if(operation==1)fieldSpriteHide=address;else fieldSpriteRestore=address;
   }
   ringPrepare=ShortBridge(0xC1F3F3,0xC1F412);ringInput=ShortBridge(0xC0695E,0xC00078);ringConfirm=ShortBridge(0xC07E30,0xC00078);
   if (!crystalPurchases)
   {
    foreach(byte e in Enumerable.Range(0x81,8).Select(n=>(byte)n))eligibility[e]=Eligibility(e);
    purchases=Enumerable.Range(0,5).Select(n=>Transaction(n)).Concat(Enumerable.Range(0x81,8).Select(n=>Transaction(-1,(byte)n))).ToArray();
    InstallPresentationHooks(original);
   }
   // Debounce only after C06696/C06AA5 initialize native input ownership.
   // Calling C0695E before that initialization reads stale $1836/menu state.
   Require(0x6675,0xE2,0x30,0xAD,0x12,0x18);var release=new Code();ActiveGuard(release);release.L(0xAF,RingActive);release.W(0x29,0x40);release.If(0xF0,"saved");release.L(0x22,fieldSpriteSave);release.B(0xE2,0x20);release.L(0xAF,RingActive);release.B(0x29,0xBF);release.L(0x8F,RingActive);release.B(0xC2,0x20);release.Label("saved");release.L(0x22,fieldSpriteHide);release.L(0xAF,RingActive);release.W(0x29,0x80);release.If(0xF0,"native");release.L(0xAF,0x7E1800);release.W(0x29,0xC000);release.If(0xF0,"released");release.Pop();release.L(0x5C,0xC0668C);release.Label("released");release.B(0xE2,0x20,0xA9,1);release.L(0x8F,RingActive);release.Label("native");if(crystalPurchases)release.L(0x22,crystalInlineInput);release.Pop();release.B(0xE2,0x30,0xAD,0x12,0x18);release.L(0x5C,0xC0667A);Hook(0x6675,Emit(release,"RingInputReady"),0x5C,5);
   if (crystalPurchases) { InstallCrystalWeaponPicker(); return; }
   // Keep the accepted native Watts weapon list/icons/rank decoding. Confirmation
   // selects a crafting owner instead of running the native upgrade transaction.
   Require(0x7AB5,0x22,0x08,0xCF,0xD0);
   var c=new Code();ActiveGuard(c);c.L(0x22,0xC06BE2);c.B(0xC2,0x30);c.W(0x29,255);c.B(0x0A,0xAA);
   c.L(0xAF,RingMode);c.W(0x29,255);c.If(0xF0,"weapon");
   c.L(0xAF,0x7E1835);c.W(0x29,255);c.B(0x0A,0xAA);c.L(0xBF,0x7E18A0);c.W(0x29,255);c.B(0x4A,0x4A,0x3A,0xE2,0x20);c.L(0x8F,RingChoice);
   c.L(0xAF,RingMode);c.B(0xC9,1);c.If(0xD0,"purchase");c.L(0xAF,RingChoice);c.B(0xC9,5);c.If(0xF0,"close");
   c.Label("purchase");c.L(0x22,0xD0CF08);c.B(0xE2,0x20,0xA9,0x40,0x0C,0x04,0x18);c.L(0x22,ringConfirm);c.If(0xD0,"back");
   // Native event transactions normally run with DB=7E; keep that same ABI
   // while the native ring owns DB=00. The accepted kernels are unchanged.
   c.B(0x8B,0xE2,0x20,0xA9,0x7E,0x48,0xAB);c.L(0xAF,RingMode);c.B(0xC9,2);c.If(0xF0,"infusion");
   for(int n=0;n<5;n++){c.L(0xAF,RingChoice);c.B(0xC9,n);c.If(0xD0,"p"+n);c.L(0x22,purchases[n]);c.Jump("ran");c.Label("p"+n);}c.Jump("ran");
   c.Label("infusion");for(int n=0;n<8;n++){c.L(0xAF,RingChoice);c.B(0xC9,n);c.If(0xD0,"i"+n);c.L(0x22,purchases[n+5]);c.Jump("ran");c.Label("i"+n);}
   c.Label("ran");c.B(0xAB,0xE2,0x20);c.L(0xAF,Result);c.If(0xD0,"back");c.L(0xAF,RingMode);c.B(0xC9,1);c.If(0xD0,"infused");c.L(0xAF,RingChoice);c.L(0x8F,Detail);c.B(0xA9,14);c.L(0x8F,RingChoice);c.Jump("close");c.Label("infused");c.B(0xA9,5);c.L(0x8F,Detail);c.B(0xA9,14);c.L(0x8F,RingChoice);c.Jump("close");
   c.Label("back");c.Pop();c.L(0x5C,0xC07B0C);
   c.Label("weapon");c.L(0x22,0xC07C4C);c.B(0xC2,0x20);c.L(0xAF,0x7E1843);c.W(0x29,255);c.L(0x8F,Selected);c.W(0xA9,0);c.L(0x8F,Detail);
   c.B(0xE2,0x20,0xA9,0);c.L(0x8F,RingChoice);
   c.Label("close");c.Pop();c.L(0x5C,0xC07B76);
   c.Label("native");c.Pop();c.L(0x22,0xD0CF08);c.L(0x5C,0xC07AB9);Hook(0x7AB5,Emit(c,"RingConfirm"),0x5C);

   // A scoped list producer in the existing native ring. Each entry retains its
   // native icon word; low count bytes carry a private choice key, never inventory.
   Require(0x10CFC1,0xE2,0x20,0xAD,0x47,0x18);
   c=new Code();ActiveGuard(c,true);c.W(0xA9,0);for(int i=0;i<32;i+=2)c.L(0x8F,0x7E18A0+i);
   c.L(0x8F,0x7E182E);c.B(0xE2,0x20);c.L(0x8F,0x7E1846);c.W(0xA0,0);
   c.L(0xAF,RingMode);c.B(0xC9,1);c.If(0xD0,"elements");c.B(0xC2,0x20);
   // Glove, boots, armor, walnut, medical herb and a native spirit icon.
   int[] iconWords={NativeIcon(original,3,0),NativeIcon(original,6,1),NativeIcon(original,5,1),NativeIcon(original,0,4),NativeIcon(original,0,3),NativeIcon(original,1,7)};
   for(int start=0;start<6;start++){c.L(0xAF,Detail);c.W(0x29,255);c.W(0xC9,start);c.If(0xD0,"start"+start);for(int i=0;i<6;i++){int entry=(start+i)%6;RingEntry(c,iconWords[entry],entry+1);}c.Jump("end");c.Label("start"+start);}for(int i=0;i<6;i++)RingEntry(c,iconWords[i],i+1);c.Jump("end");
   c.Label("elements");
   for(int n=0;n<8;n++){
    c.L(0x22,eligibility[(byte)(0x81+n)]);c.B(0xC2,0x20);c.W(0x29,255);c.W(0xC9,0);c.If(0xD0,"skip"+n);
    RingEntry(c,NativeIcon(original,1,Enumerable.Range(0,8).First(i=>SpellShuffleAssignments.getSpiritFamilyByIndex(i)==0x81+n)),n+1);c.Label("skip"+n);
   }
   c.Label("end");c.B(0xC2,0x20);c.B(0x98,0x18);c.W(0x69,0x1880);c.B(0x83,1);c.Pop();c.L(0x5C,0xD0D318);
   c.Label("native");c.Pop();c.B(0xE2,0x20,0xAD,0x47,0x18);c.L(0x5C,0xD0CFC6);
   Hook(0x10CFC1,Emit(c,"RingList"),0x5C,5);

   // Native label and quantity formatting must not interpret private entries as
   // inventory/spells or show forge prices. No other ring is changed.
   Require(0x10D3F0,0xE2,0x20,0xAD,0x03,0x18);
   c=new Code();ActiveGuard(c,true);c.W(0xA9,0);for(int i=0;i<22;i+=2)c.L(0x8F,0x7E19D2+i);
   c.L(0xAF,0x7E180A);c.W(0x29,255);c.B(0x0A,0xAA);c.L(0xBF,0x7E18A0);c.W(0x29,255);c.B(0x4A,0x4A,0x3A);c.L(0x8F,Scratch);
   c.L(0xAF,RingMode);c.W(0x29,255);c.W(0xC9,1);c.If(0xD0,"spirits");
   for(int n=0;n<6;n++){c.L(0xAF,Scratch);c.W(0xC9,n);c.If(0xD0,"a"+n);c.W(0xA2,0);c.B(0xE2,0x20);Text(c,Attributes[n],0x7E19D2);c.Jump("end");c.Label("a"+n);}
   c.Jump("end");c.Label("spirits");
   for(int n=0;n<8;n++){c.L(0xAF,Scratch);c.W(0xC9,n);c.If(0xD0,"e"+n);c.W(0xA2,0);c.B(0xE2,0x20);Text(c,SomVanillaValues.elementOrbByteToName((byte)(0x81+n),true),0x7E19D2);c.Jump("end");c.Label("e"+n);}
   c.Label("end");c.Pop();c.L(0x5C,0xD0D318);c.Label("native");c.Pop();c.B(0xE2,0x20,0xAD,0x03,0x18);c.L(0x5C,0xD0D3F5);Hook(0x10D3F0,Emit(c,"RingLabel"),0x5C,5);
   Require(0x10D5F3,0xE2,0x30,0xAD,0x47,0x18);
   c=new Code();ActiveGuard(c);c.L(0x22,PrepareInfo());c.Pop();c.L(0x5C,0xD0D318);c.Label("native");c.Pop();c.B(0xE2,0x30,0xAD,0x47,0x18);c.L(0x5C,0xD0D5F8);Hook(0x10D5F3,Emit(c,"RingDetails"),0x5C,5);
  }
  static int NativeIcon(byte[] r,int category,int index){int p=r[0x18FD60+category*2]|r[0x18FD61+category*2]<<8;int at=0x18FD60+p+index*2;return r[at]|r[at+1]<<8;}
  void RingEntry(Code c,int icon,int key){c.B(0xC2,0x20);c.W(0xA9,icon);c.B(0x99,0x80,0x18);c.W(0xA9,key<<2);c.B(0x99,0xA0,0x18,0xC8,0xC8);}
  int OpenRing(int mode)
  {
   var c=new Code();c.Push();if(mode==0)c.L(0x22,menuPaletteSave);c.Label("open");
   if(!crystalPurchases && mode==2){foreach(byte element in Enumerable.Range(0x81,8).Select(n=>(byte)n)){c.L(0x22,eligibility[element]);c.B(0xC2,0x20);c.W(0x29,255);c.W(0xC9,0);c.If(0xF0,"available");}c.B(0xE2,0x20,0xA9,15);c.L(0x8F,0x7ECF0F);c.Pop();c.B(0x6B);c.Label("available");}
   c.L(0x22,ringPrepare);c.B(0xE2,0x20,0xA9,255);c.L(0x8F,RingChoice);c.B(0xA9,mode);c.L(0x8F,RingMode);if(crystalPurchases)Zero(c,CrystalPending,8);c.B(0xA9,0xC1);c.L(0x8F,RingActive);
   c.B(0xC2,0x30);c.L(0xAF,0x7E003A);c.B(0xAA);c.L(0xAF,0x7E0099);c.W(0x29,255);c.W(0xA0,254);c.L(0x22,0xC0004E);
   c.L(0x22,menuPaletteRestore);c.L(0x22,fieldSpriteRestore);c.B(0xE2,0x20,0xA9,0);c.L(0x8F,RingActive);c.L(0xAF,RingChoice);if(!crystalPurchases && mode==1){c.B(0xC9,14);c.If(0xF0,"open");}c.B(0xC9,255);c.If(0xD0,"chosen");c.B(0xA9,15);c.Label("chosen");c.L(0x8F,0x7ECF0F);c.Pop();c.B(0x6B);return Emit(c,"OpenRing"+mode);
  }
  void InstallRingWorkshop(byte[] original)
  {
   int[] fields=Enumerable.Range(0,16).Select(n=>ctx.eventHackMgr.registerNewEvent("crafting field "+n,FieldText(n)-0xC00000)).ToArray();
   infoStreams=BuildInfoStreams(fields);InstallRingHooks(original);
   var free=new Queue<int>(Enumerable.Range(0x600,0x1C0).Where(i=>!ctx.replacementEvents.ContainsKey(i)&&VanillaEventUtil.getVanillaEvent(original,i).SequenceEqual(new byte[]{0})));
   Func<int> next=()=>{if(free.Count==0)throw new InvalidOperationException("Crafting event capacity");int id=free.Dequeue();ctx.replacementEvents[id]=new List<byte>{0};return id;};
   int forge=next(),leave=next(),weapons=next(),attributes=next(),elements=next();
   var nativeForge=new EventScript();nativeForge.Add(EventCommandEnum.OPEN_GP.Value,0x5F,EventCommandEnum.WEAPON_UPGRADE_MENU.Value,EventCommandEnum.CLOSE_GP.Value);nativeForge.Jump(0x1B7);nativeForge.End();ctx.replacementEvents[forge]=nativeForge;
   var root=new EventScript();root.AddDialogueBoxWithChoices("Watts: Weapon Workshop\n",new byte[]{2,11,21},new[]{"Forge","Craft","Leave"},new[]{EventScript.GetJumpCmd(forge),EventScript.GetJumpCmd(weapons),EventScript.GetJumpCmd(leave)},EventScript.GetJumpCmd(leave));root.End();ctx.replacementEvents[0x1B7]=root;
   var exit=new EventScript();exit.Add(EventCommandEnum.CLOSE_GP.Value);exit.End();ctx.replacementEvents[leave]=exit;
   var north=new EventScript();north.Jsr(0x480);north.Jump(0x1B7);north.End();ctx.replacementEvents[0x378]=north;
   for(int mode=0;mode<3;mode++){
    var e=new EventScript();int cmd=ctx.eventHackMgr.registerNewEvent("crafting ring "+mode,OpenRing(mode)-0xC00000,false);e.Add(0x57,(byte)cmd);
    e.Logic(0x0F,15,15,EventScript.GetJumpCmd(mode==0?0x1B7:mode==1?weapons:attributes));
    if(mode==0)e.Jump(attributes);else{e.Logic(0x0F,14,14,EventScript.GetJumpCmd(mode==2?attributes:weapons));if(mode==1)e.Logic(0x0F,5,5,EventScript.GetJumpCmd(elements));}
    e.Jump(mode==2?attributes:weapons);e.End();ctx.replacementEvents[new[]{weapons,attributes,elements}[mode]]=e;
   }
   ctx.workingData.setInt(Prefix+"WattsEvent",0x1B7);ctx.workingData.setIntArray(Prefix+"Events",new[]{forge,leave,weapons,attributes,elements});
  }
 }
}
