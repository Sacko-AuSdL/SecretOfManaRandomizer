using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.processing.common.structure;

namespace SoMRandomizer.processing.common
{
// Manually accepted Round10 Fix3 combat recipes; existing Jehk owns ALL
// entrance, death, reward, healing, return and saved-progression events.
public static class AcceptedJehkFix3
{
 public static int Start,End;
 public static readonly int[] Hooks={0x220FB,0x2215E};
 public static readonly DirectBossSpawn[] Landings={
  new DirectBossSpawn(15,17),new DirectBossSpawn(21,19),new DirectBossSpawn(20,21),
  new DirectBossSpawn(12,13),new DirectBossSpawn(14,16),new DirectBossSpawn(15,17),
  new DirectBossSpawn(21,18),new DirectBossSpawn(20,21),new DirectBossSpawn(21,20),
  new DirectBossSpawn(21,19),new DirectBossSpawn(20,21)};
 public static bool Has(RandoContext c){return c.doppelgangerExpansion!=null
  && c.doppelgangerExpansion.DirectJehk
  && (c.doppelgangerExpansion.JehkBoss==0x69||c.doppelgangerExpansion.JehkBoss==0x7B||c.doppelgangerExpansion.JehkBoss==0x5D);}
 static void Require(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
 static void Word(byte[] r,int a,int v){r[a]=(byte)v;r[a+1]=(byte)(v>>8);}
 public static bool Owns(int a){return a>=Start&&a<End||Hooks.Any(h=>a>=h&&a<h+5);}
 internal static void Apply(byte[] original,byte[] r,RandoContext c)
 {
  if(!Has(c))return;
  BossArenaGeometry.RequireNativeBoundaries(original,r,72,73,false);
  Require(!c.generatedMaps.ContainsKey(72),"Jehk was redirected.");
  Door entry;var nativeEntry=VanillaDoorUtil.getDoor(original,0x304);
  if(!c.replacementDoors.TryGetValue(0x304,out entry))entry=VanillaDoorUtil.getDoor(r,0x304);
  Require(entry.getTargetMap()==72&&entry.getXpos()==nativeEntry.getXpos()&&entry.getYpos()==nativeEntry.getYpos()
   &&entry.getLayer2Collision()==nativeEntry.getLayer2Collision()&&entry.getTransitionType()==nativeEntry.getTransitionType(),"Jehk entry contract changed.");
  Require(r.Skip(VanillaMapUtil.getObjectOffset(r,72)).Take(8).SequenceEqual(original.Skip(VanillaMapUtil.getObjectOffset(original,72)).Take(8)),"Jehk scenery/header changed.");
  var actors=VanillaMapUtil.getObjects(r,72);byte boss=c.doppelgangerExpansion.JehkBoss;
  Require(actors.Count==3&&actors[0].getSpecies()==boss&&actors[0].getXpos()==14&&actors[0].getYpos()==16
   &&actors[0].getEvent()==0x6BB&&actors[0].getEventVisFlag()==0x3F&&actors[0].getEventVisMaximum()==4,
   "Accepted native Jehk actor/callback contract changed.");
  Require(actors.Skip(1).All(x=>x.getEventVisMinimum()==15&&x.getEventVisFlag()==0),"Extra shadows are not hidden.");
  if(boss==0x69||boss==0x7B){InstallViper(r,c,boss);return;}
  foreach(int a in AcceptedDirectBossPlacements.BeakX.Concat(AcceptedDirectBossPlacements.BeakY))
   Require(r.Skip(a).Take(2).SequenceEqual(original.Skip(a).Take(2)),"Spring landing operands already owned.");
  for(int i=0;i<Landings.Length;i++){
   Word(r,AcceptedDirectBossPlacements.BeakX[i],Landings[i].X*16);
   Word(r,AcceptedDirectBossPlacements.BeakY[i],Landings[i].Y*16);
  }
 }
 sealed class ChainCode {
  public List<byte>B=new List<byte>();Dictionary<string,int>L=new Dictionary<string,int>();List<Tuple<int,string>>F=new List<Tuple<int,string>>();
  public void E(params byte[] b){B.AddRange(b);}public void W(byte op,int n){E(op,(byte)n,(byte)(n>>8));}public void Label(string n){L.Add(n,B.Count);}public void Go(string n){E(0x82,0,0);F.Add(Tuple.Create(B.Count-2,n));}public void If(byte op,string n){E((byte)(op^0x20),3);Go(n);}public byte[] Bytes(){foreach(var f in F){int n=L[f.Item2]-f.Item1-2;B[f.Item1]=(byte)n;B[f.Item1+1]=(byte)(n>>8);}return B.ToArray();}
 }
 static void InstallViper(byte[] r,RandoContext c,byte boss){
  foreach(int h in Hooks)Require(r.Skip(h).Take(5).SequenceEqual(new byte[]{0x9D,2,8,0xE2,0x30}),"Viper OAM store already owned.");
  var b=new ChainCode();b.E(8,0x48,0xDA,0x5A,0xAF,0xDC,0,0x7E);b.W(0xC9,72);b.If(0xD0,"original");b.E(0xA5,0x87,0xAA);b.W(0xA0,8);
  b.Label("walk");b.E(0x8A);b.W(0xC9,0xE600);b.If(0x90,"original");b.W(0xC9,0xF800);b.If(0xB0,"original");b.W(0x89,511);b.If(0xD0,"original");
  // Accepted native Jehk has one visible boss, object0 -> E600.
  // Hidden native trial records are not alternative roots. Never use stale
  // helper species bytes as an unrestricted last-owner fallback.
  b.E(0x8A);b.W(0xC9,0xE600);b.If(0xD0,"helper");b.E(0xBF,0xE7,1,0x7E);b.W(0x29,255);b.W(0xC9,boss);b.If(0xD0,"original");b.Go("fix");
  b.Label("helper");b.W(0xC0,0);b.If(0xF0,"original");b.E(0xBD,0x8E,0);b.W(0xC9,0x77A7);b.If(0xF0,"segment");b.W(0xC9,0x77BF);b.If(0xF0,"segment");
  b.W(0xC9,0x311D);b.If(0xD0,"original");b.E(0xBD,0x90,0);b.W(0xC9,0x3182);b.If(0xD0,"original");b.Go("parent");
  b.Label("segment");b.E(0xBD,0x90,0);b.W(0xC9,0x7938);b.If(0xD0,"original");b.Label("parent");b.E(0xBD,0xB0,0,0xAA,0x88);b.Go("walk");
  b.Label("fix");b.E(0x7A,0xFA,0x68,0x48);b.W(0x09,0x3000);b.E(0x9D,2,8,0x68,0x28,0xE2,0x30,0x6B);
  b.Label("original");b.E(0x7A,0xFA,0x68,0x9D,2,8,0x28,0xE2,0x30,0x6B);
  byte[] code=b.Bytes();SoMRandomizer.util.CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,code.Length);Start=c.workingOffset;End=Start+code.Length;Array.Copy(code,0,r,Start,code.Length);c.workingOffset=End;int cpu=Start+0xC00000;foreach(int h in Hooks){r[h]=0x22;r[h+1]=(byte)cpu;r[h+2]=(byte)(cpu>>8);r[h+3]=(byte)(cpu>>16);r[h+4]=0xEA;}
 }
}
}
