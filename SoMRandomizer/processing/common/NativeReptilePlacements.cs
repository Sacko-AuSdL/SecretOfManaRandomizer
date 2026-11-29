using System;using System.Linq;using SoMRandomizer.processing.common.structure;
namespace SoMRandomizer.processing.common {
// Own-species accepted combat overlays; location events, flags and doors stay owned
// by the destination. The three admissions are separate from donor conversions.
public static class NativeReptilePlacements {
 static readonly int[] AcceptedAdditional={317,237,100,238,230,231,377};
 public static bool Admits(int map,byte boss){return boss==0x5C&&(map==166||map==232||map==246||AcceptedAdditional.Contains(map));}
 public static bool Has(RandoContext c,int map){return c!=null&&c.bossEncounters!=null&&c.bossEncounters.Bindings.Any(b=>b.DestinationMap==map&&b.SelectedEncounter==0x5C)&&Admits(map,0x5C);}
 internal static void Apply(byte[] original,byte[] r,RandoContext c){foreach(int map in new[]{166,232,246}.Concat(AcceptedAdditional).Where(m=>Has(c,m))){
  var slot=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map);int index=slot.originalObjNum;var objects=VanillaMapUtil.getObjects(r,map);var actor=objects[index];
  if(c.generatedMaps.ContainsKey(map)||actor.getSpecies()!=0x5C||actor.getEvent()!=VanillaMapUtil.getObjects(original,map)[index].getEvent())throw new InvalidOperationException("Native reptile destination contract changed.");
  if(AcceptedAdditional.Contains(map)){
   var native=VanillaMapUtil.getObjects(original,map)[index];
   OrdinaryDisplay(r,map);
   // Red's accepted normal-generation prototype used (18,10), rather than
   // the raw donor actor's (12,16). Preserve the tested combat anchor exactly.
   CopyActor(original,r,map,index,actor,(byte)(map==100?16:map==231?18:map==377?15:native.getXpos()),(byte)(map==231?10:map==377?15:native.getYpos()));
  }else CopyActor(original,r,map,index,actor,(byte)(map==166?14:map==232?12:16),(byte)(map==166?13:map==232?16:19));
 }}
 // Explicit diagnostic call only; no admission or normal-generation caller.
 public static void InstallPrototype(byte[] r,RandoContext c,int map){
  if(!AcceptedAdditional.Contains(map))throw new InvalidOperationException("Unreviewed direct Jabber destination.");
  var slot=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map);
  var actor=VanillaMapUtil.getObjects(r,map)[slot.originalObjNum];
  if(c.generatedMaps.ContainsKey(map)||actor.getSpecies()!=slot.getOriginalBossId(c.originalRom)
   ||actor.getEvent()!=VanillaMapUtil.getObjects(c.originalRom,map)[slot.originalObjNum].getEvent()
   ||r[VanillaMapUtil.getObjectOffset(r,map)+3]!=c.originalRom[VanillaMapUtil.getObjectOffset(c.originalRom,map)+3])throw new InvalidOperationException("Direct Jabber destination already changed: map "+map);
  // These reviewed destinations are ordinary tile arenas. The structure's
  // broad getMode7Enabled mask also matches native dragon/BG2 header bits;
  // preserve those native bits rather than clearing them or misclassifying them.
  // Existing ordinary-OBJ profile used by the accepted native Jabber/Hydra
  // recipes. BG1 scenery/collision and native palettes remain untouched.
  OrdinaryDisplay(r,map);
  // The charging Mech II starts at the far edge. Reuse its already-reviewed
  // connected center-floor pocket rather than stranding a stationary Jabber.
  CopyActor(c.originalRom,r,map,slot.originalObjNum,actor,(byte)(map==100?16:actor.getXpos()),actor.getYpos());
 }
 static void OrdinaryDisplay(byte[] r,int map){
  if(map!=238&&map!=230&&map!=231)return;
  if(!r.Skip(0x80100+25*9).Take(9).SequenceEqual(new byte[]{0,0x15,0,0,0x15,0x10,0x7D,0,0}))throw new InvalidOperationException("Normal OBJ display profile changed.");
  r[VanillaMapUtil.getObjectOffset(r,map)+5]=25;
 }
 static void CopyActor(byte[] original,byte[] r,int map,int index,MapObject target,byte x,byte y){
  var source=VanillaBossMaps.BY_VANILLA_BOSS_ID[(byte)0x5C];var actor=VanillaMapUtil.getObjects(original,source.originalMapNum)[source.originalObjNum];
  actor.setEvent(target.getEvent());actor.setEventVisFlag(target.getEventVisFlag());actor.setEventVisMinimum(target.getEventVisMinimum());actor.setEventVisMaximum(target.getEventVisMaximum());actor.setLayer2Collision(target.getLayer2Collision());
  actor.setXpos(x);actor.setYpos(y);VanillaMapUtil.putObject(r,actor,map,index);
 }
}
}
