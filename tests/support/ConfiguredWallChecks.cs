using System;using System.Linq;using System.Reflection;using SoMRandomizer.processing;using SoMRandomizer.config.settings;using SoMRandomizer.processing.common;using SoMRandomizer.processing.common.structure;
// Test-only adapter. Public pools remain unchanged until native combat is verified.
public sealed class ConfiguredWallGenerator:SpellShuffleTestGenerator {
 public int Map;public byte Boss;public bool Quick;
 protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c){
  typeof(RandoContext).GetField("nativeSlimeArenaManualMask",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(c,NativeSlimeArenaRendering.ArenaBit(Map));base.generate(o,r,seed,s,c);if(!Quick)return;
  var a=VanillaMapUtil.getObjects(r,Map)[Map==72||Map==361?0:BossEncounterRegistry.Destinations().Single(v=>v.originalMapNum==Map).originalObjNum];
  var owner=Owners[Map];var e=new EventScript();e.Logic((byte)owner[0],(byte)owner[2],15,EventScript.GetJumpCmd(0x6AE));e.SetFlag((byte)owner[0],(byte)owner[1]);e.SetFlag(0x0B,2);if(Map==361){e.SetFlag(0x56,0);e.Jump(0x669);}else if(Map==143)e.Jump(0x84);else{e.Door(Doors[Map]);e.Jump(0x704);}e.End();c.replacementEvents[0x6AC]=e;
  var back=new EventScript();back.Door(0x194);back.End();c.replacementEvents[0x6AE]=back;
  var guide=VanillaMapUtil.getObjects(o,91)[0];guide.setAlwaysVisible();guide.setLayer2Collision(false);guide.setFrozen(true);guide.setXpos(21);guide.setYpos(38);guide.setEvent(0x6AC);VanillaMapUtil.putObject(r,guide,92,0);
  var ready=c.replacementEvents[0x103];DirectDiagnosticProfile.AddSupplies(ready);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);var hub=new EventScript();hub.Door(0x194);ready.InsertRange(ready.Count-1,hub);
 }
 public static readonly System.Collections.Generic.Dictionary<int,int> Doors=new System.Collections.Generic.Dictionary<int,int>{{290,0x51},{226,0x3A5},{361,0x2C2},{430,0x348},{260,0x8D},{79,0x14D},{347,0x151},{46,0x3C7},{310,0x13A},{111,0x124},{60,0x1E3},{213,0x38B},{418,0x3DF},{119,0x2A3},{377,0x345},{317,0x19F},{237,0x3F6},{100,0x35D},{340,0x193},{488,0x152},{364,0x2CA},{495,0x14B},{434,0x31A},{277,0x144},{72,0x304},{204,0x375},{244,0x153},{143,0xA0},{325,0x14C},{408,0x318},};
 public static readonly System.Collections.Generic.Dictionary<int,int[]> Owners=new System.Collections.Generic.Dictionary<int,int[]>{{290,new[]{0x15,7,8}},{226,new[]{0x46,4,5}},{361,new[]{0x26,2,3}},{430,new[]{0x44,1,5}},{260,new[]{0x10,11,12}},{79,new[]{0x27,3,4}},{347,new[]{0x2C,2,3}},{46,new[]{0x47,2,3}},{310,new[]{0x17,5,6}},{111,new[]{0x37,1,2}},{60,new[]{0x21,0,3}},{213,new[]{0x46,2,3}},{418,new[]{0x44,5,6}},{119,new[]{0x37,4,5}},{377,new[]{0x58,0,1}},{317,new[]{0x1B,3,4}},{237,new[]{0x75,1,2}},{100,new[]{0x35,5,6}},{340,new[]{0x28,14,15}},{488,new[]{0x4E,3,4}},{364,new[]{0x26,3,4}},{495,new[]{(int)EventFlags.EARTHPALACE_FLAG,5,6}},{434,new[]{0x40,2,3}},{277,new[]{0xA0,0,1}},{72,new[]{0x3F,4,5}},{204,new[]{0x46,0,1}},{244,new[]{0x4E,1,2}},{143,new[]{0x19,0,1}},{325,new[]{0x24,0,5}},{408,new[]{0x2D,7,8}},};
}
public static class ConfiguredWallChecks {
 static void Check(bool v,string s){if(!v)throw new Exception(s);}
 public static string Run(byte[] o,byte[] r,ConfiguredWallGenerator g,byte[] control){
  return Run(o,r,g,control,g.Map,g.Boss,g.Quick);
 }
 public static string Run(byte[] o,byte[] r,SpellShuffleTestGenerator g,byte[] control,int map,byte boss,bool quick=false){
  var slot=BossEncounterRegistry.Destinations().Single(v=>v.originalMapNum==map);var c=g.LastContext;
  var b=c.bossEncounters.Bindings.Single(v=>v.DestinationMap==map);Check(b.Execution==BossExecutionKind.Direct&&b.PhysicalMap==map&&!c.generatedMaps.ContainsKey(map),"Wall left native arena");
  var objs=VanillaMapUtil.getObjects(r,map);var before=VanillaMapUtil.getObjects(control,map);Check(objs.Count==before.Count&&objs.Count<=7,"Native records changed/exhausted");
  int index=map==72||map==361?0:slot.originalObjNum;var a=objs[index];var old=before[index];var layout=NativeWallArenaPlacements.Layouts[map];Check(a.getSpecies()==boss&&a.getXpos()==layout.X&&a.getYpos()==layout.Y&&a.getEvent()==old.getEvent()&&a.getEventVisFlag()==old.getEventVisFlag()&&a.getEventVisMinimum()==old.getEventVisMinimum()&&a.getEventVisMaximum()==old.getEventVisMaximum(),"Location-owned wall actor changed");
  for(int n=0;n<objs.Count;n++)if(n!=index){var x=new byte[8];var y=new byte[8];objs[n].put(x,0);before[n].put(y,0);if(map==430&&n>=4){Check(x.Skip(2).SequenceEqual(y.Skip(2))&&x[0]==0&&x[1]==255,"Story stand-in removal touched NPC data");}else Check(x.SequenceEqual(y),"Native extra object changed");}
  if(map==361){Check(!TripleTonpoleBossArenaRedirect.isNativeTriple(c)&&c.workingData.getInt(TripleTonpoleBossArenaRedirect.PROPERTY_ICE_BOSS)==boss,"Ice configured wall was bound as a native trio");Check(c.replacementEvents[0x66A].Take(6).SequenceEqual(new byte[]{0x29,0x25,0x29,0x25,0x29,0x25}),"Single native callback no longer claims the complete Ice encounter");Check(c.workingData.hasSetting(BossEntryDelay.GateRoutine)&&c.workingData.get("BossEntryDelayMaps").Split(',').Contains("361"),"Ice wall bypassed accepted group startup delay");}
  var source=VanillaBossMaps.BY_VANILLA_BOSS_ID[boss];int init=0x10000+(o[0x20046+boss*2]|o[0x20047+boss*2]<<8);Check(r.Skip(init).Take(16).SequenceEqual(o.Skip(init).Take(16)),"Native wall initializer changed");
  foreach(var e in c.replacementEvents)Check(quick||e.Value.SequenceEqual(VanillaEvent(control,e.Key,e.Value.Count)),"Destination event changed "+e.Key.ToString("X"));
  foreach(int table in new[]{0x83000,0x84000,0x85000,0x87000})Check(r.Skip(table).Take(0x400).SequenceEqual(control.Skip(table).Take(0x400)),"Native door/pointer table changed");
  if(boss==0x58)Check((r[0x27DF5]|r[0x27DF6]<<8)==layout.FaceEnd,"Exclusive native Wall Face threshold missing");
  Check(c.workingData.getInt("ConfiguredWallMaximumActors"+map)<=9,"Wall helper/NPC capacity exceeded");
  return "PASS configured native wall "+map+":"+boss.ToString("X2")+" anchor="+layout.X+","+layout.Y+" objects="+objs.Count+" destination event="+a.getEvent().ToString("X3")+"; "+(quick?"diagnostic structural verification":"production event/reward/door equivalence");
 }
 static byte[] VanillaEvent(byte[] r,int id,int length){int table=(r[0x1E7A3]|r[0x1E7A4]<<8|r[0x1E7A5]<<16)-0xC00000;int ptr=(r[table+id*3]|r[table+id*3+1]<<8|r[table+id*3+2]<<16)-0xC00000;return r.Skip(ptr).Take(length).ToArray();}
}
