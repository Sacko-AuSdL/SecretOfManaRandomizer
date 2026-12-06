using System;using System.Linq;using SoMRandomizer.processing;using SoMRandomizer.processing.common;using SoMRandomizer.config.settings;
public static class NativeTripleCapacityChecks{
 static void Check(bool b,string why){if(!b)throw new Exception(why);}
 static int Long(byte[] r,int at){return r[at]|r[at+1]<<8|r[at+2]<<16;}
 public static string Run(byte[] o,byte[] r,SpellShuffleTestGenerator g){
  var c=g.LastContext;int[] maps=NativeTrioPlacements.Maps(c,0x80);Check(maps.Length==2&&maps[1]==489&&(NativeTrioPlacements.ExtendedMaps.Contains(maps[0])||NativeTrioPlacements.MultiRecordMaps.Contains(maps[0])||maps[0]==72),"Owner ordering/capacity");
  foreach(int map in maps){var d=NativeTrioPlacements.Destination(map);var records=VanillaMapUtil.getObjects(r,map);var actors=NativeTrioPlacements.RecordIndices(map).Select(i=>records[i]).ToArray();Check(actors.Length==3&&actors.All(a=>a.getSpecies()==0x71&&a.getEvent()==0&&a.getEventVisFlag()==d.Flag),"Unexpected counter callback/actor");Check(c.bossEncounters.Bindings.Single(b=>b.DestinationMap==map).EncounterCompletionEvent==NativeTrioPlacements.Completion(c,map),"Wrong registry completion");Check(!c.generatedMaps.ContainsKey(map)&&d.Doors.All(door=>!c.replacementDoors.ContainsKey(door)),"Redirected native owner");}
  int tick=Long(r,0xB6A5),cases=0;
  foreach(int map in maps.Concat(new[]{260}))foreach(int mask in Enumerable.Range(0,8))foreach(int forms in Enumerable.Range(0,8))foreach(int hp in new[]{0,100})foreach(int owner in new[]{0,1}){
   var m=new SpellShuffleMachine(r){P=0x30,DB=0x7E};m.Write(0x7E00DC,map,2);foreach(int owned in maps){var d=NativeTrioPlacements.Destination(owned);m.Write(0x7ECF00+d.Flag,owned==72?4:d.Completed-1,1);}m.Write(0x7ECFE3,255,1);
   for(int i=0;i<3;i++){m.Write(0x7EE7E7+i*512,(forms&(1<<i))!=0?0x7A:0x71,1);m.Write(0x7EE791+i*512,(mask&(1<<i))!=0?128:0,1);m.Write(0x7EE000+i*512,1,1);m.Write(0x7EE182+i*512,hp,2);m.Write(0x7EE02C+i*512,i==1?owner:0,1);}
   m.Stops.Add(0xC1E76D);m.Run(tick);bool dispatch=maps.Contains(map)&&mask==7&&hp>0&&owner==1;
   Check(m.Visits.Contains(0xC1E76D)==dispatch,"Premature/wrong group dispatch map="+map+" mask="+mask+" forms="+forms);
   if(dispatch)Check(m.A==NativeTrioPlacements.Completion(c,map)&&m.Read(0x7E00D4,2)==0x200,"Wrong owned event/controller");Check(m.Read(0x7ECFE3,1)==255,"Shared E3 touched");cases++;
  }
  foreach(bool reverse in new[]{false,true}){
   var e=new SystematicBossStageBChecks.Machine(r);foreach(int owned in maps){var d=NativeTrioPlacements.Destination(owned);e.Flags[d.Flag]=(byte)(owned==72?4:d.Completed-1);}e.Flags[0xE3]=7;
   foreach(int map in reverse?maps.Reverse():maps){var d=NativeTrioPlacements.Destination(map);int ev=NativeTrioPlacements.Completion(c,map);e.Map=map;e.Run(ev);Check(e.Flags[d.Flag]>=d.Completed&&e.Flags[0xE3]==7,"Wrong location completion/shared counter");int orbs=e.Orbs,writes=e.PrizeWrites,attributes=e.Attributes.Count;var flags=(byte[])e.Flags.Clone();e.Run(ev);Check(e.Orbs==orbs&&e.PrizeWrites==writes&&e.Attributes.Count==attributes&&e.Flags.SequenceEqual(flags),"Duplicate rewards");e=e.Reload(d.Doors[0]);e.Run(ev);Check(e.Orbs==orbs&&e.PrizeWrites==writes&&e.Attributes.Count==attributes&&e.Flags.SequenceEqual(flags),"Reload duplicated reward");Check(NativeTrioPlacements.RecordIndices(map).Select(i=>VanillaMapUtil.getObjects(r,map)[i]).All(a=>e.Flags[a.getEventVisFlag()]>a.getEventVisMaximum()),"Reload respawn");}
   Check(maps.All(map=>e.Flags[NativeTrioPlacements.Destination(map).Flag]>=NativeTrioPlacements.Destination(map).Completed),"Second fight overwrote first");
  }
  // Callback zero survives native 71->7A transformation; completion is exclusively the idle group owner.
  var transform=new SpellShuffleMachine(r){P=0,DP=0x200,DB=0x7E};transform.Write(0x7E0287,0xE600,2);transform.Write(0x7EE672,0,2);transform.Stops.Add(0xC055EC);transform.Run(0xC26292,true);Check(transform.A==0x7A&&transform.Read(0x7EE672,2)==0,"Transformation callback ownership");
  return "PASS "+cases+" dispatcher cases; separate terminal-death groups/events (71/7A), live transformations never count; controlled living owner; partial deaths/wipe/unknown map suppressed; both reward orders, exact-once flags, native cleared SRAM reload, no E3 dependency.";
 }
}
