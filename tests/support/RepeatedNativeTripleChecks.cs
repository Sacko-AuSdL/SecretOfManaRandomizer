using System;using System.Linq;using SoMRandomizer.processing;using SoMRandomizer.processing.common;using SoMRandomizer.config.settings;using SoMRandomizer.processing.common.structure;
public sealed class RepeatedNativeTripleGenerator:SpellShuffleTestGenerator{
 public bool Pilot=true,Manual;
 protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c){
  c.workingData.setBool(NativeTrioPlacements.RepeatedTriplePilot,Pilot);base.generate(o,r,seed,s,c);if(!Manual)return;
  BossArenaGeometry.RequireUnusedEvents(o,c,0x6AC,0x6AD,0x6AE);
  var first=new EventScript();first.Door(0x375);first.Jump(0x5EC);first.End();c.replacementEvents[0x6AC]=first;
  var second=new EventScript();second.Jsr(0x547);second.End();c.replacementEvents[0x6AD]=second;
  var back=new EventScript();back.Door(0x194);back.End();c.replacementEvents[0x6AE]=back;
  var ready=c.replacementEvents[0x103];DirectDiagnosticProfile.AddSupplies(ready);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);
  var access=new EventScript();access.SetFlag(0x46,0);access.SetFlag(0x38,5);access.Door(0x194);ready.InsertRange(ready.Count-1,access);
  for(int n=0;n<2;n++){var a=VanillaMapUtil.getObjects(o,91)[0];a.setAlwaysVisible();a.setLayer2Collision(false);a.setXpos((byte)(n==0?21:23));a.setYpos((byte)(n==0?38:40));a.setEvent((ushort)(0x6AC+n));VanillaMapUtil.putObject(r,a,92,n);}
  // Guides replace ordinary enemies outside the arenas, only after the native clear flag.
  // Pure Lands: either original exit. Lime: leave Shade's room normally into255.
  foreach(int door in new[]{0x374,0x377,0x3B}){
   var arrival=VanillaDoorUtil.getDoor(r,door);int map=arrival.getTargetMap();var objects=VanillaMapUtil.getObjects(r,map);int slot=objects.FindIndex(a=>a.getEvent()==1&&a.getSpecies()<0x57);if(slot<0)throw new Exception("No harmless post-clear guide slot");
   var cap=(ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public).Invoke(null,new object[]{r,map,0});var walk=typeof(NativeRoofDragonGenerator).GetMethod("Walk",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);int[] point=null;
   for(int radius=1;radius<=5&&point==null;radius++)for(int dy=-radius;dy<=radius&&point==null;dy++)for(int dx=-radius;dx<=radius;dx++){if(Math.Abs(dx)+Math.Abs(dy)!=radius)continue;int x=arrival.getXpos()+dx,y=arrival.getYpos()+dy;if((bool)walk.Invoke(null,new object[]{cap.Cpu,x,y,arrival.getLayer2Collision()?3:2})&&(bool)walk.Invoke(null,new object[]{cap.Cpu,x+1,y,arrival.getLayer2Collision()?3:2})){point=new[]{x,y};break;}}
   if(point==null)throw new Exception("No reachable return guide floor");var guide=VanillaMapUtil.getObjects(o,91)[0];guide.setLayer2Collision(arrival.getLayer2Collision());guide.setXpos((byte)point[0]);guide.setYpos((byte)point[1]);guide.setEvent(0x6AE);guide.setEventVisFlag((byte)(map==255?0x38:0x46));guide.setEventVisMinimum((byte)(map==255?6:1));guide.setEventVisMaximum(15);VanillaMapUtil.putObject(r,guide,map,slot);Console.WriteLine("Post-clear return guide map="+map+" xy="+point[0]+","+point[1]);
  }
 }
}
public static class RepeatedNativeTripleChecks{
 static void Check(bool b,string why){if(!b)throw new Exception(why);}
 static int Long(byte[] r,int at){return r[at]|r[at+1]<<8|r[at+2]<<16;}
 public static string Run(byte[] o,byte[] r,RepeatedNativeTripleGenerator g){
  var c=g.LastContext;int[] maps={204,489};Check(NativeTrioPlacements.Maps(c,0x80).SequenceEqual(maps),"Owner ordering/capacity");
  foreach(int map in maps){var d=NativeTrioPlacements.Destination(map);var actors=VanillaMapUtil.getObjects(r,map);Check(actors.Count==3&&actors.All(a=>a.getSpecies()==0x71&&a.getEvent()==0&&a.getEventVisFlag()==d.Flag),"Unexpected counter callback/actor");Check(c.bossEncounters.Bindings.Single(b=>b.DestinationMap==map).EncounterCompletionEvent==NativeTrioPlacements.Completion(c,map),"Wrong registry completion");Check(!c.generatedMaps.ContainsKey(map)&&d.Doors.All(door=>!c.replacementDoors.ContainsKey(door)),"Redirected native owner");}
  int tick=Long(r,0xB6A5),cases=0;
  foreach(int map in new[]{204,489,260})foreach(int mask in Enumerable.Range(0,8))foreach(int forms in Enumerable.Range(0,8))foreach(int hp in new[]{0,100})foreach(int owner in new[]{0,1}){
   var m=new SpellShuffleMachine(r){P=0x30,DB=0x7E};m.Write(0x7E00DC,map,2);m.Write(0x7ECF46,0,1);m.Write(0x7ECF38,5,1);m.Write(0x7ECFE3,255,1);
   for(int i=0;i<3;i++){m.Write(0x7EE7E7+i*512,(forms&(1<<i))!=0?0x7A:0x71,1);m.Write(0x7EE791+i*512,(mask&(1<<i))!=0?128:0,1);m.Write(0x7EE000+i*512,1,1);m.Write(0x7EE182+i*512,hp,2);m.Write(0x7EE02C+i*512,i==1?owner:0,1);}
   m.Stops.Add(0xC1E76D);m.Run(tick);bool dispatch=maps.Contains(map)&&mask==7&&hp>0&&owner==1;
   Check(m.Visits.Contains(0xC1E76D)==dispatch,"Premature/wrong group dispatch map="+map+" mask="+mask+" forms="+forms);
   if(dispatch)Check(m.A==NativeTrioPlacements.Completion(c,map)&&m.Read(0x7E00D4,2)==0x200,"Wrong owned event/controller");Check(m.Read(0x7ECFE3,1)==255,"Shared E3 touched");cases++;
  }
  foreach(bool reverse in new[]{false,true}){
   var e=new SystematicBossStageBChecks.Machine(r);e.Flags[0x46]=0;e.Flags[0x38]=5;e.Flags[0xE3]=7;
   foreach(int map in reverse?maps.Reverse():maps){var d=NativeTrioPlacements.Destination(map);int ev=NativeTrioPlacements.Completion(c,map);e.Map=map;e.Run(ev);Check(e.Flags[d.Flag]==d.Completed&&e.Flags[0xE3]==7,"Wrong location completion/shared counter");int orbs=e.Orbs,writes=e.PrizeWrites;var flags=(byte[])e.Flags.Clone();e.Run(ev);Check(e.Orbs==orbs&&e.PrizeWrites==writes&&e.Flags.SequenceEqual(flags),"Duplicate rewards");e=e.Reload(d.Doors[0]);e.Run(ev);Check(e.Orbs==orbs&&e.PrizeWrites==writes&&e.Flags.SequenceEqual(flags),"Reload duplicated reward");Check(VanillaMapUtil.getObjects(r,map).All(a=>e.Flags[a.getEventVisFlag()]>a.getEventVisMaximum()),"Reload respawn");}
   Check(e.Flags[0x46]==1&&e.Flags[0x38]==6,"Second fight overwrote first");
  }
  // Callback zero survives native 71->7A transformation; completion is exclusively the idle group owner.
  var transform=new SpellShuffleMachine(r){P=0,DP=0x200,DB=0x7E};transform.Write(0x7E0287,0xE600,2);transform.Write(0x7EE672,0,2);transform.Stops.Add(0xC055EC);transform.Run(0xC26292,true);Check(transform.A==0x7A&&transform.Read(0x7EE672,2)==0,"Transformation callback ownership");
  return "PASS "+cases+" dispatcher cases; separate terminal-death groups/events (71/7A), live transformations never count; controlled living owner; partial deaths/wipe/unknown map suppressed; both reward orders, exact-once flags, native cleared SRAM reload, no E3 dependency.";
 }
}
