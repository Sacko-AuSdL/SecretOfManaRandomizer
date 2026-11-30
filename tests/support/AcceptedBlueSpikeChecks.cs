using System;
using System.Linq;
using System.Reflection;
using SoMRandomizer.processing.common;

public static class AcceptedBlueSpikeChecks
{
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 public static string Run(byte[] original,byte[] rom,SpellShuffleTestGenerator g,byte[] reference,SpellShuffleTestGenerator control,int map,byte[] accepted)
 {
  var c=g.LastContext;var binding=c.bossEncounters.Bindings.Single(b=>b.DestinationMap==map);
  Check(binding.SelectedEncounter==0x6B&&binding.PhysicalMap==map&&binding.Execution==BossExecutionKind.Direct&&!c.generatedMaps.ContainsKey(map),"Not production direct Blue Spike");
  var a=VanillaMapUtil.getObjects(rom,map)[0];var prior=VanillaMapUtil.getObjects(reference,map)[0];var tested=VanillaMapUtil.getObjects(accepted,map)[0];
  Check(a.ToString()==tested.ToString(),"Accepted manual actor differs");
  int[] xs=NativeArenaLandings.X(0x6B),ys=NativeArenaLandings.Y(0x6B);
  foreach(int at in xs.Concat(ys))Check(rom.Skip(at).Take(2).SequenceEqual(accepted.Skip(at).Take(2)),"Accepted landing changed");
  foreach(int start in new[]{1,6,11})foreach(int at in xs){var m=new SpellShuffleMachine(rom){P=0,DP=0x200,DB=0x7E,Y=start};m.Write(0x7E0287,0xE600,2);m.Write(0x7E0230,at-3+0xC00000,3);m.Run(0xC23922,true);Check(m.Y==start+4,"Native cat setter cursor changed");}
  int header=VanillaMapUtil.getObjectOffset(rom,map);Check(rom.Skip(header).Take(8).SequenceEqual(reference.Skip(VanillaMapUtil.getObjectOffset(reference,map)).Take(8)),"Native header changed");
  Check(VanillaMapUtil.makeMapPieceReference(VanillaMapUtil.getMapPieceReference(rom,map)).SequenceEqual(VanillaMapUtil.makeMapPieceReference(VanillaMapUtil.getMapPieceReference(reference,map))),"Native scenery changed");
  foreach(int table in new[]{0x84000,0x85000,0x87000})Check(rom.Skip(table+map*2).Take(4).SequenceEqual(reference.Skip(table+map*2).Take(4)),"Allocation changed");
  foreach(int p in Enumerable.Range(0x20000,0x10000))if(!xs.Concat(ys).Concat(NativeArenaLandings.X(0x5B)).Concat(NativeArenaLandings.Y(0x5B)).Any(x=>p==x||p==x+1))Check(rom[p]==reference[p],"Accepted native AI/hitboxes differ at "+p.ToString("X6"));
  Check(c.workingData.hasSetting(BossEntryDelay.GateRoutine)&&c.workingData.get("BossEntryDelayMaps").Split(',').Contains(map.ToString()),"Accepted startup group delay missing");
  foreach(int ev in map==277?new[]{0x230,0x232,0x233,0x581}:new[]{0x4E4,0x4E5,0x6BB})if(c.replacementEvents.ContainsKey(ev))Check(c.replacementEvents[ev].SequenceEqual(control.LastContext.replacementEvents[ev]),"Location event changed");
  foreach(var bytes in new[]{rom,reference}){
   var m=new SystematicBossStageBChecks.Machine(bytes);m.Flags[0xA0]=0;m.Flags[0x3F]=4;m.Door(map==277?0x144:0x304);if(map==277)m.Run(0x232);
   m.Run(a.getEvent());Check(m.Flags[map==277?0xA0:0x3F]==(map==277?1:6),"Completion not location-owned");int orbs=m.Orbs,items=m.Items.Count;
   var reload=m.Reload(map==277?0x146:0x38);Check(reload.Flags.SequenceEqual(m.Flags),"Saved clear flag lost");
   if(map==277){reload.Door(0x147);reload.Run(0x232);}else reload.Run(0x6BA);
   Check(reload.Orbs==orbs&&reload.Items.Count==items,"Cleared return duplicates prizes");
  }
  var cap=(ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,new object[]{rom,map,0});var cpu=cap.Cpu;var bg=cap.Vram.Take(0xC000).ToArray();cpu.P=0;cpu.DB=0x7E;cpu.DP=0x200;cpu.S=0x1FF;cpu.A=12;cpu.Run(0xC224C3,true);Check(bg.SequenceEqual(cap.Vram.Take(0xC000)),"Native OBJ resource overwrites scenery");
  return "PASS accepted Blue Spike/map"+map+": exact manual actor/landings/AI, native resources, group entry delay, production event/reward/exit/reentry/save equivalence.";
 }
}
