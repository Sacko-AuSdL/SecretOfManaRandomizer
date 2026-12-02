using System;using System.Linq;using System.Collections.Generic;using System.Reflection;using SoMRandomizer.processing;using SoMRandomizer.processing.common;using SoMRandomizer.processing.common.structure;using SoMRandomizer.config.settings;
public sealed class NativeBg2FortressGenerator:SpellShuffleTestGenerator{
 public int Mask;public bool Manual;public int[] Maps;
 static ArenaVramCapture Load(byte[] r,int map){return (ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,new object[]{r,map,0});}
 protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c){base.generate(o,r,seed,s,c);if(!Manual)return;
 BossArenaGeometry.RequireUnusedEvents(o,c,0x6AC,0x6AD,0x6AE);for(int i=0;i<Maps.Length;i++){int map=Maps[i];var e=new EventScript();if(map==237)e.Jump(0x4A3);else if(map==364)e.Jump(0x66B);else if(map==100)e.Jump(0x52E);else e.Door(0x153);e.End();c.replacementEvents[0x6AC+i]=e;
 var npc=VanillaMapUtil.getObjects(o,91)[0];npc.setAlwaysVisible();npc.setLayer2Collision(false);npc.setXpos((byte)(21+i));npc.setYpos((byte)(38+i));npc.setEvent((ushort)(0x6AC+i));VanillaMapUtil.putObject(r,npc,92,i);}
 var back=new EventScript();back.Door(0x194);back.End();c.replacementEvents[0x6AE]=back;
 if(Maps.Contains(237)){var npc=VanillaMapUtil.getObjects(o,91)[0];npc.setLayer2Collision(false);npc.setXpos(15);npc.setYpos(13);npc.setEvent(0x6AE);npc.setEventVisFlag(0x75);npc.setEventVisMinimum(2);npc.setEventVisMaximum(15);VanillaMapUtil.putObject(r,npc,418,0);}
 if(Maps.Contains(244)){int guideIndex=VanillaMapUtil.getObjects(o,248).FindIndex(a=>a.getEvent()==1&&a.getSpecies()<0x57);if(guideIndex<0)throw new Exception("No generic non-boss enemy slot for diagnostic guide");var cap=Load(r,248);var walk=typeof(NativeRoofDragonGenerator).GetMethod("Walk",BindingFlags.Static|BindingFlags.NonPublic);int[] point=null;for(int radius=1;radius<=5&&point==null;radius++)for(int dy=-radius;dy<=radius&&point==null;dy++)for(int dx=-radius;dx<=radius;dx++){if(Math.Abs(dx)+Math.Abs(dy)!=radius)continue;int x=16+dx,y=49+dy;if((bool)walk.Invoke(null,new object[]{cap.Cpu,x,y,2})&&(bool)walk.Invoke(null,new object[]{cap.Cpu,x+1,y,2})){point=new[]{x,y};break;}}if(point==null)throw new Exception("No accessible return guide pocket");var npc=VanillaMapUtil.getObjects(o,91)[0];npc.setLayer2Collision(false);npc.setXpos((byte)point[0]);npc.setYpos((byte)point[1]);npc.setEvent(0x6AE);npc.setEventVisFlag(0x4E);npc.setEventVisMinimum(2);npc.setEventVisMaximum(15);VanillaMapUtil.putObject(r,npc,248,guideIndex);}
 var ready=c.replacementEvents[0x103];DirectDiagnosticProfile.AddSupplies(ready);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);var access=new EventScript();foreach(byte f in EventFlags.lostContinentElementOrbFlags)access.SetFlag(f,15);access.SetFlag(EventFlags.OPENWORLD_MANAFORT_ACCESSIBLE_FLAG,1);access.SetFlag(0x4E,1);access.SetFlag(0x26,3);access.SetFlag(0x35,4);access.Door(0x194);ready.InsertRange(ready.Count-1,access);
 }
 static int Word(byte[] b,int at){return b[at]|b[at+1]<<8;}
 static int Pixel(byte[] b,int word,int x,int y){if((word&0x4000)!=0)x=7-x;if((word&0x8000)!=0)y=7-y;int n=0,a=(word&1023)*32+y*2;for(int bit=0;bit<4;bit++)n|=((b[a+bit/2*16+bit%2]>>(7-x))&1)<<bit;return n;}
 static void AnimationOwnership(byte[] o,NativeSlimeArenaScene scene,ArenaVramCapture stock){
  var raw=NativeSlimeArenaScene.DecodeNativeBackground(o,scene.Map);var m=stock.Cpu.Memory;int dynamic=0;var used=new HashSet<int>();
  for(int y=0;y<scene.Height*16;y++)for(int x=0;x<scene.Width*16;x++){
   int cell=y/16*128+x/16,n=(y%16/8*2+x%16/8)*2,a=Word(m,0x7FC000+m[0x7F0000+cell]*8+n),b=Word(m,0x7FC800+m[0x7F4000+cell]*8+n),ac=Pixel(raw,a,x%8,y%8),bc=Pixel(raw,b,x%8,y%8);
   bool fg=bc!=0&&(ac==0||((b&0x2000)!=0&&(a&0x2000)==0));int native=fg?((b>>10)&7)*16+bc:ac!=0?((a>>10)&7)*16+ac:0;
   if(native%16!=0)used.Add(native/16);int id=scene.Ids[cell],word=Word(scene.Definitions,id*8+n),index=Pixel(scene.Graphics,word,x%8,y%8),packed=((word>>10)&7)*16+index;
   if(native%16>=12){dynamic++;int[] banks=scene.Map==237?new[]{1,2,3,4,7}:new[]{1,2,3,4,5};int expected=(Array.IndexOf(banks,native/16)+2)*16+native%16;if(packed!=expected)throw new Exception("Native animated colour/group remapped "+native+" -> "+packed+" expected "+expected);}
   else if(packed%16>=12)throw new Exception("Static colour aliases animated palette slot");
  }
  Console.WriteLine("NATIVE_SOURCE_PALETTES "+scene.Map+" "+String.Join(",",used.OrderBy(x=>x)));if(dynamic==0)throw new Exception("Animated native colour reference not exercised");
 }
 static void CycleHook(byte[] r,int map){
  foreach(int room in new[]{237,244,100,488})foreach(int bank in new[]{0xE0,0x1E0,0x40})foreach(int type in new[]{0,1})foreach(int status in new[]{0x20,0x30}){
   var m=new SpellShuffleMachine(r);m.P=status;m.A=type;m.X=0x40;m.Y=0x22;m.DB=0x7E;m.DP=0x200;m.Write(0x7E00DC,room,2);m.Write(0x7ED244,bank,2);m.Write(0x7ED24C,4,1);m.Stops.Add(0xC2BC35);m.Run(0xC2BC30,true);
   int expected=room==map&&bank==0xE0?0:4;if(m.A!=expected||m.X!=0x40||m.Y!=0x22||m.S!=0x1FD||m.DB!=0x7E||m.DP!=0x200||(m.P&0x30)!=status||(m.P&1)!=(type>=1?1:0)||((m.P&2)!=0)!=(expected==0))throw new Exception("Palette cycle hook isolation/register contract "+room+":"+bank);
  }
 }
 public static void BuffyTraversal(byte[] o,byte[] r){
  var native=Load(o,244);var changed=Load(r,244);
  if(!native.Cpu.Memory.Skip(0x7F4000).Take(128*NativeSlimeArenaScene.Create(o,244).Height).SequenceEqual(changed.Cpu.Memory.Skip(0x7F4000).Take(128*NativeSlimeArenaScene.Create(o,244).Height))||!native.Cpu.Memory.Skip(0x7FBC00).Take(768).SequenceEqual(changed.Cpu.Memory.Skip(0x7FBC00).Take(768)))throw new Exception("Buffy foreground geometry/collision differs from native");
  var walk=typeof(NativeRoofDragonGenerator).GetMethod("Walk",BindingFlags.Static|BindingFlags.NonPublic);var scene=NativeSlimeArenaScene.Create(o,244);int legal=0,perimeter=0;
  for(int plane=0;plane<=2;plane+=2)for(int y=1;y<scene.Height-1;y++)for(int x=1;x<scene.Width-1;x++){
   bool a=(bool)walk.Invoke(null,new object[]{native.Cpu,x,y,plane}),b=(bool)walk.Invoke(null,new object[]{changed.Cpu,x,y,plane});if(a!=b)throw new Exception("Buffy traversal regression at "+x+","+y+" plane="+plane);
   if(a){legal++;if(x<12||x>22||y<40)perimeter++;}
  }if(perimeter==0)throw new Exception("Native perimeter traversal not exercised");Console.WriteLine("PASS Buffy native two-plane traversal: "+legal+" walkable probes, "+perimeter+" outside the central encounter pocket; exact foreground collision");
 }
 public static string Verify(byte[] o,byte[] r,NativeBg2FortressGenerator g,byte[] control,SpellShuffleTestGenerator cg,int map,byte boss){
 var binding=g.LastContext.bossEncounters.Bindings.Single(b=>b.DestinationMap==map);bool admitted=BossEncounterRegistry.GetRandomPool(BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map)).Contains(boss);if(admitted!=(map==237||map==244||(map==100||map==364)&&boss==0x6E)||binding.PhysicalMap!=map||binding.Execution!=BossExecutionKind.Direct||binding.Capability!=(admitted?BossCapabilityStatus.Implemented:BossCapabilityStatus.ManualPilot))throw new Exception("Admission/prototype native gate changed");
 var scene=NativeSlimeArenaScene.Create(o,map,3,map==364);scene.ValidatePixels(o);var cap=Load(r,map);var before=Load(control,map);if(map==237||map==244){AnimationOwnership(o,scene,before);CycleHook(r,map);}if(!cap.Vram.Take(scene.Graphics.Length).SequenceEqual(scene.Graphics))throw new Exception("Static atlas upload mismatch");if(scene.GlyphCount>=512||scene.PaletteCount>(map==364?4:5))throw new Exception("Native BG2 resource budget exceeded");
 var objects=VanillaMapUtil.getObjects(r,map);if(map==244&&(objects[0].getXpos()!=17||objects[0].getYpos()!=46))throw new Exception("Buffy northward anchor changed");var native=VanillaMapUtil.getObjects(control,map);if(objects.Count!=native.Count||objects[0].getSpecies()!=boss||objects[0].getEvent()!=native[0].getEvent()||objects[0].getEventVisFlag()!=native[0].getEventVisFlag()||objects[0].getEventVisMinimum()!=native[0].getEventVisMinimum()||objects[0].getEventVisMaximum()!=native[0].getEventVisMaximum())throw new Exception("Native actor/callback/visibility ownership changed");
 for(int y=0;y<scene.Height;y++)for(int x=0;x<scene.Width;x++){int id=cap.Cpu.Read(0x7F0000+y*128+x,1),old=before.Cpu.Read(0x7F0000+y*128+x,1);for(int n=0;n<4;n++)if(cap.Cpu.Read(0x7FB800+id*4+n,1)!=before.Cpu.Read(0x7FB800+old*4+n,1))throw new Exception("Native collision changed map="+map+" cell="+x+","+y+" part="+n+" id="+id+" native="+old+" byte="+cap.Cpu.Read(0x7FB800+id*4+n,1)+"/"+before.Cpu.Read(0x7FB800+old*4+n,1));}

 var walk=typeof(NativeRoofDragonGenerator).GetMethod("Walk",BindingFlags.Static|BindingFlags.NonPublic);int px=objects[0].getXpos(),py=objects[0].getYpos();int door=map==237?0x3F6:map==244?0x153:map==364?0x2CA:0x35D;int plane=VanillaDoorUtil.getDoor(r,door).getLayer2Collision()?3:2;for(int y=map==100?-1:-2;y<=2;y++)for(int x=-2;x<=2;x++)if(!(bool)walk.Invoke(null,new object[]{cap.Cpu,px+x,py+y,plane}))throw new Exception("Five-cell native attack pocket inaccessible "+(px+x)+","+(py+y));
 foreach(var ev in g.LastContext.replacementEvents)if(!cg.LastContext.replacementEvents.ContainsKey(ev.Key)||!ev.Value.SequenceEqual(cg.LastContext.replacementEvents[ev.Key]))throw new Exception("Destination event changed");if(!r.Skip(0x83000).Take(0x5000).SequenceEqual(control.Skip(0x83000).Take(0x5000)))throw new Exception("Native doors/map pointers changed");
 foreach(int resource in boss==0x6E?new[]{9,10}:new[]{1,2}){var m=cap.Cpu;m.P=0;m.DB=0x7E;m.DP=0x200;m.S=0x1FF;m.A=resource;cap.Written.Clear();m.Run(0xC22614,true);bool body=resource==1||resource==10;if(cap.Written.Count==0||!cap.Written.All(p=>body?p>=0x4000&&p<0x7000:p>=0xC000))throw new Exception("Native CHR ownership conflict");}
 int source=0x10000+(o[0x20046+boss*2]|o[0x20047+boss*2]<<8);if(!r.Skip(source).Take(16).SequenceEqual(o.Skip(source).Take(16)))throw new Exception("Native AI initializer changed");
 return (admitted?"PASS production ":"PASS gated ")+map+":"+boss.ToString("X2")+" scene="+scene.PaletteCount+"/"+scene.GlyphCount+"/"+scene.TileCount+" anchor="+px+","+py+"; native geometry/collision, resources/AI, actor/event/door ownership";
 }
}
