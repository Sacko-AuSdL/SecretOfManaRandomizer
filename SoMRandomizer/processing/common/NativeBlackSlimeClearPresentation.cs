using System;using System.Linq;using System.Collections.Generic;using SoMRandomizer.util;
namespace SoMRandomizer.processing.common {
// Native presentation on cleared re-entry. Pieces, triggers, doors and map IDs
// remain destination-owned; only the native header/object pointer is restored.
public static class NativeBlackSlimeClearPresentation {
 const string Start="BlackSlimeClearStart",End="BlackSlimeClearEnd";
 sealed class Code {
  public List<byte>B=new List<byte>();readonly Dictionary<string,int>L=new Dictionary<string,int>();readonly List<Tuple<int,string>>J=new List<Tuple<int,string>>();
  public void E(params int[] b){foreach(int n in b)B.Add((byte)n);}public void Long(int op,int at){E(op,at,at>>8,at>>16);}public void Mark(string s){L.Add(s,B.Count);}public void Unless(int inverse,string s){E(inverse,3,0x82);J.Add(Tuple.Create(B.Count,s));E(0,0);}public void Jump(string s){E(0x82);J.Add(Tuple.Create(B.Count,s));E(0,0);}public byte[] Bytes(){foreach(var j in J){int n=L[j.Item2]-j.Item1-2;B[j.Item1]=(byte)n;B[j.Item1+1]=(byte)(n>>8);}return B.ToArray();}
 }
 public static void Prepare(byte[] r,RandoContext c,int map,int boss,bool transientAftermath=false){
  int first=VanillaMapUtil.getObjectOffset(r,map),end=VanillaMapUtil.getObjectOffset(r,map+1);var data=r.Skip(first).Take(end-first).ToArray();
  int expected=map==430?7:map==418||map==246||map==361||map==72||map==408?3:map==46||map==434?4:1;
  if(data.Length!=8+expected*8||boss!=NativeBlackSlimePlacements.ObjectIndex(map))throw new InvalidOperationException("Native cleared presentation object ownership changed");
  if(boss<0||8+boss*8+8>data.Length)throw new InvalidOperationException("Invalid aftermath object owner");
  data[8+boss*8]=0;data[9+boss*8]=255;
  CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,data.Length);int at=c.workingOffset;data.CopyTo(r,at);c.workingOffset+=data.Length;c.workingData.setInt(Start+map,at+0xC00000);c.workingData.setInt(End+map,(at+data.Length)&65535);if(transientAftermath)c.workingData.setInt("BlackSlimeTransient"+map,1);
 }
 static int Blob(byte[] r,RandoContext c,Code b){var data=b.Bytes();CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,data.Length);int at=c.workingOffset;data.CopyTo(r,at);c.workingOffset+=data.Length;return at+0xC00000;}
 public static void Install(byte[] r,RandoContext c){
  var maps=NativeBlackSlimePlacements.Maps(c).Where(m=>NativeBlackSlimePlacements.Rooms[m].RestoreOnClear).ToArray();if(maps.Length==0)return;
  byte[] expected={0xBF,0,0x70,0xC8,0x85,0x1D,0xBF,2,0x70,0xC8};if(!r.Skip(0xC487).Take(10).SequenceEqual(expected)||!r.Skip(0xC494).Take(4).SequenceEqual(new byte[]{0xA9,0xC8,0x85,0x1F}))throw new InvalidOperationException("Native header pointer ownership conflict");
  var a=new Code();a.E(8,0xC2,0x30,0xDA,0x5A);a.Long(0xBF,0xC87000);a.E(0x85,0x1D,0xE2,0x20,0xA9,0xC8,0x85,0x1F,0xC2,0x30);a.Long(0xBF,0xC87002);a.E(0x48);
  foreach(int map in maps){var q=NativeBlackSlimePlacements.Rooms[map];string next="next"+map,copy="copy"+map;a.Long(0xAF,0x7E00DC);a.E(0xC9,map,map>>8);a.Unless(0xF0,next);a.Long(0xAF,0x7ECF00+q.Flag);a.E(0x29,15,0,0xC9,q.Completed,0);if(c.workingData.hasSetting("BlackSlimeTransient"+map)){a.Unless(0x90,copy);a.Long(0xAF,0x7ECF0B);a.E(0x29,15,0,0xC9,13,0);a.Unless(0xF0,next);}else a.Unless(0xB0,next);a.Mark(copy);int at=c.workingData.getInt(Start+map);a.E(0xA9,at,at>>8,0x85,0x1D,0xE2,0x20,0xA9,at>>16,0x85,0x1F,0xC2,0x30,0xA9,c.workingData.getInt(End+map),c.workingData.getInt(End+map)>>8,0x83,1);a.Jump("done");a.Mark(next);}
  a.Mark("done");a.E(0x68,0x7A,0xFA,0x28,0x6B);int hook=Blob(r,c,a);r[0xC487]=0x22;r[0xC488]=(byte)hook;r[0xC489]=(byte)(hook>>8);r[0xC48A]=(byte)(hook>>16);for(int n=4;n<10;n++)r[0xC487+n]=0xEA;for(int n=0;n<4;n++)r[0xC494+n]=0xEA;
 }
}
}
