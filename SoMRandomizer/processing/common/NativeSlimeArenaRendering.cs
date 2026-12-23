using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.processing.common;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.common
{
// Manually accepted native arena recipes in the native Lime and Dread arenas.
public static class NativeSlimeArenaRendering
{
    public static int CacheHook,UploadHook,FinishHook,RefreshHook,Start,End;
    public static int OwnerFlag,CompletedValue;

    const string Plan="NativeSlimeArenaManualMask";
    public static int ArenaBit(int map){return map==361?1<<30:map==489?1:map==488?2:map==377?4:map==364?8:map==100?16:map==237?32:map==244?64:map==347?128:map==317?256:map==277?512:map==46?1024:map==260?2048:map==79?4096:map==72?8192:map==495?16384:map==226?32768:map==434?65536:NativeAdditionalBg2Placements.Bit(map);}
    public static bool Has(RandoContext c,int map){return c!=null&&c.workingData.hasSetting(Plan)&&(c.workingData.getInt(Plan)&ArenaBit(map))!=0;}
    public static bool Supports(int map,byte boss){return NativeWallArenaPlacements.Supports(map,boss)||(NativeAdditionalBg2Placements.IsScene(map)?NativeAdditionalBg2Placements.Supports(map,boss):map==434?IsBg2Boss(boss):map==226?IsBg2Boss(boss):map==495?IsBg2Boss(boss):(map==72||map==79||map==260||map==46||map==317)?IsBg2Boss(boss):map==277?(boss==0x73||boss==0x75||boss==0x77||boss==0x6E||boss==0x79):(map==237||map==244||map==347)?(boss==0x73||boss==0x75||boss==0x77||boss==0x6E||boss==0x79):map==100?(boss==0x73||boss==0x75||boss==0x77||boss==0x6E||boss==0x79):map==489?new byte[]{0x58,0x80,0x57,0x5A,0x69,0x71,0x70,0x61,0x63,0x66,0x62,0x78,0x65,0x60,0x64,0x72,0x5E,0x74,0x7D,0x5F,0x81,0x59,0x68,0x7B,0x79,0x5B,0x5D,0x76,0x5C,0x6D,0x6B,0x6F,0x73,0x75,0x77,0x6E}.Contains(boss):map==364?boss==0x58||boss==0x79||boss==0x6E:map==377?boss==0x73||boss==0x75||boss==0x77||boss==0x61||boss==0x79||boss==0x6E:map==488&&new byte[]{0x80,0x57,0x59,0x62,0x65,0x78,0x63,0x5A,0x66,0x60,0x64,0x72,0x70,0x71,0x5E,0x74,0x7D,0x5F,0x81,0x68,0x69,0x7B,0x79,0x5B,0x5D,0x76,0x5C,0x6D,0x6B,0x6F,0x73,0x75,0x77,0x6E,0x58}.Contains(boss));}
    public static bool IsManualPrototype(RandoContext c,int map,byte boss){return !Supports(map,boss)&&c!=null&&NativeWallArenaPlacements.Pilot(c,map,boss) || !Supports(map,boss)&&c!=null&&NativeAdditionalBg2Placements.Pilot(c,map,boss) || !Supports(map,boss)&&c!=null&&(map==434&&IsBg2Boss(boss)&&(c.nativeSlimeArenaManualMask&65536)!=0 || map==72&&IsBg2Boss(boss)&&(c.nativeSlimeArenaManualMask&8192)!=0 || (map==260||map==79)&&IsBg2Boss(boss)&&(c.nativeSlimeArenaManualMask&(map==260?2048:4096))!=0 || map==46&&IsBg2Boss(boss)&&(c.nativeSlimeArenaManualMask&1024)!=0 || map==317&&IsBg2Boss(boss)&&(c.nativeSlimeArenaManualMask&256)!=0 || map==277&&(boss==0x73||boss==0x75||boss==0x77||boss==0x6E)&&(c.nativeSlimeArenaManualMask&512)!=0 || map==347&&(boss==0x73||boss==0x75||boss==0x77||boss==0x6E||boss==0x79)&&(c.nativeSlimeArenaManualMask&128)!=0 || (map==237||map==244)&&(boss==0x73||boss==0x75||boss==0x77||boss==0x6E)&&(c.nativeSlimeArenaManualMask&(map==237?32:64))!=0 || map==100&&boss==0x6E&&(c.nativeSlimeArenaManualMask&16)!=0 || map==364&&boss==0x6E&&(c.nativeSlimeArenaManualMask&8)!=0) || !Supports(map,boss)&&c!=null&&(map==488||map==489)&&(boss==0x5E||boss==0x74||boss==0x7D||boss==0x81||boss==0x79)&&(c.nativeSlimeArenaManualMask&(map==489?1:2))!=0;}
    public static byte Species(RandoContext c,int map){return (byte)c.workingData.getInt("NativeSlimeSpecies"+map);}
    static IEnumerable<int> Maps(RandoContext c){return new[]{361,46,72,79,100,226,237,244,260,277,317,347,364,377,434,488,489,495}.Concat(NativeAdditionalBg2Placements.Maps).Where(m=>Has(c,m));}
    internal static void Prepare(RandoContext c,IDictionary<VanillaBossMaps.VanillaBossMap,byte> assignments){
        int mask=((Supports(489,assignments[VanillaBossMaps.LIMESLIME])||IsManualPrototype(c,489,assignments[VanillaBossMaps.LIMESLIME]))?1:0)
            |((Supports(488,assignments[VanillaBossMaps.DREADSLIME])||IsManualPrototype(c,488,assignments[VanillaBossMaps.DREADSLIME]))?2:0)
            |(Supports(377,assignments[VanillaBossMaps.METALMANTIS])?4:0)
            |((Supports(364,assignments[VanillaBossMaps.FROSTGIGAS])||IsManualPrototype(c,364,assignments[VanillaBossMaps.FROSTGIGAS]))?8:0)
            |((Supports(100,assignments[VanillaBossMaps.MECHRIDER2])||IsManualPrototype(c,100,assignments[VanillaBossMaps.MECHRIDER2]))?16:0)
            |((Supports(237,assignments[VanillaBossMaps.MECHRIDER3])||IsManualPrototype(c,237,assignments[VanillaBossMaps.MECHRIDER3]))?32:0)
            |((Supports(244,assignments[VanillaBossMaps.BUFFY])||IsManualPrototype(c,244,assignments[VanillaBossMaps.BUFFY]))?64:0)
            |((Supports(347,assignments[VanillaBossMaps.MINOTAUR])||IsManualPrototype(c,347,assignments[VanillaBossMaps.MINOTAUR]))?128:0)
            |((Supports(317,assignments[VanillaBossMaps.KILROY])||IsManualPrototype(c,317,assignments[VanillaBossMaps.KILROY]))?256:0)
            |((Supports(72,assignments[VanillaBossMaps.DOPPELGANGERS])||IsManualPrototype(c,72,assignments[VanillaBossMaps.DOPPELGANGERS]))?8192:0)
            |((Supports(260,assignments[VanillaBossMaps.MANTISANT])||IsManualPrototype(c,260,assignments[VanillaBossMaps.MANTISANT]))?2048:0)
            |((Supports(79,assignments[VanillaBossMaps.BOREAL])||IsManualPrototype(c,79,assignments[VanillaBossMaps.BOREAL]))?4096:0)
            |((Supports(277,assignments[VanillaBossMaps.TONPOLE])||IsManualPrototype(c,277,assignments[VanillaBossMaps.TONPOLE]))?512:0)
            |((Supports(46,assignments[VanillaBossMaps.KETTLEKIN])||IsManualPrototype(c,46,assignments[VanillaBossMaps.KETTLEKIN]))?1024:0);
        mask|=(Supports(434,assignments[VanillaBossMaps.HYDRA])||IsManualPrototype(c,434,assignments[VanillaBossMaps.HYDRA]))?65536:0;
        mask|=(Supports(226,assignments[VanillaBossMaps.THUNDERGIGAS])||IsManualPrototype(c,226,assignments[VanillaBossMaps.THUNDERGIGAS]))?32768:0;
        mask|=(Supports(495,assignments[VanillaBossMaps.FIREGIGAS])||IsManualPrototype(c,495,assignments[VanillaBossMaps.FIREGIGAS]))?16384:0;
        foreach(var p in assignments)if(NativeAdditionalBg2Placements.Supports(p.Key.originalMapNum,p.Value)||NativeAdditionalBg2Placements.Pilot(c,p.Key.originalMapNum,p.Value))mask|=NativeAdditionalBg2Placements.Bit(p.Key.originalMapNum);
        foreach(byte burrow in new byte[]{0x59,0x68})if((assignments[VanillaBossMaps.DREADSLIME]==burrow||assignments[VanillaBossMaps.LIMESLIME]==burrow)&&assignments.Values.Count(b=>b==burrow)!=1)throw new InvalidOperationException("Native burrow operands require the existing singleton owner.");
        foreach(var p in assignments)if(NativeWallArenaPlacements.Supports(p.Key.originalMapNum,p.Value)||NativeWallArenaPlacements.Pilot(c,p.Key.originalMapNum,p.Value))mask|=ArenaBit(p.Key.originalMapNum);
        if((c.nativeSlimeArenaManualMask&~mask)!=0)throw new InvalidOperationException("Native slime diagnostic mask does not match accepted assignments.");
        if(assignments[VanillaBossMaps.DOPPELGANGERS]==0x59&&assignments.Values.Count(b=>b==0x59)!=1)throw new InvalidOperationException("Native Jehk burrow requires the existing singleton owner.");
        NativeArenaLandings.RequireExclusive(assignments);
        c.workingData.setInt(Plan,mask);
        foreach(int map in Maps(c)){
            var slot=NativeAdditionalBg2Placements.IsScene(map)?assignments.Keys.Single(s=>s.originalMapNum==map):map==361?VanillaBossMaps.TRIPLE_TONPOLE:map==434?VanillaBossMaps.HYDRA:map==226?VanillaBossMaps.THUNDERGIGAS:map==495?VanillaBossMaps.FIREGIGAS:map==72?VanillaBossMaps.DOPPELGANGERS:map==260?VanillaBossMaps.MANTISANT:map==79?VanillaBossMaps.BOREAL:map==46?VanillaBossMaps.KETTLEKIN:map==317?VanillaBossMaps.KILROY:map==277?VanillaBossMaps.TONPOLE:map==347?VanillaBossMaps.MINOTAUR:map==237?VanillaBossMaps.MECHRIDER3:map==244?VanillaBossMaps.BUFFY:map==100?VanillaBossMaps.MECHRIDER2:map==364?VanillaBossMaps.FROSTGIGAS:map==377?VanillaBossMaps.METALMANTIS:map==489?VanillaBossMaps.LIMESLIME:VanillaBossMaps.DREADSLIME;
            c.workingData.setInt("NativeSlimeSpecies"+map,assignments[slot]);
        }
        if(Has(c,489))c.workingData.setInt(LimeSlimeBossArenaRedirect.PROPERTY_FOREIGN_IN_SHADE_SLOT,1);
        if(Has(c,488))c.workingData.setInt(DreadSlimeBossArenaRedirect.PROPERTY_FOREIGN_IN_DREAD_SLOT,1);
    }
    internal static void Apply(byte[] original,byte[] output,RandoContext c){
        if(!Maps(c).Any())
        {
            AcceptedWallVisuals.Install(output,c,new Dictionary<int,NativeSlimeArenaScene>());
            NativeSlimeBurrowPlacements.Apply(output,c);
            c.bossCoordinateOwners.CaptureHelperReaders(output);
            NativeArenaLandings.Apply(output,c);
            if(AcceptedDirectBossPlacements.IceSingle(c)==0x79)InstallSlimeLichFade(output,c,new[]{361});
            return;
        }
        foreach(int map in Maps(c)){
            if(NativeWallArenaPlacements.Has(c,map)){NativeWallArenaPlacements.Apply(original,output,c,map);continue;}
            if(NativeAdditionalBg2Placements.IsScene(map)){NativeAdditionalBg2Placements.Apply(original,output,c,map);continue;}
            if(map==434){NativeAdditionalBurrowPlacements.RequireScene(original,output,c,map);VanillaBossMaps.HYDRA.process(output,0x57);}
            else if(map==226||map==495||map==72||map==260||map==79||map==46||map==100||map==237||map==244||map==347||map==277||map==317)NativeAdditionalBurrowPlacements.RequireScene(original,output,c,map);else BossArenaGeometry.RequireNativeBoundaries(original,output,map,map+1,false);
            if(c.generatedMaps.ContainsKey(map))throw new InvalidOperationException("Native slime map already owned.");
            int door=map==434?0x31A:map==226?0x3A5:map==495?0x14B:map==72?0x304:map==260?0x8D:map==79?0x14D:map==46?0x3C7:map==317?0x19F:map==277?0x144:map==347?0x151:map==237?0x3F6:map==244?0x153:map==100?0x35D:map==364?0x2CA:map==377?0x345:map==489?0x3A:0x152;
            if(c.replacementDoors.ContainsKey(door)){
                if(map!=72)throw new InvalidOperationException("Native slime entry already redirected.");
                var expected=new byte[4];var planned=new byte[4];VanillaDoorUtil.getDoor(original,door).put(expected,0);c.replacementDoors[door].put(planned,0);if(!expected.SequenceEqual(planned))throw new InvalidOperationException("Jehk entry redirected away from native arena.");
            }
            var objects=VanillaMapUtil.getObjects(output,map);
            if(objects.Count!=(map==434?4:map==72?3:map==46?4:map==100?2:1))throw new InvalidOperationException("Native scene object count changed.");
            int objectIndex=map==434||map==46?3:0;var target=objects[objectIndex];
            if(target.getSpecies()!=(map==434?0x6D:map==226?0x7D:map==495?0x74:map==72?Species(c,map):map==260?0x57:map==79?0x68:map==46?0x70:map==317?0x65:map==277?0x71:map==347?0x5A:map==237?0x72:map==244?0x78:map==100?0x64:map==364?0x5E:map==377?0x63:map==489?0x6A:0x7C)||target.getEvent()!=(map==434?0x59B:map==226?0x5F5:map==495?0x237:map==72?0x6BB:map==260?0x112:map==79?0x381:map==46?0x4CA:map==317?0x36A:map==277?0x233:map==347?0x2CA:map==237?0x4A4:map==244?0x422:map==100?0x52F:map==364?0x66D:map==377?0x527:map==489?0x544:0x425))throw new InvalidOperationException("Native slime callback contract changed.");
            if((Species(c,map)==0x81||Species(c,map)==0x80) && NativeTrioPlacements.Has(c,map,Species(c,map))){
                // The accepted scene compositor owns header/cache/VRAM only;
                // the common trio writer installs the native shadow records afterwards.
                int trioHeader=VanillaMapUtil.getObjectOffset(output,map);output[trioHeader+3]&=7;output[trioHeader+5]=0;continue;
            }
            var source=VanillaBossMaps.BY_VANILLA_BOSS_ID[Species(c,map)];
            var actor=VanillaMapUtil.getObjects(original,source.originalMapNum)[source.originalObjNum];
            actor.setXpos((byte)(map==434?15:map==226?24:map==495?15:map==72?14:map==260?15:map==79?20:map==46?11:map==317?18:map==277?16:map==347?16:map==237?16:map==244?17:map==100?12:map==364?10:map==377?15:12));actor.setYpos((byte)(map==434?23:map==226?32:map==495?20:map==72?16:map==260?15:map==79?21:map==46?12:map==317?24:map==277?14:map==347?20:map==237?20:map==244?46:map==100?19:map==364?((Species(c,map)==0x79||Species(c,map)==0x6E)?14:12):map==377?(IsWall(c,map)?13:15):IsWall(c,map)?8:12));actor.setEvent(target.getEvent());
            if(NativeArenaLandings.Supports(map,Species(c,map))){var p=NativeArenaLandings.Targets(map,Species(c,map))[0];actor.setXpos(p.X);actor.setYpos(p.Y);}
            actor.setEventVisFlag(target.getEventVisFlag());actor.setEventVisMinimum(target.getEventVisMinimum());actor.setEventVisMaximum(target.getEventVisMaximum());actor.setLayer2Collision(map==434?VanillaDoorUtil.getDoor(output,0x31A).getLayer2Collision():target.getLayer2Collision());
            VanillaMapUtil.putObject(output,actor,map,objectIndex);int at=VanillaMapUtil.getObjectOffset(output,map);output[at+3]&=7;output[at+5]=0;if(map==377||IsWall(c,map)||IsBg2Boss(Species(c,map)))output[at+4]=(byte)((output[at+4]&0xC0)|0x2E);
            // Exact accepted stationary Wall Face/Dread operand. Wall Face's
            // existing singleton owns this operand; Doom's moving AI is separate.
            if((map==488||map==489)&&Species(c,map)==0x58){output[0x27DF5]=0x70;output[0x27DF6]=1;}
        }
        foreach(int map in new[]{434,72,79,260,277}.Where(m=>Has(c,m)))output[VanillaMapUtil.getObjectOffset(output,map)+1]&=0x7F;
        // The Frost Watermelon prototype owns $6C00-$6FFF for its body.
        // Retire that arena's unrelated fog DMA; keep accepted placements unchanged.
        if(Has(c,364)&&Species(c,364)==0x6E)output[VanillaMapUtil.getObjectOffset(output,364)]&=0x7F;
        foreach(int map in new[]{434,72,79,260,277,317,347}.Where(m=>Has(c,m)))output[VanillaMapUtil.getObjectOffset(output,map)]&=0x7F;
        var scenes=InstallSlimes(output,c);
        AcceptedWallVisuals.Install(output,c,scenes);
        if(Has(c,377)&&Species(c,377)==0x61)MetalMantisWall.Install(output,c);
        NativeWallArenaPlacements.InstallDescent(output,c);
        NativeSlimeBurrowPlacements.Apply(output,c);
        c.bossCoordinateOwners.CaptureHelperReaders(output);
        NativeArenaLandings.Apply(output,c);
    }
    public static bool IsBg2Boss(byte boss){return boss==0x79||boss==0x6E||boss==0x73||boss==0x75||boss==0x77;}
    public static bool IsWall(RandoContext c,int map){return Has(c,map)&&(Species(c,map)==0x58||Species(c,map)==0x61);}
    sealed class Code
    {
        public List<byte>B=new List<byte>();public int At;
        readonly Dictionary<string,int>labels=new Dictionary<string,int>();readonly List<Tuple<int,string>>branches=new List<Tuple<int,string>>();
        public void E(params int[] b){foreach(int n in b)B.Add((byte)n);}
        public void L(int op,int a){E(op,a,a>>8,a>>16);}
        public void Mark(string s){labels.Add(s,B.Count);}
        public void If(int inverse,string s){E(inverse,3,0x82);branches.Add(Tuple.Create(B.Count,s));E(0,0);}
        public void Jump(string s){E(0x82);branches.Add(Tuple.Create(B.Count,s));E(0,0);}
        public byte[] Finish(){foreach(var b in branches){int n=labels[b.Item2]-b.Item1-2;B[b.Item1]=(byte)n;B[b.Item1+1]=(byte)(n>>8);}return B.ToArray();}
    }
    static void Save(Code c){c.E(8,0xC2,0x30,0x48,0xDA,0x5A);}
    static void Restore(Code c){c.E(0x7A,0xFA,0x68,0x28);}
    static int Blob(byte[] r,RandoContext c,byte[] b){CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,b.Length);int at=c.workingOffset;Array.Copy(b,0,r,at,b.Length);c.workingOffset+=b.Length;return at+0xC00000;}
    static void Copy(Code c,int source,int target,int length){
        if((length&1)!=0)throw new Exception("Word copy requires even length.");
        c.E(0xA2,0,0);int loop=c.B.Count;c.L(0xBF,source);c.L(0x9F,target);c.E(0xE8,0xE8,0xE0,length,length>>8,0x90,0);
        c.B[c.B.Count-1]=(byte)(loop-c.B.Count);
    }
    static void Upload(Code c,int source,int length){
        // Channel7/VMAIN are the same synchronous forced-blank loader resources
        // already used by native C1F413. No extra VRAM or OAM area is claimed.
        c.E(0xE2,0x20,0xA9,0x80);c.L(0x8F,0x002115);c.E(0xC2,0x20,0xA9,0,0);c.L(0x8F,0x002116);
        c.E(0xA9,1,0x18);c.L(0x8F,0x004370);c.E(0xA9,source,source>>8);c.L(0x8F,0x004372);
        c.E(0xA9,length,length>>8);c.L(0x8F,0x004375);c.E(0xE2,0x20,0xA9,source>>16);c.L(0x8F,0x004374);
        c.E(0xA9,0x80);c.L(0x8F,0x00420B);c.E(0xC2,0x20);
    }
    static void NoBg2(Code c){c.E(0xE2,0x20);c.L(0xAF,0x7E0021);c.E(0x29,0xFD);c.L(0x8F,0x7E0021);c.L(0x8F,0x00212C);c.E(0xC2,0x20);}
    static void InstallSlimeLichFade(byte[] r,RandoContext context,int[] maps){
        // Native $C26ECB moves the fading body to the subscreen and blends BG1.
        // The crystal compositor's black floor is transparent BG1 (backdrop),
        // so include that black backdrop without changing the native palette fade.
        var c=new Code();Save(c);c.L(0xAF,0x7E00DC);
        foreach(int map in maps.Take(maps.Length-1)){c.E(0xC9,map,map>>8);c.If(0xD0,"blend");}
        int last=maps.Last();c.E(0xC9,last,last>>8);c.If(0xF0,"native");c.Mark("blend");
        Restore(c);c.E(0xAD,0x23,0,0x09,0x21);c.L(0x8F,0x002131);c.E(0x6B);
        c.Mark("native");Restore(c);c.E(0xAD,0x23,0,0x09,1);c.L(0x8F,0x002131);c.E(0x6B);
        int at=InstallHook(r,context,0x26EDF,new byte[]{0xAD,0x23,0,0x09,1,0x8F,0x31,0x21,0},c.Finish());
        context.workingData.setInt("NativeSlimeLichFadeHook",at);
        if(maps.Contains(488))context.workingData.setInt("NativeDreadLichFadeHook",at);
        // $C26EEB restores the original $23 after the fade; no persistent render state.
    }
    static void Scene(Code c,byte[] r,RandoContext context,NativeSlimeArenaScene s,bool upload){
        Copy(c,Blob(r,context,s.Ids),0x7F0000,s.Ids.Length);
        Copy(c,Blob(r,context,s.Definitions),0x7FC000,s.Definitions.Length);
        Copy(c,Blob(r,context,s.Collisions),0x7FB800,s.Collisions.Length);
        Copy(c,Blob(r,context,s.Palettes),0x7E0600+s.PaletteBase*32,s.Palettes.Length);
        // Minotaur's real foreground has already been composed into BG1.
        // Retire its visual definitions so native field/menu rebuilds cannot
        // put temple glyphs into the Lich-owned BG2 canvas. Collision remains
        // in the separate, untouched $7FBC00 table and native foreground IDs.
        // Fire's native foreground must not redraw carpet/window glyphs into
        // the moving dragon/Watermelon canvas after a full-screen menu return.
        // It is already present in packed BG1. Keep the native foreground IDs
        // and collision table; retire only their visual definitions, using the
        // same native transparent BG2 glyph as the accepted Minotaur recipe.
        if(NativeAdditionalBg2Placements.IsScene(s.Map)||s.Map==434||s.Map==226||s.Map==495||s.Map==347&&Species(context,s.Map)==0x79){var empty=new byte[192*8];for(int i=1;i<empty.Length;i+=2)empty[i]=3;Copy(c,Blob(r,context,empty),0x7FC800,empty.Length);}


        if(upload)Upload(c,Blob(r,context,s.Graphics),s.Graphics.Length);
    }
    static int InstallHook(byte[] r,RandoContext c,int offset,byte[] expected,byte[] routine){
        if(!r.Skip(offset).Take(expected.Length).SequenceEqual(expected))throw new Exception("Scene hook ownership conflict "+offset.ToString("X6"));
        int at=Blob(r,c,routine);r[offset]=0x22;r[offset+1]=(byte)at;r[offset+2]=(byte)(at>>8);r[offset+3]=(byte)(at>>16);for(int n=4;n<expected.Length;n++)r[offset+n]=0xEA;return at;
    }
    // Allocate accepted native scenes together, with ONE owner per shared hook.
    static void InstallMetalRefresh(byte[] r,RandoContext context){
        byte[] tail={0xA2,14,0,0xBD,0xF0,5,0x95,0x20,0xCA,0xCA,0x10,0xF7};
        if(!r.Skip(0xCB1A).Take(12).SequenceEqual(tail))throw new InvalidOperationException("Native refresh-tail ownership changed.");
        var c=new Code();foreach(byte b in tail)c.E(b);Save(c);c.L(0xAF,0x7E00DC);c.E(0xC9,0x79,1);c.If(0xF0,"done");
        c.L(0xAF,0x7ECF58);c.E(0x29,15,0,0xC9,1,0);c.If(0xB0,"done");NoBg2(c);
        c.Mark("done");Restore(c);c.E(0x6B);RefreshHook=Blob(r,context,c.Finish());
        r[0xCB1A]=0x5C;r[0xCB1B]=(byte)RefreshHook;r[0xCB1C]=(byte)(RefreshHook>>8);r[0xCB1D]=(byte)(RefreshHook>>16);
    }
    // Diagnostic-only roof scope, sharing the existing refresh-tail owner.
    // With no roof owner, the accepted Metal refresh remains byte-identical.
    // Dragon command Display0 owns its native layer setup but must retain the
    // roof's location-owned sky backdrop. Replay the native lookup everywhere
    // else; the following native stores own $27/$0600/$7EDE00 and fade backups.
    // Native background palette rotation must not rotate the BG7 boss palette.
    // Background groups are retained in the compiler's five owned banks.
    static void InstallPaletteCycleOwnership(byte[] r,RandoContext context,int[] owners){
        var c=new Code();Save(c);c.L(0xAF,0x7E00DC);
        foreach(int map in owners){c.E(0xC9,map,map>>8);c.If(0xD0,"owner"+map);}c.Jump("native");
        foreach(int map in owners){c.Mark("owner"+map);c.L(0xBF,0x7ED204);c.E(0xC9,0xE0,0);c.If(0xD0,"skip");if(Species(context,map)==0x79||IsWall(context,map)){c.E(0xC9,0xC0,0);c.If(0xD0,"skip");}c.Jump("native");}
        c.Mark("skip");Restore(c);c.E(0xC9,1,0xA9,0,0x6B);
        c.Mark("native");Restore(c);c.E(0xC9,1,0xBD,12,0xD2,0x6B);
        int at=InstallHook(r,context,0x2BC30,new byte[]{0xC9,1,0xBD,12,0xD2},c.Finish());context.workingData.setInt("NativeScenePaletteCycleHook",at);
    }
    static void InstallRoofBackdrop(byte[] r,RandoContext context,ushort color){
        int source=Blob(r,context,new byte[]{(byte)color,(byte)(color>>8)});
        var c=new Code();Save(c);c.L(0xAF,0x7E00DC);c.E(0xC9,100,0);c.If(0xF0,"native");c.E(0xE0,0,0);c.If(0xF0,"native");
        Restore(c);c.L(0xAF,source);c.E(0x6B);
        c.Mark("native");Restore(c);c.E(0xBF,7,1,0xC8,0x6B);
        int hook=InstallHook(r,context,0x2AA88,new byte[]{0xBF,7,1,0xC8},c.Finish());
        context.workingData.setInt("NativeRoofBackdropHook",hook);
    }
    static void InstallRoofRefresh(byte[] r,RandoContext context){
        byte[] tail={0xA2,14,0,0xBD,0xF0,5,0x95,0x20,0xCA,0xCA,0x10,0xF7};
        if(!r.Skip(0xCB1A).Take(12).SequenceEqual(tail))throw new InvalidOperationException("Native roof refresh-tail conflict.");
        var c=new Code();foreach(byte b in tail)c.E(b);Save(c);c.L(0xAF,0x7E00DC);
        foreach(int map in NativeAdditionalBg2Placements.Maps.Where(m=>Has(context,m))){c.E(0xC9,map,map>>8);c.If(0xF0,"extra"+map);if(map==143){c.L(0xAF,0x7ECF50);c.E(0x29,15,0,0xC9,1,0);c.If(0xF0,"inactive143");}c.L(0xAF,0x7ECF00+NativeAdditionalBg2Placements.CompletionFlag(map));c.E(0x29,15,0,0xC9,NativeAdditionalBg2Placements.CompletionValue(map),0);c.If(0xB0,"done");if(map==143)c.Mark("inactive143");NoBg2(c);c.Jump("done");c.Mark("extra"+map);c.L(0xAF,0x7E00DC);}
        if(Has(context,377)){c.E(0xC9,0x79,1);c.If(0xF0,"roof");c.L(0xAF,0x7ECF58);c.E(0x29,15,0,0xC9,1,0);c.If(0xB0,"done");NoBg2(c);c.Jump("done");c.Mark("roof");}
        foreach(int map in new[]{46,72,79,260,277,317}.Where(m=>Has(context,m))){c.E(0xC9,map,map>>8);c.If(0xF0,"after"+map);c.L(0xAF,0x7ECF00+(map==72?0x3F:map==260?0x10:map==79?0x27:map==46?0x47:map==277?0xA0:0x1B));c.E(0x29,15,0,0xC9,map==72?5:map==260?12:map==79?4:map==46?3:map==277?1:4,0);c.If(0xB0,"done");NoBg2(c);c.Jump("done");c.Mark("after"+map);c.L(0xAF,0x7E00DC);}
        if(Has(context,347)){c.E(0xC9,0x5B,1);c.If(0xF0,"afterMinotaur");c.L(0xAF,0x7ECF2C);c.E(0x29,15,0,0xC9,3,0);c.If(0xB0,"done");NoBg2(c);c.Jump("done");c.Mark("afterMinotaur");c.L(0xAF,0x7E00DC);}
        if(Has(context,226)){c.E(0xC9,226,0);c.If(0xF0,"afterThunder");c.L(0xAF,0x7ECF46);c.E(0x29,15,0,0xC9,5,0);c.If(0xB0,"done");NoBg2(c);c.Jump("done");c.Mark("afterThunder");c.L(0xAF,0x7E00DC);}
        if(Has(context,100)){c.E(0xC9,100,0);c.If(0xF0,"done");c.L(0xAF,0x7ECF35);c.E(0x29,15,0,0xC9,8,0);c.If(0xB0,"done");NoBg2(c);}
        c.Mark("done");Restore(c);c.E(0x6B);RefreshHook=Blob(r,context,c.Finish());
        r[0xCB1A]=0x5C;r[0xCB1B]=(byte)RefreshHook;r[0xCB1C]=(byte)(RefreshHook>>8);r[0xCB1D]=(byte)(RefreshHook>>16);
    }
    // Native water/footstep scenery animations use the $7F8200 queue. After a
    // fullscreen return Hydra can repopulate it even with decorative animation
    // disabled in its header (observed DMA: $7F8400 -> VRAM $0940). Packed
    // scenery owns those glyphs. Retire only queue uploads intersecting that
    // atlas; native boss OBJ/BG2 uploads and every other map remain unchanged.
    static void InstallSceneAnimationOwnership(byte[] r,RandoContext context,IDictionary<int,NativeSlimeArenaScene> scenes){
        var limits=new byte[1024];foreach(var p in scenes){if(p.Value.GlyphCount*32>0x4000)throw new InvalidOperationException("Packed scenery exceeds native BG1 graphics ownership.");int end=p.Value.GlyphCount*16;limits[p.Key*2]=(byte)end;limits[p.Key*2+1]=(byte)(end>>8);}
        int table=Blob(r,context,limits);context.workingData.setInt("NativeSceneAnimationTable",table);
        foreach(int site in new[]{0xC3A4,0xC3D6}){
            var c=new Code();Save(c);c.L(0xAF,0x7E00DC);c.E(0xC9,0,2);c.If(0x90,"native");c.E(0x0A,0xAA);c.L(0xBF,table);c.If(0xD0,"native");
            // No persistent scratch RAM: retain the bound above the saved registers.
            c.E(0x48,0xA3,5,0xAA);c.L(0xBF,0x7F820C);c.E(0xC3,1);c.If(0xB0,"skip");c.E(0x68);c.Jump("native");
            c.Mark("skip");c.E(0x68);Restore(c);c.E(0xE2,0x20);c.L(0x5C,0xC0C35F);
            c.Mark("native");Restore(c);c.L(0xBF,0x7F820C);c.L(0x5C,0xC00000+site+4);
            InstallHook(r,context,site,new byte[]{0xBF,0x0C,0x82,0x7F},c.Finish());r[site]=0x5C;
        }
        if(scenes.ContainsKey(434))context.workingData.setInt("NativeHydraSceneAnimationGlyphs",scenes[434].GlyphCount);
    }
    static int BackgroundBase(RandoContext c,int map){return NativeAdditionalBg2Placements.IsScene(map)&&Species(c,map)==0x79?1:map==434||map==226||map==495||Species(c,map)==0x79&&new[]{100,237,244,347,277}.Contains(map)?1:0;}
    static void InstallIndexedTileAliases(byte[] r,RandoContext context,Dictionary<int,NativeSlimeArenaScene> scenes)
    {
        var maps=scenes.Where(p=>p.Value.IndexedTileAliases.Count!=0).OrderBy(p=>p.Key).ToArray();
        if(maps.Length==0)return;
        var resolve=new Code();
        // Keep the hidden high accumulator byte. $0B identifies the native
        // BG1/BG2 tile cache, and only the BG1 atlas was remapped.
        resolve.E(0xC2,0x20,0x48,0xE2,0x20,0xA5,0x0B);
        resolve.If(0xF0,"unchanged");
        resolve.E(0xC2,0x20);
        resolve.L(0xAF,0x7E00DC);
        foreach(var map in maps)
        {
            resolve.E(0xC9,map.Key,map.Key>>8);
            resolve.If(0xF0,"nextMap"+map.Key);
            resolve.E(0x68,0xE2,0x20);
            foreach(var alias in map.Value.IndexedTileAliases.OrderBy(p=>p.Key))
            {
                resolve.E(0xC9,alias.Key);
                resolve.If(0xF0,"nextAlias"+map.Key+"_"+alias.Key);
                resolve.E(0xA9,alias.Value,0x6B);
                resolve.Mark("nextAlias"+map.Key+"_"+alias.Key);
            }
            resolve.E(0x6B);
            resolve.Mark("nextMap"+map.Key);
        }
        resolve.Mark("unchanged");
        resolve.E(0xC2,0x20,0x68,0xE2,0x20,0x6B);
        int target=Blob(r,context,resolve.Finish());

        // Preserve the native collision classification and the tile ID
        // latched for the ordinary C0:B643 event/door dispatch.
        var contact=new Code();
        contact.E(0xA5,0x00);contact.L(0x22,target);contact.E(0xC5,0x4D,0x6B);
        InstallHook(r,context,0x1B9A3,new byte[]{0xA5,0,0xC5,0x4D},contact.Finish());
        var latch=new Code();
        latch.E(0xA5,0x06);latch.L(0x22,target);latch.E(0xDD,0x4C,0xE0,0x6B);
        InstallHook(r,context,0xD67B,new byte[]{0xA5,6,0xDD,0x4C,0xE0},latch.Finish());
    }

    // Existing native Mode1 BG palette bank1 is background-owned; BG0/HUD and
    // native boss BG6/7 remain untouched. Existing accepted owners retain base2.
    // Selection pools remain unchanged; this replaces the former donor binding.
    static Dictionary<int,NativeSlimeArenaScene> InstallSlimes(byte[] r,RandoContext context){
        Start=context.workingOffset;var scenes=new Dictionary<int,NativeSlimeArenaScene>();
        foreach(int map in Maps(context)){var s=NativeSlimeArenaScene.Create(context.originalRom,map,NativeAdditionalBg2Placements.IsScene(map)?NativeAdditionalBg2Placements.InitialScene(map):map==434?2:map==226?4:map==347?2:(map==277||map==317)?0:3,map==364&&Species(context,map)==0x6E,BackgroundBase(context,map),NativeWallArenaPlacements.Has(context,map)?4:0);s.ValidatePixels(context.originalRom);scenes.Add(map,s);}
        NativeSlimeArenaScene open=null;if(scenes.ContainsKey(377)){open=NativeSlimeArenaScene.Create(context.originalRom,377,4,false,0,NativeWallArenaPlacements.Has(context,377)?4:0);scenes[377].ShareAtlas(context.originalRom,open);scenes[377].ValidatePixels(context.originalRom);open.ValidatePixels(context.originalRom);}
        NativeSlimeArenaScene minotaurOpen=null;if(scenes.ContainsKey(347)){minotaurOpen=NativeSlimeArenaScene.Create(context.originalRom,347,3,false,BackgroundBase(context,347),NativeWallArenaPlacements.Has(context,347)?4:0);scenes[347].ShareAtlas(context.originalRom,minotaurOpen);scenes[347].ValidatePixels(context.originalRom);minotaurOpen.ValidatePixels(context.originalRom);}
        NativeSlimeArenaScene thunderOpen=null;if(scenes.ContainsKey(226)){thunderOpen=NativeSlimeArenaScene.Create(context.originalRom,226,5,true,1,NativeWallArenaPlacements.Has(context,226)?4:0);scenes[226].ShareAtlas(context.originalRom,thunderOpen);scenes[226].ValidatePixels(context.originalRom);thunderOpen.ValidatePixels(context.originalRom);}
        NativeSlimeArenaScene hydraOpen=null;if(scenes.ContainsKey(434)){hydraOpen=NativeSlimeArenaScene.Create(context.originalRom,434,3,true,1,NativeWallArenaPlacements.Has(context,434)?4:0);scenes[434].ShareAtlas(context.originalRom,hydraOpen);scenes[434].ValidatePixels(context.originalRom);hydraOpen.ValidatePixels(context.originalRom);}

        var states=new Dictionary<int,NativeSlimeArenaScene[]>();
        foreach(int map in new[]{277,317}.Where(m=>scenes.ContainsKey(m))){int n=map==277?2:4;var variants=Enumerable.Range(0,n).Select(value=>NativeSlimeArenaScene.Create(context.originalRom,map,value,false,BackgroundBase(context,map),NativeWallArenaPlacements.Has(context,map)?4:0)).ToArray();scenes[map]=variants[0];variants[0].ShareAtlas(context.originalRom,variants.Skip(1).ToArray());foreach(var v in variants)v.ValidatePixels(context.originalRom);states.Add(map,variants);}
        foreach(var p in scenes)if(IsBg2Boss(Species(context,p.Key))&&p.Value.PaletteBase+p.Value.PaletteCount>(Species(context,p.Key)==0x79?6:7))throw new InvalidOperationException("Scene palette overlaps native boss palette ownership.");
        foreach(int map in scenes.Keys.Where(NativeAdditionalBg2Placements.IsScene).ToArray()){var variants=NativeAdditionalBg2Placements.States(map).Select(v=>NativeSlimeArenaScene.Create(context.originalRom,map,v,false,BackgroundBase(context,map),NativeWallArenaPlacements.Has(context,map)?4:0)).ToArray();scenes[map]=variants[0];variants[0].ShareAtlas(context.originalRom,variants.Skip(1).ToArray());foreach(var v in variants)v.ValidatePixels(context.originalRom);states.Add(map,variants);}
        InstallIndexedTileAliases(r,context,scenes);
        InstallSceneAnimationOwnership(r,context,scenes);
        var c=new Code();Save(c);
        foreach(var p in scenes){c.L(0xAF,0x7E00DC);c.E(0xC9,p.Key,p.Key>>8);c.If(0xF0,"next"+p.Key);if(p.Key==377){c.L(0xAF,0x7ECF58);c.E(0x29,15,0,0xC9,1,0);c.If(0x90,"metalOpen");}
            if(p.Key==434){c.L(0xAF,0x7ECF40);c.E(0x29,15,0,0xC9,3,0);c.If(0x90,"hydraOpen");}
            if(p.Key==226){c.L(0xAF,0x7ECF46);c.E(0x29,15,0,0xC9,5,0);c.If(0x90,"thunderOpen");}
            if(p.Key==347){c.L(0xAF,0x7ECF2C);c.E(0x29,15,0,0xC9,2,0);c.If(0xF0,"minotaurOpen");}
            if(states.ContainsKey(p.Key)){if(p.Key==143||p.Key==430){c.E(0xA9,0,0,0x48);var flags=NativeAdditionalBg2Placements.SceneFlags(p.Key);for(int bit=0;bit<flags.Length;bit++){c.L(0xAF,0x7ECF00+flags[bit]);c.E(0x29,15,0,0xC9,NativeAdditionalBg2Placements.SceneThreshold(p.Key,bit),0);c.If(0xB0,"clearBit"+p.Key+"_"+bit);c.E(0x68,0x09,1<<bit,0,0x48);c.Mark("clearBit"+p.Key+"_"+bit);}c.E(0x68);}else{c.L(0xAF,0x7ECF00+(NativeAdditionalBg2Placements.IsScene(p.Key)?NativeAdditionalBg2Placements.Flag(p.Key):p.Key==277?0xA0:0xA4));c.E(0x29,15,0);}for(int state=1;state<states[p.Key].Length;state++){c.E(0xC9,NativeAdditionalBg2Placements.IsScene(p.Key)?NativeAdditionalBg2Placements.States(p.Key)[state]:state,0);c.If(state==states[p.Key].Length-1?0x90:0xD0,"state"+p.Key+"_"+state);}}
            Scene(c,r,context,p.Value,false);c.Jump("done");
            if(states.ContainsKey(p.Key))for(int state=1;state<states[p.Key].Length;state++){c.Mark("state"+p.Key+"_"+state);Scene(c,r,context,states[p.Key][state],false);Copy(c,Blob(r,context,states[p.Key][state].ForegroundCollisions),0x7FBC00,states[p.Key][state].ForegroundCollisions.Length);c.Jump("done");}
            if(p.Key==434){c.Mark("hydraOpen");Scene(c,r,context,hydraOpen,false);Copy(c,Blob(r,context,hydraOpen.ForegroundCollisions),0x7FBC00,hydraOpen.ForegroundCollisions.Length);c.Jump("done");}
            if(p.Key==226){c.Mark("thunderOpen");Scene(c,r,context,thunderOpen,false);Copy(c,Blob(r,context,thunderOpen.ForegroundCollisions),0x7FBC00,thunderOpen.ForegroundCollisions.Length);c.Jump("done");}
            if(p.Key==347){c.Mark("minotaurOpen");Scene(c,r,context,minotaurOpen,false);Copy(c,Blob(r,context,minotaurOpen.ForegroundCollisions),0x7FBC00,minotaurOpen.ForegroundCollisions.Length);c.Jump("done");}
            if(p.Key==377){c.Mark("metalOpen");Scene(c,r,context,open,false);Copy(c,Blob(r,context,open.ForegroundCollisions),0x7FBC00,open.ForegroundCollisions.Length);c.Jump("done");}c.Mark("next"+p.Key);}
        c.Mark("done");Restore(c);c.E(0xA5,0x9C,0x85,0x12,0xA5,0x9D,0x6B);
        CacheHook=InstallHook(r,context,0xD03E,new byte[]{0xA5,0x9C,0x85,0x12,0xA5,0x9D},c.Finish());
        c=new Code();Save(c);
        foreach(var p in scenes){c.L(0xAF,0x7E00DC);c.E(0xC9,p.Key,p.Key>>8);c.If(0xF0,"next"+p.Key);Upload(c,Blob(r,context,p.Value.Graphics),p.Value.Graphics.Length);c.Jump("done");c.Mark("next"+p.Key);}
        c.Mark("done");Restore(c);c.L(0x22,0x01E0D7);c.E(0x6B);
        UploadHook=InstallHook(r,context,0xBC27,new byte[]{0x22,0xD7,0xE0,1},c.Finish());
        // Full-screen weapon/status menus reload the native map tiles, then
        // call the same object loader through a separate return path. Reuse
        // our scoped forced-blank atlas upload there as well as on room entry.
        c=new Code();Save(c);
        foreach(var p in scenes){c.L(0xAF,0x7E00DC);c.E(0xC9,p.Key,p.Key>>8);c.If(0xF0,"next"+p.Key);Copy(c,Blob(r,context,p.Value.Palettes),0x7E0600+p.Value.PaletteBase*32,p.Value.Palettes.Length);c.Jump("done");c.Mark("next"+p.Key);}
        c.Mark("done");Restore(c);c.L(0x22,UploadHook);c.E(0x6B);
        InstallHook(r,context,0x1FFE4,new byte[]{0x22,0xD7,0xE0,1},c.Finish());

        c=new Code();Save(c);
        foreach(int map in scenes.Keys){if(NativeAdditionalBg2Placements.IsScene(map)){c.L(0xAF,0x7E00DC);c.E(0xC9,map,map>>8);c.If(0xF0,"next"+map);if(map==143){c.L(0xAF,0x7ECF50);c.E(0x29,15,0,0xC9,1,0);c.If(0xF0,"inactive143");}c.L(0xAF,0x7ECF00+NativeAdditionalBg2Placements.CompletionFlag(map));c.E(0x29,15,0,0xC9,NativeAdditionalBg2Placements.CompletionValue(map),0);c.If(0xB0,"done");if(map==143)c.Mark("inactive143");NoBg2(c);c.Jump("done");c.Mark("next"+map);continue;}c.L(0xAF,0x7E00DC);c.E(0xC9,map,map>>8);c.If(0xF0,"next"+map);if(map==434){c.L(0xAF,0x7ECF40);c.E(0x29,15,0,0xC9,3,0);c.If(0xB0,"done");NoBg2(c);c.Jump("done");}if(map==226){c.L(0xAF,0x7ECF46);c.E(0x29,15,0,0xC9,5,0);c.If(0xB0,"done");NoBg2(c);c.Jump("done");}if(map==495){c.L(0xAF,0x7ECF00+EventFlags.EARTHPALACE_FLAG);c.E(0x29,15,0,0xC9,6,0);c.If(0xB0,"done");NoBg2(c);c.Jump("done");}if(map==377){c.L(0xAF,0x7ECF58);c.E(0x29,15,0,0xC9,1,0);c.If(0xB0,"done");}if(map==100){c.L(0xAF,0x7ECF35);c.E(0x29,15,0,0xC9,8,0);c.If(0xB0,"done");NoBg2(c);c.Jump("done");}if(map==46){c.L(0xAF,0x7ECF47);c.E(0x29,15,0,0xC9,3,0);c.If(0xB0,"done");NoBg2(c);c.Jump("done");}if(map==72||map==79||map==260||map==277||map==317){c.L(0xAF,0x7ECF00+(map==72?0x3F:map==260?0x10:map==79?0x27:map==46?0x47:map==277?0xA0:0x1B));c.E(0x29,15,0,0xC9,map==72?5:map==260?12:map==79?4:map==46?3:map==277?1:4,0);c.If(0xB0,"done");NoBg2(c);c.Jump("done");}if(map==347){c.L(0xAF,0x7ECF2C);c.E(0x29,15,0,0xC9,3,0);c.If(0xB0,"done");NoBg2(c);c.Jump("done");}if(map==237||map==244){c.L(0xAF,0x7ECF00+(map==237?0x75:0x4E));c.E(0x29,15,0,0xC9,2,0);c.If(0xB0,"done");NoBg2(c);c.Jump("done");}if(map==364&&IsBg2Boss(Species(context,map))){c.L(0xAF,0x7ECF26);c.E(0x29,15,0,0xC9,4,0);c.If(0xB0,"done");NoBg2(c);c.Jump("done");}if(!IsWall(context,map)){if(IsBg2Boss(Species(context,map))){c.L(0xAF,0x7ECF00+((map==489?0x38:0x4E)>>1));c.E(0x29,15,0,0xC9,map==489?6:4,0);c.If(0xB0,"done");}NoBg2(c);}c.Jump("done");c.Mark("next"+map);}
        c.Mark("done");Restore(c);c.E(0x9C,4,0x1D,0xE2,0x30,0x6B);
        byte[] displaced={0x9C,4,0x1D,0xE2,0x30};
        if(r[0xBC45]==0x22 && context.workingData.hasSetting("Mode7NeutralRewardStageCreated") && context.workingData.getBool("Mode7NeutralRewardStageCreated")){
            displaced=r.Skip(0xBC45).Take(5).ToArray();
            int prior=displaced[1]|displaced[2]<<8|displaced[3]<<16;
            // Replace only the replay tail with the existing neutral-stage owner.
            c.B.RemoveRange(c.B.Count-6,6);c.L(0x22,prior);c.E(0x6B);
        }
        FinishHook=InstallHook(r,context,0xBC45,displaced,c.Finish());if(scenes.ContainsKey(100)){InstallRoofRefresh(r,context);InstallRoofBackdrop(r,context,scenes[100].Backdrop);}else if(scenes.ContainsKey(361)||scenes.Keys.Any(NativeAdditionalBg2Placements.IsScene)||scenes.ContainsKey(434)||scenes.ContainsKey(226)||scenes.ContainsKey(495)||scenes.ContainsKey(72)||scenes.ContainsKey(79)||scenes.ContainsKey(260)||scenes.ContainsKey(46)||scenes.ContainsKey(347)||scenes.ContainsKey(277)||scenes.ContainsKey(317))InstallRoofRefresh(r,context);else if(scenes.ContainsKey(377))InstallMetalRefresh(r,context);
        int[] cyclic=scenes.Keys.Where(m=>m==46||m==237||m==244||NativeAdditionalBg2Placements.IsScene(m)).ToArray();if(cyclic.Length!=0)InstallPaletteCycleOwnership(r,context,cyclic);
        int[] lichMaps=scenes.Keys.Where(m=>Species(context,m)==0x79).Concat(AcceptedDirectBossPlacements.IceSingle(context)==0x79?new[]{361}:new int[0]).ToArray();
        if(lichMaps.Length!=0)InstallSlimeLichFade(r,context,lichMaps);
        End=context.workingOffset;return scenes;
    }
}

}
