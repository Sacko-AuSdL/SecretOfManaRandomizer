using SoMRandomizer.processing.common.structure;using System;using System.Linq;using System.Reflection;using SoMRandomizer.processing;using SoMRandomizer.processing.common;using SoMRandomizer.config.settings;
public sealed class NativeTrioAdditionalGenerator:SpellShuffleTestGenerator{
 public bool Pilot;public int ManualMap=-1;
 protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c){c.workingData.setBool(NativeTrioPlacements.AdditionalTriplePilot,Pilot);base.generate(o,r,seed,s,c);if(ManualMap<0)return;
  BossArenaGeometry.RequireUnusedEvents(o,c,0x6AC,0x6AE);var entry=new EventScript();if(ManualMap==488)entry.Jsr(0x423);else if(ManualMap==489)entry.Jsr(0x547);else if(ManualMap==204){entry.Door(0x375);entry.Jump(0x5EC);}else throw new Exception("Unreviewed representative native entry");entry.End();c.replacementEvents[0x6AC]=entry;var back=new EventScript();back.Door(0x194);back.End();c.replacementEvents[0x6AE]=back;
  var npc=VanillaMapUtil.getObjects(o,91)[0];npc.setAlwaysVisible();npc.setLayer2Collision(false);npc.setXpos(21);npc.setYpos(38);npc.setEvent(0x6AC);VanillaMapUtil.putObject(r,npc,92,0);
  var ready=c.replacementEvents[0x103];DirectDiagnosticProfile.AddSupplies(ready);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);var access=new EventScript();access.SetFlag(0x46,0);access.SetFlag(0x4E,2);access.SetFlag(0x38,5);access.Door(0x194);ready.InsertRange(ready.Count-1,access);
 }
}
public static class NativeTrioAdditionalChecks{
 static void Check(bool b,string why){if(!b)throw new Exception(why);}
 static SystematicBossStageBChecks.Machine State(byte[] r,int map){var d=NativeTrioPlacements.Destination(map);var m=new SystematicBossStageBChecks.Machine(r);m.Map=map;m.Flags[d.Flag]=(byte)(d.Completed-1);return m;}
 public static string Run(byte[] o,byte[] r,NativeTrioAdditionalGenerator g,byte[] control,NativeTrioAdditionalGenerator cg,int map){
  var d=NativeTrioPlacements.Destination(map);var c=g.LastContext;var binding=c.bossEncounters.Bindings.Single(b=>b.DestinationMap==map);
  Check(binding.SelectedEncounter==0x80&&binding.PhysicalMap==map&&binding.Execution==BossExecutionKind.Direct&&!c.generatedMaps.ContainsKey(map),"Not native trio execution");
  var actors=VanillaMapUtil.getObjects(r,map);Check(actors.Count==3,"Wrong native actor capacity");var native=VanillaMapUtil.getObjects(o,361);var points=NativeTrioPlacements.Positions[map];
  for(int n=0;n<3;n++)Check(actors[n].getSpecies()==0x71&&actors[n].getEvent()==0x6D2&&actors[n].getXpos()==points[n*2]&&actors[n].getYpos()==points[n*2+1]&&actors[n].getEventVisFlag()==d.Flag&&actors[n].getEventVisMaximum()==d.Completed-1,"Wrong actor ownership");
  // Compare logical records, not pointers shifted by the bounded prefix allocator.
  for(int other=0;other<496;other++)if(other!=map){var a=VanillaMapUtil.getObjects(r,other);var b=VanillaMapUtil.getObjects(control,other);Check(a.Count==b.Count&&a.Select(x=>x.ToString()).SequenceEqual(b.Select(x=>x.ToString())),"Unrelated actor records changed "+other);}
  Check(VanillaMapUtil.makeMapPieceReference(VanillaMapUtil.getMapPieceReference(r,map)).SequenceEqual(VanillaMapUtil.makeMapPieceReference(VanillaMapUtil.getMapPieceReference(control,map))),"Scenery references changed");
  Check(VanillaMapUtil.getTriggers(r,map).SequenceEqual(VanillaMapUtil.getTriggers(control,map)),"Native exits/triggers changed");
  foreach(int door in d.Doors){var a=new byte[4];var b=new byte[4];VanillaDoorUtil.getDoor(r,door).put(a,0);VanillaDoorUtil.getDoor(control,door).put(b,0);Check(a.SequenceEqual(b),"Native door redirected");}
  var load=typeof(VampireArenaChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);var cap=(ArenaVramCapture)load.Invoke(null,new object[]{r,map,0});var before=(ArenaVramCapture)load.Invoke(null,new object[]{control,map,0});
  int width=cap.Cpu.Read(0x7E00C0,2)/16,height=cap.Cpu.Read(0x7E00C2,2)/16;
  for(int plane=0;plane<2;plane++)for(int y=0;y<height;y++)for(int x=0;x<width;x++){int id=cap.Cpu.Read(0x7F0000+plane*0x4000+y*128+x,1),old=before.Cpu.Read(0x7F0000+plane*0x4000+y*128+x,1);for(int k=0;k<4;k++)Check(cap.Cpu.Read(0x7FB800+id*4+k,1)==before.Cpu.Read(0x7FB800+old*4+k,1),"Collision changed");}
  var walk=typeof(NativeRoofDragonGenerator).GetMethod("Walk",BindingFlags.Static|BindingFlags.NonPublic);
  foreach(var a in actors)for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)Check((bool)walk.Invoke(null,new object[]{cap.Cpu,(int)a.getXpos()+dx,(int)a.getYpos()+dy,2}),"Native melee/actor pocket blocked");
  Check(c.replacementEvents[d.Death].SequenceEqual(cg.LastContext.replacementEvents[d.Death]),"Destination rewards modified");
  for(int mask=0;mask<8;mask++){var m=State(r,map);for(int n=0;n<3;n++)if((mask&(1<<n))!=0)m.Run(0x6D2);if(mask!=7){Check(m.Flags[d.Flag]==d.Completed-1&&m.Orbs==0&&m.PrizeWrites==0,"Premature group completion");continue;}
   var expected=State(control,map);expected.Run(d.Death);Check(m.Flags.Where((v,k)=>k!=0xE3&&v!=expected.Flags[k]).Count()==0&&m.Orbs==expected.Orbs&&m.PrizeWrites==expected.PrizeWrites&&m.Items.SequenceEqual(expected.Items)&&m.Doors.SequenceEqual(expected.Doors)&&m.Map==expected.Map,"Location reward/return mismatch");
   int orbs=m.Orbs,prizes=m.PrizeWrites;var flags=(byte[])m.Flags.Clone();m.Run(0x6D2);Check(m.Orbs==orbs&&m.PrizeWrites==prizes&&m.Flags.SequenceEqual(flags),"Repeated reward");var saved=m.Reload(d.Doors[0]);Check(actors.All(a=>saved.Flags[a.getEventVisFlag()]<a.getEventVisMinimum()||saved.Flags[a.getEventVisFlag()]>a.getEventVisMaximum()),"Cleared reload respawn");saved.Run(0x6D2);Check(saved.Orbs==orbs&&saved.PrizeWrites==prizes,"Reload duplicated reward");
  }
  int entry=NativeTrioPlacements.TripleEntryEvent(map);if(NativeTrioPlacements.TripleWalkon(map)){
   foreach(int phase in new[]{d.Completed-1,d.Completed}){var m=State(r,map);m.Flags[d.Flag]=(byte)phase;m.Flags[0xE3]=2;m.Run(entry);Check(m.Flags[0xE3]==(phase==d.Completed-1?0:2),"Native walk-on reset guard");}
  }else{var actual=c.replacementEvents[entry].ToList();var reset=new byte[]{0x30,0xE3,0};int at=Enumerable.Range(0,actual.Count-2).Single(i=>actual.Skip(i).Take(3).SequenceEqual(reset));actual.RemoveRange(at,3);var old=cg.LastContext.replacementEvents.ContainsKey(entry)?cg.LastContext.replacementEvents[entry]:VanillaEventUtil.getVanillaEvent(o,entry).ToList();Check(actual.SequenceEqual(old),"Native entry changed beyond counter reset");var m=State(r,map);m.Flags[0xE3]=2;m.RunFrom(entry,at,true);Check(m.Flags[0xE3]==0&&m.Map==map,"Counter reset/door tail");}
  var transform=new SpellShuffleMachine(r){P=0,DP=0x200,DB=0x7E};transform.Write(0x7E0287,0xE600,2);transform.Write(0x7EE672,0x6D2,2);transform.Stops.Add(0xC055EC);transform.Run(0xC26292,true);Check(transform.A==0x7A&&transform.Read(0x7EE672,2)==0x6D2,"Transformation lost callback");
  foreach(int door in d.Doors)foreach(int hp in new[]{0,100}){var a=DoppelgangerAutosaveChecks.Probe(r,door,hp);var b=DoppelgangerAutosaveChecks.Probe(control,door,hp);Check(a.SequenceEqual(b),"Native boss-room autosave policy changed");}
  return "PASS native Triple "+map+": three actors, original scene/collision/doors, all partial deaths, exact owned rewards, transformation, entry reset, cleared SRAM reload and autosave equivalence";
 }
}
