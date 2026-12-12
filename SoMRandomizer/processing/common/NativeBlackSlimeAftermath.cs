using System;using System.Linq;using System.Collections.Generic;using SoMRandomizer.util;
namespace SoMRandomizer.processing.common {
// Accepted in-place aftermath. Same destination ID, pieces, triggers and doors;
// only its native header/object presentation changes after Mode7 combat.
public static class NativeBlackSlimeAftermath {
 const string Start="BlackSlimeClearStart",End="BlackSlimeClearEnd";
 sealed class Code {
  public List<byte>B=new List<byte>();readonly Dictionary<string,int>L=new Dictionary<string,int>();readonly List<Tuple<int,string>>J=new List<Tuple<int,string>>();
  public void E(params int[] b){foreach(int n in b)B.Add((byte)n);}public void Long(int op,int at){E(op,at,at>>8,at>>16);}public void Mark(string s){L.Add(s,B.Count);}public void Unless(int inverse,string s){E(inverse,3,0x82);J.Add(Tuple.Create(B.Count,s));E(0,0);}public void Jump(string s){E(0x82);J.Add(Tuple.Create(B.Count,s));E(0,0);}public byte[] Bytes(){foreach(var j in J){int n=L[j.Item2]-j.Item1-2;B[j.Item1]=(byte)n;B[j.Item1+1]=(byte)(n>>8);}return B.ToArray();}
 }
 public static void Prepare(byte[] r,RandoContext c,int map,int boss){NativeBlackSlimeClearPresentation.Prepare(r,c,map,boss,true);}
 static int Blob(byte[] r,RandoContext c,Code b){var data=b.Bytes();CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,data.Length);int at=c.workingOffset;data.CopyTo(r,at);c.workingOffset+=data.Length;return at+0xC00000;}
 public static void Install(byte[] r,RandoContext c){
  var maps=NativeBlackSlimePlacements.Maps(c).Where(m=>NativeBlackSlimePlacements.Rooms[m].InPlace).ToArray();if(maps.Length==0)return;int hook;Code a;
  if(r[0xBC45]!=0x22||r[0xBC49]!=0xEA)throw new InvalidOperationException("Aftermath finish owner conflict");int prior=r[0xBC46]|r[0xBC47]<<8|r[0xBC48]<<16;
  // The scene owner restores the ordinary destination death type. Run it
  // first, then establish this encounter's Mode7/death contract, as the
  // already accepted direct-room finish wrapper does.
  a=new Code();a.Long(0x22,prior);a.E(8,0xC2,0x30,0x48,0xDA,0x5A);foreach(int map in maps){var q=NativeBlackSlimePlacements.Rooms[map];string next="fnext"+map,active="active"+map;a.Long(0xAF,0x7E00DC);a.E(0xC9,map,map>>8);a.Unless(0xF0,next);a.Long(0xAF,0x7ECF0B);a.E(0x29,15,0,0xC9,13,0);a.Unless(0xF0,active);a.E(0xE2,0x20);a.Long(0x22,0xC00098);a.E(0xA9,0);a.Long(0x8F,0x7EA162);a.E(0xA9,2);a.Long(0x8F,0x7ECF0B);a.E(0xC2,0x30);a.Jump("finish");a.Mark(active);a.Long(0xAF,0x7ECF00+q.Flag);a.E(0x29,15,0,0xC9,q.Completed,0);a.Unless(0x90,"finish");a.E(0xE2,0x20,0xA9,15);a.Long(0x8F,0x7ECF0B);a.E(0xC2,0x30);a.Jump("finish");a.Mark(next);}
  a.Mark("finish");a.E(0x7A,0xFA,0x68,0x28,0x6B);hook=Blob(r,c,a);r[0xBC46]=(byte)hook;r[0xBC47]=(byte)(hook>>8);r[0xBC48]=(byte)(hook>>16);c.workingData.setInt("BlackSlimeAftermathHeader",hook);
 }
}
}
