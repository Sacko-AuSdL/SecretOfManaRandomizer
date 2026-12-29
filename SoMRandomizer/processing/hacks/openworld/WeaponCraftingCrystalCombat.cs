using System;
using System.Linq;
using SoMRandomizer.processing.openworld;
using SoMRandomizer.processing.hacks.common.enhancement;

namespace SoMRandomizer.processing.hacks.openworld
{
    public sealed partial class WeaponCraftingNative
    {
        private int crystalFormOffsets;
        private const int ManaSwordForm = 17;

        private void InstallCrystalCombat(byte[] original)
        {
            const int table = 0x101000;
            bool generatedElements = ctx.workingData.hasSetting(WeaponRandomizer.ELEMENTS_TABLE_OFFSET_HIROM);
            if (generatedElements)
                Array.Clear(rom, ctx.workingData.getInt(WeaponRandomizer.ELEMENTS_TABLE_OFFSET_HIROM), 72);
            for (int form = 0; form < 72; form++)
            {
                int position = table + form * 12;
                bool temporarySword = form == ManaSwordForm;
                // This row is also addressable by a permanent rank-eight Sword.
                // The ordinary player read hooks below normalize that case.
                rom[position + 1] = temporarySword ? original[position + 1] : (byte)0;
                rom[position + 2] = (byte)((rom[position + 2] & 0xFC) | (temporarySword ? original[position + 2] & 3 : 0));
                rom[position + 5] = temporarySword ? original[position + 5] : (byte)0;
                rom[position + 6] = temporarySword ? original[position + 6] : (byte)0;
                rom[position + 7] = temporarySword ? original[position + 7] : (byte)CrystalCraftingState.AccuracyValue(0);
                rom[position + 9] = temporarySword ? original[position + 9] : (byte)0;
                rom[position + 10] = temporarySword ? original[position + 10] : (byte)0;
                rom[position + 11] = temporarySword ? original[position + 11] : (byte)80;
            }
            crystalFormOffsets = Data(Enumerable.Range(0, 72).Select(form => (byte)(form / 9 * 4)).ToArray());
            InstallCrystalAttributes();
            CrystalWeaponRead(0x49B2, 0x1007, CraftingCategory.Accuracy,
                Enumerable.Range(0, 3).Select(CrystalCraftingState.AccuracyValue).ToArray(), "Accuracy");
            CrystalWeaponRead(0x4A16, 0x1006, CraftingCategory.Critical,
                Enumerable.Range(0, 3).Select(CrystalCraftingState.CriticalValue).ToArray(), "Critical", add: true);
            CrystalWeaponRead(0x49F2, 0x1005, CraftingCategory.EnemyType,
                Enumerable.Range(0, 9).Select(id => id == 0 ? 0 : 1 << (id - 1)).ToArray(), "Species");
            CrystalWeaponRead(0x49E6, 0x1009, CraftingCategory.Status,
                CrystalCraftingState.StatusMasks, "Status", word: true);
            CrystalWeaponRead(0x456D, 0x100B, CraftingCategory.Status,
                CrystalCraftingState.StatusRates, "StatusRate", saberRate: true);
            CrystalWeaponRead(0x45BB, 0x100B, CraftingCategory.Status,
                CrystalCraftingState.StatusRates, "StatusRateAlternate", saberRate: true);
            InstallCrystalAffinity();
        }

        // A holds the actor offset. Return X = family record offset for
        // physical player actors only. Actor identity is independent of class.
        private void ResolveCrystalFamily(Code code, bool equipped = false)
        {
            code.W(0xC9, 0x600);
            code.If(0xB0, "native");
            code.B(0xAA);
            code.W(0x29, 0x1FF);
            code.If(0xD0, "native");
            code.L(0xBF, equipped ? 0x7EE1E8 : 0x7EE1E3);
            code.W(0x29, 255);
            code.W(0xC9, 72);
            code.If(0xB0, "native");
            code.W(0xC9, ManaSwordForm);
            code.If(0xD0, "ordinary");
            code.B(0x48);
            code.L(0xAF, 0x7ECC78);
            code.W(0x29, 255);
            code.If(0xF0, "untransformed");
            code.B(0x68);
            code.Jump("native");
            code.Label("untransformed");
            code.B(0x68);
            code.Label("ordinary");
            code.B(0xAA);
            code.L(0xBF, crystalFormOffsets);
            code.W(0x29, 255);
            code.B(0xAA);
        }

