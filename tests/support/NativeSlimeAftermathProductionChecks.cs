using System;using System.Linq;using SoMRandomizer.processing.common;
public static class NativeSlimeAftermathProductionChecks {
 static void Check(bool v,string why){if(!v)throw new Exception(why);}
 static ArenaVramCapture Load(byte[] r,int map,int flag,int state,int type){var c=new ArenaVramCapture(r);var m=c.Cpu;m.P=0x30;m.DB=0;m.EmulateMathHardware=true;m.Write(0x7E00DC,map,2);m.Write(0x7ECF00+flag,state,1);m.Write(0x7ECF0B,type,1);m.Run(0xC0C481,true);Action<int,int> run=(a,b)=>{m.Stops.Add(b);m.Run(a,true);Check(m.PC==b,"Loader boundary");m.Stops.Clear();m.S=0x1FF;};run(0xC0C9EA,0xC0C9F8);run(0xC0C9F8,0xC0CA06);m.P=0x20;m.DB=0;run(0xC0BC27,0x01E0D7);run(0xC0BC45,0xC0BC4A);return c;}
 public static string Run(byte[] o,byte[] r,SpellShuffleTestGenerator g,byte[] control,SpellShuffleTestGenerator cg,int map,byte boss){
  string core=NativeBlackSlimeExpansionChecks.Run(o,r,g,control,cg,map,boss);var q=NativeBlackSlimePlacements.Rooms[map];Check(q.InPlace&&NativeBlackSlimePlacements.Supports(map,boss),"Not publicly enabled in-place execution");
  int copy=g.LastContext.workingData.getInt("BlackSlimeClearStart"+map)-0xC00000;int native=VanillaMapUtil.getObjectOffset(control,map);
  Check(r.Skip(copy).Take(8).SequenceEqual(control.Skip(native).Take(8)),"Aftermath header differs from native destination");
  var objects=VanillaMapUtil.getObjects(control,map);int owner=NativeBlackSlimePlacements.ObjectIndex(map);
  int end=g.LastContext.workingData.getInt("BlackSlimeClearEnd"+map);
  Check(((copy+8+objects.Count*8)&65535)==end,"Aftermath object block truncated");
  for(int n=0;n<objects.Count;n++)for(int k=0;k<8;k++){
   // The defeated owner's species/position were already selected by BossSwaps
   // before this snapshot; only its guaranteed invisibility matters afterward.
   if(n==owner&&k>=2)continue;
   byte expected=control[native+8+n*8+k];
   if((map==325||map==408||map==434)&&k==4)expected&=0xF7;
   if(n==owner||map==430&&n>=4){if(k==0)expected=0;if(k==1)expected=255;}
   Check(r[copy+8+n*8+k]==expected,"Aftermath NPC/object record changed: "+n+":"+k);
  }
  foreach(int state in new[]{q.Completed-1,q.Completed,15})foreach(int type in new[]{2,13,15}){
   var a=Load(control,map,q.Flag,state,type);var b=Load(r,map,q.Flag,state,type);bool restored=state>=q.Completed||type==13;
   Check(b.Cpu.Read(0x7ECF0B,1)==(type==13?2:state<q.Completed?15:type),"Death policy/transition ownership differs");
   Check(a.Cpu.Read(0x7E00C0,2)==b.Cpu.Read(0x7E00C0,2)&&a.Cpu.Read(0x7E00C2,2)==b.Cpu.Read(0x7E00C2,2),"Native camera changed");
   if(restored){Check(a.Cpu.Read(0x7E00B8,1)==b.Cpu.Read(0x7E00B8,1),"Original display not restored");
    for(int plane=0;plane<2;plane++)for(int y=0;y<a.Cpu.Read(0x7E00C2,2)/16;y++)for(int x=0;x<a.Cpu.Read(0x7E00C0,2)/16;x++){
     int aa=a.Cpu.Read(0x7F0000+plane*0x4000+y*128+x,1),bb=b.Cpu.Read(0x7F0000+plane*0x4000+y*128+x,1);for(int k=0;k<4;k++)Check(a.Cpu.Read(0x7FB800+plane*0x400+aa*4+k,1)==b.Cpu.Read(0x7FB800+plane*0x400+bb*4+k,1),"Native aftermath collision differs");
    }
   }else Check((b.Cpu.Read(0x7E00B8,1)&8)!=0,"Native Mode7 combat display missing");
  }
  return core+"; nine native aftermath/clear/type states, both restored collision layers and native death/Continue policy passed";
 }
}
