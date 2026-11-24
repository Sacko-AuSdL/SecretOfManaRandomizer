using System;
using System.Linq;
using SoMRandomizer.processing.common;
// Test-only bounded independent prefix allocation. No public admission implied.
public static class NativeObjectPrefixAllocationChecks
{
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 public static void Expand(byte[] r,int map){
  int first=VanillaMapUtil.getObjectOffset(r,0),end=VanillaMapUtil.getObjectOffset(r,map+1),start=VanillaMapUtil.getObjectOffset(r,map);
  Check(map==340||map==407,"Unreviewed allocation owner.");
  Check(first>=0x88FD0&&first<=0x89000&&end>start&&end-start==16,"Unexpected native object allocation.");
  Check(r.Skip(first-16).Take(16).All(b=>b==255),"Prefix capacity already owned.");
  Array.Copy(r,first,r,first-16,end-first);
  for(int m=0;m<512;m++){int a=0x87000+m*2,p=0x80000+(r[a]|r[a+1]<<8);if(p>=first&&p<end){p-=16;r[a]=(byte)p;r[a+1]=(byte)(p>>8);}}
 }
 public static string Run(byte[] original){
  foreach(var order in new[]{new[]{340,407},new[]{407,340}}){
   var r=(byte[])original.Clone();
   foreach(int map in order){
    var before=(byte[])r.Clone();Expand(r,map);
    for(int m=0;m<511;m++)if(m!=map){int a=VanillaMapUtil.getObjectOffset(before,m),b=VanillaMapUtil.getObjectOffset(before,m+1),next=VanillaMapUtil.getObjectOffset(r,m);if(b>a)Check(before.Skip(a).Take(b-a).SequenceEqual(r.Skip(next).Take(b-a)),"Other map records changed: "+m);}
    Check(VanillaMapUtil.getObjects(r,map).Count==3,"Expanded native object count != 3");
   }
   Check(VanillaMapUtil.getObjects(r,340).Count==3&&VanillaMapUtil.getObjects(r,407).Count==3,"Second allocation clobbered first.");
   Check(r.Skip(0x8E0B0).Take(0x1E30).SequenceEqual(original.Skip(0x8E0B0).Take(0x1E30)),"C8 executable corrupted.");
  }return "PASS independent map340/map407 object capacities in both allocation orders; all other serialized map records and C8 code preserved. Test-only, not public eligibility.";
 }
}
