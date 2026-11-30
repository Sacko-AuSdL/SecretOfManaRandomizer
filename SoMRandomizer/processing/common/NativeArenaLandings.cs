using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.processing.common.structure;
namespace SoMRandomizer.processing.common {
// Translation of already accepted landing recipes, preserving each species'
// eleven native target/return operands or the three native cat setters.
public static class NativeArenaLandings {
 public static bool Supports(int map,byte boss){return NativeAdditionalLandingPlacements.Supports(map,boss) || (map==488||map==489)&&(boss==0x5B||boss==0x5D||boss==0x76||boss==0x6B)||map==407&&(boss==0x5D||boss==0x76||boss==0x6B)||map==361&&boss==0x6B;}
 public static int Species(RandoContext c,int map){return NativeAdditionalLandingPlacements.Has(c,map)?NativeAdditionalLandingPlacements.Species(c,map):map==361?AcceptedDirectBossPlacements.IceSingle(c):map==407?AcceptedNativeDoomArena.Boss(c):NativeSlimeArenaRendering.Has(c,map)?NativeSlimeArenaRendering.Species(c,map):-1;}
 public static bool Has(RandoContext c,int map){int boss=Species(c,map);return boss>=0&&Supports(map,(byte)boss);}
 public static int[] X(int boss){return boss==0x6B?new[]{0x2DD24,0x2DCFE,0x2DD11}:boss==0x5B?new[]{0x2DCBA,0x2DCCD,0x2DCE0}:boss==0x5D?AcceptedDirectBossPlacements.BeakX:AcceptedDirectBossPlacements.IceAxeX;}
 public static int[] Y(int boss){return boss==0x6B?new[]{0x2DD29,0x2DD03,0x2DD16}:boss==0x5B?new[]{0x2DCBF,0x2DCD2,0x2DCE5}:boss==0x5D?AcceptedDirectBossPlacements.BeakY:AcceptedDirectBossPlacements.IceAxeY;}
 public static DirectBossSpawn[] Targets(int map,int boss){
  if(NativeAdditionalLandingPlacements.Supports(map,boss))return NativeAdditionalLandingPlacements.Targets(map,boss);
  DirectBossSpawn[] source;int dx,dy;
  if(boss==0x6B){source=new[]{new DirectBossSpawn(11,16),new DirectBossSpawn(8,16),new DirectBossSpawn(15,16)};dx=map==361?0:map==407?3:1;dy=map==361?0:map==407?-1:-4;}
  else if(boss==0x5B){source=new[]{new DirectBossSpawn(14,15),new DirectBossSpawn(10,16),new DirectBossSpawn(18,18)};dx=-3;dy=-4;}
  else if(boss==0x5D){source=AcceptedDirectBossPlacements.BeakLandings;dx=map==407?-4:-7;dy=map==407?5:2;}
  else{source=new[]{new DirectBossSpawn(11,15),new DirectBossSpawn(8,15),new DirectBossSpawn(15,15),new DirectBossSpawn(8,14),new DirectBossSpawn(15,14),new DirectBossSpawn(9,16),new DirectBossSpawn(14,16),new DirectBossSpawn(10,18),new DirectBossSpawn(13,18),new DirectBossSpawn(8,15),new DirectBossSpawn(15,15)};dx=map==407?3:1;dy=map==407?0:-3;}
  return source.Select(p=>new DirectBossSpawn(checked((byte)(p.X+dx)),checked((byte)(p.Y+dy)))).ToArray();
 }
 internal static void RequireExclusive(IDictionary<VanillaBossMaps.VanillaBossMap,byte> assignments){foreach(var p in assignments)if(Supports(p.Key.originalMapNum,p.Value)&&assignments.Values.Count(b=>b==p.Value)!=1)throw new InvalidOperationException("Native landing operands require the existing singleton owner.");}
 internal static void Apply(byte[] r,RandoContext c){foreach(int map in new[]{72,277,361,407,488,489}.Where(m=>Has(c,m))){int boss=Species(c,map);int[] xs=X(boss),ys=Y(boss);var points=Targets(map,boss);
  for(int i=0;i<points.Length;i++)foreach(int at in new[]{xs[i],ys[i]})if(r[at]!=c.originalRom[at]||r[at+1]!=c.originalRom[at+1])throw new InvalidOperationException("Native landing coordinate owner conflict.");
  for(int i=0;i<points.Length;i++){int x=points[i].X*16,y=points[i].Y*16;r[xs[i]]=(byte)x;r[xs[i]+1]=(byte)(x>>8);r[ys[i]]=(byte)y;r[ys[i]+1]=(byte)(y>>8);}
 }}
}
}
