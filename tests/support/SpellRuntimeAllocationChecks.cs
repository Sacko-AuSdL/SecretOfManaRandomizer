using System;
using System.Linq;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.hacks.openworld;
public static class SpellRuntimeAllocationChecks
{
    public static void Verify(byte[] before,byte[] rom,RandoContext c,int initial)
    {
        var d=c.workingData;
        int[][] regions={new[]{d.getInt(SpellShuffle.TABLE_OFFSET),d.getInt("spellShuffleCoreEnd"),8192},
            new[]{d.getInt("spellShuffleAnimationStart"),d.getInt("spellShuffleAnimationEnd"),4096},
            new[]{d.getInt(SpellShuffle.PALETTE_TABLE),d.getInt("spellShufflePaletteEnd"),24576}};
        int previous=initial;
        foreach(var p in regions)
        {
            if(p[0]<previous || p[1]<=p[0] || p[1]-p[0]>p[2] || (p[0]>>16)!=((p[1]-1)>>16) || p[1]>rom.Length)
                throw new Exception("Spell runtime region exceeds its reserved bank or overlaps another owner.");
            previous=p[1];
        }
        if(previous!=c.workingOffset) throw new Exception("Unaccounted spell allocation.");
        int[][] hooks={new[]{0x10CEB2,6},new[]{0x10D074,4},new[]{0x10D080,4},new[]{0x10D089,7},new[]{0x3FAA,6},new[]{0xBC14,4},new[]{0x8E8A0,7},new[]{0x18741,4},new[]{0xEE7A,5},new[]{0x185B1,4},new[]{0x18D48,6},new[]{0x187C4,5},new[]{0x187A1,5}};
        foreach(var h in hooks)
        {
            if(rom[h[0]]!=0x22 && rom[h[0]]!=0x5C) throw new Exception("Expected spell hook missing.");
            int target=rom[h[0]+1]+256*rom[h[0]+2]+65536*rom[h[0]+3]-0xC00000;
            if(!regions.Any(p=>target>=p[0] && target<p[1])) throw new Exception("Spell hook escapes owned allocation.");
        }
        for(int i=0;i<rom.Length;i++) if(rom[i]!=before[i] && !regions.Any(p=>i>=p[0] && i<p[1]) && !hooks.Any(p=>i>=p[0] && i<p[0]+p[1]))
            throw new Exception("Unrelated spell ROM write at "+i.ToString("X6"));
    }
}
