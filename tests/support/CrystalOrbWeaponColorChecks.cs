using System;using System.Linq;using System.Collections.Generic;
using SoMRandomizer.processing.common;using SoMRandomizer.processing.hacks.openworld;
public static class CrystalOrbWeaponColorChecks
{
 static int checks;static void Check(bool value,string why){checks++;if(!value)throw new Exception(why);}
 public static void Run(byte[] rom,RandoContext c)
 {
  var reqs=CrystalOrbRequirements.getResolvedRequirements(c);int table=c.workingData.getInt(CrystalOrbWeaponColors.OrbTable),rooms=c.workingData.getInt(CrystalOrbWeaponColors.RoomTable);
  var ramps=new HashSet<string>();for(int weapon=0;weapon<8;weapon++){var vals=Enumerable.Range(0,5).Select(n=>CrystalOrbWeaponColors.Color(weapon,n)).ToArray();Check(vals.All(n=>n<32768),"Non-SNES colour");Check(ramps.Add(string.Join(",",vals)),"Duplicate weapon ramp");for(int n=0;n<15;n++){int at=0x81000+0x55*30+n*2;int expected=CrystalOrbWeaponColors.Tint((ushort)(rom[at]|rom[at+1]<<8),weapon);Check((rom[table+weapon*30+n*2]|rom[table+weapon*30+n*2+1]<<8)==expected,"Wrong source tint");}}
  // Execute the actual full sprite palette loader, including the native source
  // multiply, actor save, BOTH live/restore-copy writes, and subsequent rotation.
  foreach(int map in reqs.Keys.Concat(new[]{92}).Distinct())foreach(int actor in new[]{0,0x200,0x400,0x600,0x800,0x1600})foreach(int dest in new[]{0x22,0x82,0xA2})foreach(int species in new[]{0x54,0x55,0x56}){
   var m=new SpellShuffleMachine(rom){X=actor,Y=0x456,P=0x20,DB=0x7E,A=0x55,EmulateMathHardware=true};m.Write(0x7E00DC,map,2);m.Write(0x7EE180+actor,species,1);m.Write(0x7EE0F8+actor,dest,2);m.Writes.Clear();m.Run(0xC1E022,true);
   Check(m.X==actor&&m.Y==0x456,"Native sprite loader indices");
   for(int n=0;n<15;n++){int native=rom[0x81000+species*30+n*2]|rom[0x81001+species*30+n*2]<<8;int expected=reqs.ContainsKey(map)&&reqs[map].Type==CrystalOrbRequirementType.SpecificWeapon&&actor>=0x600&&species==0x55?CrystalOrbWeaponColors.Tint((ushort)native,reqs[map].Value):native;Check(m.Read(0x7E0700+dest+n*2,2)==expected,"Wrong visible Orb colour map="+map+" species="+species);Check(m.Read(0x7EDF00+dest+n*2,2)==expected,"Restore copy differs");}
   Check(!m.Writes.Any(a=>a>=0x7E0700&&a<0x7E0800&&(a<0x7E0700+dest||a>=0x7E071E+dest)),"Shared OBJ colour escaped fifteen-entry owner");
  }
  // Actual existing melee/projectile hooks on the final serialized ROM: all
  // eight correct weapons queue a pass; wrong families cannot queue one. The
  // accepted one-shot command still owns the original checker flag/event.
  foreach(int map in new[]{420,421,422,423,424,425,426,291})foreach(int player in new[]{0,0x200,0x400})foreach(bool correct in new[]{false,true}){
   var req=reqs[map];int weapon=req.Value;var m=new SpellShuffleMachine(rom){X=player,P=0,DB=0x7E};m.Write(0x7E00DC,map,2);m.Write(0x7EE02C+player,1,1);m.Write(0x7EE1E8+player,(correct?weapon:(weapon+1)%5)*9+6,1);m.Write(0x7EE000+0x600,1,1);m.Write(0x7EE1E7+0x600,0x55,1);m.Write(0x7EE002+0x600,244,2);m.Write(0x7EE004+0x600,132,2);
   if(weapon<5){m.Write(6,0x7F0000,3);m.Write(0x7F0000,255,2);m.Run(c.workingData.getInt(CrystalOrbWeaponBreaking.ROUTINE_OFFSET_HIROM));}
   else{m.Y=player/8;int family=correct?weapon:(weapon==5?7:5);m.Write(0x7ED000+m.Y,family==5?1:family==6?3:2,1);m.Write(0x7ED002+m.Y,244,2);m.Write(0x7ED004+m.Y,132,2);m.Run(c.workingData.getInt(CrystalOrbWeaponBreaking.RANGED_PROJECTILE_ROUTINE_OFFSET_HIROM));}
   Check(m.Read(CustomRamOffsets.CRYSTAL_ORB_PENDING_STATE,1)==(correct?1:0),"Final native weapon acceptance/rejection map="+map+" weapon="+weapon);
   m.Write(CustomRamOffsets.CRYSTAL_ORB_PENDING_STATE,correct?2:0,1);m.Write(CustomRamOffsets.CRYSTAL_ORB_PENDING_TARGET_16BIT,0x600,2);m.Write(CustomRamOffsets.CRYSTAL_ORB_PENDING_MAP_16BIT,map,2);m.Write(0x7E00D4,0x600,2);int flag=c.replacementEvents[req.OrbEvent][1];m.Run(c.workingData.getInt(CrystalOrbWeaponBreaking.PHYSICAL_PASS_COMMAND_OFFSET_HIROM));Check(m.Read(0x7ECF00+flag,1)==(correct?2:0),"Original event checker ownership");Check(m.Read(CustomRamOffsets.CRYSTAL_ORB_PENDING_STATE,1)==0,"One-shot pass not consumed");
  }
  // The actual per-word map palette loader preserves native indexing and flags
  // across all seven BG banks, excluding transparent entry gaps added by vanilla.
  foreach(int map in new[]{420,421,422,423,424,425,426,291}){int h=VanillaMapUtil.getObjectOffset(rom,map),baseIndex=rom[h+1]&127;Check((rom[h+1]&128)==0,"Weapon room animation overwrites tint");for(int n=0;n<210;n+=2){var m=new SpellShuffleMachine(rom){X=baseIndex*210+n,Y=0x22,P=0x41,DB=0};m.Write(0x7E00DC,map,2);m.Run(c.workingData.getInt(CrystalOrbWeaponColors.RoomHook));int expected=rom[rooms+reqs[map].Value*210+n]|rom[rooms+reqs[map].Value*210+n+1]<<8;Check(m.A==expected&&m.X==baseIndex*210+n&&m.Y==0x22&&(m.P&0x41)==0x41,"Room loader contract");}}
  // No production activation; feature Off / no weapon routes changes zero bytes,
  // no pointers, no events, no allocation and no RNG draws.
  var raw=(byte[])rom.Clone();var off=new RandoContext{workingOffset=0x200000};Check(!CrystalOrbWeaponColors.Install(raw,off)&&raw.SequenceEqual(rom)&&off.workingOffset==0x200000,"Gate Off modified ROM");off.workingData.setBool(CrystalOrbWeaponColors.Gate,true);Check(!CrystalOrbWeaponColors.Install(raw,off)&&raw.SequenceEqual(rom),"No-weapons changed native rendering");
  Console.WriteLine("PASS weapon Orb/room native instruction checks: "+checks+" assertions; fifteen-entry ownership; player/NPC/native fallbacks; gate Off exact");
 }
}
