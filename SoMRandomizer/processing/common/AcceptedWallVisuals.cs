using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.common
{
    // Accepted Fix5b leaves; one owner for shared OAM/target hooks. Other
    // foreground scenes are intentionally excluded instead of raising all OBJ.
    public static class AcceptedWallVisuals
    {
        static byte[] NativeCanvasDefinitions(byte[] rom,int map)
        {
            int header=VanillaMapUtil.getObjectOffset(rom,map);
            // The original Mode 1 combat canvas is BG2. A compositor, affine
            // arena, or scripted foreground owns a different drawing contract.
            if((rom[header+3]&0xF8)!=0xF0 || rom[header+5]!=0)return null;
            var pieces=VanillaMapUtil.getMapPieceReference(rom,map);
            if(pieces.fgPieces.Count!=0)return null;

            byte selector=rom[header+2];
            var tiles=VanillaTilesetUtil.DecodeTileset16(VanillaTilesetUtil.getCompressedVanillaTileset16(rom,selector&63));
            int half=(selector&0x40)!=0?192:0;
            var definitions=new byte[192*8];
            // Check every BG1 piece, including alternate event states. Raising
            // the party above BG2 must never obscure intentional BG1 foreground.
            foreach(var piece in pieces.bgPieces)
            {
                foreach(byte tile in VanillaMapUtil.loadVanillaMapPiece(rom,piece.pieceIndex))
                {
                    if(tile>=192)return null;
                    for(int i=0;i<4;i++)
                    {
                        ushort word=tiles.Tiles[half+tile].Tiles[i].ToBinary();
                        if((word&0x2000)!=0)return null;
                        definitions[tile*8+i*2]=(byte)word;
                        definitions[tile*8+i*2+1]=(byte)(word>>8);
                    }
                }
            }
            return definitions;
        }

        public static void Install(byte[] rom,RandoContext context,IDictionary<int,NativeSlimeArenaScene> scenes)
        {
            // Keep the accepted compositor priority, eye targets and contact
            // policy. Any additional native canvas must qualify independently.
            var walls=scenes.Where(p=>(p.Key==489||p.Key==364||NativeWallArenaPlacements.Has(context,p.Key))&&NativeSlimeArenaRendering.IsWall(context,p.Key))
                .ToDictionary(p=>p.Key,p=>p.Value.Definitions);
            int[] eyeTargets=walls.Keys.ToArray();
            var contactMaps=walls.Keys.Where(map=>map==489).ToList();
            if(context.bossEncounters!=null)
            {
                foreach(var encounter in context.bossEncounters.Bindings)
                {
                    int map=encounter.PhysicalMap;
                    byte boss=encounter.SelectedEncounter;
                    if(map!=encounter.DestinationMap || scenes.ContainsKey(map) || context.generatedMaps.ContainsKey(map)
                        || (boss!=SomVanillaValues.BOSSID_WALLFACE && boss!=SomVanillaValues.BOSSID_DOOMSWALL))continue;
                    byte[] definitions=NativeCanvasDefinitions(rom,map);
                    if(definitions==null)continue;
                    walls.Add(map,definitions);
                    contactMaps.Add(map);
                }
            }
            if(walls.Count!=0)
                WallForegroundPriority.Install(rom,context,walls,true,true);
            if(eyeTargets.Length!=0)
                WallForegroundPriority.InstallEyeTargets(rom,context,eyeTargets);
            AcceptedWallContact.Install(rom,context,contactMaps);
            if(walls.ContainsKey(489)) {
                if(NativeSlimeArenaRendering.Species(context,489)!=0x61)return;
                // Exact accepted Lime descent leaf; map/species scoped. No
                // global Wall Face threshold or other Doom arena is changed.
                byte[] expected={0xBD,0x30,0,0x18,0x7D,0x3E,0};
                if(!rom.Skip(0x27E08).Take(7).SequenceEqual(expected))throw new InvalidOperationException("Wall descent hook already owned.");
                byte[] code={8,0xC2,0x20,0x48,0xAF,0xDC,0,0x7E,0xC9,0xE9,1,0xD0,0x19,
                    0xBD,0x80,1,0x29,0xFF,0,0xC9,0x61,0,0xD0,0x0E,0xBD,0x32,0,0xC9,0xE0,0,0x90,6,0x9E,0x3E,0,0x9E,0x40,0,
                    0x68,0x28,0xBD,0x30,0,0x18,0x7D,0x3E,0,0x6B};
                CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset,code.Length);int at=context.workingOffset,cpu=at+0xC00000;
                Array.Copy(code,0,rom,at,code.Length);context.workingOffset+=code.Length;
                context.workingData.setInt("AcceptedLimeWallDescent",cpu);
                rom[0x27E08]=0x22;rom[0x27E09]=(byte)cpu;rom[0x27E0A]=(byte)(cpu>>8);rom[0x27E0B]=(byte)(cpu>>16);
                for(int i=4;i<7;i++)rom[0x27E08+i]=0xEA;
            }
        }
    }
}
