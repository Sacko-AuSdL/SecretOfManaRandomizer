using System;using System.Linq;using SoMRandomizer.processing.common.structure;
namespace SoMRandomizer.processing.common {
// Own-species accepted combat overlays; location events, flags and doors stay owned
// by the destination. The three admissions are separate from donor conversions.
public static class NativeReptilePlacements {
 public static bool Admits(int map,byte boss){return boss==0x5C&&(map==166||map==232||map==246);}
 public static bool Has(RandoContext c,int map){return c!=null&&c.bossEncounters!=null&&c.bossEncounters.Bindings.Any(b=>b.DestinationMap==map&&b.SelectedEncounter==0x5C)&&Admits(map,0x5C);}
 internal static void Apply(byte[] original,byte[] r,RandoContext c){foreach(int map in new[]{166,232,246}.Where(m=>Has(c,m))){
  var slot=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map);int index=slot.originalObjNum;var objects=VanillaMapUtil.getObjects(r,map);var actor=objects[index];
  if(c.generatedMaps.ContainsKey(map)||actor.getSpecies()!=0x5C||actor.getEvent()!=VanillaMapUtil.getObjects(original,map)[index].getEvent())throw new InvalidOperationException("Native reptile destination contract changed.");
  var target=actor;var source=VanillaBossMaps.BY_VANILLA_BOSS_ID[(byte)0x5C];actor=VanillaMapUtil.getObjects(original,source.originalMapNum)[source.originalObjNum];
  actor.setEvent(target.getEvent());actor.setEventVisFlag(target.getEventVisFlag());actor.setEventVisMinimum(target.getEventVisMinimum());actor.setEventVisMaximum(target.getEventVisMaximum());actor.setLayer2Collision(target.getLayer2Collision());
  // Exact accepted Stage A anchors; retain native scenery/display and other NPCs.
  actor.setXpos((byte)(map==166?14:map==232?12:16));actor.setYpos((byte)(map==166?13:map==232?16:19));VanillaMapUtil.putObject(r,actor,map,index);
 }}
}
}
