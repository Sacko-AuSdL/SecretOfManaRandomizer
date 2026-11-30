using System;
using System.Linq;
using System.Reflection;
using SoMRandomizer.processing.common;

public static class NativeLandingAdmissionChecks
{
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 public static string Policies(){
  var slots=BossEncounterRegistry.Destinations();
  foreach(byte boss in new byte[]{0x5B,0x5D,0x6B,0x76})Check(slots.Count(s=>BossEncounterRegistry.GetRandomPool(s).Contains(boss))==38,"Tiger/beak coverage incomplete");
  foreach(var p in new[]{new[]{317,0x58},new[]{237,0x75},new[]{340,0x58},new[]{340,0x61},new[]{340,0x75},new[]{226,0x58},new[]{226,0x73},new[]{226,0x75}})
   Check(!BossEncounterRegistry.GetRandomPool(slots.Single(s=>s.originalMapNum==p[0])).Contains((byte)p[1]),"Disabled authentic-arena prototype admitted");
  return "PASS Spikey Tiger, Blue Spike, Spring Beak and Axe Beak each cover all 38 destinations; all eight authentic imports remain disabled.";
 }
 static bool Walk(SpellShuffleMachine m,int x,int y){return (bool)typeof(VampireArenaChecks).GetMethod("Walk",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{m,x,y,m.Read(0x7E00C0,2)/16,m.Read(0x7E00C2,2)/16});}
 public static string Run(byte[] o,byte[] r,SpellShuffleTestGenerator g,byte[] reference,SpellShuffleTestGenerator cg,int map,int boss,int referenceBoss)
 {
  var c=g.LastContext;var binding=c.bossEncounters.Bindings.Single(b=>b.DestinationMap==map);Check(binding.PhysicalMap==map&&binding.Execution==BossExecutionKind.Direct&&!c.generatedMaps.ContainsKey(map),"Non-native execution");
  var a=VanillaMapUtil.getObjects(r,map)[0];var prior=VanillaMapUtil.getObjects(reference,map)[0];Check(a.getSpecies()==boss&&a.getEvent()==prior.getEvent()&&a.getEventVisFlag()==prior.getEventVisFlag()&&a.getEventVisMinimum()==prior.getEventVisMinimum()&&a.getEventVisMaximum()==prior.getEventVisMaximum()&&a.getLayer2Collision()==prior.getLayer2Collision(),"Destination actor contract differs");
  int at=VanillaMapUtil.getObjectOffset(r,map),before=VanillaMapUtil.getObjectOffset(reference,map);Check(r.Skip(at).Take(8).SequenceEqual(reference.Skip(before).Take(8)),"Accepted display/header differs");
  foreach(int table in new[]{0x84000,0x85000,0x87000})Check(r.Skip(table+map*2).Take(4).SequenceEqual(reference.Skip(table+map*2).Take(4)),"Native allocation changed");
  foreach(var p in c.replacementEvents)Check(cg.LastContext.replacementEvents.ContainsKey(p.Key)&&p.Value.SequenceEqual(cg.LastContext.replacementEvents[p.Key]),"Event script changed: "+p.Key.ToString("X3"));
  Check(r.Skip(0x83000).Take(0x1000).SequenceEqual(reference.Skip(0x83000).Take(0x1000)),"Native door changed");
  var cap=(ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public).Invoke(null,new object[]{r,map,0});var m=cap.Cpu;
  var rc=(ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public).Invoke(null,new object[]{reference,map,0});
  Check(cap.Vram.SequenceEqual(rc.Vram)&&m.Memory.Skip(0x7FB800).Take(0x1000).SequenceEqual(rc.Cpu.Memory.Skip(0x7FB800).Take(0x1000)),"Native scenery/collision/composition differs from accepted reference");
  int init=0x10000+(o[0x20046+boss*2]|o[0x20047+boss*2]<<8);Check(r.Skip(init).Take(16).SequenceEqual(o.Skip(init).Take(16)),"Native subtype/controller/resource initializer changed");
  int[] owned;
  if(map==377){
   owned=new int[0];Check(NativeSlimeArenaRendering.IsBg2Boss((byte)boss)&&NativeSlimeArenaRendering.IsBg2Boss((byte)referenceBoss),"Not common dragon controller");
   var bg=cap.Vram.Take(0x4000).ToArray();var collision=m.Memory.Skip(0x7FB800).Take(0x1000).ToArray();
   foreach(int resource in new[]{1,2}){m.P=0;m.DB=0x7E;m.DP=0x200;m.S=0x1FF;m.A=resource;cap.Written.Clear();m.Run(0xC22614,true);Check(cap.Written.Count>0&&cap.Written.All(x=>resource==1?x>=0x4000&&x<0x7000:x>=0xC000),"Native dragon resource ownership conflict");}
   Check(bg.SequenceEqual(cap.Vram.Take(0x4000))&&collision.SequenceEqual(m.Memory.Skip(0x7FB800).Take(0x1000)),"Dragon load changes scenery/collision");
   for(int dx=-2;dx<=2;dx++)for(int dy=-2;dy<=2;dy++)Check(Walk(m,a.getXpos()+dx,a.getYpos()+dy),"Dragon combat floor inaccessible");
   Check(a.getXpos()==prior.getXpos()&&a.getYpos()==prior.getYpos(),"Accepted dragon anchor differs");
  }else{
   var targets=NativeAdditionalLandingPlacements.Targets(map,boss);int[] xs=NativeArenaLandings.X(boss),ys=NativeArenaLandings.Y(boss);var rx=NativeArenaLandings.X(referenceBoss);var ry=NativeArenaLandings.Y(referenceBoss);var refTargets=Enumerable.Range(0,rx.Length).Select(i=>new DirectBossSpawn((byte)((reference[rx[i]]|reference[rx[i]+1]<<8)/16),(byte)((reference[ry[i]]|reference[ry[i]+1]<<8)/16))).ToArray();
   Check(targets.Length==xs.Length&&targets.Length==ys.Length,"Native target count differs");
   for(int i=0;i<targets.Length;i++){
    Check(targets[i].X==refTargets[i].X&&targets[i].Y==refTargets[i].Y,"Accepted same-destination target order differs");
    Check((r[xs[i]]|r[xs[i]+1]<<8)==targets[i].X*16&&(r[ys[i]]|r[ys[i]+1]<<8)==targets[i].Y*16,"Effective target differs");
    // Compare actual native movement probes at all nine approach cells,
    // including accepted perch/spike geometry, rather than rectangle bounds.
    bool approach=false;for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++){bool pass=Walk(m,targets[i].X+dx,targets[i].Y+dy);Check(pass==Walk(rc.Cpu,targets[i].X+dx,targets[i].Y+dy),"Native approach geometry changed");approach|=pass;}Check(approach,"Target has no native attack approach");
    if(xs[i]<0x30000){var setter=new SpellShuffleMachine(r){P=0,DP=0x200,DB=0x7E,Y=1};setter.Write(0x7E0287,0xE600,2);setter.Write(0x7E0230,xs[i]-3+0xC00000,3);setter.Run(0xC23922,true);Check(setter.Read(0x7EE62B,2)==targets[i].X*16&&setter.Y==5,"Native actual landing setter failed");}
   }
   owned=xs.Concat(ys).Concat(NativeArenaLandings.X(referenceBoss)).Concat(NativeArenaLandings.Y(referenceBoss)).ToArray();
   Check(targets.Select(p=>p.Y).Max()-targets.Select(p=>p.Y).Min()>=(map==361?0:4),"Accepted destination coverage collapsed");
   if(map==361)Check(c.workingData.get("BossEntryDelayMaps").Split(',').Contains("361"),"Native Ice group entry delay missing");
  }
  for(int p=0x20000;p<0x30000;p++)if(!owned.Any(x=>p==x||p==x+1))Check(r[p]==reference[p],"Unowned native AI/hitbox/attack mutation "+p.ToString("X6"));
  int door=map==361?0x2C2:map==277?0x144:map==72?0x304:0x345;
  foreach(int hp in new[]{0,100})Check(DoppelgangerAutosaveChecks.Probe(r,door,hp).SequenceEqual(DoppelgangerAutosaveChecks.Probe(reference,door,hp)),"Native autosave/party-defeat guard differs");
  var outcomes=new SystematicBossStageBChecks.Machine[2];int index=0;
  foreach(var bytes in new[]{r,reference}){
   var e=new SystematicBossStageBChecks.Machine(bytes);e.Flags[0xA0]=0;e.Flags[0x26]=0;e.Flags[0x56]=0;e.Flags[0x3F]=4;e.Flags[0x58]=0;e.Flags[0x34]=3;
   if(map==361)e.Run(0x669);else if(map==377)e.Run(0x51D);else{e.Door(door);if(map==277)e.Run(0x232);}Check(e.Map==map,"Native entry does not reach destination");
   e.Run(a.getEvent());int flag=map==361?0x26:map==277?0xA0:map==72?0x3F:0x58,clear=map==361?3:map==72?6:1;
   Check(e.Flags[flag]==clear,"Location completion flag incorrect");int vis=e.Flags[a.getEventVisFlag()];Check(vis<a.getEventVisMinimum()||vis>a.getEventVisMaximum(),"Cleared native boss can respawn");
   int count=e.Orbs,items=e.Items.Count;var saved=e.Reload(map==361?0x2C3:map==277?0x146:map==72?0x38:0x345);Check(saved.Flags.SequenceEqual(e.Flags),"Save lost progression");
   if(map==361){saved.Door(0x2C0);saved.Run(0x668);saved.Run(0x669);}else if(map==277){saved.Door(0x147);saved.Run(0x232);}else if(map==72)saved.Run(0x6BA);else saved.Run(0x51D);
   Check(saved.Orbs==count&&saved.Items.Count==items,"Re-entry duplicates location rewards");outcomes[index++]=saved;
  }
  Check(outcomes[0].Flags.SequenceEqual(outcomes[1].Flags)&&outcomes[0].Items.SequenceEqual(outcomes[1].Items)&&outcomes[0].Orbs==outcomes[1].Orbs&&outcomes[0].Map==outcomes[1].Map,"Native reward/return/reload outcome differs from accepted reference");
  return "PASS "+map+":"+boss.ToString("X2")+": accepted geometry/render profile, native source controller/resources, complete target/approach probes, unchanged AI/hitboxes/events/doors/allocations, native reward/exit/reentry/autosave/defeat equivalence; no new manual pass claimed.";
 }
}
