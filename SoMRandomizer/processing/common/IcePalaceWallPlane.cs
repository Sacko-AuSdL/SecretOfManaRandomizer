using System;using System.Linq;using System.Collections.Generic;using SoMRandomizer.util;
namespace SoMRandomizer.processing.common {
// Exact manually accepted Fix5 initialization. No coordinate/hurtbox changes.
public static class IcePalaceWallPlane {
 public static void Install(byte[] r,RandoContext c){
  if(!NativeWallArenaPlacements.Has(c,361)||NativeSlimeArenaRendering.Species(c,361)!=0x58)return;
  if(r[0x216B0]!=0x22||r[0x216B4]!=0xEA)throw new InvalidOperationException("Unknown native Z setter");
  int prior=r[0x216B1]|r[0x216B2]<<8|r[0x216B3]<<16;var b=new List<byte>();Action<int[]> e=x=>b.AddRange(x.Select(n=>(byte)n));
  e(new[]{0x22,prior,prior>>8,prior>>16,8,0xC2,0x20,0x48,0xAF,0xDC,0,0x7E,0xC9,0x69,1});int m=b.Count;e(new[]{0xD0,0,0xE2,0x20,0xBD,0xE7,1,0xC9,0x58});int s=b.Count;e(new[]{0xD0,0,0xA9,2,0x9D,0x0B,0});int done=b.Count;e(new[]{0xC2,0x20,0x68,0x28,0x6B});b[m+1]=(byte)(done-m-2);b[s+1]=(byte)(done-s-2);
  CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,b.Count);int at=c.workingOffset;b.CopyTo(r,at);c.workingOffset+=b.Count;r[0x216B1]=(byte)at;r[0x216B2]=(byte)(at>>8);r[0x216B3]=(byte)(0xC0+(at>>16));c.workingData.setInt("AcceptedIceWallPlane",at+0xC00000);
 }
}
}
