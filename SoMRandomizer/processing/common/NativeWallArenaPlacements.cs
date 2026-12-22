using System;using System.Linq;using System.Collections.Generic;using SoMRandomizer.util;
namespace SoMRandomizer.processing.common {
// Native-wall configurations accepted through geometry, native combat and event equivalence.
// Parent-relative eyes keep their native positioning and accepted target offsets.
public static class NativeWallArenaPlacements {
 public sealed class Layout {public readonly int X,Y,Limit;public Layout(int x,int y,int limit){X=x;Y=y;Limit=limit;}public int FaceEnd {get{return Math.Max(0x170,Limit+0x90);}}}
 public static readonly Dictionary<int,Layout> Layouts=new Dictionary<int,Layout>{
 {361,new Layout(11,10,224)},{290,new Layout(26,38,640)},{226,new Layout(24,32,544)},{260,new Layout(15,9,224)},{79,new Layout(20,15,320)},{347,new Layout(16,10,224)},{46,new Layout(11,7,192)},
 {310,new Layout(13,7,192)},{111,new Layout(14,8,224)},{60,new Layout(15,8,224)},{213,new Layout(19,16,352)},
 {418,new Layout(15,14,320)},{119,new Layout(14,8,224)},{377,new Layout(15,13,224)},{317,new Layout(18,18,352)},
 {237,new Layout(16,14,320)},{100,new Layout(12,17,352)},{340,new Layout(18,10,256)},{488,new Layout(12,8,224)},
 {364,new Layout(10,12,224)},{495,new Layout(15,13,320)},{434,new Layout(15,20,352)},
 {277,new Layout(16,12,256)},{72,new Layout(14,10,256)},{204,new Layout(18,10,256)},
 {244,new Layout(16,11,288)},{143,new Layout(17,34,640)},
 {430,new Layout(23,22,448)},{325,new Layout(18,11,288)},{408,new Layout(14,14,320)},};
 static readonly HashSet<int> Enabled=new HashSet<int>(Layouts.Keys.SelectMany(map=>new byte[]{0x58,0x61}.Where(boss=>Reviewed(map,boss)).Select(boss=>map*256+boss)));
 public static bool Reviewed(int map,byte boss){return Layouts.ContainsKey(map)&&(boss==0x58||boss==0x61)&&!(map==377&&boss==0x61)&&!((map==488||map==364)&&boss==0x58);}
 public static bool Supports(int map,byte boss){return Reviewed(map,boss)&&Enabled.Contains(map*256+boss);}
 public static byte[] Candidates(int map){return new byte[]{0x58,0x61}.Where(b=>Supports(map,b)).ToArray();}
 public static bool Pilot(RandoContext c,int map,byte boss){return c!=null&&Reviewed(map,boss)&&(c.nativeSlimeArenaManualMask&NativeSlimeArenaRendering.ArenaBit(map))!=0;}
 public static bool Has(RandoContext c,int map){return NativeSlimeArenaRendering.Has(c,map)&&Reviewed(map,NativeSlimeArenaRendering.Species(c,map));}
 internal static void Apply(byte[] original,byte[] rom,RandoContext c,int map){
  var expected=original;
  if(map==143||map==377){expected=(byte[])original.Clone();if(map==143){int trigger=VanillaMapUtil.getTriggerOffset(expected,map)+2;for(int n=4;n<8;n++)expected[trigger+n]=0;}else{int refs=VanillaMapUtil.getPiecePlacementOffset(expected,map);expected[refs+6]=0x58;expected[refs+7]=0x1F;}}
  NativeAdditionalBurrowPlacements.RequireScene(expected,rom,c,map);if(c.generatedMaps.ContainsKey(map))throw new InvalidOperationException("Native wall map already owned.");
  NativeAdditionalBg2Placements.PrepareLayers(rom,map,NativeSlimeArenaRendering.Species(c,map));
  if(map==434)VanillaBossMaps.HYDRA.process(rom,0x57);
  var slot=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map);int index=map==72||map==361?0:slot.originalObjNum;var objects=VanillaMapUtil.getObjects(rom,map);var target=objects[index];
  if(map==430){
   // These are unused vanilla story-party stand-ins, not the post-victory
   // Watermelon travel NPC (record 3). Open World starts flag41 at2.
   for(int i=4;i<=6;i++){var a=objects[i];if(a.getEventVisFlag()!=0x41||a.getEventVisMinimum()!=3||a.getEventVisMaximum()!=4||a.getEvent()!=0x30+i-4)throw new InvalidOperationException("Snap story actor contract changed.");a.setEventVisFlag(0);a.setEventVisMinimum(15);a.setEventVisMaximum(15);VanillaMapUtil.putObject(rom,a,map,i);}
  }
  // Both eyes, both BG2 render owners AND both native eye sprite owners need
  // six helper slots (native drivers 7EC3/8009/8374/83D8/8138/821B). Count a
  // conservative maximum during the boss's visibility interval, preserving
  // dormant NPC records rather than reserving slots for impossible overlaps.
  int active=objects.Count(a=>a.getEventVisFlag()==0?a.getEventVisMinimum()==0:a.getEventVisFlag()!=target.getEventVisFlag()||a.getEventVisMinimum()<=target.getEventVisMaximum()&&a.getEventVisMaximum()>=target.getEventVisMinimum());
  if(active+6>9)throw new InvalidOperationException("Insufficient native slots for wall parent, six helpers and destination objects.");
  c.workingData.setInt("ConfiguredWallMaximumActors"+map,active+6);
  byte boss=NativeSlimeArenaRendering.Species(c,map);var source=VanillaBossMaps.BY_VANILLA_BOSS_ID[boss];var actor=VanillaMapUtil.getObjects(original,source.originalMapNum)[source.originalObjNum];var p=Layouts[map];
  actor.setXpos((byte)p.X);actor.setYpos((byte)p.Y);actor.setEvent(target.getEvent());actor.setEventVisFlag(target.getEventVisFlag());actor.setEventVisMinimum(target.getEventVisMinimum());actor.setEventVisMaximum(target.getEventVisMaximum());actor.setLayer2Collision(map==434?VanillaDoorUtil.getDoor(rom,0x31A).getLayer2Collision():target.getLayer2Collision());VanillaMapUtil.putObject(rom,actor,map,index);
  int at=VanillaMapUtil.getObjectOffset(rom,map);rom[at]&=0x7F;rom[at+1]&=0x7F;rom[at+3]&=7;rom[at+4]=(byte)((rom[at+4]&0xC0)|0x2E);rom[at+5]=0;if(boss==0x58){rom[0x27DF5]=(byte)p.FaceEnd;rom[0x27DF6]=(byte)(p.FaceEnd>>8);}
 }
 sealed class Code {public List<byte>B=new List<byte>();readonly Dictionary<string,int>L=new Dictionary<string,int>();readonly List<Tuple<int,string>>J=new List<Tuple<int,string>>();public void E(params int[] b){foreach(int n in b)B.Add((byte)n);}public void Long(int op,int at){E(op,at,at>>8,at>>16);}public void Mark(string s){L.Add(s,B.Count);}public void If(int inverse,string s){E(inverse,3,0x82);J.Add(Tuple.Create(B.Count,s));E(0,0);}public byte[] Finish(){foreach(var j in J){int n=L[j.Item2]-j.Item1-2;B[j.Item1]=(byte)n;B[j.Item1+1]=(byte)(n>>8);}return B.ToArray();}}
 internal static void InstallRepeatedFaceThresholds(byte[] rom,RandoContext context)
 {
  if(context.bossEncounters==null)return;
  var walls=context.bossEncounters.Bindings.Where(b=>b.SelectedEncounter==SomVanillaValues.BOSSID_WALLFACE)
   .OrderBy(b=>b.PhysicalMap).ToArray();
  if(walls.Length<2)return;

  const int hook=0x27DF1;
  if(!rom.Skip(hook).Take(4).SequenceEqual(new byte[]{0xBD,0x32,0,0xC9}))
   throw new InvalidOperationException("Unknown Wall Face threshold owner.");

  // Replace only LDA $0032,X / CMP #limit. Each leaf returns the
  // same accumulator and comparison flags as the displaced instructions.
  var code=new Code();
  var slots=BossEncounterRegistry.Destinations().ToDictionary(s=>s.originalMapNum);
  code.Long(0xAF,0x7E00DC);
  foreach(var wall in walls)
  {
   int map=wall.PhysicalMap, arena=wall.TemplateMap;
   int limit=Has(context,map)?Layouts[map].FaceEnd
    : NativeSlimeArenaRendering.IsWall(context,map)&&(map==488||map==489)?0x170
    : slots[arena].wallBossDeathYValue;
   string next="next"+map;
   code.E(0xC9,map,map>>8);
   code.If(0xF0,next);
   code.E(0xBD,0x32,0,0xC9,limit,limit>>8,0x6B);
   code.Mark(next);
  }
  code.E(0xBD,0x32,0,0xC9,context.originalRom[hook+4],context.originalRom[hook+5],0x6B);
  byte[] bytes=code.Finish();
  CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset,bytes.Length);
  int offset=context.workingOffset;
  Array.Copy(bytes,0,rom,offset,bytes.Length);
  context.workingOffset+=bytes.Length;
  rom[hook]=0x22;
  rom[hook+1]=(byte)offset;
  rom[hook+2]=(byte)(offset>>8);
  rom[hook+3]=(byte)(0xC0+(offset>>16));
  rom[hook+4]=rom[hook+5]=0xEA;
 }

 internal static void InstallDescent(byte[] rom,RandoContext c){
  var maps=Layouts.Keys.Where(m=>Has(c,m)&&NativeSlimeArenaRendering.Species(c,m)==0x61).ToArray();if(maps.Length==0)return;byte[] native={0xBD,0x30,0,0x18,0x7D,0x3E,0};int prior=0;
  if(!rom.Skip(0x27E08).Take(7).SequenceEqual(native)){prior=rom[0x27E09]|rom[0x27E0A]<<8|rom[0x27E0B]<<16;bool known=rom[0x27E08]==0x22&&rom.Skip(0x27E0C).Take(3).All(v=>v==0xEA)&&(c.workingData.hasSetting("AcceptedLimeWallDescent")&&prior==c.workingData.getInt("AcceptedLimeWallDescent")||c.workingData.hasSetting("MetalWallLength"+0x27E08)&&prior==MetalMantisWall.DescentHook);if(!known)throw new InvalidOperationException("Unreviewed wall descent hook owner.");}
  var a=new Code();a.E(8,0xC2,0x20,0x48);foreach(int map in maps){a.Long(0xAF,0x7E00DC);a.E(0xC9,map,map>>8);a.If(0xF0,"next"+map);a.E(0xBD,0x80,1,0x29,0xFF,0,0xC9,0x61,0);a.If(0xF0,"fallback");a.E(0xBD,0x32,0,0xC9,Layouts[map].Limit,Layouts[map].Limit>>8);a.If(0xB0,"fallback");a.E(0x9E,0x3E,0,0x9E,0x40,0);a.Mark("next"+map);}
  a.Mark("fallback");a.E(0x68,0x28);if(prior!=0)a.Long(0x22,prior);else a.E(native.Select(v=>(int)v).ToArray());a.E(0x6B);var code=a.Finish();CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,code.Length);int at=c.workingOffset;Array.Copy(code,0,rom,at,code.Length);c.workingOffset+=code.Length;c.workingData.setInt("ConfiguredWallDescent",at+0xC00000);rom[0x27E08]=0x22;rom[0x27E09]=(byte)at;rom[0x27E0A]=(byte)(at>>8);rom[0x27E0B]=(byte)(0xC0+(at>>16));for(int n=4;n<7;n++)rom[0x27E08+n]=0xEA;
 }
}
}
