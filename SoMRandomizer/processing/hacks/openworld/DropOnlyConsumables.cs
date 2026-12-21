using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.openworld;
using SoMRandomizer.util;
using System;
using System.Collections.Generic;

namespace SoMRandomizer.processing.hacks.openworld
{
    /// <summary>
    /// Modify drop tables for open world to only drop consumables and money.
    /// </summary>
    /// 
    /// <remarks>Author: Moppleton</remarks>
    public class DropOnlyConsumables : RandoProcessor
    {
        // and gold!
        protected override string getName()
        {
            return "Open world enemies only drop consumables and money";
        }

        // drop table
        // D0/3A50:	08 10 F8 40 04 [00: Rabite]
        //                      ^^ rare drop id or gold amount
        //                   ^^ common drop id or gold amount
        //                ^^ control byte; 0xC0 control whether the next two bytes are item or gold
        //             ^^ not exactly sure how these bits work, but this is related to traps chance
        //          ^^ 0x80 controls whether a chest walks around; 0x0F is drop chance
        // a bunch of the above is currently unknown - feel free to fill in
        protected override bool process(byte[] origRom, byte[] outRom, string seed, RandoSettings settings, RandoContext context)
        {
            Random r = context.randomFunctional;
            int dropTableOffset = 0x103A50;
            string trapMode = settings.get(OpenWorldSettings.PROPERTYNAME_CHEST_TRAPS);
            bool noWalkingChests = settings.getBool(OpenWorldSettings.PROPERTYNAME_NO_WALKING_CHESTS);
            string chestFreq = settings.get(OpenWorldSettings.PROPERTYNAME_CHEST_FREQUENCY);
            outRom[0x428E] = 0x0F; // more drops

            // drop items 40-45, 4A (consumables)
            byte[] items = new byte[] { 0x40, 0x41, 0x42, 0x43, 0x44, 0x45, 0x4A };
            for(int i=0; i <= 0x53; i++)
            {
                bool item1Gold = (r.Next() % 2) == 0;
                bool item2Gold = (r.Next() % 2) == 0;
                /*
                 *   controls drop types as follows:
                               common     rare
                     xx000000   item      gold
                     x0000000   gold      item
                     0x000000   item      item
                     00000000   gold      gold
                 */
                byte itemTypeControl = 0x00;
                if (item1Gold && item2Gold)
                {
                    itemTypeControl = 0x00;
                }
                else if (item1Gold && !item2Gold)
                {
                    itemTypeControl = 0x80;
                }
                else if (!item1Gold && !item2Gold)
                {
                    itemTypeControl = 0x40;
                }
                else if (!item1Gold && item2Gold)
                {
                    itemTypeControl = 0xC0;
                }

                outRom[dropTableOffset + i * 5 + 2] = 0x38;
                if(item1Gold)
                {
                    outRom[dropTableOffset + i * 5 + 3] = 250;
                }
                else
                {
                    outRom[dropTableOffset + i * 5 + 3] = items[r.Next() % items.Length];
                }
                if (item2Gold)
                {
                    outRom[dropTableOffset + i * 5 + 4] = 250;
                }
                else
                {
                    outRom[dropTableOffset + i * 5 + 4] = items[r.Next() % items.Length];
                }

                outRom[dropTableOffset + i * 5 + 2] |= itemTypeControl;

                if (noWalkingChests)
                {
                    // turn off 0x80 bit so none of them get up and walk
                    outRom[dropTableOffset + i * 5 + 0] &= 0x7F;
                }

                if(trapMode == "none")
                {
                    outRom[dropTableOffset + i * 5 + 1] = 0x10;
                }
                else if(trapMode == "many")
                {
                    outRom[dropTableOffset + i * 5 + 1] = 0xF3;
                }

                switch(chestFreq)
                {
                    case "none":
                        // no drops
                        outRom[dropTableOffset + i * 5 + 0] &= 0xF0;
                        break;
                    case "low":
                        // not many.
                        outRom[dropTableOffset + i * 5 + 0] &= 0xF0;
                        outRom[dropTableOffset + i * 5 + 0] |= 0x02;
                        break;
                    case "normal":
                        // no change
                        break;
                    case "high":
                        // rabite odds
                        outRom[dropTableOffset + i * 5 + 0] &= 0xF0;
                        outRom[dropTableOffset + i * 5 + 0] |= 0x08;
                        break;
                    case "highest":
                        // lots.
                        outRom[dropTableOffset + i * 5 + 0] &= 0xF0;
                        outRom[dropTableOffset + i * 5 + 0] |= 0x0F;
                        break;
                }
            }
            

            bool vanillaStats = context.workingData.get(OpenWorldDifficultyProcessor.ENEMY_LEVEL_TYPE)
                == OpenWorldDifficultyProcessor.ENEMY_LEVEL_TYPE_NO_SCALING;
            const string goldDropSetting = OpenWorldSettings.PROPERTYNAME_NUMERIC_GOLD_DROP_MULTIPLIER;
            int goldMultiplier = settings.getInt(goldDropSetting);
            if (goldMultiplier < settings.getDoubleMinimum(goldDropSetting) || goldMultiplier > settings.getDoubleMaximum(goldDropSetting))
                throw new InvalidOperationException("Gold drop multiplier must be within its configured settings range.");
            InstallGoldRewards(outRom, context, goldMultiplier * 50, vanillaStats);
            return true;
        }

