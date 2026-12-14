using System;using System.Linq;using System.Reflection;using SoMRandomizer.config.settings;using SoMRandomizer.processing;using SoMRandomizer.processing.common;using SoMRandomizer.processing.openworld;using SoMRandomizer.processing.hacks.openworld;using SoMRandomizer.processing.hacks.common.enhancement;using SoMRandomizer.processing.hacks.common.qol;using SoMRandomizer.util.rng;
public static class WeaponCraftingNativeMatrixChecks
{
 static void Apply(RandoProcessor p,byte[] o,byte[] r,RandoSettings s,RandoContext c){try{p.GetType().GetMethod("process",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(p,new object[]{o,r,"crafting-matrix",s,c});}catch(TargetInvocationException ex){throw ex.InnerException;}}
 public static string Run(byte[] o)
 {
  int count=0,cases=0;foreach(string shuffle in new[]{"off","perCharacter","party"})foreach(string removal in new[]{"off","fixed","random","percentage"})foreach(var roles in new[]{new[]{"OGboy","OGgirl","OGsprite"},new[]{"OGgirl","OGsprite","OGgirl"}}){
   var common=new CommonSettings();common.set("mode","open");common.set("weaponUpgradeCosts",cases%2==0?"vanilla":"reduced");var s=new OpenWorldSettings(common);s.set("spellShuffle",shuffle);s.set("spellRemoval",removal);s.set("spellRemovalAmount","6");s.set("spellRemovalPercent","50");var c=new RandoContext();c.randomFunctional=new DotNet110Random(78);c.originalRom=o;var r=new byte[0x400000];Array.Copy(o,r,o.Length);c.outputRom=r;c.workingData.setInt(WeaponRandomizer.ELEMENTS_TABLE_OFFSET_HIROM,-1);
   for(int slot=0;slot<3;slot++){c.workingData.set(SpellAvailability.Slots[slot]+"Class",roles[slot]);c.workingData.setBool(SpellAvailability.Slots[slot]+"Exists",true);}if(removal=="off")SpellShuffleAssignments.resolveAndStore(s,c,o);else Apply(new SpellAvailability(),o,r,s,c);
   // Explicit reset/init boundary; the actual native paths are covered by Mesen.
   r[0x10010]=0x5C;r[0x10011]=0x21;r[0x10012]=0;r[0x10013]=0xC0;Apply(new ElementalDamage(),o,r,s,c);Apply(new WeaponUpgradeCosts(),o,r,s,c);WeaponCraftingNative.Install(o,r,"crafting-matrix",c);r[0x36]=0x6B;var m=new SpellShuffleMachine(r);m.EmulateMathHardware=true;m.InstructionLimit=100000;
   m.Write(WeaponCraftingNative.Selected,1,1);m.Write(0x7ECC55,5,1);m.Write(0x7ECF4E,2,1);
   for(int owner=0;owner<3;owner++)for(byte element=0x81;element<=0x88;element++){
    for(int slot=0;slot<3;slot++){m.Write(0x7EE000+slot*512,slot==owner?1:0,1);for(int spirit=0;spirit<8;spirit++)m.Write(0x7EE1C8+slot*512+spirit,255,1);}m.Write(WeaponCraftingNative.Payload+11,0,1);m.Write(0x7ECF00+WeaponCraftingRules.SeedFlag(element),2,1);m.Write(0x7ECC6A,60000,3);m.Run(c.workingData.getInt("weaponCraftingInfuse"+element.ToString("X2")));
    bool allowed=SpellAvailability.Entries(c).Any(e=>e.CharacterSlot==owner&&e.Element==element);if(m.Read(WeaponCraftingNative.Result,1)!=(allowed?0:5)||m.Read(0x7ECC6A,3)!=(allowed?55000:60000))throw new Exception("Native caster/element matrix failed "+shuffle+"/"+removal+"/"+owner+"/"+element);count++;
   }
   for(int slot=0;slot<3;slot++)m.Write(0x7EE000+slot*512,0,1);m.Write(WeaponCraftingNative.Payload+11,0,1);m.Run(c.workingData.getInt("weaponCraftingInfuse81"));if(m.Read(WeaponCraftingNative.Result,1)!=5)throw new Exception("Unjoined learned caster accepted");count++;
   for(int i=0;i<5;i++)m.Write(WeaponCraftingNative.Payload+6+i,0,1);m.Write(0x7ECC6A,60000,3);int expected=60000;for(int point=0;point<5;point++){expected-=WeaponCraftingRules.AttributePrice(point);m.Run(c.workingData.getInt("weaponCraftingAdd0"));if(m.Read(0x7ECC6A,3)!=expected)throw new Exception("Native crafting price depends on forging setting");count++;}cases++;
  }
  return "PASS native compiler matrix: "+cases+" Shuffle/Removal/normal-and-duplicate-role cases; "+count+" caster, recruitment and independent-price assertions";
 }
}
