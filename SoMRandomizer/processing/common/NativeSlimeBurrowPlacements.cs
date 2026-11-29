using System;using System.Linq;using System.Collections.Generic;using SoMRandomizer.util;
namespace SoMRandomizer.processing.common {
// Reuses the accepted native Dread Tropicallo layout. One owner for each helper
// read, dispatching by destination AND parent species; original tables stay intact.
public static class NativeSlimeBurrowPlacements {
 public static int XHook,YHook;
 public static readonly int[] BodyX={12,9,15},BodyY={12,11,11};
 public static bool Has(RandoContext c,int map){return NativeAdditionalBurrowPlacements.Has(c,map)|| (map==277?UndineTropicalloPrototype.Has(c):map==72?c!=null&&c.doppelgangerExpansion!=null&&c.doppelgangerExpansion.DirectJehk&&IsBurrow(c.doppelgangerExpansion.JehkBoss):map==407?AcceptedNativeDoomArena.Has(c)&&IsBurrow((byte)AcceptedNativeDoomArena.Boss(c)):NativeSlimeArenaRendering.Has(c,map)&&IsBurrow(NativeSlimeArenaRendering.Species(c,map)));}
 public static byte Species(RandoContext c,int map){return NativeAdditionalBurrowPlacements.Has(c,map)?NativeAdditionalBurrowPlacements.Species(c,map):map==277?(byte)0x59:map==72?c.doppelgangerExpansion.JehkBoss:map==407?(byte)AcceptedNativeDoomArena.Boss(c):NativeSlimeArenaRendering.Species(c,map);}
 static bool IsBurrow(byte b){return b==0x59||b==0x68;}
 static void Check(bool b,string s){if(!b)throw new InvalidOperationException(s);}
 static void Word(byte[] r,int a,int v){r[a]=(byte)v;r[a+1]=(byte)(v>>8);}
 public static void Apply(byte[] r,RandoContext c){
  var maps=new[]{72,277,361,407,488,489}.Where(m=>Has(c,m)).ToArray();if(maps.Length==0)return;
  // Keep the accepted existing implementation byte-identical when it is alone.
  if(maps.Length==1&&maps[0]==488&&NativeSlimeArenaRendering.Species(c,488)==0x59){NativeDreadTropicallo.Apply(r,c);XHook=NativeDreadTropicallo.XHook;YHook=NativeDreadTropicallo.YHook;return;}
  if(maps.Length==1&&maps[0]==277&&Species(c,277)==0x59){NativeDreadTropicallo.Apply(r,c,277,new[]{18,16,20},new[]{10,8,10},new[]{272,304},new[]{144,192});XHook=NativeDreadTropicallo.XHook;YHook=NativeDreadTropicallo.YHook;return;}
  foreach(int map in maps){byte boss=Species(c,map);int table=boss==0x59?0x249F3:0x24A33;
   for(int i=0;i<12;i++){int a=table+4*i;Check(r.Skip(a).Take(4).SequenceEqual(c.originalRom.Skip(a).Take(4)),"Burrow body coordinates already owned.");Word(r,a,(map==277?new[]{18,16,20}[i%3]:map==361?new[]{10,14,12}[i%3]:map==72?(boss==0x68?new[]{14,15,21}[i%3]:new[]{13,14,21}[i%3]):BodyX[i%3]+(map==407?2:0))*16);Word(r,a+2,(map==277?new[]{10,8,10}[i%3]:map==361?new[]{14,14,17}[i%3]:map==72?(boss==0x68?new[]{16,17,19}[i%3]:new[]{13,16,19}[i%3]):BodyY[i%3]+(map==407?3:0))*16);}
  }
  XHook=Hook(r,c,0x24634,0xC24643,maps,new[]{160,224});YHook=Hook(r,c,0x2463A,0xC24645,maps,new[]{224,224});
 }
 static int Hook(byte[] r,RandoContext c,int site,int original,int[] maps,int[] values){
  byte[] expected={0xBF,(byte)original,(byte)(original>>8),(byte)(original>>16)};Check(r.Skip(site).Take(4).SequenceEqual(expected),"Burrow helper read already owned.");
  var b=new List<byte>();Action<int[]> e=a=>{foreach(int n in a)b.Add((byte)n);};var tables=new List<int>();
  e(new[]{8,0xC2,0x30,0xDA,0x5A});
  foreach(int map in maps){e(new[]{0xAF,0xDC,0,0x7E,0xC9,map,map>>8,0xD0,0});int mapBranch=b.Count-1;
   e(new[]{0xA4,0x87,0xB9,0x80,1,0x29,255,0,0xC9,Species(c,map),0,0xD0,0});int speciesBranch=b.Count-1;
   e(new[]{0x8A,0x29,4,0,0xAA,0xBF,0,0,0});tables.Add(b.Count-3);e(new[]{0x7A,0xFA,0x28,0x09,0,0,0x6B});
   int next=b.Count;b[mapBranch]=(byte)(next-mapBranch-1);b[speciesBranch]=(byte)(next-speciesBranch-1);
  }
  e(new[]{0x7A,0xFA,0x28,0xBF,original,original>>8,original>>16,0x6B});
  CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,b.Count+8*maps.Length);int at=c.workingOffset,address=at+0xC00000,table=address+b.Count;
  for(int i=0;i<tables.Count;i++){int p=tables[i],own=table+8*i;b[p]=(byte)own;b[p+1]=(byte)(own>>8);b[p+2]=(byte)(own>>16);for(int j=0;j<values.Length;j++){int translated=maps[i]==277?(site==0x24634?new[]{272,304}[j]:new[]{144,192}[j]):maps[i]==361?(site==0x24634?new[]{128,256}[j]:new[]{256,256}[j]):maps[i]==72?(Species(c,72)==0x68?(site==0x24634?new[]{256,320}[j]:new[]{288,320}[j]):(site==0x24634?new[]{224,240}[j]:new[]{224,272}[j])):values[j]+(maps[i]==407?(site==0x24634?32:48):0);e(new[]{translated,translated>>8,0,0});}}
  Array.Copy(b.ToArray(),0,r,at,b.Count);c.workingOffset+=b.Count;r[site]=0x22;r[site+1]=(byte)address;r[site+2]=(byte)(address>>8);r[site+3]=(byte)(address>>16);return address;
 }
}}