        // Each record contains an unsigned 24-bit award and a terminated native
        // text string for that same amount. The chest's saved A passes the record
        // offset to the banner, even when the wallet saturates.
        internal static void InstallGoldRewards(byte[] rom, RandoContext context, int goldPerLevel, bool vanillaStats)
        {
            const int recordSize = 16;
            const int levelCount = 257;
            const int dropRowSize = 5;
            const int speciesCount = 256;
            const int nativeStatsOffset = 0x101C00;
            const int nativeStatsSize = 29;
            const int wallet = 0x7ECC6A;

            int amountTableSize = levelCount * recordSize;
            int levelTableSize = vanillaStats ? speciesCount * dropRowSize : 0;
            CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset, amountTableSize + levelTableSize + 0x100);
            int amounts = context.workingOffset;
            for (int level = 0; level < levelCount; level++)
            {
                int record = amounts + level * recordSize;
                int reward = goldPerLevel * level;
                rom[record] = (byte)reward;
                rom[record + 1] = (byte)(reward >> 8);
                rom[record + 2] = (byte)(reward >> 16);
                string digits = reward.ToString(System.Globalization.CultureInfo.InvariantCulture);
                for (int i = 0; i < digits.Length; i++)
                    rom[record + 3 + i] = (byte)(0xB5 + digits[i] - '0');
                rom[record + 3 + digits.Length] = 0;
            }
            context.workingOffset += amountTableSize;

            int levelTable = context.workingOffset;
            if (vanillaStats)
            {
                // Native chest selection leaves X = actual source species * 5.
                // Keep using the generated, already one-based species level.
                for (int species = 0; species < speciesCount; species++)
                {
                    int level = species < 128 ? rom[nativeStatsOffset + species * nativeStatsSize] : 1;
                    rom[levelTable + species * dropRowSize] = (byte)Math.Max(1, level);
                }
                context.workingOffset += levelTableSize;
            }

            var award = new List<byte>();
            AddLong(award, vanillaStats ? (byte)0xBF : (byte)0xAF,
                vanillaStats ? levelTable + 0xC00000 : CustomRamOffsets.OPENWORLD_CURRENT_ENEMY_LEVEL);
            award.AddRange(new byte[] { 0x29, 0xFF, 0x00 }); // AND #$00FF
            if (!vanillaStats)
                award.Add(0x1A); // INC A: the scaled cache is a zero-based index
            award.AddRange(new byte[]
            {
                0x0A, 0x0A, 0x0A, 0x0A, // ASL A x4: level * recordSize
                0x83, 0x04,             // STA $04,S: pass record offset to the banner
                0xAA, 0x5A, 0x18,       // TAX / PHY / CLC
            });

