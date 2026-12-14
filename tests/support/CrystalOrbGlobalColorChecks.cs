using System;using System.Linq;using System.Collections.Generic;using System.Reflection;
using SoMRandomizer.config.settings;using SoMRandomizer.processing;using SoMRandomizer.processing.common;using SoMRandomizer.processing.common.structure;using SoMRandomizer.processing.hacks.openworld;
public static class CrystalOrbGlobalColorChecks
{
 public static readonly int[] Maps={291,307,348,345,240,41,35,420,421,422,423,424,425,426};
 public static readonly string[] Sites={"Earth Palace","Matango","Fire Palace 1","Fire Palace 2","Fire Palace 3","Upper Land","Luna Palace","Grand Palace 1","Grand Palace 2","Grand Palace 3","Grand Palace 4","Grand Palace 5","Grand Palace 6","Grand Palace 7"};
 static int count;static void Check(bool v,string m){count++;if(!v)throw new Exception(m);}
 public static string Run(byte[] native)
 {
  var routes=((Array)typeof(CrystalOrbRequirements).GetField("ROUTES",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null)).Cast<object>();var actual=routes.Select(x=>(int)x.GetType().GetProperty("MapNumber",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(x,null)).OrderBy(x=>x);Check(actual.SequenceEqual(Maps.OrderBy(x=>x)),"Coverage list diverged from authoritative routes");
  foreach(int weapon in Enumerable.Range(0,8)){
   var r=new byte[0x400000];Array.Copy(native,r,native.Length);var c=new RandoContext{originalRom=native,outputRom=r,workingOffset=0x300000};c.workingData.setBool(CrystalOrbWeaponColors.Gate,true);c.workingData.setInt("crystalOrbRequirementsResolved",1);
   foreach(int map in Maps){c.workingData.setInt("crystalOrbRequirementType"+map,1);c.workingData.setInt("crystalOrbRequirementValue"+map,weapon);}
   Check(CrystalOrbWeaponColors.Install(r,c),"Installer did not activate");
   foreach(int map in Maps){Check(VanillaMapUtil.getObjects(native,map).Any(o=>o.getSpecies()==0x55),"Native Orb absent from reviewed route "+map);int h=VanillaMapUtil.getObjectOffset(native,map);
    if(map<420||map>426){Check(r.Skip(h).Take(8).SequenceEqual(native.Skip(h).Take(8)),"Non-Palace environment/header changed: "+map);foreach(int n in new[]{0,28,100,208}){int x=(native[h+1]&127)*210+n;var bg=new SpellShuffleMachine(r){P=0x41,X=x,Y=0x22,DB=0};bg.Write(0x7E00DC,map,2);bg.Run(c.workingData.getInt(CrystalOrbWeaponColors.RoomHook));Check(bg.A==(native[0xC8000+x]|native[0xC8001+x]<<8)&&bg.X==x&&(bg.P&0x41)==0x41,"Non-Palace BG source differs "+map);}}
    var m=new SpellShuffleMachine(r){X=0x600,Y=0x456,P=0x20,DB=0x7E,EmulateMathHardware=true};m.Write(0x7E00DC,map,2);m.Write(0x7EE780,0x55,1);m.Write(0x7EE6F8,0xA2,2);m.Run(0xC1E022,true);
    for(int n=0;n<15;n++){int at=0x81000+0x55*30+n*2;int expected=CrystalOrbWeaponColors.Tint((ushort)(native[at]|native[at+1]<<8),weapon);Check(m.Read(0x7E07A2+n*2,2)==expected&&m.Read(0x7EDFA2+n*2,2)==expected,"Global visible/restore palette failed "+map+" weapon="+weapon);}
   }
   Check(r.Skip(0xC8000).Take(119*210).SequenceEqual(native.Skip(0xC8000).Take(119*210)),"Shared map palettes overwritten");
  }
  // Mixed mode with only Magic requirements is a true no-op, including allocation.
  var offRom=new byte[0x400000];Array.Copy(native,offRom,native.Length);var off=new RandoContext{workingOffset=0x300000};off.workingData.setBool(CrystalOrbWeaponColors.Gate,true);off.workingData.setInt("crystalOrbRequirementsResolved",1);foreach(int map in Maps){off.workingData.setInt("crystalOrbRequirementType"+map,0);off.workingData.setInt("crystalOrbRequirementValue"+map,0x81);}var before=(byte[])offRom.Clone();Check(!CrystalOrbWeaponColors.Install(offRom,off)&&off.workingOffset==0x300000&&offRom.SequenceEqual(before),"Magic-only requirements changed output");
  return "PASS global coverage: all 14 locations x 8 weapons, non-Palace native environment sources and Magic-only no-op; "+count+" assertions";
 }
}
// Rendering-only fixture: normal destination maps, native entry/Orb graphics,
// no Grand Palace copies. Fixed requirements and supplied access are test-only.
public sealed class CrystalOrbGlobalColorGenerator:SpellShuffleTestGenerator
{
 public bool Colors=true;public static readonly int[] RenderMaps={41,307,348,35};
 sealed class Bind:RandoProcessor
 {
  protected override string getName(){return "Global Orb colour fixture requirements";}
  protected override bool process(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c){CrystalOrbRequirements.resolveAndStore(s,c);foreach(int map in CrystalOrbGlobalColorChecks.Maps){c.workingData.setInt("crystalOrbRequirementType"+map,1);c.workingData.setInt("crystalOrbRequirementValue"+map,map==41?7:map==307?2:map==348?5:map==35?3:map%8);}return true;}
 }
 public CrystalOrbGlobalColorGenerator(){var steps=(List<RandoProcessor>)typeof(RomGenerator).GetField("modeSpecificHacks",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(this);steps.RemoveAll(p=>p.GetType().Name=="CrystalOrbWeaponColors");steps.Insert(steps.FindIndex(x=>x is CrystalOrbWeaponBreaking),new Bind());}
 protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
 {
  base.generate(o,r,seed,s,c);var before=(byte[])r.Clone();if(Colors){c.workingData.setBool(CrystalOrbWeaponColors.Gate,true);CrystalOrbWeaponColors.Install(r,c);}
  foreach(int map in CrystalOrbGlobalColorChecks.Maps.Where(m=>m<420)){int h=VanillaMapUtil.getObjectOffset(r,map);if(!r.Skip(h).Take(8).SequenceEqual(before.Skip(h).Take(8)))throw new Exception("Non-Palace fixture environment modified");}
  var evs=Enumerable.Range(0x780,0x40).Where(id=>!c.replacementEvents.ContainsKey(id)&&VanillaEventUtil.getVanillaEvent(o,id).SequenceEqual(new byte[]{0})).Take(4).ToArray();if(evs.Length!=4)throw new Exception("Fixture event capacity");
  for(int n=0;n<4;n++){int map=RenderMaps[n];var objs=VanillaMapUtil.getObjects(r,map);int index=objs.FindIndex(x=>x.getSpecies()==0x55);if(index<0)throw new Exception("Fixture Orb absent");var orb=objs[index];orb.setAlwaysVisible();VanillaMapUtil.putObject(r,orb,map,index);
   int nativeDoor=Enumerable.Range(0,1024).Where(i=>VanillaDoorUtil.getDoor(o,i).getTargetMap()==map).OrderBy(i=>{var d=VanillaDoorUtil.getDoor(o,i);return Math.Abs(d.getXpos()-orb.getXpos())+Math.Abs(d.getYpos()-orb.getYpos());}).First();var door=VanillaDoorUtil.getDoor(o,nativeDoor);if(map==41){door=VanillaDoorUtil.getDoor(o,0x83);door.setXpos(26);door.setYpos(62);}else if(map==307){door.setXpos(5);door.setYpos(18);}else if(map==348){door.setXpos(18);door.setYpos(16);}else if(map==35){door.setXpos(5);door.setYpos(12);}door.setTransitionType(0);int id=0x3E0+n;if(c.replacementDoors.ContainsKey(id))throw new Exception("Fixture door owned");c.replacementDoors[id]=door;var e=new EventScript();e.Door(id);e.End();c.replacementEvents[evs[n]]=e;c.workingData.setInt("orbGlobalEntry"+map,evs[n]);
  }
  var ready=c.replacementEvents[0x103];DirectDiagnosticProfile.AddSupplies(ready);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);ready.InsertRange(ready.Count-1,new byte[]{0x19,0x94});
 }
}
