using System;
using System.Linq;
using SoMRandomizer.processing.common.structure;
namespace SoMRandomizer.processing.common
{
// Additional owners for the existing static-scene compiler and native BG2 loader.
// This table adds no private maps, AI, reward events, or selection capacity.
public static class NativeAdditionalBg2Placements
{
    public static readonly int[] Maps={310,204,60,213,111,418,119,340,290};
    public static bool Public(int map){return IsScene(map);}
    public static bool IsScene(int map){return Maps.Contains(map);}
    public static int Bit(int map){int i=Array.IndexOf(Maps,map);return i<0?0:1<<(17+i);}
    public static bool Supports(int map,byte boss){return Public(map)&&(map!=340||boss!=0x73)&&NativeSlimeArenaRendering.IsBg2Boss(boss);}
    public static bool Pilot(RandoContext c,int map,byte boss){return false;}
    public static byte[] Candidates(int map){return Public(map)?(map==340?new byte[]{0x75,0x77,0x6E,0x79}:new byte[]{0x73,0x75,0x77,0x6E,0x79}):new byte[0];}
    public static int Flag(int map){return map==290?0x15:map==340?0x28:map==119?0x37:map==418?0x44:map==310?0x17:map==204?0x46:map==60?0x21:map==213?0x46:0x37;}
    public static int Clear(int map){return map==290?8:map==340?15:map==119?5:map==418?6:map==310?6:map==204?1:map==60||map==213?3:2;}
    public static int Phase(int map){return map==290?7:map==340?14:map==119?4:map==418?5:map==213?2:map==310?5:map==111?1:0;}
    public static int[] States(int map){return map==290?new[]{7,8}:map==340?new[]{14,15}:map==119?new[]{4,5,6,7}:map==418?new[]{5,6}:map==60?new[]{0,3}:map==213?new[]{2,3}:map==111?new[]{0,1,2,3,4}:new[]{Phase(map)};}
    public static DirectBossSpawn Position(int map){return map==290?new DirectBossSpawn(24,38):map==340?new DirectBossSpawn(18,12):map==119?new DirectBossSpawn(14,14):map==418?new DirectBossSpawn(15,20):map==310?new DirectBossSpawn(13,13):map==204?new DirectBossSpawn(18,17):map==60?new DirectBossSpawn(15,13):map==213?new DirectBossSpawn(19,21):new DirectBossSpawn(14,14);}
    public static DirectBossSpawn Position(int map,byte boss){return map==290&&(boss==0x6E||boss==0x79)?new DirectBossSpawn(26,39):Position(map);}
    internal static void Apply(byte[] original,byte[] rom,RandoContext c,int map)
    {
        NativeAdditionalBurrowPlacements.RequireScene(original,rom,c,map);
        var slot=BossEncounterRegistry.Destinations().Single(s=>s.originalMapNum==map);
        var objects=VanillaMapUtil.getObjects(rom,map);var target=objects[slot.originalObjNum];
        if(map==290?(target.getEventVisFlag()!=0||target.getEventVisMaximum()!=15):(target.getEventVisFlag()!=Flag(map)||target.getEventVisMaximum()!=Clear(map)-1))throw new InvalidOperationException("Unreviewed BG2 completion owner.");
        var point=Position(map,NativeSlimeArenaRendering.Species(c,map)); // Native collision/access is verified for each admitted table entry.
        var source=VanillaBossMaps.BY_VANILLA_BOSS_ID[NativeSlimeArenaRendering.Species(c,map)];
        var actor=VanillaMapUtil.getObjects(original,source.originalMapNum)[source.originalObjNum];
        actor.setXpos(point.X);actor.setYpos(point.Y);actor.setLayer2Collision(target.getLayer2Collision());
        actor.setEvent(target.getEvent());actor.setEventVisFlag(target.getEventVisFlag());actor.setEventVisMinimum(target.getEventVisMinimum());actor.setEventVisMaximum(target.getEventVisMaximum());
        VanillaMapUtil.putObject(rom,actor,map,slot.originalObjNum);
        int at=VanillaMapUtil.getObjectOffset(rom,map);rom[at]&=0x7F;rom[at+1]&=0x7F;rom[at+3]&=7;rom[at+4]=(byte)((rom[at+4]&0xC0)|0x2E);rom[at+5]=0;
    }
}
}
