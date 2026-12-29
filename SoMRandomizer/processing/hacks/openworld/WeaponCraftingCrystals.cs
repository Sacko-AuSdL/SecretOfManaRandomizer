using SoMRandomizer.processing.common;
using SoMRandomizer.processing.openworld;
using SoMRandomizer.processing.openworld.randomization;

namespace SoMRandomizer.processing.hacks.openworld
{
    public sealed partial class WeaponCraftingNative
    {
        private int crystalClaims = -1;
        private int SaveVersion => crystalClaims < 0 ? 1 : 2;
        private const int CrystalBalance = Payload + CrystalCraftingState.BalanceOffset;
        private const int CrystalClaims = Payload + CrystalCraftingState.ClaimOffset;
        internal const string CrystalReceipt = "Got crystal!";

        private static uint SeedTag(string seed)
        {
            uint tag = 2166136261;
            foreach (char ch in seed) tag = unchecked((tag ^ ch) * 16777619);
            return tag;
        }

        internal static void InstallCrystalPersistence(byte[] output, string seed, RandoContext context)
        {
            CreateCrystalRuntime(output, seed, context).InstallPersistence();
        }

        private static WeaponCraftingNative CreateCrystalRuntime(byte[] output, string seed, RandoContext context)
        {
            return new WeaponCraftingNative
            {
                rom = output,
                ctx = context,
                crystalClaims = context.workingData.getInt(CraftingCrystalPrizes.ClaimRoster + "Count"),
                seedTag = SeedTag(seed + "\0crafting-crystals\0" + context.workingData.get(CraftingCrystalPrizes.ClaimRoster)),
            };
        }

        internal static byte EmitCrystalClaim(byte[] output, RandoContext context, int id)
        {
            var native = new WeaponCraftingNative { rom = output, ctx = context };
            int address = CrystalClaims + id / 8;
            int mask = 1 << (id % 8);
            var code = new Code();
            code.Push();
            code.W(0xA2, 0); // LDX #0, beginning of the event text buffer
            code.B(0xE2, 0x20); // SEP #$20, byte operations
            code.L(0xAF, address); // LDA claim byte
            code.B(0x29, mask); // AND #claim bit
            code.If(0xD0, "endText");
            code.L(0xAF, address);
            code.B(0x09, mask); // ORA #claim bit
            code.L(0x8F, address);
            code.L(0xAF, CrystalBalance);
            code.B(0x1A); // INC A
            code.L(0x8F, CrystalBalance);
            // $A22F-$A23A holds 12 name characters; $A23B is the terminator.
            // An inline $57 substitution must not touch the adjoining UI/save state.
            if (VanillaEventUtil.getBytes(CrystalReceipt).Count > 12)
                throw new System.InvalidOperationException("Crafting Crystal receipt exceeds the native text buffer.");
            native.Text(code, CrystalReceipt);
            code.Label("endText");
            code.B(0xA9, 0);
            code.L(0x9F, 0x7EA22F);
            code.Pop();
            code.B(0x6B);
            int offset = native.Emit(code, "CrystalClaim" + id) - 0xC00000;
            return checked((byte)context.eventHackMgr.registerNewEvent("Crafting Crystal " + id, offset));
        }

        private void ValidateCrystalPayload(Code code)
        {
            // Both previews share the packed format. The pickup-only preview
            // rejects purchased records rather than silently dropping bonuses.
            if (crystalPurchases) ValidatePurchasedRecords(code);
            else for (int offset = 0; offset < CrystalCraftingState.BalanceOffset; offset += 2)
            {
                code.L(0xAF, Payload + offset);
                code.If(0xD0, "invalid");
            }
            code.B(0xE2, 0x20);
            for (int offset = CrystalCraftingState.ClaimOffset + CrystalCraftingState.ClaimBytes;
                offset < CrystalCraftingState.PayloadSize; offset++)
            {
                code.L(0xAF, Payload + offset);
                code.If(0xD0, "invalid");
            }
            code.W(0xA0, 0); // LDY #0, popcount
            for (int i = 0; i < CrystalCraftingState.ClaimBytes; i++)
            {
                int bits = System.Math.Max(0, System.Math.Min(8, crystalClaims - i * 8));
                code.L(0xAF, CrystalClaims + i);
                if (bits < 8)
                {
                    code.B(0x29, 0x100 - (1 << bits)); // Reject unassigned claim IDs
                    code.If(0xD0, "invalid");
                    if (bits == 0) continue;
                    code.L(0xAF, CrystalClaims + i);
                }
                code.W(0xA2, bits);
                code.Label("claimBit" + i);
                code.B(0x4A, 0x90, 1, 0xC8, 0xCA); // LSR A; BCC skip INY; DEX
                code.If(0xD0, "claimBit" + i);
            }
            code.B(0x98); // TYA
            if (crystalPurchases)
            {
                code.B(0x38); // claims minus verified purchase count
                code.L(0xEF, Scratch + 4);
                code.If(0x90, "invalid");
            }
            code.L(0xCF, CrystalBalance);
            code.If(0xD0, "invalid");
        }

        private void ValidatePurchasedRecords(Code code)
        {
            code.W(0xA9, 0);
            code.L(0x8F, Scratch + 4);
            for (int weapon = 0; weapon < CrystalCraftingState.WeaponCount; weapon++)
            {
                code.W(0xA2, weapon * CrystalCraftingState.WeaponBytes);
                code.L(0xBF, Payload + 2);
                code.W(0x29, 0xFC00);
                code.If(0xD0, "invalid");
                CrystalAttributeTotal(code);
                code.W(0xC9, CrystalCraftingState.Describe(CraftingCategory.Attribute).Prices.Length + 1);
                code.If(0xB0, "invalid");
                AddPurchaseCount(code);
                foreach (CraftingCategory category in new[] { CraftingCategory.Element, CraftingCategory.Status,
                    CraftingCategory.EnemyType, CraftingCategory.Accuracy, CraftingCategory.Critical })
                {
                    CrystalCraftingState.Field field = CrystalCraftingState.Describe(category);
                    ReadCrystalField(code, field);
                    code.W(0xC9, field.Maximum + 1);
                    code.If(0xB0, "invalid");
                    if (CrystalCraftingState.IsSelection(category))
                    {
                        code.W(0xC9, 0);
                        code.If(0xF0, "empty" + weapon + category);
                        code.W(0xA9, 1);
                        code.Label("empty" + weapon + category);
                    }
                    AddPurchaseCount(code);
                }
            }
        }

        private static void AddPurchaseCount(Code code)
        {
            code.B(0x18);
            code.L(0x6F, Scratch + 4);
            code.L(0x8F, Scratch + 4);
        }
    }
}
