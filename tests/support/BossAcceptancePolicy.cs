using System;
using System.Linq;
using System.Collections.Generic;
// Evidence policy, not an emulator and not a selector. Manual acceptance and
// runtime equivalence stay separate; new lifecycle machinery keeps its gate.
public sealed class BossAcceptanceEvidence {
 public bool ManualCombat,ManualReference,SameDestination,SameRecipe,CombatBytes,RuntimeEvents,SaveAndWipe,Resources;
 public bool NewDispatcher,UnsafeSharedState,UnknownDependency;
}
public static class BossAcceptancePolicy {
 public static bool CanPromote(BossAcceptanceEvidence e){return e.ManualCombat&&e.ManualReference&&e.SameDestination&&e.SameRecipe&&e.CombatBytes&&e.RuntimeEvents&&e.SaveAndWipe&&e.Resources&&!e.NewDispatcher&&!e.UnsafeSharedState&&!e.UnknownDependency;}
 public static void Tests(){
  Func<BossAcceptanceEvidence> valid=()=>new BossAcceptanceEvidence{ManualCombat=true,ManualReference=true,SameDestination=true,SameRecipe=true,CombatBytes=true,RuntimeEvents=true,SaveAndWipe=true,Resources=true};
  if(!CanPromote(valid()))throw new Exception("Equivalent validated recipe was blocked.");
  foreach(var field in new[]{"ManualCombat","ManualReference","SameDestination","SameRecipe","CombatBytes","RuntimeEvents","SaveAndWipe","Resources","NewDispatcher","UnsafeSharedState","UnknownDependency"}){
   var e=valid();var f=typeof(BossAcceptanceEvidence).GetField(field);f.SetValue(e,!((bool)f.GetValue(e)));if(CanPromote(e))throw new Exception("Unsafe automatic acceptance: "+field);
  }
 }
 // Parse commands, not byte-pattern guesses inside dialogue. Text can differ;
 // every flag, wait, close, jump, door, inventory and music command stays exact.
 public static byte[] Recipe(byte[] b){var output=new List<byte>();
  for(int pc=0;pc<b.Length;){int op=b[pc++];if(op>=0x7F)continue;if(op==0){output.Add(0);break;}int n=0;
   if(op==0x40)n=4;else if(op==0x42)n=2;else if(op==0x4A)n=5;else if(op==0x30||op==0x31||op==0x32||op==0x36)n=2;else if(op==0x39)n=3;else if(op>=0x10&&op<=0x2F||op==8||op==0x1E)n=1;
   else if(op==0x50||op==0x51||op==0x52||op==2||op==3||op==6||op==9||op==0x0A){}
   else throw new Exception("Unverified recipe opcode "+op.ToString("X2"));
   output.Add((byte)op);for(int i=0;i<n;i++)output.Add(b[pc++]);
  }return output.ToArray();
 }
}
