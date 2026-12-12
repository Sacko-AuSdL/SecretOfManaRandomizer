using System;using System.Linq;using SoMRandomizer.processing.common;
public static class IceWallPlaneChecks {
 static void Check(bool v,string s){if(!v)throw new Exception(s);}
 public static string Run(byte[] control,byte[] fixedRom){
  foreach(int map in new[]{361,166,364})foreach(int species in new[]{0x58,0x61,0x68})foreach(int z in new[]{0,1,2,3}){
   var a=new SpellShuffleMachine(control){P=0x20,DB=0x7E,DP=0x200,X=0xE600,A=z};var b=new SpellShuffleMachine(fixedRom){P=a.P,DB=a.DB,DP=a.DP,X=a.X,A=a.A};
   foreach(var m in new[]{a,b}){m.Write(0x7E00DC,map,2);m.Write(0x7EE7E7,species,1);m.Stops.Add(0xC216B5);m.Run(0xC216B0,true);}
   Check(a.A==b.A&&a.P==b.P&&a.X==b.X&&a.Y==b.Y&&a.DB==b.DB&&a.DP==b.DP&&a.S==b.S,"Scoped setter changed caller ABI");
   Check(b.Read(0x7EE60B,1)==(map==361&&species==0x58?2:a.Read(0x7EE60B,1)),"Plane correction escaped its encounter");
  }
  foreach(int slot in new[]{0,1,2})foreach(int z in new[]{2,3}){
   var m=new SpellShuffleMachine(fixedRom){P=0,DB=0x7E,DP=0x200};m.Write(0x7E0287,0xE600,2);m.Write(0x7E0224,slot,2);m.Write(0x7E0262,0,2);m.Write(0x7E0264,0,2);m.Write(0x7EE60B,z,1);m.Write(0x7EE00B+slot*512,2,1);m.Run(0xC206C5,true);
   Check((m.P&1)==(z==3?1:0),"Native physical-attack plane guard differs");
  }
  Check(fixedRom.Skip(0x28416).Take(6).SequenceEqual(new byte[]{0xB9,0x32,0,0x9D,0x32,0}),"Unaccepted separate centre-image shift remains");
  Check(fixedRom.Skip(0x197F09).Take(16).SequenceEqual(control.Skip(0x197F09).Take(16)),"Native wall contact shape changed");
  Check(fixedRom.Skip(0x112240).Take(64).SequenceEqual(control.Skip(0x112240).Take(64)),"Native Sword animation/reach changed");
  return "PASS 36 scoped native plane-setter ABI cases; actual C206C5 guard for all three party slots; original centre-image coordinates, wall contact and Sword frames preserved";
 }
}
