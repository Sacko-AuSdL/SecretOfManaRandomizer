using System;using System.Linq;using System.Reflection;using System.Collections.Generic;
using SoMRandomizer.config.settings;using SoMRandomizer.processing;using SoMRandomizer.processing.common;using SoMRandomizer.processing.openworld;using SoMRandomizer.processing.hacks.openworld;using SoMRandomizer.util.rng;
public static class SpellRemovalTests {
 static int count;static void Check(bool b,string why){count++;if(!b)throw new Exception(why);}
 static bool Apply(RandoProcessor p,byte[] o,byte[] r,RandoSettings s,RandoContext c){try{return(bool)p.GetType().GetMethod("process",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(p,new object[]{o,r,"removal-test",s,c});}catch(TargetInvocationException ex){throw ex.InnerException;}}
 static OpenWorldSettings Settings(string shuffle="party",string removal="fixed",int amount=12,string distribution="random",bool mana=true){var common=new CommonSettings();common.set("mode","open");var s=new OpenWorldSettings(common);s.set("spellShuffle",shuffle);s.set("spellRemoval",removal);s.set("spellRemovalAmount",amount.ToString());s.set("spellRemovalDistribution",distribution);s.setBool("spellRemovalManaMagic",mana);return s;}
 static RandoContext Context(int seed,string[] roles,bool[] exists=null){var c=new RandoContext();c.randomFunctional=new DotNet110Random(seed);for(int i=0;i<3;i++){c.workingData.set(SpellAvailability.Slots[i]+"Class",roles[i]);c.workingData.setBool(SpellAvailability.Slots[i]+"Exists",exists==null||exists[i]);}return c;}
 static byte[] Copy(byte[] o){var r=new byte[0x400000];Array.Copy(o,r,o.Length);return r;}
 public static string Percentage(byte[] o){count=0;
  foreach(string shuffle in new[]{"off","perCharacter","party"})foreach(string distribution in new[]{"random","balanced"})foreach(bool mana in new[]{false,true})foreach(string[] roles in new[]{new[]{"OGboy","OGgirl","OGsprite"},new[]{"OGgirl","OGgirl","OGsprite"},new[]{"OGsprite","OGboy","OGboy"}})foreach(int percent in new[]{0,1,25,50,99,100}){
   var s=Settings(shuffle,"percentage",1,distribution,mana);s.set("spellRemovalPercent",percent.ToString());var c=Context(77,roles);Apply(new SpellAvailability(),o,Copy(o),s,c);var all=SpellAvailability.Entries(c,true);int eligible=all.Count(e=>mana||!e.RequiresManaMagicUnlock);int expected=(eligible*percent+50)/100;
   Check(c.workingData.getInt(SpellAvailability.Count)==expected&&all.Count-SpellAvailability.Entries(c).Count==expected,"Percentage actual eligible pool/rounding");
   if(!mana)Check(all.Where(e=>e.RequiresManaMagicUnlock).All(e=>SpellAvailability.IsAvailable(c,e.CharacterSlot,e.DestinationId)),"Percentage removed protected Mana Magic");
  }
  Check(SpellAvailability.PercentageCount(21,50)==11&&SpellAvailability.PercentageCount(63,50)==32&&SpellAvailability.PercentageCount(40,100)==40,"Half-up rounding/endpoints");
  foreach(int bad in new[]{-1,101}){bool rejected=false;try{SpellAvailability.PercentageCount(42,bad);}catch(ArgumentException){rejected=true;}Check(rejected,"Invalid percentage silently clamped");}
  var zero=Context(1,new[]{"OGboy","OGboy","OGboy"});var settings=Settings("off","percentage");settings.set("spellRemovalPercent","100");Apply(new SpellAvailability(),o,Copy(o),settings,zero);Check(zero.workingData.getInt(SpellAvailability.Count)==0,"Empty eligible percentage pool");
  return "PASS Percentage Spell Removal: "+count+" focused pool, distribution, protection and rounding assertions";
 }
 public static string Run(byte[] o){count=0;var normal=new[]{"OGboy","OGgirl","OGsprite"};var off=Settings("off","off");Check(off.getDefault("spellRemoval")=="off"&&off.getDefaultBool("spellRemovalManaMagic"),"Setting defaults");var c=Context(21,normal);var r=Copy(o);Check(!Apply(new SpellAvailability(),o,r,off,c)&&r.SequenceEqual(Copy(o))&&c.workingOffset==0x200000,"Off mutated ROM/state");Check(c.randomFunctional.Next()==new DotNet110Random(21).Next(),"Off consumed RNG");
 foreach(string shuffle in new[]{"off","perCharacter","party"})foreach(string distribution in new[]{"random","balanced"})foreach(bool mana in new[]{false,true})foreach(string[] roles in new[]{normal,new[]{"OGgirl","OGgirl","OGsprite"},new[]{"OGsprite","OGsprite","OGsprite"},new[]{"OGgirl","OGboy","OGgirl"}}){
  for(int seed=1;seed<=5;seed++){
   var s=Settings(shuffle,"fixed",12,distribution,mana);var a=Context(seed,roles);var b=Context(seed,roles);Apply(new SpellShuffleAssignments(),o,Copy(o),s,a);Apply(new SpellShuffleAssignments(),o,Copy(o),s,b);Apply(new SpellAvailability(),o,Copy(o),s,a);Apply(new SpellAvailability(),o,Copy(o),s,b);
   var all=SpellAvailability.Entries(a,true);var kept=SpellAvailability.Entries(a);var removed=all.Where(e=>!SpellAvailability.IsAvailable(a,e.CharacterSlot,e.DestinationId)).ToArray();Check(removed.Length==12&&kept.Count+12==all.Count,"Wrong exact entry count");Check(removed.Select(e=>e.CharacterSlot*64+e.DestinationId).Distinct().Count()==12,"Duplicate removal");
   for(int slot=0;slot<3;slot++)Check(SpellAvailability.RemovedSlots(a,slot).SequenceEqual(SpellAvailability.RemovedSlots(b,slot)),"Nondeterministic removal");
   if(!mana)Check(removed.All(e=>!e.RequiresManaMagicUnlock),"Protected Mana Magic removed");
   if(distribution=="balanced"){var groups=all.Where(e=>mana||!e.RequiresManaMagicUnlock).GroupBy(e=>e.Element).ToArray();var counts=groups.Select(g=>removed.Count(e=>e.Element==g.Key)).ToArray();Check(counts.Max()-counts.Min()<=1,"Unbalanced assigned spirits");}
   foreach(byte family in Enumerable.Range(129,8).Select(n=>(byte)n))foreach(var path in SpellShuffleAssignments.getOrbAccessPaths(a,family)){
    int slot=Array.IndexOf(SpellAvailability.Slots,path.Key);Check(kept.Any(e=>e.CharacterSlot==slot&&e.UnlockSpirit==path.Value&&(e.SpellId==0x17 && shuffle=="off"?family==0x85:e.Element==family&&(o[0x102AD8+e.SpellId*64]&128)!=0)),"Orb survived without an actual usable spell");
   }
   var random=Settings(shuffle,"random",12,distribution,mana);var rc=Context(seed,roles);Apply(new SpellAvailability(),o,Copy(o),random,rc);Check(rc.workingData.getInt(SpellAvailability.Count)>=1&&rc.workingData.getInt(SpellAvailability.Count)<=12,"Random count bounds");
  }
 }
 // Remove every entry, including Mana Magic, while retaining identity rows for
 // native (unshuffled) menus and obtaining exactly zero eligible Magic Orbs.
 foreach(string shuffle in new[]{"off","perCharacter","party"}){
  var s=Settings(shuffle,"fixed",42);c=Context(37,normal);Apply(new SpellAvailability(),o,Copy(o),s,c);Check(SpellAvailability.Entries(c).Count==0&&SpellShuffleAssignments.getValidOrbElements(c).Count==0,"Full removal left castable entries/Orbs");
 }
 var capped=Context(1,normal);Apply(new SpellAvailability(),o,Copy(o),Settings("party","fixed",43),capped);Check(capped.workingData.getInt(SpellAvailability.Count)==42,"Overlarge fixed count not capped");
 var empty=Context(1,new[]{"OGboy","OGboy","OGboy"});Apply(new SpellAvailability(),o,Copy(o),Settings("party","fixed",1),empty);Check(empty.workingData.getInt(SpellAvailability.Count)==0,"Empty fixed pool did not remove zero");
 var absent=Context(3,normal,new[]{true,false,true});Apply(new SpellAvailability(),o,Copy(o),Settings("off","fixed",21),absent);Check(SpellAvailability.Entries(absent).Count==0&&SpellAvailability.Entries(absent,true).All(e=>e.CharacterSlot==2),"Absent character pool mismatch");
 Runtime(o);SparseCursors(o);return "PASS Spell Removal: "+count+" model/native-runtime assertions";
 }
 public static string Amounts(byte[] o){count=0;
  var parties=new[]{new[]{"OGboy","OGgirl","OGsprite"},new[]{"OGgirl","OGgirl","OGsprite"},new[]{"OGsprite","OGboy","OGboy"},new[]{"OGboy","OGboy","OGboy"}};
  foreach(string shuffle in new[]{"off","perCharacter","party"})foreach(string distribution in new[]{"random","balanced"})foreach(bool mana in new[]{false,true})foreach(string mode in new[]{"fixed","random"})foreach(var roles in parties){
   var s=Settings(shuffle,mode,63,distribution,mana);var a=Context(91,roles);var b=Context(91,roles);var oracle=Context(91,roles);
   SpellShuffleAssignments.resolveAndStore(s,oracle,o);var all=SpellAvailability.Entries(oracle,true);int eligible=all.Count(e=>mana||!e.RequiresManaMagicUnlock);
   int expected=eligible==0?0:mode=="fixed"?eligible:1+oracle.randomFunctional.Next(eligible);
   Apply(new SpellAvailability(),o,Copy(o),s,a);Apply(new SpellAvailability(),o,Copy(o),s,b);
   Check(a.workingData.getInt(SpellAvailability.Count)==expected,"Capped amount or seeded random bound");
   Check(all.Count-SpellAvailability.Entries(a).Count==expected,"Actual removed entry count");
   for(int slot=0;slot<3;slot++)Check(SpellAvailability.RemovedSlots(a,slot).SequenceEqual(SpellAvailability.RemovedSlots(b,slot)),"Capped removal nondeterministic");
   if(!mana)Check(all.Where(e=>e.RequiresManaMagicUnlock).All(e=>SpellAvailability.IsAvailable(a,e.CharacterSlot,e.DestinationId)),"Cap removed protected Mana Magic");
   if(eligible==0)Check(a.randomFunctional.Next()==oracle.randomFunctional.Next(),"Empty amount consumed removal RNG");
  }
  foreach(string mode in new[]{"fixed","random"}){
   var absent=Context(19,new[]{"OGboy","OGgirl","OGsprite"},new[]{true,false,false});Apply(new SpellAvailability(),o,Copy(o),Settings("off",mode,63),absent);Check(absent.workingData.getInt(SpellAvailability.Count)==0,"Absent casters counted");
   foreach(int invalid in new[]{0,64}){bool rejected=false;try{Apply(new SpellAvailability(),o,Copy(o),Settings("off",mode,invalid),Context(1,parties[0]));}catch(ArgumentException){rejected=true;}Check(rejected,"Invalid configured range accepted");}
  }
  return "PASS capped Fixed/Random Amounts: "+count+" eligible-pool, protection, empty-pool RNG and deterministic assertions";
 }
 public static string SparseCursors(byte[] original)
 {
  int cases=0;
  foreach(string shuffle in new[]{"off","perCharacter","party"})
  foreach(string[] roles in new[]{new[]{"OGboy","OGgirl","OGsprite"},new[]{"OGsprite","OGboy","OGgirl"}})
  {
   var settings=Settings(shuffle);
   var context=Context(87,roles);
   var rom=Copy(original);
   SpellShuffleAssignments.resolveAndStore(settings,context,rom);
   context.workingData.setBool(SpellAvailability.Resolved,true);
   for(int player=0;player<3;player++) context.workingData.set(SpellAvailability.RemovedPrefix+player, "");
   Apply(new CharacterClasses(),original,rom,settings,context);
   Apply(new SpellShuffle(),original,rom,settings,context);
   var machine=new SpellShuffleMachine(rom);
   for(int player=0;player<3;player++)
   {
    bool girl=roles[player]=="OGgirl";
    if(roles[player]=="OGboy")continue;
    int roleOffset=girl?3:0;
    for(int mask=1;mask<=7;mask++)
    {
     int[] surviving=Enumerable.Range(0,3).Where(bit=>(mask&(1<<bit))!=0).ToArray();
     for(int ordinal=0;ordinal<surviving.Length;ordinal++)
     {
      machine.P=0x20;machine.DB=0x7E;machine.DP=0;
      machine.Write(0x7E1808,player,1);
      machine.Write(0x7EE1C8+512*player,mask<<roleOffset,1);
      machine.Write(CharacterMenuState.Elements+player,0,1);
      machine.Write(0x7E180A,ordinal,1);
      machine.Write(0x7E182E,0,1);
      machine.Write(0x7E180B,surviving.Length,1);
      machine.Run(0xC06BE2);
      machine.Run(girl?0xC06B91:0xC06BB2);
      machine.Run(0xD0CE5D);
      int destination=surviving[ordinal]+roleOffset;
      int expected=SpellShuffleAssignments.getRow(context,player)[destination];
      Check(machine.Read(CharacterMenuState.Spells+8*player,1)==(girl?ordinal<<4:ordinal),"Saved cursor no longer uses compact order");
      Check(machine.Read(0x7E1839,1)==expected && machine.Read(0x7E1846,1)==0,"Sparse ring selected the wrong spell or spirit");
      Check(machine.Read(0x7E1842,1)==rom[0x102AD8+expected*64] &&
       machine.Read(0x7E1843,1)==rom[0x102ADF+expected*64],"Sparse ring selected the wrong targeting or MP cost");
      cases++;
     }
    }
   }
  }
  return "PASS "+cases+" native sparse cursor selections";
 }

 static void Runtime(byte[] o){
  foreach(string[] roles in new[]{new[]{"OGboy","OGgirl","OGsprite"},new[]{"OGgirl","OGgirl","OGsprite"},new[]{"OGsprite","OGsprite","OGgirl"}})foreach(int amount in new[]{1,20,roles.Count(v=>v!="OGboy")*21}){
   var s=Settings("party","fixed",amount);var c=Context(710+amount,roles);var r=Copy(o);Apply(new SpellAvailability(),o,r,s,c);Apply(new CharacterClasses(),o,r,s,c);
   Check(r.Skip(0x102AD8).Take(42*64).SequenceEqual(o.Skip(0x102AD8).Take(42*64)),"Spell effects changed");
   Apply(new SpellShuffle(),o,r,s,c);
   for(int slot=0;slot<3;slot++){
    var menu=new SpellShuffleMachine(r);menu.Write(0x7E1808,slot,1);
    for(int player=0;player<3;player++){menu.Write(CharacterMenuState.Elements+player,255,1);for(int spirit=0;spirit<8;spirit++){menu.Write(0x7EE1C8+512*player+spirit,63,1);menu.Write(CharacterMenuState.Spells+8*player+spirit,255,1);}}
    var kept=SpellAvailability.Entries(c).Where(e=>e.CharacterSlot==slot).ToArray();
    if(kept.Length>0){menu.Run(0xD0CE5D);int actual=menu.Read(0x7E1839,1),spirit=menu.Read(0x7E1846,1);Check(kept.Any(e=>e.SpellId==actual&&SpellShuffleAssignments.getSpiritIndex(e.DestinationId)==spirit),"Stale native confirm selected a removed spell");}
    else{int entry=r[0x10D129]|r[0x10D12A]<<8|r[0x10D12B]<<16;menu.Y=0x1880;menu.P=0;menu.Run(entry);Check((menu.P&1)!=0&&menu.Y==0x1880,"Empty magic list did not take native no-spells path");}
   }
   foreach(int status in new[]{0,0x20,0x30})foreach(int learned in new[]{0,3,7,0x18,0x38,0x3F}){
    var m=new SpellShuffleMachine(r){P=status,A=0xABCD,X=0x23,Y=0x56};for(int slot=0;slot<3;slot++)for(int spirit=0;spirit<8;spirit++){m.Write(0x7EE1C8+512*slot+spirit,learned,1);m.Write(CharacterMenuState.Spells+8*slot+spirit,0xFF,1);}for(int slot=0;slot<3;slot++)m.Write(CharacterMenuState.Elements+slot,255,1);
    m.Run(c.workingData.getInt(SpellRemovalRuntime.SanitizeRoutine));Check(m.A==0xABCD&&m.X==0x23&&m.Y==0x56&&m.P==status&&m.S==0x1FF,"Sanitizer ABI/stack changed");
    for(int slot=0;slot<3;slot++)if(roles[slot]!="OGboy")for(int spirit=0;spirit<8;spirit++){
     int mask=learned&SpellAvailability.LearnedMask(c,slot,spirit);Check(m.Read(0x7EE1C8+512*slot+spirit,1)==mask,"Removed bit reappeared");int cursor=m.Read(CharacterMenuState.Spells+8*slot+spirit,1),ordinal=roles[slot]=="OGgirl"?cursor>>4:cursor;Check(mask==0?cursor==0:ordinal<Enumerable.Range(0,6).Count(bit=>(mask&(1<<bit))!=0),"Stale selection exceeds the visible spell count");
    }
    var saved=(byte[])m.Memory.Clone();var second=new SpellShuffleMachine(r);Array.Copy(saved,second.Memory,saved.Length);second.Run(c.workingData.getInt(SpellRemovalRuntime.SanitizeRoutine));for(int slot=0;slot<3;slot++)for(int spirit=0;spirit<8;spirit++)Check(second.Read(0x7EE1C8+512*slot+spirit,1)==m.Read(0x7EE1C8+512*slot+spirit,1),"Reload/grant sanitation not idempotent");
   }
  }
 }
}
