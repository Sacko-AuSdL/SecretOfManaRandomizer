using System;using System.Linq;using System.Reflection;using SoMRandomizer.processing.common;
public static class NativeBlackSlimeClearedRoomChecks {
 static void Check(bool v,string s){if(!v)throw new Exception(s);}
 public static string Run(byte[] o,byte[] r,SpellShuffleTestGenerator g,byte[] control,SpellShuffleTestGenerator cg,int map,byte boss){
  Check(map==111||map==119,"Unreviewed cleared-room fixture");
  Check(NativeBlackSlimePlacements.Supports(map,boss),"Reviewed room is not publicly admitted");
  string baseResult=NativeBlackSlimeExpansionChecks.Run(o,r,g,control,cg,map,boss);
  var q=NativeBlackSlimePlacements.Rooms[map];Check(q.Entry<0&&q.RestoreOnClear,"Raw-door/cleared presentation contract changed");
  var owner=g.LastContext.bossEncounters.Bindings.Single(b=>b.DestinationMap==map);Check(owner.EntryEvents.Count==0&&owner.EntryDoors.Contains(q.Door),"Raw entrance represented by an invalid event ID");
  Check(g.LastContext.generatedMaps.Keys.All(m=>m!=map),"Destination combat map was replaced");
  int nativeObjects=VanillaMapUtil.getObjectOffset(control,map),end=VanillaMapUtil.getObjectOffset(control,map+1);
  Check(end-nativeObjects==16,"Only reviewed single-object native cleared layouts are supported");
  int copy=g.LastContext.workingData.getInt("BlackSlimeClearStart"+map)-0xC00000;
  Check(r.Skip(copy).Take(8).SequenceEqual(control.Skip(nativeObjects).Take(8)),"Cleared header differs from the original destination");
  Check(r[copy+8]==0&&r[copy+9]==255,"Cleared boss actor is not hidden");
  Check(r.Skip(0x87000+map*2).Take(4).SequenceEqual(control.Skip(0x87000+map*2).Take(4)),"Native C8 object allocation changed");
  var multi=(byte[])r.Clone();int table=0x87000+(map+1)*2,pointer=(multi[table]|multi[table+1]<<8)+8;multi[table]=(byte)pointer;multi[table+1]=(byte)(pointer>>8);int offset=g.LastContext.workingOffset;bool refused=false;
  try{NativeBlackSlimeClearPresentation.Prepare(multi,g.LastContext,map,0);}catch(InvalidOperationException){refused=true;}
  Check(refused&&g.LastContext.workingOffset==offset,"Unreviewed multi-object clear allocation was not safely rejected");
  var load=typeof(ConfiguredWallGeometryChecks).GetMethod("Load",BindingFlags.NonPublic|BindingFlags.Static);
  foreach(int state in new[]{q.Completed,Math.Min(15,q.Completed+2),15}){
   var a=(ArenaVramCapture)load.Invoke(null,new object[]{control,map,state});var b=(ArenaVramCapture)load.Invoke(null,new object[]{r,map,state});
   Check(a.Cpu.Read(0x7E00B8,1)==b.Cpu.Read(0x7E00B8,1),"Cleared room still uses combat display flags");
   Check(a.Cpu.Read(0x7E00C0,2)==b.Cpu.Read(0x7E00C0,2)&&a.Cpu.Read(0x7E00C2,2)==b.Cpu.Read(0x7E00C2,2),"Cleared camera bounds changed");
   for(int plane=0;plane<2;plane++)for(int y=0;y<a.Cpu.Read(0x7E00C2,2)/16;y++)for(int x=0;x<a.Cpu.Read(0x7E00C0,2)/16;x++){
    int aa=a.Cpu.Read(0x7F0000+plane*0x4000+y*128+x,1),bb=b.Cpu.Read(0x7F0000+plane*0x4000+y*128+x,1);
    for(int k=0;k<4;k++)Check(a.Cpu.Read(0x7FB800+plane*0x400+aa*4+k,1)==b.Cpu.Read(0x7FB800+plane*0x400+bb*4+k,1),"Cleared collision differs from native");
   }
  }
  return baseResult+"; original cleared header, both collision planes, camera, raw entrances and C8 ownership verified";
 }
}
