using System;using System.Linq;using System.Collections.Generic;using SoMRandomizer.config.settings;using SoMRandomizer.processing.common.structure;using SoMRandomizer.util;
namespace SoMRandomizer.processing.common {
// Native single-object destination expansion. Existing singleton selection bounds capacity to two owners.
public static class NativeTrioPlacements {
 // Accepted bounded two-owner policy. Other Triple configurations remain singleton-protected.
 public const string RepeatedTriplePilot="NativeRepeatedTriplePilot";
 const string Policy="NativeRepeatedTriplePolicy",Runtime="NativeRepeatedTripleRuntime";
 static bool Flag(RandoContext c,string key){return c!=null&&c.workingData.hasSetting(key)&&c.workingData.getBool(key);}
 internal static void Configure(RandoContext c){c.workingData.setBool(Policy,true);c.workingData.setBool(Runtime,false);}
 static bool ReviewedPair(IEnumerable<int> maps){var owned=maps.OrderBy(m=>m).ToArray();return owned.Length==2&&owned[1]==489&&(owned[0]==204||ExtendedMaps.Contains(owned[0])||(MultiRecordMaps.Contains(owned[0])&&owned[0]!=434)||owned[0]==72);}
 // This is a joint owner budget, not an unlimited per-species duplication switch.
 static bool SafeOwners(IEnumerable<KeyValuePair<VanillaBossMaps.VanillaBossMap,byte>> owners){
  var all=owners.ToArray();return ReviewedPair(all.Where(p=>p.Value==0x80).Select(p=>p.Key.originalMapNum))&&all.Where(p=>p.Value==0x81).All(p=>p.Key.originalMapNum==72||p.Key.originalMapNum==361);
 }
 internal static bool CanAllocate(RandoContext c,VanillaBossMaps.VanillaBossMap slot,byte boss,IEnumerable<VanillaBossMaps.VanillaBossMap> assigned,IDictionary<VanillaBossMaps.VanillaBossMap,byte> values){
  var owners=assigned.Where(m=>m!=slot).Select(m=>new KeyValuePair<VanillaBossMaps.VanillaBossMap,byte>(m,values[m])).Concat(new[]{new KeyValuePair<VanillaBossMaps.VanillaBossMap,byte>(slot,boss)}).ToArray();
  return owners.Count(p=>p.Value==0x80)<2||SafeOwners(owners);
 }
 internal static bool CanRepeat(RandoContext c,VanillaBossMaps.VanillaBossMap slot,IEnumerable<VanillaBossMaps.VanillaBossMap> assigned,IDictionary<VanillaBossMaps.VanillaBossMap,byte> values){
  return (Flag(c,Policy)||Flag(c,RepeatedTriplePilot))&&assigned.Count(m=>values[m]==0x80)==1&&CanAllocate(c,slot,0x80,assigned,values);
 }
 const string TripleMapsKey="NativeRepeatedTripleMaps",LastTripleOwner="NativeRepeatedTripleIdleOwner";
 public static bool RepeatedTriple(RandoContext c){return Flag(c,RepeatedTriplePilot)||Flag(c,Runtime);}
 public static int[] Maps(RandoContext c,int boss){if(boss==0x80&&RepeatedTriple(c)&&c.workingData.hasSetting(TripleMapsKey))return c.workingData.get(TripleMapsKey).Split(',').Where(s=>s.Length>0).Select(int.Parse).ToArray();int map=Map(c,boss);return map<0?new int[0]:new[]{map};}
 public static int Completion(RandoContext c,int map){if(!RepeatedTriple(c))return 0x6D2;int index=Array.IndexOf(Maps(c,0x80),map);if(index<0)throw new InvalidOperationException("Unowned repeated Triple completion");return 0x6D2+index;}
 internal static bool CanChain(RandoContext c,int previous){return c.workingData.hasSetting(LastTripleOwner)&&c.workingData.getInt(LastTripleOwner)==previous;}
 internal static void Claim(RandoContext c,int cpu){c.workingData.setInt(LastTripleOwner,cpu);}
 public const string PocketPilot="NativeTrioPocketPilot";
 public static readonly int[] PocketMaps={79,244,317};
 // The accepted terminal-status gate needs no shared E3 counter or entrance edits.
 public static readonly int[] ExtendedMaps={347,310,377,325,111,60,119};
 public static readonly int[] MultiRecordMaps={430,408,418,46,246,434};
 public static int OriginalRecords(int map){return map==430?7:map==46||map==434?4:MultiRecordMaps.Contains(map)?3:0;}
 public static int[] RecordIndices(int map){return map==408||map==418||map==246?new[]{2,3,4}:map==46||map==434?new[]{3,4,5}:new[]{0,1,2};}
 public static bool IndependentTriple(RandoContext c,int map){return RepeatedTriple(c)||ExtendedMaps.Contains(map)||MultiRecordMaps.Contains(map)||map==72;}
 public static bool AdmitsShadows(int map){return PocketMaps.Contains(map)||ExtendedMaps.Contains(map)||MultiRecordMaps.Contains(map)||map==277;}
 static readonly DoppelgangerEncounterExpansion.ShadowDestination[] ExtendedDestinations={
  new DoppelgangerEncounterExpansion.ShadowDestination(434,0x40,4,0x59B,-1,-1,-1,0x31A),
  new DoppelgangerEncounterExpansion.ShadowDestination(430,0x44,2,0x4B8,-1,-1,-1,0x348),
  new DoppelgangerEncounterExpansion.ShadowDestination(408,0x2D,8,0x559,-1,-1,-1,0x318,0x14E),
  new DoppelgangerEncounterExpansion.ShadowDestination(418,0x44,6,0x4A2,-1,-1,-1,0x3DF),
  new DoppelgangerEncounterExpansion.ShadowDestination(46,0x47,3,0x4CA,-1,-1,-1,0x3C7),
  new DoppelgangerEncounterExpansion.ShadowDestination(246,0x4E,7,0x42D,-1,-1,-1,0x2F),
  new DoppelgangerEncounterExpansion.ShadowDestination(72,0x3F,6,0x6BB,0x38,0x626,-1,0x304),
  new DoppelgangerEncounterExpansion.ShadowDestination(347,0x2C,3,0x2CA,-1,-1,-1,0x151,0x262),
  new DoppelgangerEncounterExpansion.ShadowDestination(310,0x17,6,0x1E2,-1,-1,-1,0x13A),
  new DoppelgangerEncounterExpansion.ShadowDestination(377,0x58,1,0x527,-1,-1,-1,0x345),
  new DoppelgangerEncounterExpansion.ShadowDestination(325,0x24,5,0x282,-1,-1,-1,0x14C,0x16D),
  new DoppelgangerEncounterExpansion.ShadowDestination(111,0x37,2,0x5A2,-1,-1,-1,0x124,0x284,0x2A2),
  new DoppelgangerEncounterExpansion.ShadowDestination(60,0x21,3,0x251,-1,-1,-1,0x1E3,0x227),
  new DoppelgangerEncounterExpansion.ShadowDestination(119,0x37,5,0x5A5,-1,-1,-1,0x125,0x2A3,0x2A6)
 };
 public const string AdditionalTriplePilot="NativeAdditionalTriplePilot";
 public static readonly int[] AdditionalTripleMaps={204,213,226,230,231,232,488,489};
 public static bool TripleWalkon(int map){return map==204||map==213||map==226;}
 public const string IceShadowsPilot="NativeIceShadowsPilot";
 public static readonly int[] IceShadowPositions={8,14,14,14,12,17};
 public const string ShadowKey="NativeTrioShadowMap",TripleKey="NativeTrioTripleMap";
 public static readonly Dictionary<int,int[]> Positions=new Dictionary<int,int[]> {
   { 434, new[]{13,22,17,22,15,25} },
   { 430, new[]{23,26,23,24,25,26} },
   { 408, new[]{14,18,12,18,14,20} },
   { 418, new[]{15,20,15,22,13,20} },
   { 46, new[]{11,11,11,9,9,11} },
   { 246, new[]{18,21,18,19,20,21} },
   { 72, new[]{14,16,14,18,16,16} },
   { 347, new[]{16,14,18,14,16,16} },
   { 310, new[]{13,13,11,13,11,15} },
   { 377, new[]{12,16,14,16,12,14} },
   { 325, new[]{22,13,24,13,22,11} },
   { 111, new[]{14,11,11,12,10,14} },
   { 60, new[]{15,10,17,10,15,8} },
   { 119, new[]{14,14,14,16,16,14} },
   { 79, new[]{20,21,22,21,20,19} },
   { 244, new[]{17,46,17,44,19,46} },
   { 317, new[]{18,24,18,22,20,24} },
   { 100, new[]{16,20,13,19,19,19} },
   { 143, new[]{17,38,15,36,19,36} },
   { 166, new[]{14,6,13,9,17,9} },
   { 204, new[]{15,10,13,12,12,15} },
   { 213, new[]{19,23,16,24,21,25} },
   { 226, new[]{24,32,25,29,27,33} },
   { 230, new[]{12,16,12,12,10,14} },
   { 231, new[]{12,16,16,16,14,18} },
   { 232, new[]{12,16,12,12,10,14} },
   { 237, new[]{14,20,14,16,12,18} },
   { 238, new[]{13,11,13,7,11,9} },
   { 260, new[]{13,14,13,10,11,12} },
   { 277, new[]{19,12,18,9,21,10} },
   { 290, new[]{22,37,15,38,26,37} },
   { 364, new[]{10,12,7,13,13,13} },
   { 495, new[]{15,20,15,16,13,18} },
   { 488, new[]{12,12,12,8,10,10} },
   { 489, new[]{12,12,12,8,10,10} }
 };
 public static readonly int[] TripleMaps=new[]{100,143,166,237,238,260,277,290,364,495}.Concat(AdditionalTripleMaps).Concat(PocketMaps).Concat(ExtendedMaps).Concat(MultiRecordMaps).Concat(new[]{72}).ToArray();
 public static int TripleEntryEvent(int map){return EntryEvents[map];}
 static readonly Dictionary<int,int> EntryEvents=new Dictionary<int,int>{{79,0x37F},{244,0x421},{317,0x36B},{204,0x5EC},{213,0x5F0},{226,0x5F4},{230,0x5EE},{231,0x5F2},{232,0x5F6},{488,0x424},{489,0x543},{100,0x52E},{143,0x84},{290,0x1BE},{260,0x10C},{166,0x16D},{237,0x4A3},{238,0x4B3},{364,0x66B},{495,0x236}};
 public static bool Supports(int map,int boss){if(map==434)return boss==0x80||boss==0x81;return boss==0x81?(map!=72&&Positions.ContainsKey(map)||map==361):boss==0x80&&TripleMaps.Contains(map);}
 public static bool Prototype(RandoContext c,int map,int boss){return c!=null&&((boss==0x80||boss==0x81)&&PocketMaps.Contains(map)&&Flag(c,PocketPilot)||boss==0x80&&AdditionalTripleMaps.Contains(map)&&c.workingData.hasSetting(AdditionalTriplePilot)&&c.workingData.getBool(AdditionalTriplePilot)||boss==0x81&&(map==361&&c.workingData.hasSetting(IceShadowsPilot)&&c.workingData.getBool(IceShadowsPilot)||!Supports(map,boss)&&(map==488||map==489)&&(c.nativeSlimeArenaManualMask&(map==489?1:2))!=0));}
 public static int Map(RandoContext c,int boss){string k=boss==0x81?ShadowKey:TripleKey;return c!=null&&c.workingData.hasSetting(k)?c.workingData.getInt(k):-1;}
 public static bool Has(RandoContext c,int map,int boss){return Maps(c,boss).Contains(map);}
 public static DoppelgangerEncounterExpansion.ShadowDestination Destination(int map){return ExtendedDestinations.SingleOrDefault(d=>d.Map==map)??(map==79?new DoppelgangerEncounterExpansion.ShadowDestination(79,0x27,4,0x381,0x145,0x724,0x380,0x14D):map==244?new DoppelgangerEncounterExpansion.ShadowDestination(244,0x4E,2,0x422,0x93,0x731,0x421,0x153):map==317?new DoppelgangerEncounterExpansion.ShadowDestination(317,0x1B,4,0x36A,0x1C3,0x7CF,0x36B,0x19F):map==361?new DoppelgangerEncounterExpansion.ShadowDestination(361,0x26,3,0x66A,0x2C3,0x704,0x669,0x2C2):map==277?new DoppelgangerEncounterExpansion.ShadowDestination(277,0xA0,1,0x233,-1,0x70B,0x232,0x144,0x147):DoppelgangerEncounterExpansion.ShadowDestinations.Single(d=>d.Map==map));}
 internal static void Prepare(RandoContext c,IDictionary<VanillaBossMaps.VanillaBossMap,byte> assignments){
  int count=assignments.Count(p=>p.Value==0x80);bool independent=count==2&&SafeOwners(assignments);
  if(count>1&&!independent)throw new InvalidOperationException("Repeated Triple requires a reviewed native Lime pair and only native Jehk/Ice shadow owners.");
  c.workingData.setBool(Runtime,Flag(c,Policy)&&independent);
  if(Flag(c,RepeatedTriplePilot)&&!independent)throw new InvalidOperationException("Repeated Triple proof requires its two reviewed native owners");
  foreach(int boss in new[]{0x80,0x81}){
   var slots=assignments.Where(p=>p.Value==boss&&(Supports(p.Key.originalMapNum,boss)||Prototype(c,p.Key.originalMapNum,boss))).ToArray();
   if(slots.Length>1&&!(boss==0x80&&RepeatedTriple(c)&&independent))throw new InvalidOperationException("Native trio singleton violated");
   if(boss==0x80&&RepeatedTriple(c))c.workingData.set(TripleMapsKey,string.Join(",",slots.Select(p=>p.Key.originalMapNum).OrderBy(m=>m)));
   c.workingData.setInt(boss==0x81?ShadowKey:TripleKey,slots.Length==0?-1:slots[0].Key.originalMapNum);
  }
 }
 static void Check(bool b,string s){if(!b)throw new InvalidOperationException(s);}
 static void ActiveGuard(EventScript e,int map){if(map==434)e.Logic(0x40,3,15,EventScript.GetJumpCmd(0));if(map==72)e.Logic(0x3F,5,15,EventScript.GetJumpCmd(0));if(map==143){e.Logic(0x50,0,0,EventScript.GetJumpCmd(0));e.Logic(0x50,2,15,EventScript.GetJumpCmd(0));}}
 internal static void Apply(byte[] original,byte[] r,RandoSettings settings,RandoContext c){
  foreach(int boss in new[]{0x80,0x81})foreach(int map in Maps(c,boss)){var d=Destination(map);var slot=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map);
   Check(!c.generatedMaps.ContainsKey(map)&&d.Doors.All(id=>!c.replacementDoors.ContainsKey(id)),"Native trio destination redirected");
   if(map==290||map==325||MultiRecordMaps.Contains(map))slot.process(r,(byte)boss); // Preserve the existing upstream interior-floor recipe used by ordinary replacements.
   var targets=VanillaMapUtil.getObjects(r,map);bool multi=MultiRecordMaps.Contains(map);int targetIndex=multi?slot.originalObjNum:0;
   if(map==72)Check(targets.Count==3&&targets.Select(a=>a.getSpecies()).SequenceEqual(DoppelgangerBossArenaRedirect.SHADOW_SPECIES)&&c.replacementEvents.ContainsKey(0x6BB),"Native Jehk trio/reward ownership changed");
   else Check(targets.Count==(multi?OriginalRecords(map):map==100?2:map==143||map==290||map==361?3:1)&&targets[targetIndex].getSpecies()==(map==361?0x71:slot.getOriginalBossId(original))&&targets[targetIndex].getEvent()==d.Death,"Native trio destination actor/callback already owned");
   var target=map==72?VanillaMapUtil.getObjects(original,72)[0]:targets[targetIndex];
   if(multi){
    // Preserve every NPC's record and selector index. Combat-only aliases are
    // appended; native NPCs in these rooms are hidden throughout combat.
    if(map==430)Check(targets[1].getEventVisFlag()==0&&targets[1].getEventVisMinimum()==15&&targets[1].getEvent()==0&&targets[2].getEventVisFlag()==0&&targets[2].getEventVisMinimum()==15&&targets[2].getEvent()==0,"Snap hidden record ownership changed");
    else for(int n=0;n<targets.Count;n++)if(n!=targetIndex)Check(targets[n].getEventVisFlag()==0&&targets[n].getEventVisMinimum()==15||targets[n].getEventVisFlag()==d.Flag&&(targets[n].getEventVisMaximum()<target.getEventVisMinimum()||targets[n].getEventVisMinimum()>target.getEventVisMaximum()),"NPC overlaps native combat phase");
    NativeBossObjectExpansion.Expand(r,c,map);
    // Only the two never-visible, noninteractive Snap templates move; all
    // live NPC/Watermelon-guide records retain their native indices3..6.
    if(map==430){VanillaMapUtil.putObject(r,targets[1],map,7);VanillaMapUtil.putObject(r,targets[2],map,8);}
   }else{
    if(map==143)Check(targets.All(a=>a.getSpecies()==0x5C&&a.getEventVisFlag()==0x50),"Jabber alternate boss records changed");
    else if(map!=361&&map!=72)NativeBossObjectExpansion.Expand(r,c,map);
    if(map!=143&&map!=361&&map!=72)for(int i=1;i<targets.Count;i++)VanillaMapUtil.putObject(r,targets[i],map,i+2);
   }
   int at=VanillaMapUtil.getObjectOffset(r,map);
   // Same normal OBJ display used by ordinary replacements in native BG2 boss rooms. Retain all pieces, scroll and collision.
   if(map!=488&&map!=489&&(original[VanillaMapUtil.getObjectOffset(original,map)+3]&0xF0)==0xF0)r[at+5]=25;
   var actors=VanillaMapUtil.getObjects(original,boss==0x80?361:72);Check(actors.Count==3,"Native trio source count changed");var pos=map==361?IceShadowPositions:Positions[map];
   for(int i=0;i<3;i++){var a=actors[i];Check(a.getSpecies()==(boss==0x80?0x71:DoppelgangerBossArenaRedirect.SHADOW_SPECIES[i]),"Native trio source ordering changed");a.setXpos((byte)pos[2*i]);a.setYpos((byte)pos[2*i+1]);a.setLayer2Collision(map==434?VanillaDoorUtil.getDoor(r,0x31A).getLayer2Collision():target.getLayer2Collision());a.setEventVisFlag((byte)(map==143?0x50:d.Flag));a.setEventVisMinimum((byte)(map==361?2:map==290?7:target.getEventVisMinimum()));a.setEventVisMaximum((byte)(map==143?1:map==72?4:map==434?target.getEventVisMaximum():d.Completed-1));a.setEvent((ushort)(boss==0x80&&!IndependentTriple(c,map)?0x6D2:0));VanillaMapUtil.putObject(r,a,map,RecordIndices(map)[i]);}
   if(map==143||map==290){var entry=c.replacementEvents[d.EntryEvent];entry.InsertRange(0,new byte[]{0x42,(byte)d.Flag,(byte)((d.Completed<<4)|15),0x10,0});}
   if(boss==0x80)Triple(original,r,c,d);else Shadows(original,r,settings,c,d);
  }
 }
 static void Triple(byte[] original,byte[] r,RandoContext c,DoppelgangerEncounterExpansion.ShadowDestination d){
  if(IndependentTriple(c,d.Map)){
   int completion=Completion(c,d.Map);BossArenaGeometry.RequireUnusedEvents(original,c,completion);
   var owned=new EventScript();owned.Logic((byte)d.Flag,(byte)d.Completed,15,EventScript.GetJumpCmd(0));ActiveGuard(owned,d.Map);owned.Jump(d.Death);owned.End();c.replacementEvents[completion]=owned;
   AcceptedSandshipDoppelgangers.InstallDispatcherFor(r,c,d.Map,d.Flag,d.Map==72?5:d.Completed,false,d.Map==143?0x50:-1,completion,true);
   return; // No shared E3 reads, writes or entry resets in the independent proof.
  }
  BossArenaGeometry.RequireUnusedEvents(original,c,0x6D2);var e=new EventScript();e.Logic((byte)d.Flag,(byte)d.Completed,15,EventScript.GetJumpCmd(0));ActiveGuard(e,d.Map);e.Logic(0xE3,3,15,EventScript.GetJumpCmd(0));e.IncrFlag(0xE3);e.Logic(0xE3,0,2,EventScript.GetJumpCmd(0));e.Jump(d.Death);e.End();c.replacementEvents[0x6D2]=e;
  if(d.Map==277){var walk=c.replacementEvents[0x232];Check(walk.SequenceEqual(new byte[]{0x42,0xA0,0,0x17,4,0}),"Undine native music/clear guard changed");var native=new EventScript();native.Logic(0xA0,1,15,EventScript.GetJumpCmd(0));native.SetFlag(0xE3,0);native.Jump(0x704);native.End();c.replacementEvents[0x232]=native;return;}
  if(TripleWalkon(d.Map)){
   int id=EntryEvents[d.Map],phase=d.Completed-1;var walkScript=c.replacementEvents.ContainsKey(id)?c.replacementEvents[id]:VanillaEventUtil.getVanillaEvent(original,id).ToList();
   Check(walkScript.Count==6&&walkScript[0]==0x42&&walkScript[1]==d.Flag&&walkScript[2]==phase&&walkScript[3]>=0x20&&walkScript[3]<=0x27&&walkScript[5]==0,"Pure Lands native guarded music entry changed map="+d.Map+" bytes="+BitConverter.ToString(walkScript.ToArray()));
   var native=new EventScript();native.Logic((byte)d.Flag,(byte)(phase+1),15,EventScript.GetJumpCmd(0));native.SetFlag(0xE3,0);native.Add(walkScript[3]);native.Add(walkScript[4]);native.End();c.replacementEvents[id]=native;return;
  }
  int entry=EntryEvents[d.Map],door=d.Doors[0];var script=c.replacementEvents.ContainsKey(entry)?c.replacementEvents[entry]:VanillaEventUtil.getVanillaEvent(original,entry).ToList();byte[] cmd={(byte)(0x18+(door>>8)),(byte)door};var hits=Enumerable.Range(0,script.Count-1).Where(i=>script.Skip(i).Take(2).SequenceEqual(cmd)).ToArray();Check(hits.Length==1,"Native trio entry door is not uniquely owned");script.InsertRange(hits[0],new byte[]{0x30,0xE3,0});c.replacementEvents[entry]=script;
 }
 static void Shadows(byte[] original,byte[] r,RandoSettings settings,RandoContext c,DoppelgangerEncounterExpansion.ShadowDestination d){
  int completion=RepeatedDoppelgangerEncounters.Completion(c,d.Map);BossArenaGeometry.RequireUnusedEvents(original,c,completion);var e=new EventScript();e.Logic((byte)d.Flag,(byte)d.Completed,15,EventScript.GetJumpCmd(0));ActiveGuard(e,d.Map);for(byte a=4;a<=6;a++)e.AddRange(new byte[]{0x4A,a,0x91,0x7F,0x10,0});e.Jump(d.Death);e.End();c.replacementEvents[completion]=e;
  AcceptedSandshipDoppelgangers.InstallDispatcherFor(r,c,d.Map,d.Flag,d.Map==361?2:d.Completed,d.Map==361,d.Map==143?0x50:-1,completion);
  // Native boss-record scanning also excludes cleared boss rooms. Match that policy exactly.
  if(settings.getBool(OpenWorldSettings.PROPERTYNAME_AUTOSAVE))NativeDoomTrio.ProtectShadowAutosave(r,c,RepeatedDoppelgangerEncounters.Enabled(c)?new[]{340,361}:new[]{d.Map});
 }
}
}
