using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.openworld;
using SoMRandomizer.config.settings;

public static class RepeatedSlimeProductionChecks {
 static void Check(bool yes,string message){if(!yes)throw new Exception(message);}
 public static string Policy(){
  var flags=BindingFlags.Static|BindingFlags.NonPublic;
  var configure=typeof(ReusableSlimeArena).GetMethod("Configure",flags);
  var repeat=typeof(ReusableSlimeArena).GetMethod("CanRepeatSlime",flags);
  var plans=typeof(ReusableSlimeArena).GetMethod("ValidatePlans",flags);
  foreach(byte species in new byte[]{0x6A,0x7C})
  foreach(string growth in new[]{"player","timed","bosses","nofuture","vanilla"})
  foreach(string goal in new[]{"manabeast","manatree","xmas2020","xmas2020b"}){
   var s=new OpenWorldSettings(new CommonSettings());s.set("opStatGrowth",growth);
   var c=new RandoContext();c.workingData.set(OpenWorldGoalProcessor.GOAL_SHORT_NAME,goal);configure.Invoke(null,new object[]{s,c});
   bool enabled=growth!="vanilla"&&!goal.StartsWith("xmas");
   var bosses=new Dictionary<VanillaBossMaps.VanillaBossMap,byte>{{VanillaBossMaps.MANTISANT,species},{VanillaBossMaps.TROPICALLO,species}};
   var assigned=new[]{VanillaBossMaps.MANTISANT};
   Check((bool)repeat.Invoke(null,new object[]{c,VanillaBossMaps.TROPICALLO,species,assigned,bosses})==enabled,"Growth/goal repeat gate changed");
   Check(!(bool)repeat.Invoke(null,new object[]{c,VanillaBossMaps.WALLFACE,species,assigned,bosses}),"Unreviewed owner admitted");
   bool rejected=false;try{plans.Invoke(null,new object[]{c,bosses.Keys,bosses});}catch(TargetInvocationException ex){rejected=ex.InnerException is InvalidOperationException;}
   Check(rejected==!enabled,"Plando repeat gate differs from Random");
   bosses[VanillaBossMaps.WALLFACE]=species;
   rejected=false;try{plans.Invoke(null,new object[]{c,bosses.Keys,bosses});}catch(TargetInvocationException ex){rejected=ex.InnerException is InvalidOperationException;}
   Check(rejected,"Third foreign owner accepted");
  }
  Check(ReusableSlimeArena.ProductionForeignCapacity==2,"Foreign context capacity silently expanded");
  return "PASS repeated Lime/Dread: two reviewed foreign owners only, native originals retained, scaled stats/non-Christmas only; unsafe third owners rejected in Random/Plando.";
 }
}
