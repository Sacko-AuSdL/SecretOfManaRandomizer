using System;using System.Linq;using SoMRandomizer.processing.common;using SoMRandomizer.processing.common.structure;using SoMRandomizer.config.settings;
public sealed class HydraTrioGenerator:SpellShuffleTestGenerator {
 public bool Manual;
 protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c){
  base.generate(o,r,seed,s,c);
  if(!Manual)return;
  BossArenaGeometry.RequireUnusedEvents(o,c,0x6AC,0x6AE);
  var entry=new EventScript();entry.Door(0x31A);entry.End();c.replacementEvents[0x6AC]=entry;
  var back=new EventScript();back.Door(0x194);back.End();c.replacementEvents[0x6AE]=back;
  var npc=VanillaMapUtil.getObjects(o,91)[0];npc.setAlwaysVisible();npc.setLayer2Collision(false);npc.setXpos(21);npc.setYpos(38);npc.setEvent(0x6AC);VanillaMapUtil.putObject(r,npc,92,0);
  var ready=c.replacementEvents[0x103];DirectDiagnosticProfile.AddSupplies(ready);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);
  var access=new EventScript();access.SetFlag(0x40,2);access.Door(0x194);ready.InsertRange(ready.Count-1,access);
 }
}
public static class HydraTrioChecks {
 public static string Floor(byte[] rom){
  var cap=(ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{rom,434,0});var walk=typeof(NativeRoofDragonGenerator).GetMethod("Walk",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);var rows=new System.Collections.Generic.List<string>();
  var door=VanillaDoorUtil.getDoor(rom,0x31A);rows.Add("doorLayer2="+door.getLayer2Collision()+" header="+BitConverter.ToString(rom,VanillaMapUtil.getObjectOffset(rom,434),8));
  for(int plane=2;plane<=3;plane++){var points=new System.Collections.Generic.List<string>();for(int y=17;y<=28;y++)for(int x=9;x<=21;x++){bool valid=true;for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)valid&=(bool)walk.Invoke(null,new object[]{cap.Cpu,x+dx,y+dy,plane});if(valid)points.Add(x+","+y);}rows.Add("plane"+plane+":"+string.Join(";",points));}return string.Join(" | ",rows);
 }
 public static string Run(byte[] o,byte[] r,HydraTrioGenerator g,byte[] control,HydraTrioGenerator cg,int boss){
  string result=NativeMultiRecordChecks.Run(o,r,g,control,cg,434,boss);
  var actors=VanillaMapUtil.getObjects(r,434);for(int i=0;i<3;i++)if(actors[i].ToString()!=VanillaMapUtil.getObjects(control,434)[i].ToString())throw new Exception("Hydra postbattle NPC overwritten");
  if(actors.Skip(3).Any(a=>a.getEventVisMaximum()!=2||a.getLayer2Collision()!=VanillaDoorUtil.getDoor(r,0x31A).getLayer2Collision()))throw new Exception("Trio overlaps native NPC phase3");
  if(!VanillaMapUtil.makeMapPieceReference(VanillaMapUtil.getMapPieceReference(r,434)).SequenceEqual(VanillaMapUtil.makeMapPieceReference(VanillaMapUtil.getMapPieceReference(control,434))))throw new Exception("Accepted native Hydra layer swap changed");
  return result+"; native three NPCs/phase3 retained; accepted ordinary-boss layer conversion reused";
 }
}
