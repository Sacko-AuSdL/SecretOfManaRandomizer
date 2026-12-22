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
        public static void Install(byte[] rom,RandoContext context,IDictionary<int,NativeSlimeArenaScene> scenes,bool snowWall=false)
        {
            // Metal and Dread retain their accepted native-priority recipes.
            // Fix5b's complete-body override was reviewed only for these scenes.
            var walls=scenes.Where(p=>(p.Key==489||p.Key==364||NativeWallArenaPlacements.Has(context,p.Key))&&NativeSlimeArenaRendering.IsWall(context,p.Key))
                .ToDictionary(p=>p.Key,p=>p.Value.Definitions);
            if(walls.Count==0)
            {
                AcceptedWallContact.Install(rom,context,false,snowWall);
                return;
            }
            WallForegroundPriority.Install(rom,context,walls,true,true);
            WallForegroundPriority.InstallEyeTargets(rom,context,walls.Keys);
            AcceptedWallContact.Install(rom,context,walls.ContainsKey(489),snowWall);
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
