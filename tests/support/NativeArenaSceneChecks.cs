using System;
using System.Linq;
using SoMRandomizer.processing.common;

public static class NativeArenaSceneChecks
{
    static void Check(bool b,string why){if(!b)throw new Exception(why);}
    public static string Run(byte[] original,byte[] accepted,int map)
    {
        var unchanged=(byte[])original.Clone();
        var closed=NativeSlimeArenaScene.Create(original,map);
        NativeSlimeArenaScene open=null;
        if(map==377){open=NativeSlimeArenaScene.Create(original,map,4);closed.ShareAtlas(original,open);}
        closed.ValidatePixels(original);if(open!=null)open.ValidatePixels(original);
        Check(original.SequenceEqual(unchanged),"Scenery construction mutated the supplied ROM");
        Check(closed.PaletteCount<=4&&closed.GlyphCount<0x300&&closed.TileCount<192,"Scenery exceeds owned palette/glyph/collision slots");
        if(open!=null)Check(closed.Graphics.SequenceEqual(open.Graphics)&&closed.Palettes.SequenceEqual(open.Palettes),"Completion would require an active-display atlas upload");
        var actor=VanillaMapUtil.getObjects(accepted,map)[0];
        foreach(bool completed in map==377?new[]{false,true}:new[]{false}){
            var scene=completed?open:closed;var cap=new ArenaVramCapture(accepted);var m=cap.Cpu;m.P=0x30;m.DB=0x7F;
            m.Write(0x7E00DC,map,2);m.Write(0x7ECF00+actor.getEventVisFlag(),actor.getEventVisMaximum()+(completed?1:0),1);
            m.Stops.Add(0xC0D044);m.Run(0xC0D03E,true);m.Stops.Clear();m.S=0x1FF;
            foreach(var p in new[]{Tuple.Create(0x7F0000,scene.Ids),Tuple.Create(0x7FC000,scene.Definitions),Tuple.Create(0x7FB800,scene.Collisions),Tuple.Create(0x7E0640,scene.Palettes)})
                Check(m.Memory.Skip(p.Item1).Take(p.Item2.Length).SequenceEqual(p.Item2),"Scenery differs from accepted native cache: map"+map+" RAM"+p.Item1.ToString("X6"));
            m.P=0x20;m.DB=0;m.Stops.Add(0x01E0D7);m.Run(0xC0BC27,true);
            Check(cap.Vram.Take(scene.Graphics.Length).SequenceEqual(scene.Graphics),"Accepted graphics DMA differs from reconstructed atlas");
            Check(cap.Written.Count==scene.Graphics.Length&&cap.Written.All(a=>a<0x6000),"Atlas overlaps BG2/font/map/OBJ VRAM");
        }
        return "PASS native scene map"+map+": accepted cache/palette/DMA equivalence, exact pixels and native collision records, owned resources and immutable ROM"+(open==null?"":"; shared closed/open atlas");
    }
}
