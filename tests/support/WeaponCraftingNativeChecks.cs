using System;using System.Linq;using SoMRandomizer.processing.common;using SoMRandomizer.processing.openworld;using SoMRandomizer.processing.hacks.openworld;
public static class WeaponCraftingNativeChecks
{
 static int n;static void Check(bool b,string why){n++;if(!b)throw new Exception(why);}
 static SpellShuffleMachine Machine(byte[] rom){var copy=(byte[])rom.Clone();copy[0x36]=0x6B;var m=new SpellShuffleMachine(copy);m.EmulateMathHardware=true;m.InstructionLimit=300000;for(int w=0;w<8;w++)m.Write(0x7ECC54+w,5,1);m.Write(0x7ECC6A,60000,3);m.Write(WeaponCraftingNative.Selected,1,1);return m;}
 public static string Run(byte[] rom,RandoContext c,string seed)
 {
  var m=Machine(rom);int gold=60000;
  for(int rank=0;rank<=8;rank++)for(int attribute=0;attribute<5;attribute++){
   m=Machine(rom);m.Write(0x7ECC55,rank|0x80,1);var expected=new WeaponCraftingRules.State()[1];gold=60000;
   for(int point=0;point<6;point++){var result=expected.Add(attribute,rank,ref gold);m.Run(c.workingData.getInt("weaponCraftingAdd"+attribute));Check(m.Read(WeaponCraftingNative.Result,1)==(int)result,"Attribute native result rank="+rank+" point="+point);Check(m.Read(0x7ECC6A,3)==gold,"Attribute native GP");for(int a=0;a<5;a++)Check(m.Read(WeaponCraftingNative.Payload+6+a,1)==expected.Points(a),"Attribute payload");}
  }
  m=Machine(rom);m.Write(0x7ECC6A,499,3);m.Run(c.workingData.getInt("weaponCraftingAdd0"));Check(m.Read(WeaponCraftingNative.Result,1)==3&&m.Read(0x7ECC6A,3)==499&&m.Read(WeaponCraftingNative.Payload+6,1)==0,"Poor purchase partially committed");
  for(int slot=0;slot<3;slot++)foreach(byte element in Enumerable.Range(0x81,8).Select(i=>(byte)i)){
   m=Machine(rom);m.Write(0x7ECF00+WeaponCraftingRules.SeedFlag(element),2,1);m.Write(0x7EE000+slot*512,1,1);m.Write(0x7ECF4E,2,1);var entries=SpellAvailability.Entries(c).Where(e=>e.CharacterSlot==slot&&e.Element==element).ToArray();foreach(var e in entries)m.Write(0x7EE1C8+slot*512+SpellShuffleAssignments.getSpiritIndex(e.DestinationId),SpellAvailability.LearnedMask(c,slot,SpellShuffleAssignments.getSpiritIndex(e.DestinationId)),1);
   m.Run(c.workingData.getInt("weaponCraftingInfuse"+element.ToString("X2")));Check(m.Read(WeaponCraftingNative.Result,1)==(entries.Length==0?5:0),"Infusion joined surviving caster");Check(m.Read(0x7ECC6A,3)==(entries.Length==0?60000:55000),"Infusion GP");
   if(entries.Length>0){m.Run(c.workingData.getInt("weaponCraftingInfuse"+element.ToString("X2")));Check(m.Read(0x7ECC6A,3)==55000&&m.Read(WeaponCraftingNative.Result,1)==7,"Same infusion charged");}
  }
  m=Machine(rom);m.Run(c.workingData.getInt("weaponCraftingInfuse81"));Check(m.Read(WeaponCraftingNative.Result,1)==4&&m.Read(0x7ECC6A,3)==60000,"Unsealed seed purchase");
  Check(!c.workingData.hasSetting("weaponCraftingResetAttributes"),"Removed reset remains installed");
  uint tag=2166136261;foreach(char ch in seed)tag=unchecked((tag^ch)*16777619);
  for(int saveSlot=0;saveSlot<4;saveSlot++){
   m=Machine(rom);var state=new WeaponCraftingRules.State();gold=60000;state[saveSlot].Add(saveSlot,5,ref gold);state[saveSlot].Infuse((byte)(0x81+saveSlot),true,true,ref gold);byte[] payload=state.Payload();for(int i=0;i<48;i++)m.Write(WeaponCraftingNative.Payload+i,payload[i],1);int x=saveSlot*1024;m.X=x;m.A=0x4567;m.P=0;m.Write(WeaponCraftingNative.Slot,x,2);m.Write(0x3062B7+x,3,1);m.Write(0x3062B8+x,7,1);m.Run(c.workingData.getInt("weaponCraftingSave"));var expected=WeaponCraftingRules.Encode(state,WeaponCraftingRules.WorldFingerprint(0x4567,3,7),tag);
   for(int i=0;i<64;i++){Check(m.Read(0x3062D0+x+i,1)==expected[i],"Native encoded primary "+saveSlot+" byte "+i);Check(m.Read(0x3072D0+x+i,1)==expected[i],"Native backup");}
   for(int i=0;i<48;i++)m.Write(WeaponCraftingNative.Payload+i,255,1);m.X=x+1;m.P=0;m.Stops.Add(0xC00021);m.Run(c.workingData.getInt("weaponCraftingLoad"));for(int i=0;i<48;i++)Check(m.Read(WeaponCraftingNative.Payload+i,1)==payload[i],"Native slot load "+saveSlot+" byte "+i);
   m.Stops.Clear();m.X=x+1;m.P=0;m.Write(0x3062D0+x+4,255,1);m.Stops.Add(0xC00021);m.Run(c.workingData.getInt("weaponCraftingLoad"));for(int i=0;i<48;i++)Check(m.Read(WeaponCraftingNative.Payload+i,1)==0,"Corrupt native load inherits state");
  }
  foreach(int slot in new[]{0,512,1024}){m=Machine(rom);m.P=0x20;m.X=slot;m.Y=0x77;m.DP=0x300;m.Write(0x7E03BD,slot,2);m.Write(0x7EE1E8+slot,9+5,1);for(int a=0;a<5;a++){m.Write(WeaponCraftingNative.Payload+6+a,a==2?5:0,1);m.Write(0x7EE188+slot+a,20,1);}m.Run(c.workingData.getInt("weaponCraftingStats"),true);Check(m.Read(0x7EE18A+slot,1)==25&&m.Read(0x7EE188+slot,1)==20,"Native equipped stat");Check(m.Y==slot&&(m.A&65535)==20,"Native stat leaf actor/return-value ABI");m.Run(0xC04BBE,true);Check(m.X==slot,"Native cap actor owner");for(int a=0;a<5;a++)m.Write(0x7EE188+slot+a,98,1);m.Run(c.workingData.getInt("weaponCraftingStats"),true);m.Run(0xC04BBE,true);Check(m.Read(0x7EE18A+slot,1)==99,"Native attribute cap exceeded");}
  m=Machine(rom);m.P=0x20;m.Y=0;m.X=0x600;m.DP=0x300;m.Write(0x7EE1E3,9+5,1);m.Write(WeaponCraftingNative.Payload+11,0x81,1);m.Write(0x7EE7A1,1,1);m.Write(0x7E03D4,20,1);m.Run(c.workingData.getInt("weaponCraftingAffinity"));Check(m.Read(0x7E03D4,1)==30&&m.Read(0x7EE195,1)==0,"Permanent element damage/cleanup");m.Write(0x7EE195,4,1);m.Write(0x7EE7A1,4,1);m.Write(0x7E03D4,20,1);m.Run(c.workingData.getInt("weaponCraftingAffinity"));Check(m.Read(0x7E03D4,1)==30&&m.Read(0x7EE195,1)==4,"Temporary Saber overrides crafted affinity");
  m=Machine(rom);m.P=0x20;m.Run(c.workingData.getInt("weaponCraftingStatusText"));Check(m.Read(0x7EA22F,1)!=0,"Native status text empty");
  for(int weapon=0;weapon<8;weapon++)for(int field=0;field<12;field++){
   m=Machine(rom);m.Write(WeaponCraftingNative.Selected,weapon,1);m.Writes.Clear();m.Run(c.workingData.getInt("weaponCraftingInfo"+field));Check(m.Writes.Where(a=>a>=0x7EA22F&&a<0x7EA400).All(a=>a<=0x7EA23B),"Dynamic formatter exceeds native 12-character scratch ownership");int length=0;while(length<13&&m.Read(0x7EA22F+length,1)!=0){Check(m.Read(0x7EA22F+length,1)>=0x80,"Control code inside dynamic-name substitution");length++;}Check(length<=12,"Unterminated dynamic field");
  }
  m=Machine(rom);m.P=0x20;m.Write(0x7ECC55,0x81,1);m.Write(0x7E183E,0x55,2);m.Write(WeaponCraftingNative.Payload+6,1,1);m.Stops.Add(0xC07C28);m.Run(0xC07BEA);Check((m.Read(0x7ECC55,1)&63)==2&&m.Read(WeaponCraftingNative.Payload+6,1)==1,"Native forge loses weapon-owned craft state");
  m=Machine(rom);m.Run(c.workingData.getInt("weaponCraftingAdd0"));m.Write(WeaponCraftingNative.Selected,5,1);m.Run(c.workingData.getInt("weaponCraftingAdd1"));Check(m.Read(WeaponCraftingNative.Payload+6,1)==1&&m.Read(WeaponCraftingNative.Payload+31,1)==1&&m.Read(0x7ECC6A,3)==59000,"Weapon types share allocations/pricing");m.Write(WeaponCraftingNative.Selected,1,1);m.Run(c.workingData.getInt("weaponCraftingAdd2"));Check(m.Read(0x7ECC6A,3)==58000,"Mixed attributes do not use total weapon allocation price");
  for(int mode=0;mode<2;mode++){int amount=mode==0?245535:499;int point=m.Read(WeaponCraftingNative.Payload+6,1);m.Run(c.workingData.getInt("craftingDiagnosticFunds"+mode));Check(m.Read(0x7ECC6A,3)==amount&&m.Read(WeaponCraftingNative.Payload+6,1)==point,"Diagnostic funds mutate crafting");}
  // Every forged form must lose only the legacy elemental status payload.
  for(int form=0;form<72;form++){
   int at=0x101000+form*12;Check(rom[at+1]==0&&(rom[at+2]&3)==0,"Fixed attributes retained");
   Check(((rom[at+9]|rom[at+10]<<8)&0x6454)==0,"Legacy elemental status retained");
   m=Machine(rom);m.DP=0x300;m.DB=0x7E;m.P=0x20;m.X=0;m.Write(0x7E03C0,0xD00000+form*12,3);m.Stops.Add(0xC049EF);m.Run(0xC049E3,true);
   Check((m.Read(0x7EE199,2)&0x6454)==0,"Native equip reintroduced elemental status");
   foreach(byte element in Enumerable.Range(0x81,8).Select(e=>(byte)e)){
    m=Machine(rom);m.P=0x20;m.DP=0x300;m.Y=0;m.X=0x600;m.Write(0x7EE1E3,form,1);m.Write(WeaponCraftingNative.Payload+form/9*6+5,element,1);byte bit=WeaponCraftingRules.ElementBit(element);
    m.Write(0x7EE7A1,bit,1);m.Write(0x7E03D4,40,1);m.Run(c.workingData.getInt("weaponCraftingAffinity"));Check(m.Read(0x7E03D4,1)==60,"Crafted weakness damage all forms");
    m.Write(0x7EE7A1,(bit&0xAA)!=0?bit>>1:bit<<1,1);m.Write(0x7E03D4,40,1);m.Run(c.workingData.getInt("weaponCraftingAffinity"));Check(m.Read(0x7E03D4,1)==20,"Crafted resistance damage all forms");
    m.Write(WeaponCraftingNative.Payload+form/9*6+5,0,1);m.Write(0x7E03D4,40,1);m.Run(c.workingData.getInt("weaponCraftingAffinity"));Check(m.Read(0x7E03D4,1)==40,"Uninfused weapon retains element");
   }
  }
  for(byte e=0x81;e<=0x88;e++)for(int flag=0;flag<3;flag++){
   m=Machine(rom);for(int slot=0;slot<3;slot++){m.Write(0x7EE000+slot*512,1,1);for(int spirit=0;spirit<8;spirit++)m.Write(0x7EE1C8+slot*512+spirit,255,1);}m.Write(0x7ECF00+WeaponCraftingRules.SeedFlag(e),flag,1);m.Write(0x7ECF4E,2,1);m.Run(c.workingData.getInt("weaponCraftingEligible"+e.ToString("X2")));
   int expected=flag<2?4:SpellAvailability.Entries(c).Any(a=>a.Element==e)?0:5;Check((m.A&255)==expected,"Ring and transaction seed/spell eligibility disagree");
  }
  for(int mode=1;mode<=2;mode++){
   m=Machine(rom);m.Write(WeaponCraftingNative.Live+79,1,1);m.Write(WeaponCraftingNative.Live+78,mode,1);m.Stops.Add(0xD0D318);m.Run(c.workingData.getInt("weaponCraftingRingList"));
   int count=(m.Y-0x1880)/2;Check(count==(mode==1?6:0),"Native ring entry ownership or empty list");
   if(mode==1)for(int a=0;a<6;a++)Check(m.Read(0x7E18A0+a*2,2)==(a+1)*4,"Native attribute ring mapping");
   m=Machine(rom);m.Write(WeaponCraftingNative.Live+79,1,1);m.Write(WeaponCraftingNative.Live+78,mode,1);m.Write(0x7E000C,0x5A5A,2);m.Y=0x1880;m.Stops.Add(0xD0CFBA);m.Run(0xD0CF9C,true);
   Check(m.Y==0x1880+(mode==1?12:0)&&m.Read(m.Y,2)==65535,"Native caller ring terminator pointer ABI");Check(m.Read(0x7E000C,2)==0x5A5A,"Ring builder corrupts native low-memory scratch");
  }

  // Native expired-Saber equipment cleanup, followed by the real affinity consumer.
  m=Machine(rom);m.P=0x20;m.DP=0x300;m.X=0;m.Write(0x7E03C0,0xD00000,3);m.Write(0x7EE195,4,1);m.Write(0x7EE19D,0,1);m.Stops.Add(0xC049F1);m.Run(0xC049D2,true);Check(m.Read(0x7EE195,1)==0,"Native expired Saber cleanup failed");m.Stops.Clear();m.X=0x600;m.Y=0;m.P=0x20;m.Write(WeaponCraftingNative.Payload+5,0x81,1);m.Write(0x7EE1E3,0,1);m.Write(0x7EE7A1,1,1);m.Write(0x7E03D4,40,1);m.Run(c.workingData.getInt("weaponCraftingAffinity"));Check(m.Read(0x7E03D4,1)==60&&m.Read(0x7EE195,1)==0,"Crafted affinity not restored after native Saber expiration cleanup");
  for(int weapon=0;weapon<8;weapon++){
   m=Machine(rom);m.Write(WeaponCraftingNative.Live+79,1,1);m.Write(WeaponCraftingNative.Live+78,0,1);m.Write(0x7E180B,8,1);m.Write(0x7E180A,weapon,1);m.Stops.Add(0xC07B76);m.Run(c.workingData.getInt("weaponCraftingRingConfirm"),true);Check(m.Read(WeaponCraftingNative.Selected,1)==weapon,"Native weapon ring chooses wrong crafting owner");
  }
  m=Machine(rom);m.Write(0x7ECC54,255,1);m.Write(WeaponCraftingNative.Live+79,1,1);m.Write(WeaponCraftingNative.Live+78,0,1);m.Write(0x7E180B,7,1);m.Write(0x7E180A,1,1);m.Stops.Add(0xC07B76);m.Run(c.workingData.getInt("weaponCraftingRingConfirm"),true);Check(m.Read(WeaponCraftingNative.Selected,1)==2,"Unowned weapon shifts native ring crafting owner");
  return "PASS native crafting: "+n+" emitted transaction, codec, four-slot, backup, corrupt-load, equipped-stat and affinity assertions (native init/refresh are explicit boundaries)";
 }
}
