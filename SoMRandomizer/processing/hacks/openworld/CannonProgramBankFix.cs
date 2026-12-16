using System;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.hacks.openworld
{
    public sealed class CannonProgramBankFix : RandoProcessor
    {
        protected override string getName() => "Cannon Travel program bank";

        protected override bool process(byte[] origRom, byte[] outRom, string seed,
            RandoSettings settings, RandoContext context)
        {
            const int cannonEntry = 0x8038;
            byte[] initialize = { 0x22, 0xD7, 0xB0, 0x02 }; // JSL $02:B0D7
            for (int i = 0; i < initialize.Length; i++)
                if (outRom[cannonEntry + i] != initialize[i])
                    throw new InvalidOperationException("Unexpected Cannon Travel entry code.");

            // The short JMP at $B5E3 retains the caller's program bank. The
            // terrain loop must run in bank $00, where JSR $0B00 reaches WRAM.
            // Replay the displaced initializer exactly once, then enter bank $00.
            CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset, 8);
            int trampoline = context.workingOffset;
            Array.Copy(initialize, 0, outRom, trampoline, initialize.Length);
            byte[] resume = { 0x5C, 0x3C, 0x80, 0x00 }; // JML $00:803C
            Array.Copy(resume, 0, outRom, trampoline + initialize.Length, resume.Length);
            context.workingOffset += initialize.Length + resume.Length;

            outRom[cannonEntry] = 0x5C;
            outRom[cannonEntry + 1] = (byte)trampoline;
            outRom[cannonEntry + 2] = (byte)(trampoline >> 8);
            outRom[cannonEntry + 3] = (byte)((trampoline >> 16) + 0xC0);
            return true;
        }
    }
}
