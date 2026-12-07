using System;using System.Linq;using SoMRandomizer.processing.common;
public static class NativeLichForegroundChecks{
 static void Check(bool b,string why){if(!b)throw new Exception(why);}
 public static string Run(byte[] o,byte[] r,NativeBg2FortressGenerator g,byte[] control,SpellShuffleTestGenerator cg,byte[] originalPrototype=null){
  var result=NativeLowPaletteChecks.Run(o,r,g,control,cg,347);var actual=VampireArenaChecks.Load(r,347,0);var before=VampireArenaChecks.Load(control,347,0);int nonempty=0;for(int at=0;at<192*8;at+=2){Check(actual.Cpu.Read(0x7FC800+at,2)==0x300,"Original foreground can redraw into Lich canvas");if(before.Cpu.Read(0x7FC800+at,2)!=0x300)nonempty++;}Check(nonempty>0,"Original failing foreground not exercised");
  if(originalPrototype!=null){var old=VampireArenaChecks.Load(originalPrototype,347,0);Check(Enumerable.Range(0,768).Any(i=>old.Cpu.Read(0x7FC800+i*2,2)!=0x300),"Regression fixture unexpectedly has fixed foreground");}

  // Native IDs and collision remain distinct from the retired drawing definitions.
  Check(actual.Cpu.Memory.Skip(0x7F4000).Take(128*32).SequenceEqual(before.Cpu.Memory.Skip(0x7F4000).Take(128*32)),"Native foreground IDs changed");Check(actual.Cpu.Memory.Skip(0x7FBC00).Take(768).SequenceEqual(before.Cpu.Memory.Skip(0x7FBC00).Take(768)),"Native foreground collision changed");
  for(int alive=-1;alive<3;alive++){var m=new SpellShuffleMachine(r){P=0x20};m.Write(0x7E00DC,347,2);for(int n=0;n<3;n++){m.Write(0x7EE000+n*512,1,1);m.Write(0x7EE191+n*512,n==alive?0:128,1);}m.Stops.Add(0x01E76D);m.Run(0xC1942F,true);Check(m.Visits.Contains(0x01E76D)==(alive==-1),"Party defeat dispatch changed");if(alive==-1)Check(m.A==0x7FF,"Native Game Over changed");}
  return result+"; retired "+nonempty+" original foreground words using native empty tile0300; original failing fixture detected; native identities/collision retained";
 }
}
