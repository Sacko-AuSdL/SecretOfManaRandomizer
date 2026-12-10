using System;using System.Linq;using System.Reflection;using SoMRandomizer.processing.common;
public static class NativeBlackSlimeChecks {
 static void Check(bool v,string s){if(!v)throw new Exception(s);}
 public static string Run(byte[] o,byte[] r,SpellShuffleTestGenerator g,byte[] control,byte[] accepted,int map,byte boss){
  var c=g.LastContext;var slot=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map);var q=NativeBlackSlimePlacements.Rooms[map];var binding=c.bossEncounters.Bindings.Single(b=>b.DestinationMap==map);
  Check(binding.SelectedEncounter==boss&&binding.PhysicalMap==map&&binding.Execution==BossExecutionKind.Direct,"Black slime not executing in destination map");Check(!c.generatedMaps.ContainsKey(map)&&!c.replacementDoors.ContainsKey(q.Door),"Combat map or entrance redirected");
  int index=slot.originalObjNum;var a=VanillaMapUtil.getObjects(r,map)[index];Check(a.getSpecies()==boss&&a.getXpos()==q.X&&a.getYpos()==q.Y&&a.getEvent()==VanillaMapUtil.getObjects(o,map)[index].getEvent(),"Native slime actor/location contract differs");
  if(accepted!=null){int at=VanillaMapUtil.getObjectOffset(r,map),old=VanillaMapUtil.getObjectOffset(accepted,map);Check(r.Skip(at).Take(16).SequenceEqual(accepted.Skip(old).Take(16)),"Production header/actor differs from manually accepted native Mode7 prototype");}
  for(int door=0;door<0x400;door++)if(door!=LimeSlimeBossArenaRedirect.LIME_REWARD_STAGING_DOOR)Check(r.Skip(0x83000+door*4).Take(4).SequenceEqual(control.Skip(0x83000+door*4).Take(4)),"Unrelated or destination door changed");
  Check(r.Skip(0x84000+map*2).Take(4).SequenceEqual(control.Skip(0x84000+map*2).Take(4)),"Destination triggers changed");
  int piece=VanillaMapUtil.getPiecePlacementOffset(r,map),before=VanillaMapUtil.getPiecePlacementOffset(control,map);Check(r.Skip(piece).Take(VanillaMapUtil.getPiecePlacementOffset(r,map+1)-piece).SequenceEqual(control.Skip(before).Take(VanillaMapUtil.getPiecePlacementOffset(control,map+1)-before)),"Native geometry pieces changed");
  Check(c.workingData.getInt("NativeBlackSlimeMaximumActors"+map)<=9,"Native helper capacity exceeded");
  int init=0x10000+(o[0x20046+boss*2]|o[0x20047+boss*2]<<8);Check(r.Skip(init).Take(64).SequenceEqual(o.Skip(init).Take(64)),"Native slime initialization/AI changed");
  Check(r.Skip(0xAEEF2).Take(48).SequenceEqual(o.Skip(0xAEEF2).Take(48)),"Native Mode7 graphics animation packets changed");
  var expected=VanillaEventUtil.getVanillaEvent(o,a.getEvent());int orb=-1;for(int n=0;n+1<expected.Count;n++)if(expected[n]==0x25&&expected[n+1]<=7){orb=n;break;}Check(orb>=0,"Missing original Orb boundary");
  var stage=new SoMRandomizer.processing.common.structure.EventScript();stage.SetFlag(0x0B,2);stage.Door(LimeSlimeBossArenaRedirect.LIME_REWARD_STAGING_DOOR);expected.InsertRange(orb,stage);var guard=new SoMRandomizer.processing.common.structure.EventScript();guard.Logic((byte)q.Flag,(byte)q.Completed,15,SoMRandomizer.processing.common.structure.EventScript.GetJumpCmd(0));expected.InsertRange(0,guard);
  Check(expected.SequenceEqual(c.replacementEvents[a.getEvent()]),"Exactly-once destination completion/reward tail changed");
  var entry=c.replacementEvents[q.Entry];Check(Enumerable.Range(0,entry.Count-4).Any(n=>entry.Skip(n).Take(5).SequenceEqual(new byte[]{(byte)(0x18+(q.Door>>8)),(byte)q.Door,0x30,0x0B,15})),"Native entry omitted Mode7 death type");
  foreach(int id in new[]{0x6AC,0x6AD,0x6AE})Check(!c.replacementEvents.ContainsKey(id),"Diagnostic travel event leaked into production");
  return "PASS native black slime "+map+":"+boss.ToString("X2")+" accepted actor/header equivalence, native resources, independent destination rewards/guards/door ownership and bounded allocation";
 }
}
