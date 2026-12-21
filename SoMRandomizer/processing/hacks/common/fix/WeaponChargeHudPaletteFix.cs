using System;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.hacks.common.fix
{
    /// <summary>Keeps each Mode 1 charge gauge on its physical character palette.</summary>
    public sealed class WeaponChargeHudPaletteFix : RandoProcessor
    {
        protected override string getName()
        {
            return "Weapon recovery HUD palette fix";
        }

        protected override bool process(byte[] origRom, byte[] outRom, string seed, RandoSettings settings, RandoContext context)
        {
            const int paletteSelection = 0x1E2A4;
            if (outRom[paletteSelection] != 0x24 || outRom[paletteSelection + 1] != 0xB8
                || outRom[paletteSelection + 2] != 0x30 || outRom[paletteSelection + 3] != 0x02
                || outRom[paletteSelection + 4] != 0x50 || outRom[paletteSelection + 5] != 0x02)
                throw new InvalidOperationException("Native weapon recovery HUD palette selection changed.");

            // A contains the tile attributes for the physical character. Use the
            // same map-header test as the native Mode 7 setup at $01:FD8C.
            byte[] selectPalette =
            {
                0x08, 0x48,       // PHP / PHA
                0xA5, 0xB8,       // LDA $B8: map header byte 3
                0x29, 0xF8,       // AND #$F8
                0xC9, 0xF8,       // CMP #$F8
                0xD0, 0x05,       // BNE physicalPalette
                0x68, 0x28,       // PLA / PLP
                0xA9, 0x24,       // LDA #$24: native Mode 7 attributes
                0x6B,             // RTL
                0x68, 0x28, 0x6B, // physicalPalette: PLA / PLP / RTL
            };
            CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset, selectPalette.Length);
            int routine = context.workingOffset;
            Array.Copy(selectPalette, 0, outRom, routine, selectPalette.Length);
            context.workingOffset += selectPalette.Length;

            outRom[paletteSelection] = 0x22; // JSL selectPalette
            outRom[paletteSelection + 1] = (byte)routine;
            outRom[paletteSelection + 2] = (byte)(routine >> 8);
            outRom[paletteSelection + 3] = (byte)((routine >> 16) + 0xC0);
            outRom[paletteSelection + 4] = 0x80; // BRA to the existing five attribute writes
            outRom[paletteSelection + 5] = 0x02;
            return true;
        }
    }
}
