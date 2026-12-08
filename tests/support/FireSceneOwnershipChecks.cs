using System;using System.Linq;using System.Reflection;
using SoMRandomizer.processing.common;
public static class FireSceneOwnershipChecks {
 static void Check(bool yes,string s){if(!yes)throw new Exception(s);}
 static ArenaVramCapture Load(byte[] rom){return (ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,new object[]{rom,495,0});}
 public static string Run(byte[] original,byte[] rom){
  var a=Load(rom);var b=Load(original);var m=a.Cpu;var n=b.Cpu;
  for(int at=0;at<1536;at+=2)Check(m.Read(0x7FC800+at,2)==0x300,"Native foreground can repopulate the moving BG2 canvas after menu return");
  // Visual retirement must not touch the native foreground IDs/collision.
  Check(m.Memory.Skip(0x7F4000).Take(0x4000).SequenceEqual(n.Memory.Skip(0x7F4000).Take(0x4000)),"Native foreground IDs changed");
  Check(m.Memory.Skip(0x7FBC00).Take(768).SequenceEqual(n.Memory.Skip(0x7FBC00).Take(768)),"Native foreground collision table changed");
  var walk=typeof(NativeRoofDragonGenerator).GetMethod("Walk",BindingFlags.Static|BindingFlags.NonPublic);int probes=0,open=0;
  for(int plane=2;plane<=3;plane++)for(int y=22;y<=34;y++)for(int x=7;x<=24;x++){
   bool yes=(bool)walk.Invoke(null,new object[]{m,x,y,plane});bool expected=(bool)walk.Invoke(null,new object[]{n,x,y,plane});
   Check(yes==expected,"Lower-wall native movement boundary changed");probes++;if(yes)open++;
  }
  // The retired definition uses the native transparent glyph, not a scenery
  // glyph or an extra VRAM reservation. Check after both native body resources.
  foreach(int resource in new[]{1,10}){m.P=0;m.DB=0x7E;m.DP=0x200;m.S=0x1FF;m.A=resource;m.Run(0xC22614,true);Check(a.Vram.Skip(0x6000).Take(32).All(v=>v==0),"Native transparent BG2 glyph is not empty");}
  return "PASS Fire BG2 visual definitions retired; original foreground IDs/collision retained; "+probes+" lower-wall native movement probes equal ("+open+" passable); native transparent glyph preserved.";
 }
}
