using System;using System.Linq;using System.Reflection;using SoMRandomizer.processing.common;
public static class NativeThunderBg2Checks {
 static void Check(bool yes,string s){if(!yes)throw new Exception(s);}
 static ArenaVramCapture Load(byte[] rom,int phase){var copy=(byte[])rom.Clone();var actor=VanillaMapUtil.getObjects(copy,226)[0];actor.setEventVisMinimum((byte)phase);actor.setEventVisMaximum((byte)phase);VanillaMapUtil.putObject(copy,actor,226,0);return(ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public).Invoke(null,new object[]{copy,226,0});}
 public static string Run(byte[] o,byte[] r,NativeBg2FortressGenerator g,byte[] control,NativeBg2FortressGenerator cg,int boss){
  var c=g.LastContext;var binding=c.bossEncounters.Bindings.Single(b=>b.DestinationMap==226);
  Check(binding.PhysicalMap==226&&binding.Execution==BossExecutionKind.Direct&&!c.generatedMaps.ContainsKey(226),"Not native Thunder execution");
  Check(binding.Capability==BossCapabilityStatus.Implemented&&BossEncounterRegistry.GetRandomPool(VanillaBossMaps.THUNDERGIGAS).Contains((byte)boss),"Thunder production admission missing");
  foreach(byte pending in new byte[]{0x73,0x75,0x77,0x6E})Check(!BossEncounterRegistry.GetRandomPool(VanillaBossMaps.FIREGIGAS).Contains(pending),"Unaccepted Fire placement admitted");
  var actor=VanillaMapUtil.getObjects(r,226).Single();var old=VanillaMapUtil.getObjects(control,226).Single();
  Check(actor.getSpecies()==boss&&actor.getEvent()==0x5F5&&actor.getEventVisFlag()==0x46&&actor.getEventVisMinimum()==old.getEventVisMinimum()&&actor.getEventVisMaximum()==old.getEventVisMaximum()&&actor.getLayer2Collision()==old.getLayer2Collision(),"Native encounter ownership changed: "+actor.ToString()+" reference="+old.ToString());
  Check(actor.getXpos()==24&&actor.getYpos()==32,"Thunder actor not on reviewed native floor");
  var closed=NativeSlimeArenaScene.Create(o,226,4,true,1);var opened=NativeSlimeArenaScene.Create(o,226,5,true,1);closed.ShareAtlas(o,opened);
  Check(closed.PaletteCount==5&&closed.GlyphCount<512&&closed.TileCount<192,"Thunder resource capacity changed");
  foreach(int later in Enumerable.Range(6,10))foreach(bool fg in new[]{false,true})Check(NativeSlimeArenaScene.Layer(o,226,fg,5).SequenceEqual(NativeSlimeArenaScene.Layer(o,226,fg,later)),"Later Pure Lands progression requires another scene state");
  var walk=typeof(NativeRoofDragonGenerator).GetMethod("Walk",BindingFlags.Static|BindingFlags.NonPublic);
  foreach(int state in new[]{4,5}){
   var scene=state==4?closed:opened;scene.ValidatePixels(o);var a=Load(r,state);var b=Load(control,state);var m=a.Cpu;var n=b.Cpu;
   Check(a.Vram.Take(scene.Graphics.Length).SequenceEqual(scene.Graphics),"Packed scene atlas mismatch");
   Check(m.Memory.Skip(0x7E0620).Take(scene.Palettes.Length).SequenceEqual(scene.Palettes),"Packed scene palette mismatch");
   Check(m.Memory.Skip(0x7F4000).Take(0x4000).SequenceEqual(n.Memory.Skip(0x7F4000).Take(0x4000)),"Native foreground IDs changed");
   for(int plane=0;plane<2;plane++)for(int y=0;y<scene.Height;y++)for(int x=0;x<scene.Width;x++){int id=m.Read(0x7F0000+plane*0x4000+y*128+x,1),before=n.Read(0x7F0000+plane*0x4000+y*128+x,1);for(int k=0;k<4;k++)Check(m.Read(0x7FB800+plane*0x400+id*4+k,1)==n.Read(0x7FB800+plane*0x400+before*4+k,1),"Native door/floor collision changed in state "+state);}
   for(int y=30;y<=34;y++)for(int x=22;x<=26;x++)Check((bool)walk.Invoke(null,new object[]{m,x,y,2}),"Thunder melee/attack pocket blocked");
   for(int p=0;p<1536;p+=2)Check(m.Read(0x7FC800+p,2)==0x300,"Thunder foreground can enter boss BG2 after menu return");
   m.P=0x20;m.DB=0;m.DP=0;m.S=0x1FF;m.Write(0x7E0021,0x1F,1);m.Stops.Add(0xC0BC4A);m.Run(0xC0BC45,true);m.Stops.Clear();Check((m.Read(0x7E0021,1)&2)==(state==4?2:0),"Combat/cleared BG2 ownership inverted");
  }
  var graphics=Load(r,4);var cpu=graphics.Cpu;var terrain=graphics.Vram.Take(0x4000).ToArray();
  foreach(int resource in boss==0x79?new[]{0x17,0x26}:boss==0x6E?new[]{9,10}:new[]{1,2}){
   cpu.P=0;cpu.DB=0x7E;cpu.DP=0x200;cpu.S=0x1FF;cpu.A=resource;graphics.Written.Clear();cpu.Run(0xC22614,true);bool body=boss==0x79||resource==1||resource==10;
   Check(graphics.Written.Count>0&&graphics.Written.All(p=>body?p>=0x4000&&p<0x7000:p>=0xC000),"Native boss graphics resource overlaps scene ownership");
  }
  Check(graphics.Vram.Take(0x4000).SequenceEqual(terrain),"Native body resource damages scenery");
  int source=0x10000+(o[0x20046+boss*2]|o[0x20047+boss*2]<<8);Check(r.Skip(source).Take(16).SequenceEqual(o.Skip(source).Take(16)),"Native boss AI initializer changed");
  Check(VanillaMapUtil.makeMapPieceReference(VanillaMapUtil.getMapPieceReference(r,226)).SequenceEqual(VanillaMapUtil.makeMapPieceReference(VanillaMapUtil.getMapPieceReference(control,226)))&&VanillaMapUtil.getTriggers(r,226).SequenceEqual(VanillaMapUtil.getTriggers(control,226)),"Native Thunder piece/portal identity changed");
  Check(r.Skip(0x83000).Take(0x1000).SequenceEqual(control.Skip(0x83000).Take(0x1000)),"Native entry/exit doors changed");
  foreach(var ev in c.replacementEvents)Check(cg.LastContext.replacementEvents.ContainsKey(ev.Key)&&ev.Value.SequenceEqual(cg.LastContext.replacementEvents[ev.Key]),"Destination event recipe changed");
  foreach(int state in new[]{4,5}){var results=new SystematicBossStageBChecks.Machine[2];int j=0;foreach(var rom in new[]{control,r}){var e=new SystematicBossStageBChecks.Machine(rom);e.Map=226;e.Flags[0x46]=(byte)state;if(state==4)e.Run(0x5F5);var saved=e.Reload(0x3A5);Check(saved.Flags[0x46]>=5,"Clear state lost");Check(actor.getEventVisMaximum()<saved.Flags[0x46],"Cleared actor respawned");results[j++]=saved;}Check(results[0].Flags.SequenceEqual(results[1].Flags)&&results[0].Items.SequenceEqual(results[1].Items)&&results[0].Orbs==results[1].Orbs&&results[0].Doors.SequenceEqual(results[1].Doors)&&results[0].Map==results[1].Map,"Native Pure Lands reward/continuation mismatch");}
  if(boss==0x79)typeof(NativeBg2AdmissionChecks).GetMethod("Fade",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{o,r,226});
  for(int alive=-1;alive<3;alive++){var m=new SpellShuffleMachine(r){P=0x20};m.Write(0x7E00DC,226,2);for(int n=0;n<3;n++){m.Write(0x7EE000+n*512,1,1);m.Write(0x7EE191+n*512,n==alive?0:128,1);}m.Stops.Add(0x01E76D);m.Run(0xC1942F,true);Check(m.Visits.Contains(0x01E76D)==(alive==-1),"Native party defeat dispatch changed");if(alive==-1)Check(m.A==0x7FF,"Native Game Over changed");}
  return "PASS native Thunder "+boss.ToString("X2")+": shared five-bank/344-glyph scene, combat4/clear5 pixels and both collision planes, native portals/events/rewards/save, connected melee floor, no foreground BG2 redraw.";
 }
}
