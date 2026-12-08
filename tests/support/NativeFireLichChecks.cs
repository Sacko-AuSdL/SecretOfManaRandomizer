using System;using System.Linq;using System.Reflection;using SoMRandomizer.processing.common;
public static class NativeFireLichChecks {
 static void Check(bool yes,string s){if(!yes)throw new Exception(s);}
 public static string Run(byte[] o,byte[] r,NativeBg2FortressGenerator g,byte[] control,SpellShuffleTestGenerator cg){
  string result=NativeBg2FortressGenerator.Verify(o,r,g,control,cg,495,0x79);
  Check(BossEncounterRegistry.GetRandomPool(VanillaBossMaps.FIREGIGAS).Contains((byte)0x79),"Lich not admitted in production");
  foreach(byte boss in new byte[]{0x73,0x75,0x77,0x6E})Check(!BossEncounterRegistry.GetRandomPool(VanillaBossMaps.FIREGIGAS).Contains(boss),"Pending representative acceptance bypassed");
  typeof(NativeBg2AdmissionChecks).GetMethod("Fade",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{o,r,495});
  SystematicBossStageBChecks.Machine expected=null;
  foreach(var rom in new[]{control,r}){
   var m=new SystematicBossStageBChecks.Machine(rom);m.Map=495;m.Flags[0x18]=5;m.Run(0x237);
   Check(m.Flags[0x18]==6&&m.Map==314,"Native Gnome completion/return changed");
   int orbs=m.Orbs;var saved=m.Reload(0x14B);
   Check(VanillaMapUtil.getObjects(rom,495).All(a=>saved.Flags[a.getEventVisFlag()]>a.getEventVisMaximum()),"Cleared Fire actor respawned");
   Check(saved.Flags[0x18]==6&&saved.Orbs==orbs,"Saved destination completion lost");
   if(expected==null)expected=m;else Check(m.Flags.SequenceEqual(expected.Flags)&&m.Items.SequenceEqual(expected.Items)&&m.Orbs==expected.Orbs&&m.PrizeWrites==expected.PrizeWrites&&m.Doors.SequenceEqual(expected.Doors),"Location reward ownership changed");
  }
  return result+"; accepted native Lich fade cadence/register restoration; Fire fight5/clear6, native rewards/return314 and cleared continuation.";
 }
}
