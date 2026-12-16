using System;using System.Linq;using System.Collections.Generic;
using SoMRandomizer.config.settings;using SoMRandomizer.processing;using SoMRandomizer.processing.common;using SoMRandomizer.processing.common.structure;using SoMRandomizer.processing.hacks.openworld;
public sealed class WeaponCraftingDiagnostic:SpellShuffleTestGenerator
{
 sealed class RemovedFire: RandoProcessor
 {
  protected override string getName(){return "Diagnostic unavailable fire infusion";}
  protected override bool process(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c){for(int slot=0;slot<3;slot++){var all=SoMRandomizer.processing.openworld.SpellAvailability.RemovedSlots(c,slot).Concat(SoMRandomizer.processing.openworld.SpellAvailability.Entries(c,true).Where(e=>e.CharacterSlot==slot&&e.Element==0x83).Select(e=>e.DestinationId)).Distinct().OrderBy(x=>x);c.workingData.setIntArray(SoMRandomizer.processing.openworld.SpellAvailability.RemovedPrefix+slot,all.ToArray());}return true;}
 }
 public WeaponCraftingDiagnostic(){var steps=(List<RandoProcessor>)typeof(RomGenerator).GetField("modeSpecificHacks",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(this);steps.Insert(steps.FindIndex(p=>p is SoMRandomizer.processing.openworld.SpellAvailability)+1,new RemovedFire());}
 public bool Crafting=true,ManualSupplies=true;
 public string NativeWorkshop="guide";
 static void Guide(byte[] o,byte[] r,int map,int slot,int x,int y,int ev){var npc=VanillaMapUtil.getObjects(o,91)[0];npc.setAlwaysVisible();npc.setLayer2Collision(false);npc.setFrozen(true);npc.setXpos((byte)x);npc.setYpos((byte)y);npc.setEvent((ushort)ev);VanillaMapUtil.putObject(r,npc,map,slot);}
 protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
 {
  if(Crafting)c.workingData.setBool("weaponCraftingPrototype",true);base.generate(o,r,seed,s,c);int[] services=null;if(ManualSupplies){services=Enumerable.Range(0x780,0x40).Where(i=>!c.replacementEvents.ContainsKey(i)&&VanillaEventUtil.getVanillaEvent(o,i).SequenceEqual(new byte[]{0})).Take(3).ToArray();if(services.Length!=3)throw new Exception("Diagnostic services capacity");foreach(int id in services)c.replacementEvents[id]=new List<byte>{0};BossArenaGeometry.RequireUnusedEvents(o,c,0x6AC,0x6AD,0x6AE,0x6AF);foreach(int id in new[]{0x6AC,0x6AD,0x6AE,0x6AF})c.replacementEvents[id]=new List<byte>{0};}if(Crafting)WeaponCraftingNative.Install(o,r,seed,c);if(!ManualSupplies)return;
  var travel=new EventScript();travel.AddDialogueBoxWithChoices("Workshop field guide\n",new byte[]{1,11,21},new[]{"Field","Services","Boss"},new[]{EventScript.GetJumpCmd(0x6AD),EventScript.GetJumpCmd(services[0]),EventScript.GetJumpCmd(0x6AC)},EventScript.GetJumpCmd(0));travel.End();c.replacementEvents[0x6AF]=travel;
  var service=new EventScript();service.AddDialogueBoxWithChoices("Save or adjust test funds\n",new byte[]{1,11,22},new[]{"Save","Rich","499 GP"},new[]{EventScript.GetJumpCmd(0x4F),EventScript.GetJumpCmd(services[1]),EventScript.GetJumpCmd(services[2])},EventScript.GetJumpCmd(0x6AF));service.End();c.replacementEvents[services[0]]=service;
  for(int mode=0;mode<2;mode++){
   int gold=mode==0?245535:499;var code=new List<byte>{0xE2,0x20};for(int b=0;b<3;b++)code.AddRange(new byte[]{0xA9,(byte)(gold>>(8*b)),0x8F,(byte)(0x6A+b),0xCC,0x7E});code.Add(0x6B);SoMRandomizer.util.CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,code.Count);int address=c.workingOffset;code.CopyTo(r,address);c.workingOffset+=code.Count;c.workingData.setInt("craftingDiagnosticFunds"+mode,address+0xC00000);int cmd=c.eventHackMgr.registerNewEvent("diagnostic test funds "+mode,address,false);var funds=new EventScript();funds.Add(0x57,(byte)cmd);funds.AddDialogueBox("Test funds: "+gold+" GP.\nCrafting data unchanged.");funds.Jump(services[0]);funds.End();c.replacementEvents[services[mode+1]]=funds;
  }
  var boss=new EventScript();boss.SetFlag(EventFlags.EARTHPALACE_FLAG,2);boss.Jump(0x23B);boss.End();c.replacementEvents[0x6AC]=boss;
  var field=new EventScript();field.Add(0x2F,0x44);for(byte n=1;n<=3;n++)field.Add(0x39,n,0x86,99,0x39,n,0x87,99);field.Door(0x39);field.End();c.replacementEvents[0x6AD]=field;
  var back=new EventScript();back.Door(0x194);back.End();c.replacementEvents[0x6AE]=back;
  Guide(o,r,92,0,21,38,0x1B7);Guide(o,r,92,1,23,40,0x6AF);Guide(o,r,16,20,42,100,0x6AE);
  var ready=c.replacementEvents[0x103];DirectDiagnosticProfile.AddSupplies(ready);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);
  var setup=new EventScript();for(int grant=0;grant<3;grant++)setup.Add(EventCommandEnum.ADD_GOLD.Value,0x60,0xEA);
  // Eight independent actual forged ranks, then native refresh. Orb counters
  // permit normal forging; character proficiency is deliberately unrelated.
  for(int weapon=0;weapon<8;weapon++){int rank=new[]{0,1,2,3,4,5,6,7}[weapon];setup.Add(0x1E,(byte)(0x80+weapon*9+rank));}
  for(byte flag=0xB8;flag<=0xC7;flag++)setup.SetFlag(flag,8);
  foreach(byte flag in new[]{EventFlags.EARTH_SEED,EventFlags.FIRE_SEED,EventFlags.WIND_SEED})setup.SetFlag(flag,2);
  foreach(byte flag in new[]{EventFlags.LIGHT_SEED,EventFlags.DARK_SEED,EventFlags.MOON_SEED,EventFlags.DRYAD_SEED})setup.SetFlag(flag,1);
  setup.SetFlag(EventFlags.WATER_SEED,0);
  setup.Add(0x1F,8,0x2F,0x44);setup.SetFlag(EventFlags.EARTHPALACE_FLAG,2);if(NativeWorkshop=="gaia")setup.SetFlag(EventFlags.GAIAS_NAVEL_WATTS_FLAG,8);setup.Door(0x194);ready.InsertRange(ready.Count-1,setup);
  if(NativeWorkshop!="guide"){var d=VanillaDoorUtil.getDoor(o,NativeWorkshop=="gaia"?0xFC:0x196);c.replacementDoors[0x194]=d;}
 }
}
