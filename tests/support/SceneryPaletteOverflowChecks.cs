using System;using System.Linq;using System.Security.Cryptography;using SoMRandomizer.processing.common;
public static class SceneryPaletteOverflowChecks {
 static void Check(bool v,string s){if(!v)throw new Exception(s);}
 public static string Run(byte[] o){var before=SHA256.Create().ComputeHash(o);var roof=NativeSlimeArenaScene.Create(o,100);var bounded=NativeSlimeArenaScene.Create(o,100,3,false,0,4);roof.ValidatePixels(o);
  Check(roof.PaletteCount==4&&roof.PaletteBase+roof.PaletteCount<=6,"Roof fallback exceeds even Dark Lich's palette ownership");Check(roof.SimplifiedPixels>0,"Known exact-packing overflow no longer exercises bounded scenery fallback");Check(roof.Graphics.SequenceEqual(bounded.Graphics)&&roof.Palettes.SequenceEqual(bounded.Palettes)&&roof.Ids.SequenceEqual(bounded.Ids)&&roof.Definitions.SequenceEqual(bounded.Definitions),"Fallback differs from accepted four-bank scenery compiler");Check(roof.Bg.SequenceEqual(bounded.Bg)&&roof.Fg.SequenceEqual(bounded.Fg)&&roof.Coverage.SequenceEqual(bounded.Coverage),"Fallback changed native geometry/transparent silhouette");
  foreach(int map in new[]{46,237,244,488,489}){var scene=NativeSlimeArenaScene.Create(o,map);scene.ValidatePixels(o);Check(scene.PaletteCount<=5,"Unrelated native scene palette ownership changed");}
  Check(before.SequenceEqual(SHA256.Create().ComputeHash(o)),"Scene compilation mutated source boss/OBJ/map resources");return "PASS demonstrated rooftop overflow uses accepted four-bank compiler; complete pixel reconstruction, native map pieces/coverage, bounded palettes, no source mutation and five unrelated scenery regressions";
 }
}
