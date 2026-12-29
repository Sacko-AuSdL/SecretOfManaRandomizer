using System;
using System.Collections.Generic;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.openworld;
using SoMRandomizer.processing.openworld.randomization;

namespace SoMRandomizer.processing.hacks.openworld
{
    public sealed partial class WeaponCraftingNative
    {
        private bool crystalPurchases;
        private bool crystalElementalDamage, crystalSpeciesDamage;
        private int crystalCommit;
        private readonly Dictionary<(CraftingCategory category, int option), (int quote, int buy)> crystalTransactions
            = new Dictionary<(CraftingCategory, int), (int, int)>();

        private enum CrystalResult { Success, Unowned, Full, NeedGold, NeedSeed, DamageDisabled, NeedCrystal }

        internal static void InstallCrystalRuntime(byte[] original, byte[] output, string seed, RandoSettings settings, RandoContext context)
        {
            var native = CreateCrystalRuntime(output, seed, context);
            native.crystalPurchases = true;
            native.crystalElementalDamage = settings.getBool(CommonSettings.PROPERTYNAME_WEAPON_ELEMENTAL_DAMAGE);
            native.crystalSpeciesDamage = settings.getBool(CommonSettings.PROPERTYNAME_ENEMY_SPECIES_DAMAGE);
            native.InstallPersistence();
            native.InstallCrystalTransactions();
            native.InstallCrystalCombat(original);
            native.InstallCrystalWorkshop(original);
            native.InstallCrystalStatus();
        }

        // Emit an indexed read of a field in the selected family. A and X
        // must be 16-bit. X is the family's four-byte record offset.
        private static void ReadCrystalField(Code code, CrystalCraftingState.Field field, int baseAddress = Payload)
        {
            code.L(0xBF, baseAddress + field.Offset);
            for (int bit = 0; bit < field.Bit; bit++) code.B(0x4A);
            code.W(0x29, field.Mask);
        }

        private void CrystalAttributeTotal(Code code)
        {
            code.W(0xA9, 0);
            code.L(0x8F, Sum);
            for (int attribute = 0; attribute < 5; attribute++)
            {
                ReadCrystalField(code, CrystalCraftingState.Describe(CraftingCategory.Attribute, attribute));
                code.B(0x18);
                code.L(0x6F, Sum);
                code.L(0x8F, Sum);
            }
        }

        private void InstallCrystalTransactions()
        {
            var commit = new Code();
            commit.Push();
            // Quote already validated the inputs. Buy invokes it again before
            // reaching this routine, so price and pending writes are never stale.
            Charge(commit);
            commit.B(0xC2, 0x20);
            commit.L(0xAF, Scratch + 2);
            commit.L(0x9F, Payload); // X already includes the field's byte offset
            commit.B(0xE2, 0x20);
            commit.L(0xAF, CrystalBalance);
            commit.B(0x3A);
            commit.L(0x8F, CrystalBalance);
            Refresh(commit);
            commit.Label("poor"); // defensive second affordability check in Charge
            commit.Pop();
            commit.B(0x6B);
            crystalCommit = Emit(commit, "CrystalCommit");

            foreach (CraftingCategory category in Enum.GetValues(typeof(CraftingCategory)))
            {
                int first = category == CraftingCategory.Attribute ? 0 : 1;
                int last = category == CraftingCategory.Attribute ? 4 : CrystalCraftingState.Describe(category).Maximum;
                for (int option = first; option <= last; option++)
                {
                    int quote = EmitCrystalQuote(category, option);
                    var buy = new Code();
                    buy.Push();
                    buy.L(0x22, quote);
                    buy.L(0xAF, Result);
                    buy.W(0x29, 255);
                    buy.If(0xD0, "done");
                    buy.L(0xAF, Scratch + 4);
                    buy.B(0xAA);
                    buy.L(0x22, crystalCommit);
                    buy.Label("done");
                    buy.Pop();
                    buy.B(0x6B);
                    crystalTransactions.Add((category, option), (quote, Emit(buy, "CrystalBuy" + category + option)));
                }
            }
        }

