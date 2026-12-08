using System;using System.Linq;using SoMRandomizer.processing.common;
// CPU/DMA ownership regression. Actual controller-driven full-screen transitions
// are covered separately by FullscreenSceneRestore.lua in Mesen.
public static class FullscreenSceneRestoreChecks {
 static void Check(bool yes,string message){if(!yes)throw new Exception(message);}
 public static string Run(byte[] rom,int map,bool composed) {
  var capture=(ArenaVramCapture)typeof(VampireArenaChecks).GetMethod("Load",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{rom,map,0});var m=capture.Cpu;
  if(composed)Check(rom[0x1FFE4]==0x22,"Full-screen return bypasses packed scene restore");
  var expected=(byte[])capture.Vram.Clone();var memory=m.Memory.Skip(0x7F0000).Take(0x10000).ToArray();
  for(int n=0;n<0x6000;n++)capture.Vram[n]^=0x5A;var damaged=(byte[])capture.Vram.Clone();capture.Written.Clear();
  var palette=m.Memory.Skip(0x7E0600).Take(512).ToArray();for(int n=0;n<512;n++)m.Write(0x7E0600+n,palette[n]^0x5A,1);m.Writes.Clear();
  m.P=0x20;m.DB=0x7E;m.A=0x1357;m.X=0x2468;m.Y=0x3579;m.S=0x1FF;m.Stops.Add(0x01E0D7);m.Run(0xC1FFE4,true);
  Check(m.PC==0x01E0D7,"Native object loader not reached");Check(m.A==0x1357&&m.X==0x2468&&m.Y==0x3579&&m.DB==0x7E&&m.P==0x20,"Restore wrapper changed loader ABI");
  Check(memory.SequenceEqual(m.Memory.Skip(0x7F0000).Take(0x10000)),"Full-screen upload changed map/collision cache");
  var colors=m.Writes.Where(a=>a>=0x7E0600&&a<0x7E0800).ToArray();Check(composed?colors.Length>0:colors.Length==0,"Packed palette restore missing or outside owner scope");
  for(int n=0;n<512;n++)Check(m.Read(0x7E0600+n,1)==(colors.Contains(0x7E0600+n)?palette[n]:palette[n]^0x5A),"Owned palette not restored or foreign colors overwritten");
  Check(!m.Writes.Any(a=>a>=0x7E0000&&a<0x7F0000&&!(a>=0x7E0100&&a<0x7E0200)&&!(a>=0x7E0600&&a<0x7E0800)),"Restore changed actors, event flags, palette-cycle timers or save state");
  if(composed){int upload=rom[0xBC28]|rom[0xBC29]<<8|rom[0xBC2A]<<16;Check(m.Visits.Contains(upload),"Existing scene upload not reused");}
  Check(composed?capture.Written.Count>0:capture.Written.Count==0,"Incorrect scene ownership scope");
  foreach(int n in capture.Written)Check(n<0x6000&&capture.Vram[n]==expected[n],"Packed CHR not restored or foreign VRAM overwritten");
  for(int n=0;n<capture.Vram.Length;n++)if(!capture.Written.Contains(n))Check(capture.Vram[n]==damaged[n],"Unowned VRAM changed");
  return "PASS map "+map+": "+capture.Written.Count+" scene bytes and "+colors.Length+" palette bytes restored; native loader/ABI and map/collision cache preserved; no foreign VRAM/palette writes.";
 }
}
