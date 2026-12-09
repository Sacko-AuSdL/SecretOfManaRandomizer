using System;
using System.Linq;
using SoMRandomizer.processing.common;

// Asset/compiler prototype only. No Random/Plando admission or actor adapter.
public static class NativeHydraBg2SceneChecks
{
    static void Check(bool value,string reason){if(!value)throw new Exception(reason);}
    static ArenaVramCapture Load(byte[] rom,int phase)
    {return LoadMap(rom,434,phase);}
    public static ArenaVramCapture LoadMap(byte[] rom,int map,int phase)
    {
        var c=new ArenaVramCapture(rom);var m=c.Cpu;m.P=0x30;m.DB=0;m.EmulateMathHardware=true;m.Write(0x7E00DC,map,2);
        foreach(var p in VanillaMapUtil.getMapPieceReference(rom,map).bgPieces.Concat(VanillaMapUtil.getMapPieceReference(rom,map).fgPieces))m.Write(0x7ECF00+p.eventVisibilityFlagId,p.eventVisibilityValueLow,1);
        m.Write(0x7ECF00+(map==489?0x38:0x40),phase,1);m.Run(0xC0C481,true);
        Action<int,int> until=(a,b)=>{m.Stops.Add(b);m.Run(a,true);Check(m.PC==b,"Native map-loader boundary");m.Stops.Clear();m.S=0x1FF;};
        until(0xC0C9EA,0xC0C9F8);until(0xC0C9F8,0xC0CA06);m.P=0x20;m.DB=0;until(0xC0BC27,0x01E0D7);until(0xC0BC45,0xC0BC4A);m.Write(0x7E002A,0,1);m.DB=0;m.P=0x20;until(0xC0C0F0,0xC0C118);return c;
    }
    public static string Run(byte[] original)
    {
        byte[] before=(byte[])original.Clone(),prepared=(byte[])original.Clone();VanillaBossMaps.HYDRA.process(prepared,0x57);
        var states=new[]{2,3,4}.Select(phase=>NativeSlimeArenaScene.Create(original,434,phase,true,1)).ToArray();states[0].ShareAtlas(original,states.Skip(1).ToArray());
        for(int i=0;i<states.Length;i++)
        {
            var scene=states[i];scene.ValidatePixels(prepared);Check(scene.PaletteCount==5&&scene.PaletteBase==1,"Hydra scenery overlaps BG0/UI or boss BG6/7");Check(scene.GlyphCount<512&&scene.TileCount<192,"Hydra scenery resource capacity");
            var m=Load(prepared,new[]{2,3,4}[i]).Cpu;
            for(int y=0;y<scene.Height;y++)for(int x=0;x<scene.Width;x++)
            {
                int native=m.Read(0x7F0000+y*128+x,1),packed=scene.Ids[y*128+x];
                for(int n=0;n<4;n++)Check(scene.Collisions[packed*4+n]==m.Read(0x7FB800+native*4+n,1),"Hydra BG collision mismatch phase="+new[]{2,3,4}[i]+" cell="+x+","+y+" part="+n+" nativeId="+native+" bgId="+scene.Bg[y*scene.Width+x]+" packed="+scene.Collisions[packed*4+n]+" expected="+m.Read(0x7FB800+native*4+n,1));
            }
            for(int n=0;n<768;n++)Check(scene.ForegroundCollisions[n]==m.Read(0x7FBC00+n,1),"Hydra foreground collision mismatch");
        }
        Check(original.SequenceEqual(before),"Hydra asset compiler mutated its source ROM");
        foreach(byte species in new byte[]{0x73,0x75,0x77,0x6E,0x79})Check(NativeSlimeArenaRendering.Supports(434,species)&&BossEncounterRegistry.GetRandomPool(VanillaBossMaps.HYDRA).Count(b=>b==species)==1,"Hydra production admission missing or duplicated");
        return "PASS Hydra BG2 scene assets: combat/NPC/cleared phases2/3/4, exact RGB, five BG1..5 banks, "+states[0].GlyphCount+" shared glyphs, native BG/FG collision, source immutability; verified production admission.";
    }
}