            // Credit the wallet directly. The shared native wallet entry
            // treats X=$0037 as a purchase, which collides with species $0B.
            AddLong(award, 0xBF, amounts + 0xC00000);
            AddLong(award, 0x6F, wallet);
            award.AddRange(new byte[] { 0xA8, 0xE2, 0x20 }); // TAY / SEP #$20
            AddLong(award, 0xBF, amounts + 0xC00002);
            AddLong(award, 0x6F, wallet + 2);
            award.AddRange(new byte[]
            {
                0xB0, 0x14,             // BCS cap
                0xC9, 0x98,             // CMP #$98: upper byte of the native wallet limit
                0x90, 0x19,             // BCC save
                0xD0, 0x0E,             // BNE cap
                0xC2, 0x20, 0x98,       // REP #$20 / TYA
                0xC9, 0x80, 0x96,       // CMP #$9680: one above the low word of the limit
                0xE2, 0x20, 0xB0, 0x04, // SEP #$20 / BCS cap
                0xA9, 0x98, 0x80, 0x09, // LDA #$98 / BRA save
                0xC2, 0x20,             // cap: REP #$20
                0xA0, 0x7F, 0x96,       // LDY #$967F
                0xE2, 0x20, 0xA9, 0x98, // SEP #$20 / LDA #$98
                0x48, 0xC2, 0x20, 0x98, // save: PHA / REP #$20 / TYA
            });
            AddLong(award, 0x8F, wallet);
            award.AddRange(new byte[] { 0xE2, 0x20, 0x68 }); // SEP #$20 / PLA
            AddLong(award, 0x8F, wallet + 2);
            award.AddRange(new byte[] { 0xC2, 0x20, 0x7A, 0x6B }); // REP #$20 / PLY / RTL
            WriteCall(rom, 0x8E1E0, Append(rom, context, award));

            // Keep the native banner preparation and suffix, converting the
            // cross-bank calls and returns. Only the numeric output is wider.
            int appendText = CopyNativeRoutine(rom, context, 0x5C2A, 0x5C37);
            int clearLine = CopyNativeRoutine(rom, context, 0x5D33, 0x5D45);
            var prepare = new List<byte>();
            for (int at = 0x5D08; at < 0x5D25; at++)
                prepare.Add(rom[at]);
            AddLong(prepare, 0x22, clearLine + 0xC00000);
            for (int at = 0x5D28; at < 0x5D32; at++)
                prepare.Add(rom[at]);
            prepare.Add(0x6B); // RTL
            int prepareLine = Append(rom, context, prepare);

            var banner = new List<byte> { 0x48, 0xE2, 0x20 }; // PHA / SEP #$20
            AddLong(banner, 0x22, prepareLine + 0xC00000);
            banner.AddRange(new byte[] { 0xC2, 0x20, 0x68, 0xAA, 0xE2, 0x20 }); // REP / PLA / TAX / SEP
            AddLong(banner, 0xBF, amounts + 0xC00003);
            banner.AddRange(new byte[]
            {
                0xF0, 0x07,       // BEQ suffix
                0x99, 0x00, 0xFE, // STA $FE00,Y
                0xC8, 0xE8,       // INY / INX
                0x80, 0xF3,       // BRA back to LDA long,X
                0xA2, 0x94, 0x62, // suffix: LDX #$6294 (native GP message)
            });
            AddLong(banner, 0x22, appendText + 0xC00000);
            banner.Add(0x6B); // RTL
            rom[0x8E1E6] = 0xEA; // Preserve 16-bit A from the award until PHA.
            rom[0x8E1E7] = 0xEA;
            WriteCall(rom, 0x8E1E8, Append(rom, context, banner));
        }

        private static int CopyNativeRoutine(byte[] rom, RandoContext context, int start, int end)
        {
            var bytes = new List<byte>();
            for (int at = start; at < end; at++)
                bytes.Add(rom[at]);
            bytes.Add(0x6B); // Replace the final RTS with RTL.
            return Append(rom, context, bytes);
        }

        private static int Append(byte[] rom, RandoContext context, List<byte> bytes)
        {
            int offset = context.workingOffset;
            bytes.CopyTo(rom, offset);
            context.workingOffset += bytes.Count;
            return offset;
        }

        private static void AddLong(List<byte> bytes, byte opcode, int address)
        {
            bytes.AddRange(new[] { opcode, (byte)address, (byte)(address >> 8), (byte)(address >> 16) });
        }

        private static void WriteCall(byte[] rom, int offset, int routine)
        {
            rom[offset] = 0x22;
            rom[offset + 1] = (byte)routine;
            rom[offset + 2] = (byte)(routine >> 8);
            rom[offset + 3] = (byte)((routine >> 16) + 0xC0);
        }
    }
}
