using System;using System.Linq;using System.Collections.Generic;using System.Reflection;using System.Security.Cryptography;
using SoMRandomizer.config.settings;using SoMRandomizer.processing.common;using SoMRandomizer.processing.hacks.common.enhancement;using SoMRandomizer.processing.hacks.common.util;using SoMRandomizer.util.rng;
public static class WeaponCraftingDescriptionChecks
{
 static int Long(byte[] r,int at){return r[at]|r[at+1]<<8|r[at+2]<<16;}
 public static string Run(byte[] original)
 {
  byte[][] results=new byte[2][];int[] random=new int[2];int[] boostClaims=new int[2];
  var glyphs=Enumerable.Range(32,95).Select(i=>new{Glyph=VanillaEventUtil.getByte((char)i),Text=(char)i}).GroupBy(x=>x.Glyph).ToDictionary(g=>g.Key,g=>g.First().Text);
  for(int mode=0;mode<2;mode++){
   var common=new CommonSettings();common.set("mode","open");var settings=new OpenWorldSettings(common);var c=new RandoContext();c.randomFunctional=new DotNet110Random(99887);c.randomCosmetic=new DotNet110Random(101);c.namesOfThings=new NamesOfThings(original);if(mode==1)c.workingData.setBool("weaponCraftingPrototype",true);var r=new byte[0x400000];Array.Copy(original,r,original.Length);
   typeof(WeaponRandomizer).GetMethod("process",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(new WeaponRandomizer(),new object[]{original,r,"crafting-description",settings,c});
   int loader=Long(r,0x76496)-0xC00000;if(r[loader]!=0xE2||r[loader+2]!=0x8B||r[loader+3]!=0xA9)throw new Exception("Description ownership changed");int bank=r[loader+4]-0xC0;
   for(int form=0;form<72;form++){int at=bank*65536+r[0xA0A9E+form*2]+256*r[0xA0A9F+form*2];var chars=new List<char>();for(int n=0;n<512&&r[at+n]!=0;n++)if(r[at+n]!=0x80)chars.Add(glyphs.ContainsKey(r[at+n])?glyphs[r[at+n]]:'?');string text=new string(chars.ToArray());if(new[]{"Addsagi.","Addscon.","Addsstr.","Addsint/wis.","Firedamage.","Thunderdamage.","Icedamage.","Earthdamage.","Dryaddamage.","Lunadamage.","Shadedamage.","Luminadamage."}.Any(text.Contains))boostClaims[mode]++;}
   random[mode]=c.randomFunctional.Next();results[mode]=r;
  }
  if(boostClaims[0]==0||boostClaims[1]!=0)throw new Exception("Obsolete stat descriptions retained in crafting");if(random[0]!=random[1])throw new Exception("Crafting description changes RNG");if(!results[0].Skip(0x101000).Take(72*12).SequenceEqual(results[1].Skip(0x101000).Take(72*12)))throw new Exception("Description flag changes weapon mechanics");
  return "PASS 72 native weapon descriptions: crafting omits fixed-stat and legacy-element claims; mechanics and RNG unchanged; Off SHA256="+BitConverter.ToString(SHA256.Create().ComputeHash(results[0])).Replace("-","");
 }
}
