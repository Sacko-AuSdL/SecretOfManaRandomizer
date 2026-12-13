using System;using System.Linq;using System.Reflection;
using SoMRandomizer.config.settings;using SoMRandomizer.processing;using SoMRandomizer.processing.common;using SoMRandomizer.processing.openworld;using SoMRandomizer.util.rng;
public static class WeaponCraftingTests
{
 static int checks;static void Check(bool b,string message){checks++;if(!b)throw new Exception(message);}
 static void AllAllocations(int[] points,int at,int left,Action<int[]> visit){if(at==4){points[at]=left;visit(points);return;}for(int p=0;p<=left;p++){points[at]=p;AllAllocations(points,at+1,left-p,visit);}}
 public static string Run(byte[] original)
 {
  foreach(int total in Enumerable.Range(0,6))AllAllocations(new int[5],0,total,allocation=>{
   var state=new WeaponCraftingRules.State();int gold=100000;var weapon=state[3];
   for(int a=0;a<5;a++)for(int n=0;n<allocation[a];n++){int before=gold,used=weapon.Allocated;Check(weapon.Add(a,5,ref gold)==WeaponCraftingRules.Result.Success,"Legal distribution rejected");Check(before-gold==WeaponCraftingRules.AttributePrice(used),"Price is based on attribute, not total");}
   for(int a=0;a<5;a++)Check(weapon.Points(a)==allocation[a],"Distribution changed");
   Check(weapon.Remaining(8)==5-total&&state[2].Allocated==0,"Weapon type ownership/cap");
   var encoded=WeaponCraftingRules.Encode(state,1234,0x12345678);Check(WeaponCraftingRules.Decode(encoded,1234,0x12345678).Payload().SequenceEqual(state.Payload()),"Save state lost");
   for(int byteIndex=0;byteIndex<64;byteIndex++)for(int bit=0;bit<8;bit++){var corrupt=(byte[])encoded.Clone();corrupt[byteIndex]^=(byte)(1<<bit);Check(WeaponCraftingRules.Decode(corrupt,1234,0x12345678).Payload().All(v=>v==0),"Corrupt metadata accepted");}
   Check(WeaponCraftingRules.Decode(encoded,1235,0x12345678).Payload().All(v=>v==0)&&WeaponCraftingRules.Decode(encoded,1234,0x12345679).Payload().All(v=>v==0),"Unrelated save/seed inherited crafting");
   var beforePayload=state.Payload();int beforeGold=gold;Check(weapon.Add(-1,5,ref gold)==WeaponCraftingRules.Result.InvalidSelection&&gold==beforeGold&&beforePayload.SequenceEqual(state.Payload()),"Invalid selection partially charged");
   if(total==5){Check(weapon.Add(0,8,ref gold)==WeaponCraftingRules.Result.NoPoints&&gold==beforeGold,"Sixth point allowed/charged");}
   else{gold=WeaponCraftingRules.AttributePrice(total)-1;int poorGold=gold;Check(weapon.Add(0,8,ref gold)==WeaponCraftingRules.Result.InsufficientGold&&gold==poorGold&&beforePayload.SequenceEqual(state.Payload()),"Insufficient GP partially charged");}
   gold=50000;Check(weapon.Infuse(0x87,true,true,ref gold)==WeaponCraftingRules.Result.Success&&gold==45000,"Infusion price/state");Check(weapon.Allocated==total,"Infusion consumes attribute point");
   for(byte element=0x81;element<=0x88;element++)Check(weapon.AttackElement(WeaponCraftingRules.ElementBit(element))==WeaponCraftingRules.ElementBit(element),"Temporary Saber not authoritative");Check(weapon.AttackElement(0)==64,"Permanent element not restored");
   Check(typeof(WeaponCraftingRules.Weapon).GetMethod("Reset")==null,"Permanent points expose a reset transaction");
  });
  var test=new WeaponCraftingRules.State()[0];int gp=999999;Check(test.Add(0,0,ref gp)==WeaponCraftingRules.Result.NoPoints,"Rank zero/proficiency confusion");for(int rank=1;rank<=5;rank++)Check(test.Add(0,rank,ref gp)==WeaponCraftingRules.Result.Success,"Actual forged rank not used");Check(test.Points(0)==5&&test.Apply(98,0)==99&&test.Apply(20,0)==25&&test.Apply(20,1)==20,"Five same attribute/cap");
  int noCharge=gp;foreach(byte element in Enumerable.Range(0x81,8).Select(i=>(byte)i)){Check(test.Infuse(element,false,true,ref gp)==WeaponCraftingRules.Result.SeedNotSealed&&gp==noCharge,"Unsealed seed charge");Check(test.Infuse(element,true,false,ref gp)==WeaponCraftingRules.Result.NoSurvivingSpell&&gp==noCharge,"Missing spell charge");Check(WeaponCraftingRules.ElementBit(element)!=0&&WeaponCraftingRules.SeedFlag(element)>=0x90,"Element map");}
  foreach(string shuffle in new[]{"off","perCharacter","party"})foreach(string removal in new[]{"off","fixed","random","percentage"})foreach(string distribution in new[]{"random","balanced"}){
   var common=new CommonSettings();common.set("mode","open");var settings=new OpenWorldSettings(common);settings.set("spellShuffle",shuffle);settings.set("spellRemoval",removal);settings.set("spellRemovalAmount","10");settings.set("spellRemovalPercent","50");settings.set("spellRemovalDistribution",distribution);
   var c=new RandoContext();c.randomFunctional=new DotNet110Random(901);for(int slot=0;slot<3;slot++){c.workingData.set(SpellAvailability.Slots[slot]+"Class",slot==2?"OGsprite":"OGgirl");c.workingData.setBool(SpellAvailability.Slots[slot]+"Exists",true);}
   var rom=new byte[0x400000];Array.Copy(original,rom,original.Length);if(removal!="off")typeof(SpellAvailability).GetMethod("process",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(new SpellAvailability(),new object[]{original,rom,"crafting-policy",settings,c});else SpellShuffleAssignments.resolveAndStore(settings,c,original);
   var spirits=SpellAvailability.Entries(c,true).Select(e=>e.UnlockSpirit).Distinct().ToArray();int positive=0;
   for(byte element=0x81;element<=0x88;element++)foreach(var joined in new[]{new int[0],new[]{0},new[]{1},new[]{2},new[]{0,1,2}}){bool expected=joined.Any(slot=>SpellAvailability.CanCastElement(c,slot,element,spirits,true));Check(WeaponCraftingRules.CanInfuse(c,element,joined,spirits,true)==expected,"Crafting bypasses surviving effective spell API");if(expected)positive++;Check(!WeaponCraftingRules.CanInfuse(c,element,joined,new string[0],true),"Unacquired spirit counts as caster");}
   Check(positive>0,"Eligibility fixture never exercised a surviving caster");
  }
  var native=new byte[0x400000];Array.Copy(original,native,original.Length);for(int i=0;i<72;i++)native[0x300000+i]=(byte)(i+1);var before=(byte[])native.Clone();WeaponCraftingRules.PrepareNativeTables(native,0x300000);
  for(int i=0;i<native.Length;i++){
   bool bonus=i>=0x101000&&i<0x101000+72*12&&((i-0x101000)%12==1||(i-0x101000)%12==2||(i-0x101000)%12==9||(i-0x101000)%12==10);bool element=i>=0x300000&&i<0x300048;
   if(!bonus&&!element&&native[i]!=before[i])throw new Exception("Crafting changes unrelated native weapon property");
  }
  for(int form=0;form<72;form++){int at=0x101000+form*12;Check(native[at+1]==0&&native[at+2]==(before[at+2]&0xFC),"Native bonus/type flags");Check((native[at+9]|native[at+10]<<8)==((before[at+9]|before[at+10]<<8)&~0x6454),"Elemental statuses removed, unrelated statuses preserved");}Check(native.Skip(0x300000).Take(72).All(v=>v==0),"Old randomized affinity remains");
  var valid=(byte[])native.Clone();bool rejected=false;try{WeaponCraftingRules.PrepareNativeTables(native,native.Length-1);}catch(ArgumentException){rejected=true;}Check(rejected&&valid.SequenceEqual(native),"Invalid table partially changed weapons");
  Check(WeaponCraftingRules.WorldFingerprint(500,3,7)==WeaponCraftingRules.WorldFingerprint(505,3,12),"Another slot's generation counter invalidates crafting");
  var invalid=new byte[48];invalid[0]=6;rejected=false;try{WeaponCraftingRules.State.FromPayload(invalid);}catch(ArgumentException){rejected=true;}Check(rejected,"Invalid save payload point allocation accepted");
  int[] craftingPrices=Enumerable.Range(0,5).Select(WeaponCraftingRules.AttributePrice).ToArray();
  foreach(string costs in new[]{"vanilla","reduced"}){
   var common=new CommonSettings();common.set("weaponUpgradeCosts",costs);var settings=new OpenWorldSettings(common);var output=(byte[])before.Clone();var processor=new SoMRandomizer.processing.hacks.common.qol.WeaponUpgradeCosts();
   typeof(SoMRandomizer.processing.hacks.common.qol.WeaponUpgradeCosts).GetMethod("process",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(processor,new object[]{before,output,"crafting-costs",settings,new RandoContext()});
   Check(Enumerable.Range(0,5).Select(WeaponCraftingRules.AttributePrice).SequenceEqual(craftingPrices)&&WeaponCraftingRules.InfusionPrice==5000,"Forging setting changes crafting prices");
   if(costs=="reduced")Check(output[0x18FCFB]==100&&output[0x18FCFC]==0,"Reduced forging-price fixture did not execute");
  }
  // Native save/music ownership cannot overlap the new sidecar.
  Check(WeaponCraftingRules.SaveOffset>=0x2BC+10&&WeaponCraftingRules.SaveOffset+WeaponCraftingRules.SaveLength<=0x400,"Save sidecar overlaps native/music/next slot");
  return "PASS Weapon Crafting policy/save codec: "+checks+" assertions; all 252 distributions, prices, caps, corruption, roles, Shuffle/Removal modes";
 }
}