        private int EmitCrystalQuote(CraftingCategory category, int option)
        {
            CrystalCraftingState.Field field = CrystalCraftingState.Describe(category,
                category == CraftingCategory.Attribute ? option : 0);
            var code = new Code();
            code.Push();
            code.L(0xAF, Selected);
            code.W(0x29, 255);
            code.W(0xC9, CrystalCraftingState.WeaponCount);
            code.If(0xB0, "unowned");
            code.B(0xAA);
            code.L(0xBF, 0x7ECC54);
            code.W(0x29, 63);
            code.W(0xC9, 9);
            code.If(0xB0, "unowned");
            code.B(0x8A, 0x0A, 0x0A, 0xAA);

            if (category == CraftingCategory.Attribute) CrystalAttributeTotal(code);
            else ReadCrystalField(code, field);
            if (CrystalCraftingState.IsSelection(category))
            {
                code.If(0xD0, "full");
                if (category == CraftingCategory.Element)
                {
                    if (!crystalElementalDamage) code.Jump("disabled");
                    code.L(0xAF, 0x7ECF00 + WeaponCraftingRules.SeedFlag((byte)(0x80 + option)));
                    code.W(0x29, 15);
                    code.W(0xC9, 2);
                    code.If(0x90, "seed");
                }
                if (category == CraftingCategory.EnemyType && !crystalSpeciesDamage) code.Jump("disabled");
                code.W(0xA9, 0);
            }
            else if (category != CraftingCategory.Attribute)
            {
                code.W(0xC9, option - 1);
                code.If(0xD0, "full");
            }
            code.W(0xC9, field.Prices.Length);
            code.If(0xB0, "full");
            code.B(0xA8);
            for (int stage = 0; stage < field.Prices.Length; stage++)
            {
                code.W(0xC0, stage);
                code.If(0xD0, "price" + stage);
                code.W(0xA9, field.Prices[stage]);
                code.L(0x8F, Price);
                code.Jump("prepare");
                code.Label("price" + stage);
            }
            code.Jump("full");
            code.Label("prepare");

            // Attribute and stage upgrades increment a validated field without
            // spilling into its neighbour. Permanent selections start empty.
            code.L(0xBF, Payload + field.Offset);
            code.B(0x18);
            code.W(0x69, (CrystalCraftingState.IsSelection(category) ? option : 1) << field.Bit);
            code.L(0x8F, Scratch + 2);
            code.B(0x8A, 0x18);
            code.W(0x69, field.Offset);
            code.L(0x8F, Scratch + 4);
            code.L(0xAF, CrystalBalance);
            code.W(0x29, 255);
            code.If(0xF0, "crystal");
            code.L(0xAF, 0x7ECC6C);
            code.W(0x29, 255);
            code.If(0xD0, "success");
            code.L(0xAF, 0x7ECC6A);
            code.L(0xCF, Price);
            code.If(0x90, "gold");
            code.Label("success");
            code.W(0xA9, (int)CrystalResult.Success);
            code.Jump("result");
            foreach (var error in new[] { ("unowned", CrystalResult.Unowned), ("full", CrystalResult.Full),
                ("seed", CrystalResult.NeedSeed), ("disabled", CrystalResult.DamageDisabled),
                ("crystal", CrystalResult.NeedCrystal), ("gold", CrystalResult.NeedGold) })
            {
                code.Label(error.Item1);
                code.W(0xA9, (int)error.Item2);
                code.Jump("result");
            }
            code.Label("result");
            code.B(0xE2, 0x20);
            code.L(0x8F, Result);
            code.Pop();
            code.B(0x6B);
            return Emit(code, "CrystalQuote" + category + option);
        }
    }
}
