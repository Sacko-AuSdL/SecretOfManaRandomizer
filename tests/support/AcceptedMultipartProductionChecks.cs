using System;using System.Linq;using System.Collections.Generic;using System.Reflection;using SoMRandomizer.processing.common;
public static class AcceptedMultipartProductionChecks
{
 static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
 public static string Run(byte[] o,byte[] r,SpellShuffleTestGenerator g,byte[] control,SpellShuffleTestGenerator reference,byte[] accepted,int pair){
  foreach(int map in new[]{377,72}){
   byte boss=map==377?(byte)(pair==0?0x6D:0x5C):(byte)(pair==0?0x6D:0x68);var slot=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map);int index=Math.Max(0,slot.originalObjNum);var a=VanillaMapUtil.getObjects(r,map)[index];var prior=VanillaMapUtil.getObjects(control,map)[index];
   Check(BossEncounterRegistry.GetRandomPool(slot).Contains(boss)&&!g.LastContext.generatedMaps.ContainsKey(map),"Accepted production placement missing/redirected");
   Check(a.getSpecies()==boss&&a.getEvent()==prior.getEvent()&&a.getEventVisFlag()==prior.getEventVisFlag()&&a.getLayer2Collision()==prior.getLayer2Collision(),"Actor ownership changed");
   var actual=g.LastContext.bossEncounters.Bindings.Single(b=>b.DestinationMap==map);Check(actual.SelectedEncounter==boss&&actual.PhysicalMap==map&&actual.Execution==BossExecutionKind.Direct,"Production binding differs");
   Check(a.ToString()==VanillaMapUtil.getObjects(accepted,map)[index].ToString(),"Manually accepted actor differs");
   int at=VanillaMapUtil.getObjectOffset(r,map);Check(r.Skip(at).Take(8).SequenceEqual(control.Skip(at).Take(8)),"Native arena header changed");
   foreach(int table in new[]{0x84000,0x85000,0x87000})Check(r.Skip(table+map*2).Take(4).SequenceEqual(control.Skip(table+map*2).Take(4)),"Map/object/piece allocation changed");
   var method=typeof(VampireArenaChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);var cap=(ArenaVramCapture)method.Invoke(null,new object[]{r,map,0});var m=cap.Cpu;var bg=cap.Vram.Take(0xC000).ToArray();var collision=m.Memory.Skip(0x7FB800).Take(0x1000).ToArray();m.P=0;m.DB=0x7E;m.DP=0x200;m.S=0x1FF;m.A=boss==0x68?0x1D:6;cap.Written.Clear();m.Run(0xC22614,true);
   Check(cap.Written.Count>0&&cap.Written.All(p=>p>=0xC000)&&bg.SequenceEqual(cap.Vram.Take(0xC000))&&collision.SequenceEqual(m.Memory.Skip(0x7FB800).Take(0x1000)),"Native OBJ load overwrites scenery/collision");
   if(boss==0x68){foreach(int id in new[]{0x1E,0x27}){m.P=0;m.DB=0x7E;m.DP=0x200;m.S=0x1FF;m.A=id;m.Run(0xC224C3,true);}Check(bg.SequenceEqual(cap.Vram.Take(0xC000))&&collision.SequenceEqual(m.Memory.Skip(0x7FB800).Take(0x1000)),"Boreal owned helper graphics overwrite scenery/collision");}
   var walk=typeof(VampireArenaChecks).GetMethod("Walk",BindingFlags.Static|BindingFlags.NonPublic);Func<int,int,bool> floor=(x,y)=>(bool)walk.Invoke(null,new object[]{m,x,y,m.Read(0x7E00C0,2)/16,m.Read(0x7E00C2,2)/16});
   Check(floor(a.getXpos(),a.getYpos())&&Enumerable.Range(-1,3).Any(dx=>floor(a.getXpos()+dx,a.getYpos()+2)),"Spawn/attack approach not on native floor");
   if(boss==0x68){
    var spawn=new SpellShuffleMachine(r){P=0,DP=0x200,DB=0x7E,X=0xE600};spawn.Write(0x7E0287,0xE600,2);spawn.Write(0x7E00DC,72,2);spawn.Write(0x7EE600,1,2);spawn.Write(0x7E0E60,1,1);spawn.Write(0x7EE780,0x68,2);spawn.Write(0x7EE642,1,2);spawn.Run(0xC24596,true);
    foreach(int slotId in new[]{0,1}){int child=0x7EE800+slotId*512;Check(spawn.Read(child+0x2B,2)==(slotId==0?256:320)&&spawn.Read(child+0x32,2)==(slotId==0?288:320)&&spawn.Read(child+0xB0,2)==0xE600&&spawn.Read(child+0x72,2)==0,"Native Boreal two-helper spawn contract slot="+slotId+" target="+spawn.Read(child+0x2B,2)+","+spawn.Read(child+0x32,2)+" parent="+spawn.Read(child+0xB0,2)+" callback="+spawn.Read(child+0x72,2));}
    foreach(int state in new[]{1})foreach(int offset in new[]{0,4}){var h=new SpellShuffleMachine(r){P=0,DP=0x200,DB=0x7E,A=offset,X=0xE600,Y=0x1234};h.Write(0x7E00DC,72,2);h.Write(0x7E0287,0xE600,2);h.Write(0x7EE780,0x68,2);h.Write(0x7EE642,state,2);h.Run(0xC24628,true);Check(h.Read(0x7E0295,2)==(offset==0?256:320)&&h.Read(0x7E0297,2)==(offset==0?288:320),"Native Boreal helper target read differs state="+state+" off="+offset+" actual="+h.Read(0x7E0295,2)+","+h.Read(0x7E0297,2));}foreach(var p in new[]{new[]{14,16},new[]{15,17},new[]{21,19},new[]{16,18},new[]{20,20}})Check(floor(p[0],p[1]),"Boreal native burrow/helper target off floor: "+p[0]+","+p[1]);}
   int init=0x10000+(o[0x20046+boss*2]|o[0x20047+boss*2]<<8);Check(r.Skip(init).Take(15).SequenceEqual(o.Skip(init).Take(15)),"Native subtype/AI/graphics initializer changed");
  }
  if(pair==1){foreach(int map in new[]{72,377})foreach(int species in new[]{0x59,0x68})foreach(int offset in new[]{0,4})if(map!=72||species!=0x68){
   var samples=new List<SpellShuffleMachine>();foreach(var bytes in new[]{control,r}){var m=new SpellShuffleMachine(bytes){P=0,DP=0x200,DB=0x7E,A=offset,X=0xE600,Y=0x1234};m.Write(0x7E00DC,map,2);m.Write(0x7E0287,0xE600,2);m.Write(0x7EE780,species,2);m.Write(0x7EE642,1,2);m.Run(0xC24628,true);samples.Add(m);}Check(samples[0].Read(0x7E0295,2)==samples[1].Read(0x7E0295,2)&&samples[0].Read(0x7E0297,2)==samples[1].Read(0x7E0297,2)&&samples[0].P==samples[1].P&&samples[0].X==samples[1].X&&samples[0].Y==samples[1].Y,"Scoped Boreal helper altered another owner");
  }}
  Check(r.Skip(0x24643).Take(16).SequenceEqual(control.Skip(0x24643).Take(16)),"Shared native helper tables changed");
  for(int at=0x20000;at<0x30000;at++){
   bool owned=pair==0&&AcceptedSandshipHydraFrame.Hooks.Any(h=>at>=h&&at<h+5)||pair==1&&(at>=0x24A33&&at<0x24A63||at>=0x24634&&at<0x24638||at>=0x2463A&&at<0x2463E);
   if(!owned)Check(r[at]==control[at],"Unowned AI/hitbox/coordinate write "+at.ToString("X6"));
  }
  foreach(int ev in new[]{0x51D,0x51E,0x3DB,0x4E5,0x6BB})if(g.LastContext.replacementEvents.ContainsKey(ev))Check(g.LastContext.replacementEvents[ev].SequenceEqual(reference.LastContext.replacementEvents[ev]),"Destination event changed");
  Check(r.Skip(0x83000).Take(0x1000).SequenceEqual(control.Skip(0x83000).Take(0x1000)),"Native doors changed");
  foreach(int map in new[]{377,72}){
   var a=new SystematicBossStageBChecks.Machine(r);var b=new SystematicBossStageBChecks.Machine(control);foreach(var e in new[]{a,b}){e.Flags[0x58]=0;e.Flags[0x3F]=4;if(map==377)e.Run(0x51D);else{e.Door(0x304);e.Run(0x3DB);}Check(e.Map==map,"Native entry incorrect");e.Run(map==377?VanillaMapUtil.getObjects(r,377)[0].getEvent():0x6BB);}
   Check(a.Flags.SequenceEqual(b.Flags)&&a.Items.SequenceEqual(b.Items)&&a.Orbs==b.Orbs&&a.Map==b.Map,"Destination rewards/flags/return differ");Check(a.Flags[map==377?0x58:0x3F]==(map==377?1:6)&&a.Orbs==(map==377?1:0),"Native reward contract");
   Check(a.Flags[map==377?0x37:0x5C]==1,"Pinned destination prize not granted");if(map==377){a.Door(0x346);Check(a.Map==378,"Native post-combat exit");}var loaded=a.Reload(map==377?0x346:0x38);Check(loaded.Flags.SequenceEqual(a.Flags),"Saved completion state lost");int orbs=loaded.Orbs,items=loaded.Items.Count;loaded.Run(map==377?0x51D:0x3DB);Check(loaded.Orbs==orbs&&loaded.Items.Count==items,"Cleared re-entry duplicated rewards");foreach(int hp in new[]{0,100})Check(DoppelgangerAutosaveChecks.Probe(r,a.Doors.First(d=>VanillaDoorUtil.getDoor(r,d).getTargetMap()==map),hp)[0]==0,"Boss entry autosave guard changed");
  }
  return "PASS accepted production pair "+pair+": native scenery/doors/collision, scoped actor/OBJ resources and native AI; valid floor/targets, unchanged destination completion/rewards and saved flags.";
 }
}
