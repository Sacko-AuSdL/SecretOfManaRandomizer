using System;using System.Linq;using System.Reflection;using SoMRandomizer.processing.common;
public sealed class NativeJehkBg2Generator:SpellShuffleTestGenerator{
 public bool Manual;
 protected override void generate(byte[] o,byte[] r,string seed,SoMRandomizer.config.settings.RandoSettings settings,RandoContext c){
  typeof(RandoContext).GetField("nativeSlimeArenaManualMask",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(c,0);base.generate(o,r,seed,settings,c);if(!Manual)return;
  BossArenaGeometry.RequireUnusedEvents(o,c,0x6AC,0x6AE);var entry=new SoMRandomizer.processing.common.structure.EventScript();entry.Door(0x304);entry.Jump(0x3DB);entry.End();c.replacementEvents[0x6AC]=entry;var back=new SoMRandomizer.processing.common.structure.EventScript();back.Door(0x194);back.End();c.replacementEvents[0x6AE]=back;
  var npc=VanillaMapUtil.getObjects(o,91)[0];npc.setAlwaysVisible();npc.setLayer2Collision(false);npc.setXpos(21);npc.setYpos(38);npc.setEvent(0x6AC);VanillaMapUtil.putObject(r,npc,92,0);
  var ready=c.replacementEvents[0x103];DirectDiagnosticProfile.AddSupplies(ready);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);var access=new SoMRandomizer.processing.common.structure.EventScript();access.SetFlag(0x3F,4);access.Door(0x194);ready.InsertRange(ready.Count-1,access);
 }
}
public static class NativeJehkBg2Checks{
 static void Check(bool b,string why){if(!b)throw new Exception(why);}
 public static string Run(byte[] o,byte[] r,NativeBg2FortressGenerator g,byte[] control,SpellShuffleTestGenerator cg,byte boss){
  string result=NativeBg2FortressGenerator.Verify(o,r,g,control,cg,72,boss);
  Check(g.LastContext.doppelgangerExpansion.DirectJehk&&!g.LastContext.generatedMaps.ContainsKey(72),"Not native Jehk");
  var actors=VanillaMapUtil.getObjects(r,72);Check(actors.Count==3&&actors[0].getEvent()==0x6BB&&actors.Skip(1).All(a=>a.getEventVisFlag()==0&&a.getEventVisMinimum()==15&&a.getEventVisMaximum()==15),"Hidden native shadows became active");
  var load=typeof(VampireArenaChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);var a=(ArenaVramCapture)load.Invoke(null,new object[]{r,72,0});var b=(ArenaVramCapture)load.Invoke(null,new object[]{control,72,0});var scene=NativeSlimeArenaScene.Create(o,72);NativeRoofDragonGenerator.VerifyNativePriority(o,scene,b);
  for(int plane=0;plane<2;plane++)for(int y=0;y<scene.Height;y++)for(int x=0;x<scene.Width;x++){int id=a.Cpu.Read(0x7F0000+plane*0x4000+y*128+x,1),old=b.Cpu.Read(0x7F0000+plane*0x4000+y*128+x,1);for(int k=0;k<4;k++)Check(a.Cpu.Read(0x7FB800+plane*0x400+id*4+k,1)==b.Cpu.Read(0x7FB800+plane*0x400+old*4+k,1),"Jehk collision plane mismatch");}
  SystematicBossStageBChecks.Machine expected=null;
  foreach(var bytes in new[]{control,r}){var m=new SystematicBossStageBChecks.Machine(bytes);m.Flags[0x3F]=4;m.Door(0x304);m.Run(0x6BB);Check(m.Flags[0x3F]==6&&m.Doors.Last()==0x38&&m.HPHeals==1&&m.MPHeals==1,"Jehk native reward/return/recovery");if(expected==null)expected=m;else Check(m.Flags.SequenceEqual(expected.Flags)&&m.Items.SequenceEqual(expected.Items)&&m.Orbs==expected.Orbs&&m.PrizeWrites==expected.PrizeWrites&&m.Doors.SequenceEqual(expected.Doors),"Jehk owned completion differs");var saved=m.Reload(0x304);Check(VanillaMapUtil.getObjects(bytes,72).All(actor=>saved.Flags[actor.getEventVisFlag()]<actor.getEventVisMinimum()||saved.Flags[actor.getEventVisFlag()]>actor.getEventVisMaximum()),"Cleared reload respawn");int prizes=saved.PrizeWrites,orbs=saved.Orbs;saved.Run(0x6BB);Check(saved.PrizeWrites==prizes&&saved.Orbs==orbs,"Duplicate Jehk reward");}
  foreach(int hp in new[]{0,100})Check(DoppelgangerAutosaveChecks.Probe(r,0x304,hp).SequenceEqual(DoppelgangerAutosaveChecks.Probe(control,0x304,hp)),"Jehk native autosave policy changed");
  return result+"; two native collision planes, hidden shadows, unchanged6BB/rewards/return/recovery/cleared SRAM and autosave";
 }
}
