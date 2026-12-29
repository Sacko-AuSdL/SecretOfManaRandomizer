using System;
using SoMRandomizer.processing.openworld;

namespace SoMRandomizer.processing.hacks.openworld
{
    public sealed partial class WeaponCraftingNative
    {
        private const int WeaponStatusBuffer = 0x7E9C00;
        private static readonly string[] CrystalShortElements =
            { "", "Earth", "Water", "Fire", "Light", "Wind", "Dark", "Moon", "Wood" };

        private void InstallCrystalStatus()
        {
            var code = new Code();
            code.B(0x08, 0xC2, 0x20, 0x48, 0x8A);
            code.L(0x8F, Scratch);
            code.B(0x68, 0x28);
            if (rom[0x76495] == 0x22) code.L(0x22, Address(0x76496));
            else
            {
                Require(0x76495, 0xE2, 0x20, 0x20, 0xB7, 0x6A);
                // Vanilla descriptions describe bonuses forging no longer grants.
                code.B(0xE2, 0x20);
            }
            code.Push();
            // Same high-resolution buffer and cursor rule as the existing
            // workshop. The appended summary is bounded below 96 bytes.
            code.W(0xE0, 0x300);
            code.If(0xB0, "done");
            code.L(0xAF, 0x7EA211);
            code.W(0x29, 255);
            code.W(0xC9, 8);
            code.If(0xB0, "done");
            code.B(0x0A, 0x0A);
            code.L(0x8F, Scratch + 2);
            code.B(0xDA, 0xAA);
            code.L(0xBF, Payload);
            code.L(0x1F, Payload + 2);
            code.B(0xFA);
            code.If(0xF0, "done");
            code.B(0x8A, 0x38);
            code.L(0xEF, Scratch);
            code.If(0xF0, "begin");
            code.W(0x29, 32);
            code.If(0xD0, "half");
            code.B(0xE2, 0x20);
            Text(code, "\n", WeaponStatusBuffer);
            code.Label("half");
            code.B(0xE2, 0x20);
            Text(code, "\n", WeaponStatusBuffer);
            code.Label("begin");
            code.B(0xE2, 0x20);
            for (int row = 0; row < 3; row++)
            {
                code.B(0xA9, 0);
                code.L(0x8F, Attribute);
                if (row == 0)
                {
                    CrystalStatusToken(code, CraftingCategory.Status, 0, id => CrystalCraftingState.StatusNames[id]);
                    CrystalStatusToken(code, CraftingCategory.Element, 0, id => CrystalShortElements[id]);
                    CrystalStatusToken(code, CraftingCategory.EnemyType, 0, id => CrystalOption(CraftingCategory.EnemyType, id, true));
                }
                if (row == 1)
                    for (int stat = 0; stat < 5; stat++)
                    {
                        int attribute = stat;
                        CrystalStatusToken(code, CraftingCategory.Attribute, attribute,
                            count => Abbreviations[attribute] + " " + count * CrystalCraftingState.AttributeBonus);
                    }
                if (row == 2)
                {
                    CrystalStatusToken(code, CraftingCategory.Accuracy, 0, stage => stage == 1 ? "Incr Accuracy" : "Max Accuracy");
                    CrystalStatusToken(code, CraftingCategory.Critical, 0, stage => stage == 1 ? "Incr Crit" : "High Crit");
                }
                code.L(0xAF, Attribute);
                code.If(0xF0, "blank" + row);
                Text(code, "\n", WeaponStatusBuffer);
                code.Label("blank" + row);
            }
            code.Label("done");
            code.B(0xE2, 0x20, 0xA9, 0);
            code.L(0x9F, WeaponStatusBuffer);
            code.B(0xC2, 0x20, 0x8A, 0x83, 3);
            code.Pop();
            code.B(0x6B);
            Hook(0x76495, Emit(code, "CrystalWeaponStatus"), 0x22, 5);
        }

        private void CrystalStatusToken(Code code, CraftingCategory category, int attribute, Func<int, string> getText)
        {
            string key = category.ToString() + attribute;
            code.B(0xC2, 0x20, 0xDA);
            code.L(0xAF, Scratch + 2);
            code.B(0xAA);
            var field = CrystalCraftingState.Describe(category, attribute);
            ReadCrystalField(code, field);
            code.B(0xFA, 0xE2, 0x20, 0xC9, 0);
            code.If(0xF0, "skip" + key);
            code.B(0x48);
            code.L(0xAF, Attribute);
            code.If(0xD0, "separator" + key);
            code.B(0xA9, 0x5C);
            code.L(0x9F, WeaponStatusBuffer);
            code.B(0xE8, 0xA9, 0);
            code.L(0x9F, WeaponStatusBuffer);
            code.B(0xE8);
            code.Jump("write" + key);
            code.Label("separator" + key);
            Text(code, " / ", WeaponStatusBuffer);
            code.Label("write" + key);
            code.B(0xA9, 1);
            code.L(0x8F, Attribute);
            code.B(0x68);
            for (int value = 1; value <= field.Maximum; value++)
            {
                code.B(0xC9, value);
                code.If(0xD0, "token" + key + value);
                Text(code, getText(value), WeaponStatusBuffer);
                code.Jump("skip" + key);
                code.Label("token" + key + value);
            }
            code.Label("skip" + key);
        }
    }
}
