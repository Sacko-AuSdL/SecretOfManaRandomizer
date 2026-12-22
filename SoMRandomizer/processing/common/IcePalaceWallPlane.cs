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
 internal static void InstallNorthtownRoof(byte[] rom, RandoContext context)
 {
  const int map = SomVanillaValues.MAPNUM_MECHRIDER2_ARENA;
  const int hook = 0x216B0;
  if (!NativeWallArenaPlacements.Has(context,map) || NativeSlimeArenaRendering.Species(context,map)!=SomVanillaValues.BOSSID_DOOMSWALL)
   return;
  if (rom[hook]!=0x22 || rom[hook+4]!=0xEA)
   throw new InvalidOperationException("Unknown native Z setter");

  // Run the established setter first, then normalize the rooftop wall parent
  // from the native ledge plane to the plane used by the reachable approach.
  // Leave child actors, other planes and all other boss/map pairs untouched.
  byte[] code = {
   0x22,rom[hook+1],rom[hook+2],rom[hook+3], // JSL existing Z setter
   0x08,0xC2,0x20,0x48,                   // save flags and full accumulator
   0xAF,0xDC,0,0x7E,0xC9,map,0,0xD0,0x15, // map $0064
   0xE2,0x20,0xBD,0xE7,1,0xC9,SomVanillaValues.BOSSID_DOOMSWALL,0xD0,0x0C,
   0xBD,0x0B,0,0xC9,3,0xD0,5,             // current plane is $03
   0xA9,2,0x9D,0x0B,0,
   0xC2,0x20,0x68,0x28,0x6B
  };
  CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset,code.Length);
  int offset=context.workingOffset;
  Array.Copy(code,0,rom,offset,code.Length);
  context.workingOffset+=code.Length;
  rom[hook+1]=(byte)offset;
  rom[hook+2]=(byte)(offset>>8);
  rom[hook+3]=(byte)(0xC0+(offset>>16));
 }
}
}
