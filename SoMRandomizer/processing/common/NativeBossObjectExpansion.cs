using System;
using System.Linq;
namespace SoMRandomizer.processing.common {
// Independent native-map capacities; preserve all unrelated object records.
public static class NativeBossObjectExpansion {
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 public static void Expand(byte[] r,RandoContext c,int map){
  string owner="NativeObjectExpansion_"+map;Check(!c.workingData.hasSetting(owner),"Duplicate native object expansion owner.");
  int first=VanillaMapUtil.getObjectOffset(r,0),end=VanillaMapUtil.getObjectOffset(r,map+1),start=VanillaMapUtil.getObjectOffset(r,map);
  Check(map==340||map==407||NativeTrioPlacements.Positions.ContainsKey(map),"Unreviewed allocation owner.");
  Check(first>=0x88FF0&&first<=0x89000&&end>start&&end-start==(NativeTrioPlacements.OriginalRecords(map)>0?8+8*NativeTrioPlacements.OriginalRecords(map):map==100?24:map==290?32:16),"Unexpected native object allocation.");
  Check(r.Skip(first-16).Take(16).All(b=>b==255),"Prefix capacity already owned.");
  Array.Copy(r,first,r,first-16,end-first);
  for(int m=0;m<512;m++){int a=0x87000+m*2,p=0x80000+(r[a]|r[a+1]<<8);if(p>=first&&p<end){p-=16;r[a]=(byte)p;r[a+1]=(byte)(p>>8);}}
  c.workingData.setInt(owner,16);
 }
}}
