using System;using System.Linq;using System.Collections.Generic;using System.Reflection;
using SoMRandomizer.config.settings;using SoMRandomizer.processing;using SoMRandomizer.processing.common;using SoMRandomizer.processing.common.structure;using SoMRandomizer.processing.hacks.openworld;
public sealed class CrystalOrbWeaponColorDiagnostic:SpellShuffleTestGenerator
{
 public bool Colors=true;public bool Supplies=true;
 public static readonly int[] Maps={420,421,422,423,424,425,426,291};
 sealed class Bind:RandoProcessor
 {
  protected override string getName(){return "Diagnostic weapon Orb coverage";}
  protected override bool process(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c){CrystalOrbRequirements.resolveAndStore(s,c);for(int i=0;i<8;i++){c.workingData.setInt("crystalOrbRequirementType"+Maps[i],1);c.workingData.setInt("crystalOrbRequirementValue"+Maps[i],i);}return true;}
 }
 public CrystalOrbWeaponColorDiagnostic(){var steps=(List<RandoProcessor>)typeof(RomGenerator).GetField("modeSpecificHacks",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(this);steps.RemoveAll(p=>p.GetType().Name=="CrystalOrbWeaponColors");steps.Insert(steps.FindIndex(x=>x is CrystalOrbWeaponBreaking),new Bind());}
 static void Guide(byte[] o,byte[] r,int map,int slot,int x,int y,int ev){var n=VanillaMapUtil.getObjects(o,91)[0];n.setAlwaysVisible();n.setFrozen(true);n.setLayer2Collision(false);n.setXpos((byte)x);n.setYpos((byte)y);n.setEvent((ushort)ev);VanillaMapUtil.putObject(r,n,map,slot);}
 protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
 {
  base.generate(o,r,seed,s,c);if(!Supplies){if(Colors){c.workingData.setBool(CrystalOrbWeaponColors.Gate,true);CrystalOrbWeaponColors.Install(r,c);}return;}
  var events=Enumerable.Range(0x780,0x40).Where(id=>!c.replacementEvents.ContainsKey(id)&&VanillaEventUtil.getVanillaEvent(o,id).SequenceEqual(new byte[]{0})).Take(11).ToArray();if(events.Length!=11)throw new Exception("Diagnostic event capacity");for(int i=0;i<8;i++)c.workingData.setInt("orbDiagnosticEntry"+Maps[i],events[3+i]);
  // The eighth diagnostic room is a Grand Palace scenery copy, not a production
  // arena/route. Retain the reviewed Earth Orb physical checker/event ownership.
  var header=VanillaMapUtil.getHeader(o,420);VanillaMapUtil.putHeader(r,header,291);
  var orb=VanillaMapUtil.getObjects(o,420)[0];orb.setEvent(0x239);VanillaMapUtil.putObject(r,orb,291,0);r[VanillaMapUtil.getObjectOffset(r,291)+8]=0xE7;
  int dst=VanillaMapUtil.getPiecePlacementOffset(r,291),end=VanillaMapUtil.getPiecePlacementOffset(r,292),src=VanillaMapUtil.getPiecePlacementOffset(o,420),length=VanillaMapUtil.getPiecePlacementOffset(o,421)-src;
  if(end-dst!=length+5)throw new Exception("Diagnostic piece capacity");Array.Copy(o,src,r,dst,length);Array.Copy(new byte[]{0xE7,0xFF,0x98,0,1},0,r,dst+length,5);
  // No borrowed room triggers. Door tiles use a diagnostic Rope return instead.
  for(int at=VanillaMapUtil.getTriggerOffset(r,291);at<VanillaMapUtil.getTriggerOffset(r,292);at+=2){r[at]=0;r[at+1]=0;}
  var wrapped=c.replacementEvents[0x239];var success=new EventScript();success.AddRange(wrapped.Take(5));success.Logic(wrapped[1],0,0,EventScript.GetJumpCmd(0));success.IncrFlag(0xE7);success.Jump(0x578);success.End();c.replacementEvents[0x239]=success;
  c.workingData.setBool("crystalOrbWeaponRoom291",true);
  if(Colors){c.workingData.setBool(CrystalOrbWeaponColors.Gate,true);CrystalOrbWeaponColors.Install(r,c);}
  for(int i=0;i<8;i++){int doorId=0x3F0+i;if(c.replacementDoors.ContainsKey(doorId))throw new Exception("Diagnostic door conflict");var d=new Door();d.setTargetMap((ushort)Maps[i]);d.setXpos(15);d.setYpos(16);d.setTransitionType(0);c.replacementDoors[doorId]=d;var e=new EventScript();e.Add(0x2F,0x44);e.Door(doorId);e.End();c.replacementEvents[events[3+i]]=e;}
  var backDoor=new Door();backDoor.setTargetMap(92);backDoor.setXpos(22);backDoor.setYpos(41);c.replacementDoors[0x3F8]=backDoor;
  int ropeHook=(r[0x2AB2B]|r[0x2AB2C]<<8|r[0x2AB2D]<<16)-0xC00000;int ropeTable=(r[ropeHook+11]|r[ropeHook+12]<<8|r[ropeHook+13]<<16)-0xC00000;
  if(r[ropeHook+10]!=0xBF)throw new Exception("Diagnostic native Rope table");foreach(int map in Maps){r[ropeTable+map*2]=0xF8;r[ropeTable+map*2+1]=3;}
  for(int page=0;page<2;page++){var e=new EventScript();int i=page*4;e.AddDialogueBoxWithChoices("Weapon colour rooms\n",new byte[]{0,7,13,23},Enumerable.Range(i,4).Select(n=>SomVanillaValues.weaponByteToName((byte)n)).ToArray(),Enumerable.Range(i,4).Select(n=>EventScript.GetJumpCmd(events[3+n])).ToArray(),EventScript.GetJumpCmd(0));e.End();c.replacementEvents[events[page]]=e;}
  var save=new EventScript();save.Jsr(0x4F);save.End();c.replacementEvents[events[2]]=save;
  Guide(o,r,92,0,21,38,events[0]);Guide(o,r,92,1,23,40,events[1]);
  foreach(int map in Maps.Take(7)){for(int slot=1;slot<=2;slot++){var unused=VanillaMapUtil.getObjects(o,map)[slot];unused.setNeverVisible();VanillaMapUtil.putObject(r,unused,map,slot);}Guide(o,r,map,3,15,18,events[2]);}
  var ready=c.replacementEvents[0x103];DirectDiagnosticProfile.AddSupplies(ready);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);var setup=new EventScript();foreach(int flag in Enumerable.Range(0xE7,8))setup.SetFlag((byte)flag,0);setup.Door(0x194);ready.InsertRange(ready.Count-1,setup);
 }
}
