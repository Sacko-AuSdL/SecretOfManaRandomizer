using System;using System.Linq;using SoMRandomizer.processing.common;
public static class NativeDecorPlacementChecks{
 static void Check(bool b,string why){if(!b)throw new Exception(why);}
 public static string Run(byte[] o,byte[] r,NativeBg2FortressGenerator g,byte[] control,SpellShuffleTestGenerator cg,int map,byte boss){
  string result=NativeBg2FortressGenerator.Verify(o,r,g,control,cg,map,boss);int flag=map==277?0xA0:map==260?0x10:0x27,clear=map==277?1:map==260?12:4,entry=map==277?0x232:map==260?0x10C:0x380,death=map==277?0x233:map==260?0x112:0x381,back=map==277?0x144:map==260?0x8E:0x145;
  SystematicBossStageBChecks.Machine expected=null;
  foreach(var bytes in new[]{control,r}){
   var m=new SystematicBossStageBChecks.Machine(bytes);m.Flags[flag]=(byte)(clear-1);if(map==277)m.Door(0x144);m.Run(entry);Check(m.Map==map,"Native entrance failed");m.Run(death);Check(m.Flags[flag]>=clear,"Native completion flag missing");
   if(map!=277)Check(m.Orbs==1,"Native location Orb changed");if(expected==null)expected=m;else Check(m.Flags.SequenceEqual(expected.Flags)&&m.Orbs==expected.Orbs&&m.Items.SequenceEqual(expected.Items)&&m.PrizeWrites==expected.PrizeWrites&&m.Doors.SequenceEqual(expected.Doors),"Location reward/return ownership differs");
   var saved=m.Reload(back);int orbs=saved.Orbs,prizes=saved.PrizeWrites;var flags=(byte[])saved.Flags.Clone();if(map==277){saved.Run(entry);var actor=VanillaMapUtil.getObjects(bytes,map)[0];Check(saved.Flags[actor.getEventVisFlag()]<actor.getEventVisMinimum()||saved.Flags[actor.getEventVisFlag()]>actor.getEventVisMaximum(),"Cleared Undine boss respawn");}else if(map==260)saved.Run(0x10B);else saved.Run(entry);
   Check(saved.Orbs==orbs&&saved.PrizeWrites==prizes&&saved.Flags.SequenceEqual(flags)&&(map==277||saved.Map!=map),"Cleared native entry/reload repeated encounter or rewards");
  }
  foreach(int hp in new[]{0,100}){var a=DoppelgangerAutosaveChecks.Probe(r,map==277?0x144:map==260?0x8D:0x14D,hp);var b=DoppelgangerAutosaveChecks.Probe(control,map==277?0x144:map==260?0x8D:0x14D,hp);Check(a.SequenceEqual(b),"Native autosave policy changed");}
  for(int alive=-1;alive<3;alive++){var m=new SpellShuffleMachine(r){P=0x20};for(int n=0;n<3;n++){m.Write(0x7EE000+n*512,1,1);m.Write(0x7EE191+n*512,n==alive?0:128,1);}m.Stops.Add(0x01E76D);m.Run(0xC1942F,true);Check(m.Visits.Contains(0x01E76D)==(alive==-1),"Party defeat dispatch changed");if(alive==-1)Check(m.A==0x7FF&&m.Read(0x7E00D4,2)==0,"Native Game Over changed");}
  return result+"; native reward/return/cleared entry/SRAM/defeat and autosave equivalence";
 }
}
