using System;using System.Linq;using SoMRandomizer.processing.common;
public static class NativeBlackSlimeRuntimeChecks {
 static void Check(bool v,string s){if(!v)throw new Exception(s);}
 static ArenaVramCapture ReturnGeometry(byte[] r){var cap=new ArenaVramCapture(r);var m=cap.Cpu;m.P=0x30;m.DB=0;m.EmulateMathHardware=true;m.Write(0x7E00DC,309,2);m.Write(0x7ECF17,6,1);m.Run(0xC0C481,true);Action<int,int> until=(a,b)=>{m.Stops.Add(b);m.Run(a,true);Check(m.PC==b,"Fresh return loader boundary");m.Stops.Clear();m.S=0x1FF;};until(0xC0C9EA,0xC0C9F8);until(0xC0C9F8,0xC0CA06);return cap;}
 public static string Finish(byte[] o,byte[] r,int map){var q=NativeBlackSlimePlacements.Rooms[map];foreach(int current in new[]{map,166,489,488})foreach(int flag in new[]{0,q.Completed-1,q.Completed,15})foreach(int incoming in new[]{2,15}){
  var a=new SpellShuffleMachine(o){P=0x30,DB=0,DP=0,X=0xC1,Y=0x92,A=0x63,S=0x1FF};var b=new SpellShuffleMachine(r){P=a.P,DB=a.DB,DP=a.DP,X=a.X,Y=a.Y,A=a.A,S=a.S};foreach(var m in new[]{a,b}){m.Write(0x7E00DC,current,2);m.Write(0x7ECF00+q.Flag,flag,1);m.Write(0x7ECF0B,incoming,1);m.Stops.Add(0xC0BC4A);m.Run(0xC0BC45,true);}
  Check(a.A==b.A&&a.P==b.P&&a.X==b.X&&a.Y==b.Y&&a.S==b.S&&a.DB==b.DB&&a.DP==b.DP,"Native Mode7 finish caller ABI changed");Check(b.Read(0x7ECF0B,1)==(current==map&&flag<q.Completed?15:incoming),"Native Mode7 encounter type escaped owner/clear state");
 }return "PASS native finish/Continue ownership and caller ABI across32 map/clear/entry states";}
 public static string Geometry(byte[] o,byte[] r,byte[] control,int map){
  var room=NativeBlackSlimePlacements.Rooms[map];var load=typeof(ConfiguredWallGeometryChecks).GetMethod("Load",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
  var black=(ArenaVramCapture)load.Invoke(null,new object[]{r,map,ConfiguredWallGenerator.Owners[map][1]});var normal=(ArenaVramCapture)load.Invoke(null,new object[]{control,map,ConfiguredWallGenerator.Owners[map][1]});int width=normal.Cpu.Read(0x7E00C0,2)/16,height=normal.Cpu.Read(0x7E00C2,2)/16;
  Check(width==black.Cpu.Read(0x7E00C0,2)/16&&height==black.Cpu.Read(0x7E00C2,2)/16,"Native camera/arena extents changed");
  for(int y=0;y<height;y++)for(int x=0;x<width;x++){int id=black.Cpu.Read(0x7F0000+y*128+x,1),old=normal.Cpu.Read(0x7F0000+y*128+x,1);for(int n=0;n<4;n++)Check(black.Cpu.Read(0x7FB800+id*4+n,1)==normal.Cpu.Read(0x7FB800+old*4+n,1),"Mode7 changed primary collision records");}
  // Deliberately dirty the inactive foreground cache as a Mode7 room may leave
  // it. Run the native destination loader before restoring ordinary controls.
  var reused=black;var m=reused.Cpu;for(int n=0;n<0x4000;n++)m.Write(0x7F4000+n,(n*37+91)&255,1);for(int n=0;n<0x400;n++)m.Write(0x7FBC00+n,(n*11+23)&255,1);
  m.P=0x30;m.DB=0;m.DP=0;m.S=0x1FF;m.Write(0x7E00DC,309,2);m.Write(0x7ECF17,6,1);m.Run(0xC0C481,true);Action<int,int> until=(a,b)=>{m.Stops.Add(b);m.Run(a,true);Check(m.PC==b,"Return loader boundary");m.Stops.Clear();m.S=0x1FF;};until(0xC0C9EA,0xC0C9F8);until(0xC0C9F8,0xC0CA06);
  var expected=ReturnGeometry(control);int rw=m.Read(0x7E00C0,2)/16,rh=m.Read(0x7E00C2,2)/16;for(int plane=0;plane<2;plane++)for(int y=0;y<rh;y++)for(int x=0;x<rw;x++){int id=m.Read(0x7F0000+plane*0x4000+y*128+x,1),old=expected.Cpu.Read(0x7F0000+plane*0x4000+y*128+x,1);for(int n=0;n<4;n++)Check(m.Read(0x7FB800+plane*0x400+id*4+n,1)==expected.Cpu.Read(0x7FB800+plane*0x400+old*4+n,1),"Native return cache plane="+plane+" xy="+x+","+y+" dimensions="+rw+","+rh+" ids="+id+","+old+" byte="+n);}
  return "PASS native-loader primary collision and camera extents; layer1 entry/actor ownership; normal return reload restores both collision planes after poisoned foreground cache";
 }
}
