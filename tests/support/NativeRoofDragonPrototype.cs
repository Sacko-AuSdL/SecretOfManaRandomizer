using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using SoMRandomizer.processing;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;
using SoMRandomizer.config.settings;

// Explicit test-context gate only; no public Random/Plando admission.
public sealed class NativeRoofDragonGenerator : SpellShuffleTestGenerator
{
 public bool Manual;public byte[] BeforeNativeScene;
 static ArenaVramCapture Load(byte[] r,int map){return (ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,new object[]{r,map,0});}
 sealed class Capture : RandoProcessor {readonly NativeRoofDragonGenerator owner;public Capture(NativeRoofDragonGenerator g){owner=g;}protected override string getName(){return "Roof pre-render native AI snapshot";}protected override bool process(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c){owner.BeforeNativeScene=(byte[])r.Clone();return true;}}
 public NativeRoofDragonGenerator(){var steps=(List<RandoProcessor>)typeof(RomGenerator).GetField("modeSpecificHacks",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(this);steps.Insert(steps.FindIndex(p=>p is AcceptedDirectBossPlacements),new Capture(this));}
 public int ReturnMap,GuideX,GuideY;
 protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
 {
  // Exercise the production path: no manual context mask or runtime patches.
  base.generate(o,r,seed,s,c);if(!Manual)return;
  BossArenaGeometry.RequireUnusedEvents(o,c,0x6AC,0x6AE);
  var entry=new EventScript();entry.Jump(0x52E);entry.End();c.replacementEvents[0x6AC]=entry;
  var back=new EventScript();back.Door(0x194);back.End();c.replacementEvents[0x6AE]=back;
  Guide(o,r,92,0,21,38,0,0,0x6AC,false);
  var ready=c.replacementEvents[0x103];DirectDiagnosticProfile.AddSupplies(ready);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);
  var access=new EventScript();access.SetFlag(0x35,4);access.Door(0x194);ready.InsertRange(ready.Count-1,access);
 }
 // Run after RomGenerator serializes replacement pieces and native tables.
 public void FinalizeGuides(byte[] o,byte[] r){
  // One encounter needs only the verified starting guide. Preserve the native
  // post-victory town and its NPCs; completion already owns the return there.
  ReturnMap=VanillaDoorUtil.getDoor(r,0x9C).getTargetMap();GuideX=GuideY=-1;
  CheckGuide(r,92,21,38,2);
 }
 static void Guide(byte[] o,byte[] r,int map,int index,int x,int y,int flag,int clear,int ev,bool layer){if(VanillaMapUtil.getObjects(r,map).Count<=index)throw new Exception("No owned diagnostic NPC slot");var n=VanillaMapUtil.getObjects(o,91)[0];n.setLayer2Collision(layer);n.setXpos((byte)x);n.setYpos((byte)y);n.setEvent((ushort)ev);if(flag==0)n.setAlwaysVisible();else{n.setEventVisFlag((byte)flag);n.setEventVisMinimum((byte)clear);n.setEventVisMaximum(15);}VanillaMapUtil.putObject(r,n,map,index);}
 static bool Walk(SpellShuffleMachine m,int x,int y,int plane){m.P=0x20;m.DB=0x7E;m.DP=0;m.S=0x1FF;m.X=0;m.Write(0x7E0004,2,1);m.Write(0x7E0006,0,2);m.Write(0x7E000A,0x7F0000,3);m.Write(0x7E000D,0x7FB800,3);m.Write(0x7E0010,0,2);m.Write(0x7E0012,x*16+8,2);m.Write(0x7E0014,y*16+8,2);m.Write(0x7E001A,12,1);m.Write(0x7E001B,plane,1);m.Write(0x7E001E,0,1);m.Write(0x7E001F,1,1);m.Write(0x7E004D,192,1);m.Write(0x7EE00B,plane,1);m.Write(0x7EE02C,1,1);m.Write(0x7EE01C,0,1);m.Write(0x7E00D0,0,1);m.Write(0x7E00FF,0,1);m.Run(0xC1B93E);return(m.P&1)==0;}
 static int[] Find(byte[] r,int map,int x,int y,int plane){var probe=(byte[])r.Clone();var actor=VanillaMapUtil.getObjects(probe,map)[0];actor.setEventVisFlag(0x35);actor.setEventVisMinimum(8);actor.setEventVisMaximum(15);VanillaMapUtil.putObject(probe,actor,map,0);var cap=Load(probe,map);var m=cap.Cpu;for(int radius=1;radius<=8;radius++)for(int dy=-radius;dy<=radius;dy++)for(int dx=-radius;dx<=radius;dx++){if(Math.Abs(dx)+Math.Abs(dy)!=radius)continue;int px=x+dx,py=y+dy;if(px<1||py<1||px>=m.Read(0x7E00C0,2)/16-1||py>=m.Read(0x7E00C2,2)/16-1)continue;if(Walk(m,px,py,plane)&&new[]{new[]{1,0},new[]{-1,0},new[]{0,1},new[]{0,-1}}.Any(d=>Walk(m,px+d[0],py+d[1],plane)))return new[]{px,py};}throw new Exception("No verified reachable return-guide pocket map="+map+" at "+x+","+y+" plane="+plane);}
 public static void CheckGuide(byte[] r,int map,int x,int y,int plane){var m=Load(r,map).Cpu;if(!Walk(m,x,y,plane)||!new[]{new[]{1,0},new[]{-1,0},new[]{0,1},new[]{0,-1}}.Any(d=>Walk(m,x+d[0],y+d[1],plane)))throw new Exception("Diagnostic NPC not naturally approachable");}
 // Independent reference: the stock loader's live BG1/BG2 IDs, definitions
 // and glyphs, composed according to SNES Mode1 depth (BG1 wins ties).
 static int Pixel(byte[] v,int word,int x,int y){if((word&0x4000)!=0)x=7-x;if((word&0x8000)!=0)y=7-y;int a=(word&1023)*32+y*2,n=0;for(int bit=0;bit<4;bit++)n|=((v[a+bit/2*16+bit%2]>>(7-x))&1)<<bit;return n;}
 static int Word(byte[] a,int n){return a[n]|a[n+1]<<8;}
 public static void VerifyNativePriority(byte[] o,NativeSlimeArenaScene s,ArenaVramCapture stock){
  var m=stock.Cpu.Memory;var pal=VanillaPaletteUtil.getMapPaletteSet(o,VanillaMapUtil.getHeader(o,s.Map).getPaletteSet());var colors=new ushort[128];
  for(int bank=1;bank<8;bank++)for(int n=1;n<16;n++){var c=pal.getColor(bank-1,n-1);colors[bank*16+n]=(ushort)(c.getRed()/8|c.getGreen()/8<<5|c.getBlue()/8<<10);}
  int floor=0,sky=0;
  for(int y=0;y<s.Height*16;y++)for(int x=0;x<s.Width*16;x++){
   int cell=y/16*128+x/16,part=y%16/8*2+x%16/8;
   int a=Word(m,0x7FC000+m[0x7F0000+cell]*8+part*2),b=Word(m,0x7FC800+m[0x7F4000+cell]*8+part*2);
   int ai=Pixel(stock.Vram,a,x%8,y%8),bi=Pixel(stock.Vram,b,x%8,y%8);
   bool bg1=ai!=0&&((a&0x2000)!=0||(b&0x2000)==0||bi==0);
   ushort expected=bg1?colors[((a>>10)&7)*16+ai]:bi!=0?colors[((b>>10)&7)*16+bi]:s.Backdrop;
   if(expected!=s.Pixels[y*s.Width*16+x])throw new Exception("Native Mode1 roof depth/pixel mismatch at "+x+","+y+" words="+a.ToString("X4")+","+b.ToString("X4")+" indices="+ai+","+bi+" colors="+expected.ToString("X4")+","+s.Pixels[y*s.Width*16+x].ToString("X4"));
   if(ai!=0&&bi!=0&&(a&0x2000)==(b&0x2000))floor++;if(ai==0&&bi!=0)sky++;
  }
  if(s.Map==100&&(floor<10000||sky<10000))throw new Exception("Roof floor/landscape priority reference not exercised");
  if(s.Graphics.Length>=0x4000||s.Palettes.Length!=s.PaletteCount*32||s.PaletteBase<1||s.PaletteBase+s.PaletteCount>7)throw new Exception("Roof atlas ownership exceeds BG2-6 / native CHR bounds");
 }
 static void Backdrop(byte[] o,byte[] r,int color){
  int native=0x80107+o[VanillaMapUtil.getObjectOffset(o,100)+5]*9;
  if(color!=Word(o,native)||color!=0x728C)throw new Exception("Native roof backdrop reference changed");
  foreach(int map in new[]{100,115,340,364,489})foreach(int record in new[]{0,19,23})foreach(int p in new[]{1,0x21}){
   var m=new SpellShuffleMachine(r){P=p,DB=0x7E,DP=0x200,A=0xAB55,X=record*9,Y=0x1234};m.Write(0x7E00DC,map,2);m.Stops.Add(0xC2AA8C);m.Run(0xC2AA88,true);
   int mask=(p&32)!=0?255:65535,expected=(map==100&&record==0?color:Word(r,0x80107+record*9))&mask;
   if((m.A&mask)!=expected||m.X!=record*9||m.Y!=0x1234||m.S!=0x1FD||m.DB!=0x7E||(m.P&0x7D)!=(p&0x7D))throw new Exception("Backdrop lookup isolation failed map="+map+" record="+record+" p="+p.ToString("X2")+" result="+m.A.ToString("X4")+" expected="+expected.ToString("X4")+" X="+m.X+" Y="+m.Y+" S="+m.S+" DB="+m.DB+" P="+m.P.ToString("X2"));
  }
  var stores=new SpellShuffleMachine(r){P=0,DB=0x7E,DP=0,X=0};stores.Write(0x7E00DC,100,2);stores.Stops.Add(0xC2AA95);stores.Run(0xC2AA88,true);
  foreach(int addr in new[]{0x7E0027,0x7E0600,0x7EDE00})if(stores.Read(addr,2)!=color)throw new Exception("Native backdrop/fade-backup stores bypassed");
 }
 static void Melee(byte[] r,SpellShuffleMachine floor,SpellShuffleMachine stock,int plane){
  // Decode the real native upward Sword tip; body target dimensions come from
  // the actual Fix1 Mesen gameplay trace, not from its visible sprite outline.
  var m=new SpellShuffleMachine(r){P=0,DB=0x7E,X=0x200};m.Write(0x7E0014,0x200,2);m.Write(0x7E0012,0xD4,1);m.Write(0x7EE26A,0x31E2,2);m.Write(0x7EE226,204,2);m.Write(0x7EE26C,0x1000,2);m.Write(0x7EE274,0x8E,1);m.Run(0xC0F227,true);
  int[] weapon={(sbyte)m.Read(0x7EE2C0,1),(sbyte)m.Read(0x7EE2C1,1),m.Read(0x7EE2C2,1),m.Read(0x7EE2C3,1)};
  if(!weapon.SequenceEqual(new[]{-4,-30,8,8}))throw new Exception("Native Sword reference changed");
  int count=0;
  foreach(int x in new[]{11,12})foreach(int y in new[]{20,21}){
   int px=x*16+8,py=y*16+8;
   if(!Walk(floor,x,y,plane)||!Walk(stock,x,y,plane))throw new Exception("Melee origin outside native entry-connected walkway");
   foreach(var d in new[]{new[]{1,0},new[]{-1,0},new[]{0,1},new[]{0,-1}})if(!Walk(floor,x+d[0],y+d[1],plane)||!Walk(stock,x+d[0],y+d[1],plane))throw new Exception("Melee origin lacks native maneuvering floor");
   m=new SpellShuffleMachine(r){P=0,DB=0x7E};m.Write(0x7E0006,px>192?128:0,1);m.Write(0x7E0007,py>304?128:0,1);m.Write(0x7E000A,Math.Abs(px-192),1);m.Write(0x7E000B,Math.Abs(py-304),1);
   for(int n=0;n<4;n++){m.Write(0x7E0010+n,weapon[n],1);m.Write(0x7E0014+n,n<2?0:32,1);}m.Run(0xC1D42A,true);if((m.P&1)==0)count++;
  }
  if(count!=4)throw new Exception("Insufficient native Sword contact origins after roof anchor adjustment");
 }
 public static string Verify(byte[] o,byte[] r,NativeRoofDragonGenerator g,byte[] control,SpellShuffleTestGenerator cg,byte boss){
  if(BossEncounterRegistry.GetRandomPool(VanillaBossMaps.MECHRIDER2).Count(x=>x==boss)!=1)throw new Exception("Roof admission missing or duplicated");
  var c=g.LastContext;var binding=c.bossEncounters.Bindings.Single(b=>b.DestinationMap==100);if(binding.PhysicalMap!=100||binding.Execution!=BossExecutionKind.Direct||binding.Capability!=BossCapabilityStatus.Implemented||c.generatedMaps.ContainsKey(100))throw new Exception("Roof production/native binding incorrect");
  var scene=NativeSlimeArenaScene.Create(o,100);scene.ValidatePixels(o);var cap=Load(r,100);var prior=Load(control,100);
  if(scene.PaletteCount!=5||scene.GlyphCount!=186||scene.TileCount!=73||scene.Width!=48||scene.Height!=40)throw new Exception("Reviewed roof scene changed");
  VerifyNativePriority(o,scene,prior);
  if(!cap.Vram.Take(scene.Graphics.Length).SequenceEqual(scene.Graphics))throw new Exception("Real native loader did not upload exact roof atlas");
  // Compare every actual native collision record, then execute the native
  // movement probe on the complete combat pocket and entry corridor. This
  // avoids repeating identical full-map interpreter sweeps for three subtypes.
  for(int y=0;y<40;y++)for(int x=0;x<48;x++){int oldId=prior.Cpu.Read(0x7F0000+y*128+x,1),id=cap.Cpu.Read(0x7F0000+y*128+x,1);for(int n=0;n<4;n++)if(prior.Cpu.Read(0x7FB800+oldId*4+n,1)!=cap.Cpu.Read(0x7FB800+id*4+n,1))throw new Exception("Actual native BG collision semantics changed");}
  if(!cap.Cpu.Memory.Skip(0x7F4000).Take(128*40).SequenceEqual(prior.Cpu.Memory.Skip(0x7F4000).Take(128*40))||!cap.Cpu.Memory.Skip(0x7FBC00).Take(768).SequenceEqual(prior.Cpu.Memory.Skip(0x7FBC00).Take(768)))throw new Exception("Native foreground collision changed");
  var a=VanillaMapUtil.getObjects(r,100);var b=VanillaMapUtil.getObjects(control,100);if(a.Count!=2||a[0].getSpecies()!=boss||a[0].getEvent()!=0x52F||a[0].getEventVisFlag()!=b[0].getEventVisFlag()||a[0].getLayer2Collision()!=b[0].getLayer2Collision()||a[1].ToString()!=b[1].ToString())throw new Exception("Roof actor/NPC/event ownership changed");
  var entry=VanillaDoorUtil.getDoor(r,0x35D);int entryPlane=entry.getLayer2Collision()?3:2;
  if(a[0].getXpos()!=12||a[0].getYpos()!=19)throw new Exception("Reviewed roof anchor changed");
  for(int x=10;x<=14;x++)for(int y=18;y<=21;y++)if(!Walk(cap.Cpu,x,y,entryPlane)||!Walk(prior.Cpu,x,y,entryPlane))throw new Exception("Roof connected combat/approach floor inaccessible");
  Melee(r,cap.Cpu,prior.Cpu,entryPlane);
  for(int x=12;x<=entry.getXpos();x++)if(!Walk(cap.Cpu,x,20,entryPlane)||!Walk(prior.Cpu,x,20,entryPlane))throw new Exception("Native roof entry corridor disconnected");
  foreach(int table in new[]{0x84000,0x85000,0x87000})if(!r.Skip(table+200).Take(4).SequenceEqual(control.Skip(table+200).Take(4)))throw new Exception("Adjacent roof pointer changed");
  if(!r.Skip(0x83000).Take(0x1000).SequenceEqual(control.Skip(0x83000).Take(0x1000)))throw new Exception("Roof entry/return door changed");
  var m=cap.Cpu;var bg=cap.Vram.Take(0x4000).ToArray();foreach(int resource in boss==0x6E?new[]{9,10}:new[]{1,2}){m.P=0;m.DB=0x7E;m.DP=0x200;m.S=0x1FF;m.A=resource;cap.Written.Clear();m.Run(0xC22614,true);if(cap.Written.Count==0||!cap.Written.All(p=>(resource==1||resource==10)?p>=0x4000&&p<0x7000:p>=0xC000))throw new Exception("Roof dragon resource conflict");}if(!bg.SequenceEqual(cap.Vram.Take(0x4000)))throw new Exception("Dragon overwrites roof");
  // Normal generation relocates shared fix trampolines before this stage.
  // Compare against this encounter's own completed native initialization,
  // proving that the renderer adds no AI, attack, hitbox or coordinate patch.
  if(g.BeforeNativeScene==null)throw new Exception("Missing pre-render snapshot");
  for(int n=0x20000;n<0x30000;n++)if((n<0x2AA88||n>=0x2AA8C)&&r[n]!=g.BeforeNativeScene[n])throw new Exception("Roof changed native C2 outside scoped backdrop lookup");
  Backdrop(o,r,scene.Backdrop);
  int init=0x10000+(o[0x20046+boss*2]|o[0x20047+boss*2]<<8);if(!r.Skip(init).Take(16).SequenceEqual(o.Skip(init).Take(16)))throw new Exception("Native dragon subtype/controller initializer changed");
  foreach(var ev in c.replacementEvents)if(!cg.LastContext.replacementEvents.ContainsKey(ev.Key)||!ev.Value.SequenceEqual(cg.LastContext.replacementEvents[ev.Key]))throw new Exception("Roof event comparison differs at "+ev.Key.ToString("X3"));
  var outcomes=new SystematicBossStageBChecks.Machine[2];int i=0;foreach(var bytes in new[]{r,control}){var e=new SystematicBossStageBChecks.Machine(bytes);e.Flags[0x35]=4;e.Run(0x52E);if(e.Map!=100||e.Flags[0x35]!=5)throw new Exception("Native roof entry");e.Run(0x52F);if(e.Flags[0x35]!=8||e.Orbs!=1)throw new Exception("Native roof completion");var reload=e.Reload(0x9C);int orbs=reload.Orbs,items=reload.Items.Count;reload.Run(0x52E);if(reload.Map==100||reload.Orbs!=orbs||reload.Items.Count!=items)throw new Exception("Roof cleared reentry/reload");outcomes[i++]=reload;}if(!outcomes[0].Flags.SequenceEqual(outcomes[1].Flags)||!outcomes[0].Items.SequenceEqual(outcomes[1].Items)||outcomes[0].Map!=outcomes[1].Map)throw new Exception("Roof reward/return ownership differs");
  return "PASS production roof "+boss.ToString("X2")+": exact five-bank Mode1 native scenery and both collision planes, unchanged doors/events/NPC/allocation/AI, native CHR ownership, completion/clear/reload, accepted Fix2 implementation; native production admission.";
 }
}