        private void CrystalWeaponRead(int site, int address, CraftingCategory category, int[] values,
            string tag, bool word = false, bool add = false, bool saberRate = false)
        {
            if (add) Require(site, 0xA0, (byte)address, (byte)(address >> 8), 0x18, 0x77, 0xC0);
            else Require(site, 0xA0, (byte)address, (byte)(address >> 8), 0xB7, 0xC0);
            int lookup = Data(values.SelectMany(value => word
                ? new[] { (byte)value, (byte)(value >> 8) } : new[] { (byte)value }).ToArray());
            var code = new Code();
            code.W(0xA0, address);
            code.Push();
            if (saberRate)
            {
                code.L(0xBF, 0x7EE19D);
                code.W(0x29, 255);
                code.If(0xD0, "native");
            }
            code.B(0x8A);
            ResolveCrystalFamily(code);
            ReadCrystalField(code, CrystalCraftingState.Describe(category));
            if (word) code.B(0x0A);
            code.B(0xAA);
            if (!word) code.B(0xE2, 0x20);
            code.L(0xBF, lookup);
            if (add) code.B(0x18, 0x63, 5); // add the saved native proficiency term
            code.B(0x83, 5); // substitute the saved accumulator, leaving hidden B intact
            code.Pop();
            code.B(0x6B);
            code.Label("native");
            code.Pop();
            if (add) code.B(0x18, 0x77, 0xC0);
            else code.B(0xB7, 0xC0);
            code.B(0x6B);
            Hook(site, Emit(code, "Crystal" + tag), 0x22, add ? 6 : 5);
        }

        private void InstallCrystalAttributes()
        {
            Require(0x4AFF, 0xA9, 0, 0xEB, 0x9B);
            int amounts = Data(Enumerable.Range(0, 4).Select(n => (byte)(n * CrystalCraftingState.AttributeBonus)).ToArray());
            var code = new Code();
            code.Push();
            code.B(0x9B, 0x8A);
            ResolveCrystalFamily(code, equipped: true);
            for (int stat = 0; stat < 5; stat++)
            {
                ReadCrystalField(code, CrystalCraftingState.Describe(CraftingCategory.Attribute, stat));
                code.B(0xDA, 0xAA, 0xE2, 0x20);
                code.L(0xBF, amounts);
                code.B(0xFA, 0x18, 0x79, 0x88 + stat, 0xE1);
                code.B(0xC9, WeaponCraftingRules.AttributeCap + 1);
                code.If(0x90, "cap" + stat);
                code.B(0xA9, WeaponCraftingRules.AttributeCap);
                code.Label("cap" + stat);
                code.B(0x99, 0x88 + stat, 0xE1);
                if (stat < 4) code.B(0xC2, 0x20);
            }
            // Same leaf ABI as native equipment and the accepted legacy hook.
            code.B(0x08, 0x68, 0x83, 7, 0xC2, 0x20, 0xB9, 0x8C, 0xE1);
            code.W(0x29, 255);
            code.B(0x83, 5, 0x98, 0x83, 1);
            code.Pop();
            code.L(0x5C, 0xC04B76);
            code.Label("native");
            code.Pop();
            code.B(0xA9, 0, 0xEB, 0x9B);
            code.L(0x5C, 0xC04B03);
            Hook(0x4AFF, Emit(code, "CrystalStats"), 0x5C);
        }

        private void InstallCrystalAffinity()
        {
            if (!crystalElementalDamage) return;
            Require(0x51FC, 0x22);
            int previous = Address(0x51FD);
            int bits = Data(Enumerable.Range(0, 9).Select(id =>
                WeaponCraftingRules.ElementBit((byte)(id == 0 ? 0 : 0x80 + id))).ToArray());
            var code = new Code();
            code.Push();
            code.B(0xB9, 0x95, 0xE1);
            code.W(0x29, 255);
            code.If(0xD0, "native");
            code.B(0x98);
            ResolveCrystalFamily(code);
            ReadCrystalField(code, CrystalCraftingState.Describe(CraftingCategory.Element));
            code.If(0xF0, "native");
            code.B(0xAA, 0xE2, 0x20);
            code.L(0xBF, bits);
            code.B(0x99, 0x95, 0xE1);
            code.Pop();
            code.L(0x22, previous);
            code.Push();
            code.B(0xE2, 0x20, 0xA9, 0, 0x99, 0x95, 0xE1);
            code.Pop();
            code.B(0x6B);
            code.Label("native");
            code.Pop();
            code.L(0x22, previous);
            code.B(0x6B);
            Hook(0x51FC, Emit(code, "CrystalAffinity"));
        }
    }
}
