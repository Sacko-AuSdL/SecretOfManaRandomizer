using System;
using System.Linq;
using System.Reflection;
using SoMRandomizer.processing.common;

public static class NativeBg2AdmissionChecks
{
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 static ArenaVramCapture Load(byte[] r,int map){return (ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,new object[]{r,map,0});}
 static bool Walk(SpellShuffleMachine m,int x,int y){return (bool)typeof(VampireArenaChecks).GetMethod("Walk",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{m,x,y,m.Read(0x7E00C0,2)/16,m.Read(0x7E00C2,2)/16});}
 static void Reset(SpellShuffleMachine m){m.P=0;m.DB=0x7E;m.DP=0x200;m.S=0x1FF;}
 public static string Run(byte[] o,byte[] r,SpellShuffleTestGenerator g,byte[] control,SpellShuffleTestGenerator cg,int map,int boss)
 {
  var c=g.LastContext;var b=c.bossEncounters.Bindings.Single(x=>x.DestinationMap==map);Check(b.PhysicalMap==map&&b.Execution==BossExecutionKind.Direct&&!c.generatedMaps.ContainsKey(map),"Not native direct execution");
  var a=VanillaMapUtil.getObjects(r,map)[0];var prior=VanillaMapUtil.getObjects(control,map)[0];Check(a.getSpecies()==boss&&a.getEvent()==prior.getEvent()&&a.getEventVisFlag()==prior.getEventVisFlag()&&a.getEventVisMinimum()==prior.getEventVisMinimum()&&a.getEventVisMaximum()==prior.getEventVisMaximum()&&a.getLayer2Collision()==prior.getLayer2Collision(),"Destination actor/reward owner differs");
  foreach(int table in new[]{0x84000,0x85000,0x87000})Check(r.Skip(table+map*2).Take(4).SequenceEqual(control.Skip(table+map*2).Take(4)),"Adjacent map allocation differs");
  Check(r.Skip(0x83000).Take(0x1000).SequenceEqual(control.Skip(0x83000).Take(0x1000)),"Native door changed");
  foreach(var p in c.replacementEvents)Check(cg.LastContext.replacementEvents.ContainsKey(p.Key)&&p.Value.SequenceEqual(cg.LastContext.replacementEvents[p.Key]),"Destination event/reward changed "+p.Key.ToString("X3"));
  var cap=Load(r,map);var m=cap.Cpu;var rc=Load(control,map);var bg=cap.Vram.Take(0x4000).ToArray();var ids=m.Memory.Skip(0x7F0000).Take(0x1000).ToArray();var collisions=m.Memory.Skip(0x7FB800).Take(0x1000).ToArray();
  int header=VanillaMapUtil.getObjectOffset(r,map);Check((r[header+4]&63)==0x2E&&r[header+5]==0,"Accepted native BG2 scroll/display missing");
  bool composed=NativeSlimeArenaRendering.Has(c,map);
  if(composed){var scene=NativeSlimeArenaScene.Create(o,map,3,map==364&&boss==0x6E);scene.ValidatePixels(o);if(map==364&&boss==0x6E)Check(cap.Vram.Take(scene.Graphics.Length).SequenceEqual(scene.Graphics),"Native packed atlas upload differs");Check(scene.PaletteCount<=4&&scene.Graphics.Length<=0x4000,"BG2 scene capacity exceeded");}
  else Check(cap.Vram.SequenceEqual(rc.Vram),"Accepted same-destination native scenery differs");
  for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++)Check(Walk(m,a.getXpos()+x,a.getYpos()+y)&&Walk(rc.Cpu,a.getXpos()+x,a.getYpos()+y),"Native 25-cell combat approach inaccessible");
  int init=0x10000+(o[0x20046+boss*2]|o[0x20047+boss*2]<<8);Check(r.Skip(init).Take(16).SequenceEqual(o.Skip(init).Take(16)),"Native species initializer changed");
  if(boss==0x79){foreach(var res in new[]{new[]{0x1D,0x17},new[]{0x1D,0x26},new[]{0x11,0x16},new[]{0x11,0x25}}){Reset(m);m.A=res[1];cap.Written.Clear();m.Run(res[0]==0x11?0xC224C3:0xC22614,true);if(res[0]==0x1D)Check(cap.Written.Count>0&&cap.Written.All(p=>p>=0x4000&&p<0x7000),"Native Lich CHR owner conflict");}Fade(o,r,map);}
  else foreach(int resource in boss==0x6E?new[]{9,10}:new[]{1,2}){Reset(m);m.A=resource;cap.Written.Clear();m.Run(0xC22614,true);bool body=resource==1||resource==10;Check(cap.Written.Count>0&&cap.Written.All(p=>body?p>=0x4000&&p<0x7000:p>=0xC000),"Native dragon CHR owner conflict");}
  Check(bg.SequenceEqual(cap.Vram.Take(0x4000))&&ids.SequenceEqual(m.Memory.Skip(0x7F0000).Take(0x1000))&&collisions.SequenceEqual(m.Memory.Skip(0x7FB800).Take(0x1000)),"Native body load damages scenery/collision");
  Reset(m);m.Write(0x2115,0x80,1);cap.Written.Clear();m.Run(0xC2234B,true);Check(cap.Written.Count==4096&&cap.Written.All(p=>p>=0x7000&&p<0x8000),"Native BG2 canvas overlaps another owner");
  for(int p=0x20000;p<0x30000;p++)if(!(boss==0x79&&p>=0x26EDF&&p<0x26EE8))Check(r[p]==control[p],"Unowned AI/hitbox/native rendering change "+p.ToString("X6"));
  Lifecycle(r,control,map,a.getEvent());
  return "PASS native BG2 "+map+":"+boss.ToString("X2")+": accepted scroll/display, source CHR/canvas/initializer and AI, exact scenery, native 25-cell attack pocket, unchanged location events/doors/rewards/clear/reload/defeat; no manual pass inferred.";
 }
 static void Lifecycle(byte[] r,byte[] control,int map,int death){
  int door=map==361?0x2C2:map==364?0x2CA:0x345,flag=map==377?0x58:0x26,clear=map==361?3:map==364?6:1;
  foreach(int hp in new[]{0,100})Check(DoppelgangerAutosaveChecks.Probe(r,door,hp).SequenceEqual(DoppelgangerAutosaveChecks.Probe(control,door,hp)),"Native autosave/party-defeat policy changed");
  var results=new SystematicBossStageBChecks.Machine[2];int index=0;
  foreach(var bytes in new[]{r,control}){var e=new SystematicBossStageBChecks.Machine(bytes);e.Flags[0x26]=map==364?(byte)3:(byte)0;e.Flags[0x56]=0;e.Flags[0x58]=0;e.Flags[0x34]=3;e.Run(map==361?0x669:map==364?0x66B:0x51D);Check(e.Map==map,"Native entrance failed");e.Run(death);Check(e.Flags[flag]==clear,"Destination completion failed");int orbs=e.Orbs,items=e.Items.Count;var saved=e.Reload(map==361?0x2C3:map==364?0x2CB:0x345);Check(saved.Flags.SequenceEqual(e.Flags),"Saved flags lost");saved.Run(map==361?0x669:map==364?0x66B:0x51D);Check(saved.Orbs==orbs&&saved.Items.Count==items,"Cleared re-entry duplicates prize");results[index++]=saved;}
  Check(results[0].Flags.SequenceEqual(results[1].Flags)&&results[0].Items.SequenceEqual(results[1].Items)&&results[0].Orbs==results[1].Orbs&&results[0].Map==results[1].Map,"Location reward/return/reload differs from accepted reference");
 }
 static int[] FadeRegisters(byte[] r,int map){var m=new SpellShuffleMachine(r){P=1,DB=0x7E,DP=0x200,X=0x1234,Y=0x4567};m.Write(0x7E00DC,map,2);m.Write(0x7E0021,0x17,1);m.Write(0x7E0022,0,1);m.Write(0x7E0023,0x40,1);m.Run(0xC26ECB,true);Check(m.X==0x1234&&m.Y==0x4567&&m.S==0x1FF,"Native fade context changed");var v=new[]{m.Read(0x212C,1),m.Read(0x212D,1),m.Read(0x2131,1)};m.P=0;m.Run(0xC26EEB,true);Check(m.Read(0x212C,1)==0x17&&m.Read(0x212D,1)==0&&m.Read(0x2131,1)==0x40,"Fade did not restore state");return v;}
 static int Word(byte[] r,int p){return r[p]|r[p+1]<<8;}
 static int[] Palette(byte[] r,int dest,bool reverse){var m=new SpellShuffleMachine(r){P=0,DB=0x7E,DP=0x200,X=0x1000};int from=reverse?0:0x44,to=reverse?0x44:0,src=0x20000+Word(r,0x10BB24+from*2);for(int i=0;i<16;i++)m.Write(0x7E0600+dest*32+i*2,Word(r,src+i*2),2);m.Write(0x7E0287,0x1000,2);m.Write(0x7E1000,1,2);m.Write(0x7E109A,54,2);m.Write(0x7E109C,to,2);m.Write(0x7E109E,dest,2);var values=new System.Collections.Generic.List<int>();for(int f=0;f<90;f++){Reset(m);m.X=0x1000;m.Run(0xC2274C,true);values.Add(m.Read(0x7E0600+dest*32+30,2));if((m.P&1)!=0&&m.Read(0x7E1094,2)==6)break;}Check(values.Count>54&&values.Distinct().Count()>15,"Gradual native palette fade collapsed");return values.ToArray();}
 static void Fade(byte[] original,byte[] r,int owner){foreach(int map in new[]{owner,246,340,226}){var actual=FadeRegisters(r,map);Check(actual[0]==0x15&&actual[1]==2&&actual[2]==(map==owner?0x61:0x41),"Scoped native fade/backdrop ownership incorrect");}foreach(int bank in new[]{6,7})foreach(bool reverse in new[]{false,true})Check(Palette(r,bank,reverse).SequenceEqual(Palette(original,bank,reverse)),"Original native fade cadence/palette changed");}
}
