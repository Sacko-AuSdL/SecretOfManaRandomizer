using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.processing.common.structure;
using SoMRandomizer.util;
namespace SoMRandomizer.processing.common {
// Native Mode7 on the destination map. No arena copies, context flags or
// object-prefix allocation. Ordinary foreground caches are Mode7 scratch;
// reviewed primary floors and accepted native floor-layer swaps opt in.
public static class NativeBlackSlimePlacements {
 public sealed class Room {
  public readonly int Map,X,Y,Flag,Completed,Entry,Door;public readonly bool InPlace,RestoreOnClear;
  public Room(int map,int x,int y,int flag,int completed,int entry,int door,bool inPlace=false,bool restoreOnClear=false){Map=map;X=x;Y=y;Flag=flag;Completed=completed;Entry=entry;Door=door;InPlace=inPlace;RestoreOnClear=inPlace||restoreOnClear;}
 }
 public static readonly Dictionary<int,Room> Rooms=new Dictionary<int,Room>{{310,new Room(310,13,13,0x17,6,0x1E7,0x13A)},
  {488,new Room(488,12,12,0x4E,4,0x424,0x152)},
  {489,new Room(489,12,12,0x38,6,0x543,0x03A)},
  {79,new Room(79,16,22,0x27,4,0x37F,0x14D)},
  {317,new Room(317,16,16,0x1B,4,0x36B,0x19F)},
  {340,new Room(340,15,12,0x28,15,0x28A,0x193)},
  {60,new Room(60,15,10,0x21,3,-1,0x1E3,true)},
  {111,new Room(111,14,14,0x37,2,-1,0x124,false,true)},
  {119,new Room(119,14,14,0x37,5,-1,0x125,false,true)},
  {277,new Room(277,19,12,0xA0,1,-1,0x144,true)},
  {347,new Room(347,16,17,0x2C,3,-1,0x151,true)},
  {230,new Room(230,12,16,0x46,2,-1,0x37F,true)},
  {213,new Room(213,19,21,0x46,3,-1,0x38B,true)},
  {231,new Room(231,12,16,0x46,4,-1,0x395,true)},
  {232,new Room(232,12,16,0x46,6,-1,0x3AD,true)},
  {377,new Room(377,15,15,0x58,1,-1,0x345,true)},
  {204,new Room(204,18,17,0x46,1,-1,0x375,true)},
  {226,new Room(226,24,32,0x46,5,-1,0x3A5,true)},
  {430,new Room(430,23,26,0x44,2,-1,0x348,true)},
  {407,new Room(407,14,15,0x2D,4,-1,0x14F,true)},
  {418,new Room(418,15,20,0x44,6,-1,0x3DF,true)},
  {46,new Room(46,11,11,0x47,3,-1,0x3C7,true)},
  {244,new Room(244,17,45,0x4E,2,-1,0x153,true)},
  {246,new Room(246,18,21,0x4E,8,-1,0x2F,true)},
  {361,new Room(361,11,14,0x26,3,-1,0x2C2,true)},
  {72,new Room(72,14,16,0x3F,6,-1,0x304,true)},
  {325,new Room(325,18,17,0x24,5,-1,0x14C,true)},
  {408,new Room(408,14,18,0x2D,8,-1,0x14E,true)},
  {434,new Room(434,15,25,0x40,4,-1,0x31A,true)}};
 static readonly HashSet<int> Enabled=new HashSet<int>{310*256+0x6A,310*256+0x7C,
  488*256+0x6A,489*256+0x7C,79*256+0x6A,79*256+0x7C,
  317*256+0x6A,317*256+0x7C,340*256+0x6A,340*256+0x7C,
  111*256+0x6A,111*256+0x7C,119*256+0x6A,119*256+0x7C,60*256+0x6A,60*256+0x7C,277*256+0x6A,277*256+0x7C,347*256+0x6A,347*256+0x7C,230*256+0x6A,230*256+0x7C,213*256+0x6A,213*256+0x7C,231*256+0x6A,231*256+0x7C,232*256+0x6A,232*256+0x7C,377*256+0x6A,377*256+0x7C,204*256+0x6A,204*256+0x7C,226*256+0x6A,226*256+0x7C,430*256+0x6A,430*256+0x7C,407*256+0x6A,407*256+0x7C,418*256+0x6A,418*256+0x7C,46*256+0x6A,46*256+0x7C,244*256+0x6A,244*256+0x7C,246*256+0x6A,246*256+0x7C,361*256+0x6A,361*256+0x7C,72*256+0x6A,72*256+0x7C,325*256+0x6A,325*256+0x7C,408*256+0x6A,408*256+0x7C,434*256+0x6A,434*256+0x7C};
 public static int ObjectIndex(int map){return Math.Max(0,BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map).originalObjNum);}
 public static bool NativePresentation(int map){return map==488||map==489;}
 const string Plan="NativeBlackSlimeMaps",SpeciesKey="NativeBlackSlimeSpecies",PilotKey="NativeBlackSlimePilot";
 public const int DirectCapacityPerSpecies=2;
 public static bool Supports(int map,byte boss){return Enabled.Contains(map*256+boss);}
 public static byte[] Candidates(int map){return new byte[]{0x6A,0x7C}.Where(b=>Supports(map,b)).ToArray();}
 public static bool Pilot(RandoContext c,int map,byte boss){return c!=null&&Rooms.ContainsKey(map)&&(boss==0x6A||boss==0x7C)&&c.workingData.hasSetting(PilotKey+map)&&c.workingData.getInt(PilotKey+map)==boss;}
 public static bool Has(RandoContext c,int map){return c!=null&&c.workingData.hasSetting(SpeciesKey+map);}
 public static byte Species(RandoContext c,int map){return (byte)c.workingData.getInt(SpeciesKey+map);}
 public static int[] Maps(RandoContext c){return c.workingData.hasSetting(Plan)?c.workingData.get(Plan).Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(Int32.Parse).ToArray():new int[0];}
 internal static void Prepare(RandoContext c,IDictionary<VanillaBossMaps.VanillaBossMap,byte> assignments){
  var selected=assignments.Where(p=>Supports(p.Key.originalMapNum,p.Value)||Pilot(c,p.Key.originalMapNum,p.Value)).OrderBy(p=>p.Key.originalMapNum).ToArray();
  foreach(byte boss in new byte[]{0x6A,0x7C})if(selected.Count(p=>p.Value==boss)>DirectCapacityPerSpecies)throw new InvalidOperationException("Native black slime direct-owner capacity exceeded.");
  c.workingData.set(Plan,String.Join(",",selected.Select(p=>p.Key.originalMapNum)));
  foreach(var p in selected)c.workingData.setInt(SpeciesKey+p.Key.originalMapNum,p.Value);
 }
 internal static void AllocateStage(byte[] r,RandoContext c){LimeSlimeBossArenaRedirect.createNeutralRewardStagingMap(r,c);}
 internal static void Apply(byte[] original,byte[] r,RandoContext c){foreach(int map in Maps(c)){
  var q=Rooms[map];var slot=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map);
  if(c.generatedMaps.ContainsKey(map))throw new InvalidOperationException("Native black slime arena already owned.");
  if(c.replacementDoors.ContainsKey(q.Door)){
   var native=new byte[4];var planned=new byte[4];VanillaDoorUtil.getDoor(original,q.Door).put(native,0);c.replacementDoors[q.Door].put(planned,0);
   if(map!=72||!native.SequenceEqual(planned))throw new InvalidOperationException("Native black slime entry already owned.");
  }
  bool foreground=map==325||map==408||map==434;
  if(foreground){
   // Reuse the accepted native floor-layer swap, not the scratch foreground
   // cache consumed by Mode7. The same floor/collision records now belong to
   // primary traversal; every native entrance and retained actor follows it.
   if(map==434)VanillaBossMaps.HYDRA.process(r,0x57);else NativeAdditionalBg2Placements.PrepareLayers(r,map,0x57);
   for(int id=0;id<1024;id++){var d=VanillaDoorUtil.getDoor(r,id);if(d.getTargetMap()!=map)continue;d.setLayer2Collision(false);VanillaDoorUtil.putDoor(r,d,id);}
   foreach(var a in c.replacementDoors.Where(p=>p.Value.getTargetMap()==map))a.Value.setLayer2Collision(false);
   var nativeObjects=VanillaMapUtil.getObjects(r,map);for(int n=0;n<nativeObjects.Count;n++){var a=nativeObjects[n];a.setLayer2Collision(false);VanillaMapUtil.putObject(r,a,map,n);}
  }
  if(slot.collideLayer2&&!foreground||VanillaDoorUtil.getDoor(r,q.Door).getLayer2Collision())throw new InvalidOperationException("Native black slime requires reviewed layer1 traversal.");
  int index=ObjectIndex(map);var objects=VanillaMapUtil.getObjects(r,map);var target=objects[index];
  if(map==361||map==72){for(int i=1;i<objects.Count;i++){var a=objects[i];a.setNeverVisible();VanillaMapUtil.putObject(r,a,map,i);}}
  if(map==430){
   // Accepted Snap Dragon story-stand-in policy. Record3 remains the native
   // post-victory Watermelon travel NPC, including its original event.
   for(int i=4;i<=6;i++){var a=objects[i];if(a.getEventVisFlag()!=0x41||a.getEventVisMinimum()!=3||a.getEventVisMaximum()!=4||a.getEvent()!=0x30+i-4)throw new InvalidOperationException("Snap story actor contract changed.");a.setEventVisFlag(0);a.setEventVisMinimum(15);a.setEventVisMaximum(15);VanillaMapUtil.putObject(r,a,map,i);}
  }
  int active=objects.Count(a=>a.getEventVisFlag()==0?a.getEventVisMinimum()==0:a.getEventVisFlag()!=target.getEventVisFlag()||a.getEventVisMinimum()<=target.getEventVisMaximum()&&a.getEventVisMaximum()>=target.getEventVisMinimum());
  if(active+6>9||target.getLayer2Collision())throw new InvalidOperationException("Native black slime actor or collision ownership exceeds reviewed capacity.");
  if(q.InPlace)NativeBlackSlimeAftermath.Prepare(r,c,map,index);else if(q.RestoreOnClear)NativeBlackSlimeClearPresentation.Prepare(r,c,map,index);
  var source=VanillaMapUtil.getObjects(original,Species(c,map)==0x6A?489:488)[0];source.setXpos((byte)q.X);source.setYpos((byte)q.Y);source.setEvent(target.getEvent());source.setEventVisFlag(target.getEventVisFlag());source.setEventVisMinimum(target.getEventVisMinimum());source.setEventVisMaximum(target.getEventVisMaximum());source.setLayer2Collision(false);VanillaMapUtil.putObject(r,source,map,index);
  int h=VanillaMapUtil.getObjectOffset(r,map);r[h+3]=(byte)((r[h+3]&7)|0xF8);r[h+1]=0x2F;r[h+5]=0x0E;
  c.workingData.setInt("NativeBlackSlimeMaximumActors"+map,active+6);
 }}
 internal static void InstallFinish(byte[] r,RandoContext c){
  var maps=Maps(c);if(maps.Length==0)return;
  // Chain the existing native finish/neutral-stage/scenery owner. This also
  // covers raw native doors, Continue and status-screen object reloads.
  if(r[0xBC45]!=0x22||r[0xBC49]!=0xEA)throw new InvalidOperationException("Unknown native black slime finish owner.");
  int prior=r[0xBC46]|r[0xBC47]<<8|r[0xBC48]<<16;var b=new List<byte>{0x22,(byte)prior,(byte)(prior>>8),(byte)(prior>>16),8,0xC2,0x30,0x48,0xDA,0x5A};
  foreach(int map in maps.Where(m=>!Rooms[m].InPlace)){var q=Rooms[map];b.AddRange(new byte[]{0xAF,0xDC,0,0x7E,0xC9,(byte)map,(byte)(map>>8),0xD0,22,0xAF,(byte)q.Flag,0xCF,0x7E,0x29,15,0,0xC9,(byte)q.Completed,0,0xB0,10,0xE2,0x20,0xA9,15,0x8F,0x0B,0xCF,0x7E,0xC2,0x30});}
  b.AddRange(new byte[]{0x7A,0xFA,0x68,0x28,0x6B});CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,b.Count);int at=c.workingOffset;b.CopyTo(r,at);c.workingOffset+=b.Count;c.workingData.setInt("NativeBlackSlimeFinish",at+0xC00000);r[0xBC46]=(byte)at;r[0xBC47]=(byte)(at>>8);r[0xBC48]=(byte)(0xC0+(at>>16));NativeBlackSlimeClearPresentation.Install(r,c);NativeBlackSlimeAftermath.Install(r,c);
 }
 static EventScript Script(RandoContext c,int id){if(!c.replacementEvents.ContainsKey(id))c.replacementEvents[id]=VanillaEventUtil.getVanillaEvent(c.originalRom,id);var result=new EventScript();result.AddRange(c.replacementEvents[id]);return result;}
 internal static void PatchEvents(RandoContext c){foreach(int map in Maps(c).Where(m=>m!=340&&m!=72))PatchRoomEvents(c,map);}
 internal static void PatchJehkEvents(RandoContext c){if(Has(c,72))PatchRoomEvents(c,72);}
 internal static void PatchSandshipEvents(RandoContext c){if(Has(c,340))PatchRoomEvents(c,340);}
 static void PatchRoomEvents(RandoContext c,int map){
  var q=Rooms[map];if(q.Entry>=0){var entry=Script(c,q.Entry);int at=-1;for(int n=0;n+1<entry.Count;n++)if(entry[n]==0x18+(q.Door>>8)&&entry[n+1]==(byte)q.Door){if(at>=0)throw new InvalidOperationException("Ambiguous black slime entrance.");at=n;}
  if(at<0)throw new InvalidOperationException("Native black slime entry door missing.");entry.InsertRange(at+2,new byte[]{0x30,0x0B,15});c.replacementEvents[q.Entry]=entry;}
  // Original crystal destinations already leave Mode7 before presenting rewards.
  // Keep their destination-owned completion scripts byte-for-byte unchanged.
  if(NativePresentation(map))return;
  var slot=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map);int id=map==72?0x6BB:VanillaMapUtil.getObjects(c.originalRom,map)[ObjectIndex(map)].getEvent();var death=Script(c,id);int boundary=-1;
  // Leave the native Mode7 display before the first reward OR native return,
  // whichever occurs first. Never insert a staging door after the real return.
  for(int n=0;n+1<death.Count;n++)if(death[n]==0x25&&death[n+1]<=7||death[n]>=0x18&&death[n]<=0x1B){boundary=n;break;}
  // These native destinations present their prize through a delegated event
  // or inline replacement rather than a fixed-orb JSR. Restore before that
  // original presentation command; retain the complete native tail verbatim.
  byte[] prefix=map==204||map==325?new byte[]{0x24,0x1B,0x25,(byte)(map==204?2:1)}:map==244?new byte[]{0x29,0x4E,0x27,0x31}:map==246?new byte[]{0x29,0x4E,0x29,0x4E,0x27,0x36}:map==361?new byte[]{0x29,0x25,0x29,0x25,0x29,0x25,0x30,0x56,5,0x30,0x26,3}:map==72?new byte[]{0x42,0x3F,0x6F,0x10,0,0x30,0x3F,5,0x14,0xE5}:null;
  if(prefix!=null){if(!death.Take(prefix.Length).SequenceEqual(prefix))throw new InvalidOperationException("Delegated native slime reward contract changed.");boundary=map==361?12:prefix.Length-2;}
  if(boundary<0)throw new InvalidOperationException("Native black slime has no reviewed fixed-orb presentation boundary.");
  var cleanup=LimeSlimeBossArenaRedirect.getNeutralRewardStagingTransition();if(q.InPlace){cleanup=new EventScript();cleanup.SetFlag(0x0B,13);cleanup.Door(q.Door);}death.InsertRange(boundary,cleanup);var guard=new EventScript();guard.Logic((byte)q.Flag,(byte)q.Completed,15,EventScript.GetJumpCmd(0));death.InsertRange(0,guard);c.replacementEvents[id]=death;
 }
}
}
