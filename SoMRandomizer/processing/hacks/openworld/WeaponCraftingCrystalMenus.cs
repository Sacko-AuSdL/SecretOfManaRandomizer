using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;
using SoMRandomizer.processing.openworld;

namespace SoMRandomizer.processing.hacks.openworld
{
    public sealed partial class WeaponCraftingNative
    {
        private void InstallCrystalWeaponPicker()
        {
            Require(0x7AB5, 0x22, 0x08, 0xCF, 0xD0);
            var code = new Code();
            ActiveGuard(code);
            code.L(0xAF, RingMode);
            code.W(0x29, 255);
            code.If(0xF0, "weapon");
            code.L(0x22, 0xC06BE2);
            code.B(0xC2, 0x30);
            ReadCrystalRingChoice(code, 0x7E1835);
            code.B(0xE2, 0x20);
            code.L(0x8F, RingChoice);
            code.L(0x22, InstallCrystalInlinePurchase());
            code.If(0xB0, "chosen");
            code.Jump("back");
            code.Label("weapon");
            code.L(0x22, 0xC07C4C);
            code.B(0xC2, 0x20);
            code.L(0xAF, 0x7E1843);
            code.W(0x29, 255);
            code.W(0xC9, 8);
            code.If(0xB0, "back");
            code.B(0xAA);
            code.L(0xBF, 0x7ECC54);
            code.W(0x29, 63);
            code.W(0xC9, 9);
            code.If(0xB0, "back");
            code.B(0x8A, 0xE2, 0x20);
            code.L(0x8F, Selected);
            code.B(0xA9, 0);
            code.L(0x8F, RingChoice);
            code.Label("chosen");
            code.Pop();
            code.L(0x5C, 0xC07B76);
            code.Label("back");
            code.Pop();
            code.L(0x5C, 0xC07B0C);
            code.Label("native");
            code.Pop();
            code.L(0x22, 0xD0CF08);
            code.L(0x5C, 0xC07AB9);
            Hook(0x7AB5, Emit(code, "RingConfirm"), 0x5C);
            InstallCrystalActionTail();

            // Crafting is independent of forge rank. The selected ID is still
            // validated against the owned-weapon table before exiting the ring.
            Require(0x19FCC1, 0xC2, 0x30, 0xE2, 0x20);
            code = new Code();
            ActiveGuard(code);
            code.Pop();
            code.L(0x5C, 0xD9FCF1);
            code.Label("native");
            code.Pop();
            code.B(0xC2, 0x30, 0xE2, 0x20);
            code.L(0x5C, 0xD9FCC5);
            Hook(0x19FCC1, Emit(code, "RingAvailability"), 0x5C);
            Require(0x10D5F3, 0xE2, 0x30, 0xAD, 0x47, 0x18);
            code = new Code();
            ActiveGuard(code);
            code.L(0x22, PrepareInfo());
            code.Pop();
            code.L(0x5C, 0xD0D318);
            code.Label("native");
            code.Pop();
            code.B(0xE2, 0x30, 0xAD, 0x47, 0x18);
            code.L(0x5C, 0xD0D5F8);
            Hook(0x10D5F3, Emit(code, "RingDetails"), 0x5C, 5);
            InstallRingPanel();
        }

        // Unused tail of the transient OBJ backup in slot-two padding.
        // Each ring starts with a fresh latch and quote. These bytes are not saved.
        private const int CrystalPending = MenuSpriteBackup + 96;
        private const int CrystalNotice = CrystalPending + 1;
        private const int CrystalHeld = CrystalPending + 2;
        private const int CrystalCursor = CrystalPending + 3;
        private const int CrystalQuotedPrice = CrystalPending + 4;
        private const int CrystalQuoteOwner = CrystalPending + 6;
        private const int CrystalSkipNativeTail = CrystalPending + 7;
        private const int CrystalNoSeeds = 7, CrystalInfused = 8;
        private int crystalInlineInput, crystalQuoteStream, crystalNoticeStream, crystalNoSeedsStream, crystalInfusedStream;
        private int crystalBlinkStart, crystalBlinkStop, crystalElementAvailability;

        private static void RequestCrystalPanel(Code code)
        {
            code.B(0xE2, 0x20, 0xA9, 4);
            code.L(0x0F, 0x7E1802);
            code.L(0x8F, 0x7E1802);
        }

        private int BuildCrystalInlineInput()
        {
            var code = new Code();
            code.Push();
            code.L(0xAF, RingActive);
            code.W(0x29, 255);
            code.W(0xC9, 1);
            code.If(0xD0, "done");

            // Invalidate a quote when a direction is pressed or the native cursor
            // moved. Native Y exits only if there is no pending confirmation.
            code.L(0xAF, 0x7E1800);
            code.W(0x89, 0x4000);
            code.If(0xD0, "buttons");
            code.W(0x29, 0x0F00);
            code.If(0xD0, "clear");
            code.L(0xAF, 0x7E180A);
            code.B(0xE2, 0x20);
            code.L(0xCF, CrystalCursor);
            code.If(0xF0, "buttons");
            code.Label("clear");
            code.B(0xE2, 0x20);
            code.L(0xAF, CrystalPending);
            code.L(0x0F, CrystalNotice);
            code.If(0xF0, "buttons");
            Zero(code, CrystalPending, 2);
            code.L(0x22, crystalBlinkStop);
            RequestCrystalPanel(code);

            // Debounce native B and Y independently.
            code.Label("buttons");
            code.B(0xC2, 0x20);
            code.L(0xAF, 0x7E1800);
            code.B(0xEB, 0xE2, 0x20, 0x29, 0xC0, 0x48);
            code.L(0x4F, CrystalHeld);
            code.B(0x23, 1);
            code.B(0xAA, 0x68);
            code.L(0x8F, CrystalHeld);
            code.B(0x8A, 0x89, 0x40);
            code.If(0xF0, "suppressHeld");
            code.L(0xAF, CrystalPending);
            code.If(0xF0, "cancelRing");
            Zero(code, CrystalPending, 2);
            code.L(0x22, crystalBlinkStop);
            RequestCrystalPanel(code);
            code.B(0xA2, 0, 0);
            code.Jump("suppressHeld");
            code.Label("cancelRing");
            code.W(0xA2, 0x40);
            code.Label("suppressHeld");
            code.L(0xAF, 0x7E1801);
            code.B(0x89, 0x0F);
            code.If(0xF0, "apply");
            code.B(0x8A, 0x29, 0x7F, 0xAA);
            code.Label("apply");
            code.B(0x8A, 0x48);
            code.L(0xAF, 0x7E1801);
            code.B(0x29, 0x3F, 0x03, 1);
            code.L(0x8F, 0x7E1801);
            code.B(0x68);
            code.Label("done");
            code.Pop();
            code.B(0x6B);
            return Emit(code, "CrystalInlineInput");
        }

        private int InstallCrystalInlinePurchase()
        {
            var code = new Code();
            code.Push();
            // The ring uses bank 00. Calls to the validated transaction and native
            // equipment refresh use the same 7E bank as the workshop event.
            code.B(0x8B, 0xE2, 0x20, 0xA9, 0x7E, 0x48, 0xAB);
            code.L(0xAF, RingMode);
            code.B(0xC9, CrystalCategoryRing);
            code.If(0xF0, "stage");
            code.Jump("dispatch");
            code.Label("stage");
            code.L(0xAF, RingChoice);
            code.B(0xC9, (int)CraftingCategory.Element);
            code.If(0xD0, "category");
            code.L(0x22, crystalElementAvailability);
            code.L(0xAF, CrystalNotice);
            code.If(0xD0, "rejected");
            code.Jump("open");
            code.Label("category");
            code.B(0xC9, (int)CraftingCategory.Accuracy);
            code.If(0x90, "open");
            code.Label("dispatch");

            int token = 0;
            foreach (var transaction in crystalTransactions)
            {
                token++;
                var (category, option) = transaction.Key;
                string next = "transaction" + token;
                bool stage = category == CraftingCategory.Accuracy || category == CraftingCategory.Critical;
                code.L(0xAF, RingMode);
                code.B(0xC9, stage ? CrystalCategoryRing : CrystalFirstBonusRing + (int)category);
                code.If(0xD0, next);
                code.L(0xAF, RingChoice);
                code.B(0xC9, stage ? (int)category : category == CraftingCategory.Attribute ? option : option - 1);
                code.If(0xD0, next);
                if (stage)
                {
                    code.B(0xC2, 0x20);
                    code.L(0xAF, Selected);
                    code.W(0x29, 7);
                    code.B(0x0A, 0x0A, 0xAA);
                    ReadCrystalField(code, CrystalCraftingState.Describe(category));
                    code.B(0xE2, 0x20, 0xC9, option - 1);
                    code.If(0xD0, next);
                }

                code.L(0x22, transaction.Value.quote);
                code.B(0xE2, 0x20);
                code.L(0xAF, Result);
                code.If(0xD0, "rejected");
                code.L(0xAF, CrystalPending);
                code.B(0xC9, token);
                code.If(0xD0, "quote" + token);
                code.L(0xAF, Selected);
                code.L(0xCF, CrystalQuoteOwner);
                code.If(0xD0, "quote" + token);
                code.B(0xC2, 0x20);
                code.L(0xAF, Price);
                code.L(0xCF, CrystalQuotedPrice);
                code.If(0xD0, "quote" + token);
                code.L(0x22, transaction.Value.buy);
                code.B(0xE2, 0x20);
                code.L(0xAF, Result);
                code.If(0xD0, "rejected");
                code.Jump("bought");

                code.Label("quote" + token);
                code.B(0xC2, 0x20);
                code.L(0xAF, Price);
                code.L(0x8F, CrystalQuotedPrice);
                code.B(0xE2, 0x20, 0xA9, token);
                code.L(0x8F, CrystalPending);
                code.L(0xAF, Selected);
                code.L(0x8F, CrystalQuoteOwner);
                code.L(0xAF, 0x7E180A);
                code.L(0x8F, CrystalCursor);
                code.B(0xA9, 0);
                code.L(0x8F, CrystalNotice);
                code.Jump("selected");
                code.Label(next);
            }
            code.B(0xA9, (int)CrystalResult.Full);
            code.Label("bought");
            code.B(0xAB);
            code.L(0x22, 0xD0CF28); // Native successful shop purchase, effect $2C
            code.L(0xAF, RingMode);
            code.B(0xC9, CrystalFirstBonusRing + (int)CraftingCategory.Element);
            code.If(0xF0, "infusionBought");
            code.B(0xA9, 0);
            code.Jump("clear");
            code.Label("infusionBought");
            // Refresh the native list in place so the current ring displays
            // only its installed infusion after the permanent purchase.
            Zero(code, CrystalPending, 2);
            code.L(0x22, crystalBlinkStop);
            code.Jump("handled");
            code.Label("rejected");
            code.B(0xAB);
            code.Label("clear");
            code.L(0x8F, CrystalNotice);
            code.L(0xAF, 0x7E180A);
            code.L(0x8F, CrystalCursor);
            Zero(code, CrystalPending, 1);
            code.L(0x22, crystalBlinkStop);
            code.Jump("stay");
            code.Label("selected");
            code.B(0xAB);
            code.L(0x22, 0xD0CF08); // Native selection sound
            code.L(0x22, crystalBlinkStart);
            code.Label("stay");
            code.B(0xA9, 1);
            code.L(0x8F, CrystalSkipNativeTail);
            code.Label("handled");
            // Only a selection that actually closes a ring owns its event
            // result. A later Y must still report the native cancel sentinel.
            code.B(0xA9, 255);
            code.L(0x8F, RingChoice);
            RequestCrystalPanel(code);
            code.Pop();
            code.B(0x18, 0x6B);
            code.Label("open");
            code.B(0xAB);
            code.Pop();
            code.B(0x38, 0x6B);
            return Emit(code, "CrystalInlinePurchase");
        }

        private int CrystalBlinkRoutine(int nativeEntry)
        {
            int call = ShortBridge(nativeEntry, 0xC00078);
            var code = new Code();
            code.Push();
            code.L(0x22, call);
            code.Pop();
            code.B(0x6B);
            return Emit(code, nativeEntry == 0xC0794A ? "CrystalBlinkStart" : "CrystalBlinkStop");
        }

        private int BuildCrystalElementAvailability()
        {
            var code = new Code();
            code.Push();
            code.L(0xAF, Selected);
            code.W(0x29, 7);
            code.B(0x0A, 0x0A, 0xAA);
            ReadCrystalField(code, CrystalCraftingState.Describe(CraftingCategory.Element));
            code.If(0xD0, "infused");
            code.B(0xE2, 0x20);
            if (crystalElementalDamage)
            {
                for (int n = 1; n <= 8; n++)
                {
                    ReadCrystalSeed(code, n);
                    code.If(0xB0, "open");
                }
                code.B(0xA9, CrystalNoSeeds);
            }
            else code.B(0xA9, (int)CrystalResult.DamageDisabled);
            code.Jump("done");
            code.Label("open");
            code.B(0xA9, 0);
            code.Jump("done");
            code.Label("infused");
            code.B(0xE2, 0x20, 0xA9, CrystalInfused);
            code.Label("done");
            code.L(0x8F, CrystalNotice);
            code.Pop();
            code.B(0x6B);
            return Emit(code, "CrystalElementAvailability");
        }

        private static void ReadCrystalSeed(Code code, int option)
        {
            code.L(0xAF, 0x7ECF00 + WeaponCraftingRules.SeedFlag((byte)(0x80 + option)));
            code.B(0x29, 15, 0xC9, 2);
        }

        private void InstallCrystalActionTail()
        {
            // The native forge tail rebuilds the weapon list at index zero.
            // A consumed inline action only needs the native per-frame cleanup.
            Require(0x68AC, 0xAD, 0x26, 0x18, 0xD0, 0x05);
            var code = new Code();
            ActiveGuard(code, true);
            code.L(0xAF, CrystalSkipNativeTail);
            code.W(0x29, 255);
            code.If(0xF0, "native");
            Zero(code, CrystalSkipNativeTail, 1);
            code.Pop();
            code.L(0x5C, 0xC068E0);
            code.Label("native");
            code.Pop();
            code.B(0xAD, 0x26, 0x18);
            code.If(0xD0, "opened");
            code.L(0x5C, 0xC068B1);
            code.Label("opened");
            code.L(0x5C, 0xC068B6);
            Hook(0x68AC, Emit(code, "CrystalActionTail"), 0x5C, 5);
        }

        private void CrystalLetterGuard(Code code)
        {
            ActiveGuard(code, true);
            code.L(0xAF, RingMode);
            code.W(0x29, 255);
            code.W(0xC9, CrystalFirstBonusRing + (int)CraftingCategory.Element);
            code.If(0xF0, "native");
        }

        private void InstallCrystalLetterPalettes()
        {
            // The original letter ring used the party's white/dark ramp and
            // bypassed the native equipment palette borrowing for these glyphs.
            foreach (var (offset, resume, finish, displaced) in new[]
            {
                (0x10CD8E, 0xD0CD93, 0xD0CDF8, new byte[] { 0xC2, 0x30, 0xAD, 0x47, 0x18 }),
                (0x10CB1F, 0xD0CB24, 0, new byte[] { 0xC2, 0x30, 0xA2, 0x02, 0x07 })
            })
            {
                Require(offset, displaced);
                var code = new Code();
                CrystalLetterGuard(code);
                code.L(0x22, menuPaletteRestore);
                code.Pop();
                if (finish != 0) code.L(0x5C, finish);
                else code.B(0x6B);
                code.Label("native");
                code.Pop();
                code.B(displaced.Select(value => (int)value).ToArray());
                code.L(0x5C, resume);
                Hook(offset, Emit(code), 0x5C, 5);
            }

            Require(0x7069, 0x95, 0x06, 0xAD, 0x10, 0x18);
            var oam = new Code();
            CrystalLetterGuard(oam);
            oam.B(0xA3, 5);
            oam.W(0x29, 0xF1FF);
            oam.W(0x09, 0x0200);
            oam.B(0x83, 5);
            oam.Label("native");
            oam.Pop();
            oam.B(0x95, 0x06, 0xAD, 0x10, 0x18);
            oam.L(0x5C, 0xC0706E);
            Hook(0x7069, Emit(oam, "CrystalLetterPalette"), 0x5C, 5);
        }

        private void InstallCrystalLetterIcons(byte[] original)
        {
            var glyphGroups = CrystalGlyphLabels();
            int glyphs = Data(glyphGroups.Where(group => group != null).SelectMany(group => group)
                .SelectMany(label => AttributeGlyph(original, label, -1, true)).ToArray());
            Require(0x10CA6E, 0xC2, 0x30, 0x29, 0xFF, 0);
            var code = new Code();
            CrystalLetterGuard(code);
            int glyphOffset = 0;
            for (int n = 0; n < glyphGroups.Length; n++)
            {
                if (glyphGroups[n] == null) continue;
                code.W(0xC9, CrystalCategoryRing + n);
                code.If(0xD0, "glyphRing" + n);
                code.B(0x8A, 0x38);
                code.W(0xE9, 0x1880);
                code.W(0xC9, glyphGroups[n].Length * 2);
                code.If(0xB0, "native");
                code.B(0x18);
                code.W(0x69, glyphOffset * 2);
                code.Jump("copy");
                code.Label("glyphRing" + n);
                glyphOffset += glyphGroups[n].Length;
            }
            code.Jump("native");
            code.Label("copy");
            for (int shift = 0; shift < 6; shift++) code.B(0x0A);
            code.B(0xAA);
            code.W(0xA0, 0);
            code.Label("word");
            code.L(0xBF, glyphs);
            code.B(0x99, 0, 0x19, 0xE8, 0xE8, 0xC8, 0xC8);
            code.W(0xC0, 128);
            code.If(0x90, "word");
            code.Pop();
            code.L(0x5C, 0xD0D318);
            code.Label("native");
            code.Pop();
            code.B(0xC2, 0x30);
            code.W(0x29, 255);
            code.L(0x5C, 0xD0CA73);
            Hook(0x10CA6E, Emit(code, "CrystalLetterIcon"), 0x5C, 5);
        }

        private const int CrystalCategoryRing = 1;
        private const int CrystalFirstBonusRing = 2;

        private static void ReadCrystalRingChoice(Code code, int cursor)
        {
            code.L(0xAF, cursor);
            code.W(0x29, 255);
            code.B(0x0A, 0xAA);
            code.L(0xBF, 0x7E18A0);
            code.W(0x29, 255);
            code.B(0x4A, 0x4A, 0x3A);
        }

        private string[][] CrystalRingLabels() => new[]
        {
            new[] { "Attributes", "Element", "Status", "Enemy Type", "Accuracy", "Critical Hit" },
            Abbreviations,
            Enumerable.Range(1, 8).Select(n => CrystalOption(CraftingCategory.Element, n, true)).ToArray(),
            CrystalCraftingState.StatusNames.Skip(1).ToArray(),
            Enumerable.Range(1, 8).Select(n => CrystalOption(CraftingCategory.EnemyType, n, true)).ToArray()
        };

        private string[][] CrystalGlyphLabels() => new[]
        {
            new[] { "A", "E", "S", "T", "AC", "CR" },
            Abbreviations,
            null,
            new[] { "PSN", "SLW", "ENG" },
            new[] { "HUM", "PLT", "INS", "BST", "REP", "UND", "SPI", "DRG" }
        };

        private void InstallCrystalBonusRings(byte[] original, string[][] labels)
        {
            int Spirit(int n) => NativeIcon(original, 1, Enumerable.Range(0, 8)
                .First(i => SpellShuffleAssignments.getSpiritFamilyByIndex(i) == 0x81 + n));
            var glyphs = CrystalGlyphLabels();
            int[][] icons = labels.Select((entries, ring) => glyphs[ring] == null
                ? Enumerable.Range(0, 8).Select(Spirit).ToArray()
                : Enumerable.Repeat(NativeIcon(original, 3, 0), entries.Length).ToArray()).ToArray();

            Require(0x10CFC1, 0xE2, 0x20, 0xAD, 0x47, 0x18);
            var code = new Code();
            ActiveGuard(code, true);
            code.W(0xA9, 0);
            for (int i = 0; i < 32; i += 2) code.L(0x8F, 0x7E18A0 + i);
            code.L(0x8F, 0x7E182E);
            code.B(0xE2, 0x20);
            code.L(0x8F, 0x7E1846);
            code.W(0xA0, 0);
            for (int ring = 0; ring < icons.Length; ring++)
            {
                if (icons[ring].Length != labels[ring].Length || icons[ring].Length > 8)
                    throw new InvalidOperationException("Invalid native Crafting ring capacity.");
                code.B(0xE2, 0x20);
                code.L(0xAF, RingMode);
                code.B(0xC9, CrystalCategoryRing + ring);
                code.If(0xD0, "ring" + ring);
                if (glyphs[ring] == null)
                {
                    code.B(0xC2, 0x20);
                    code.L(0xAF, Selected);
                    code.W(0x29, 7);
                    code.B(0x0A, 0x0A, 0xAA);
                    ReadCrystalField(code, CrystalCraftingState.Describe(CraftingCategory.Element));
                    code.B(0xE2, 0x20);
                    code.L(0x8F, Scratch);
                }
                for (int n = 0; n < icons[ring].Length; n++)
                {
                    if (glyphs[ring] == null)
                    {
                        code.B(0xE2, 0x20);
                        code.L(0xAF, Scratch);
                        code.If(0xF0, "testSeed" + n);
                        code.B(0xC9, n + 1);
                        code.If(0xD0, "seed" + n);
                        code.Jump("showSeed" + n);
                        code.Label("testSeed" + n);
                        ReadCrystalSeed(code, n + 1);
                        code.If(0x90, "seed" + n);
                        code.Label("showSeed" + n);
                    }
                    RingEntry(code, icons[ring][n], n + 1);
                    if (glyphs[ring] == null) code.Label("seed" + n);
                }
                code.Jump("end");
                code.Label("ring" + ring);
            }
            code.Label("end");
            code.B(0xC2, 0x20, 0x98, 0x18);
            code.W(0x69, 0x1880);
            code.B(0x83, 1);
            code.Pop();
            code.L(0x5C, 0xD0D318);
            code.Label("native");
            code.Pop();
            code.B(0xE2, 0x20, 0xAD, 0x47, 0x18);
            code.L(0x5C, 0xD0CFC6);
            Hook(0x10CFC1, Emit(code, "CrystalRingList"), 0x5C, 5);

            Require(0x10D3F0, 0xE2, 0x20, 0xAD, 0x03, 0x18);
            code = new Code();
            ActiveGuard(code, true);
            code.W(0xA9, 0);
            for (int i = 0; i < 22; i += 2) code.L(0x8F, 0x7E19D2 + i);
            ReadCrystalRingChoice(code, 0x7E180A);
            code.L(0x8F, Scratch);
            for (int ring = 0; ring < labels.Length; ring++)
            {
                code.L(0xAF, RingMode);
                code.W(0x29, 255);
                code.W(0xC9, CrystalCategoryRing + ring);
                code.If(0xD0, "label" + ring);
                for (int n = 0; n < labels[ring].Length; n++)
                {
                    string next = "entry" + ring + "_" + n;
                    code.L(0xAF, Scratch);
                    code.W(0xC9, n);
                    code.If(0xD0, next);
                    code.W(0xA2, 0);
                    code.B(0xE2, 0x20);
                    Text(code, labels[ring][n], 0x7E19D2);
                    code.Jump("done");
                    code.Label(next);
                }
                code.Jump("done");
                code.Label("label" + ring);
            }
            code.Label("done");
            code.Pop();
            code.L(0x5C, 0xD0D318);
            code.Label("native");
            code.Pop();
            code.B(0xE2, 0x20, 0xAD, 0x03, 0x18);
            code.L(0x5C, 0xD0D3F5);
            Hook(0x10D3F0, Emit(code, "CrystalRingLabel"), 0x5C, 5);
        }

        private byte CrystalCommand(string label, int address, bool prints = false)
        {
            return checked((byte)ctx.eventHackMgr.registerNewEvent(label, address - 0xC00000, prints));
        }

        private static void CrystalCall(EventScript e, byte command) => e.Add(0x57, command);

        private void CrystalText(Code code, string text)
        {
            if (VanillaEventUtil.getBytes(text).Count > 12)
                throw new InvalidOperationException("Workshop substitution exceeds 12 characters: " + text);
            Text(code, text);
        }

        private int CrystalFormat(int address, Func<int, string> text, int max, string label,
            bool selectedField = false, CraftingCategory category = CraftingCategory.Attribute, int attribute = 0)
        {
            var code = new Code();
            code.Push();
            if (selectedField)
            {
                code.L(0xAF, Selected);
                code.W(0x29, 255);
                code.W(0xC9, 8);
                code.If(0xB0, "empty");
                code.B(0x0A, 0x0A, 0xAA);
                if (category == CraftingCategory.Attribute && attribute >= 5)
                {
                    CrystalAttributeTotal(code);
                    code.L(0xAF, Sum);
                }
                else ReadCrystalField(code, CrystalCraftingState.Describe(category, attribute));
            }
            else
            {
                code.L(0xAF, address);
                code.W(0x29, 255);
            }
            code.W(0xA2, 0);
            code.B(0xE2, 0x20);
            for (int n = 0; n <= max; n++)
            {
                code.B(0xC9, n);
                code.If(0xD0, "choice" + n);
                CrystalText(code, text(n));
                code.Jump("end");
                code.Label("choice" + n);
            }
            code.Jump("end");
            code.Label("empty");
            code.W(0xA2, 0);
            code.B(0xE2, 0x20);
            code.Label("end");
            code.B(0xA9, 0);
            code.L(0x9F, 0x7EA22F);
            code.Pop();
            code.B(0x6B);
            return Emit(code, label);
        }

        private int CrystalCategoryStatus()
        {
            int accuracy = CrystalFormat(0, n => new[] { "75 to 85", "85 to 100", "100 Limit" }[n],
                2, "CrystalAccuracyProgress", true, CraftingCategory.Accuracy);
            int critical = CrystalFormat(0, n => n == 2 ? "2/2 Limit" : "Stage " + n + "/2",
                2, "CrystalCriticalProgress", true, CraftingCategory.Critical);
            var code = new Code();
            code.Push();
            code.L(0xAF, Detail);
            code.W(0x29, 255);
            code.W(0xC9, (int)CraftingCategory.Accuracy);
            code.If(0xD0, "critical");
            code.L(0x22, accuracy);
            code.Jump("end");
            code.Label("critical");
            code.W(0xC9, (int)CraftingCategory.Critical);
            code.If(0xD0, "empty");
            code.L(0x22, critical);
            code.Jump("end");
            code.Label("empty");
            code.B(0xE2, 0x20, 0xA9, 0);
            code.L(0x8F, 0x7EA22F);
            code.Label("end");
            code.Pop();
            code.B(0x6B);
            return Emit(code, "CrystalCategoryStatus");
        }

        private int CrystalAttributeBonus()
        {
            var code = new Code();
            code.Push();
            code.L(0xAF, Selected);
            code.W(0x29, 7);
            code.B(0x0A, 0x0A, 0xAA);
            for (int n = 0; n < Abbreviations.Length; n++)
            {
                code.L(0xAF, Detail);
                code.W(0x29, 255);
                code.W(0xC9, n);
                code.If(0xD0, "stat" + n);
                ReadCrystalField(code, CrystalCraftingState.Describe(CraftingCategory.Attribute, n));
                code.Jump("format");
                code.Label("stat" + n);
            }
            code.W(0xA9, 0);
            code.Label("format");
            code.W(0xA2, 0);
            code.B(0xE2, 0x20);
            for (int n = 0; n <= 3; n++)
            {
                code.B(0xC9, n);
                code.If(0xD0, "count" + n);
                CrystalText(code, (n * CrystalCraftingState.AttributeBonus).ToString());
                code.Jump("end");
                code.Label("count" + n);
            }
            code.Label("end");
            code.B(0xA9, 0);
            code.L(0x9F, 0x7EA22F);
            code.Pop();
            code.B(0x6B);
            return Emit(code, "CrystalAttributeBonus");
        }

        private int CrystalWalletText()
        {
            var code = new Code();
            code.Push();
            code.L(0xAF, 0x7ECC6A);
            code.L(0x8F, Scratch);
            code.L(0xAF, 0x7ECC6C);
            code.W(0x29, 255);
            code.L(0x8F, Scratch + 2);
            code.W(0xA2, 0);
            for (int place = 1000000; place > 0; place /= 10)
            {
                code.W(0xA0, 0);
                code.Label("digit" + place);
                code.L(0xAF, Scratch + 2);
                code.W(0xC9, place >> 16);
                code.If(0x90, "write" + place);
                code.If(0xD0, "subtract" + place);
                code.L(0xAF, Scratch);
                code.W(0xC9, place & 65535);
                code.If(0x90, "write" + place);
                code.Label("subtract" + place);
                code.L(0xAF, Scratch);
                code.B(0x38);
                code.W(0xE9, place & 65535);
                code.L(0x8F, Scratch);
                code.L(0xAF, Scratch + 2);
                code.W(0xE9, place >> 16);
                code.L(0x8F, Scratch + 2);
                code.B(0xC8);
                code.Jump("digit" + place);
                code.Label("write" + place);
                if (place != 1)
                {
                    code.W(0xC0, 0);
                    code.If(0xD0, "print" + place);
                    code.W(0xE0, 0);
                    code.If(0xF0, "next" + place);
                    code.Label("print" + place);
                }
                code.B(0x98, 0xE2, 0x20);
                Digit(code);
                code.B(0xC2, 0x20);
                code.Label("next" + place);
            }
            code.B(0xE2, 0x20, 0xA9, 0);
            code.L(0x9F, 0x7EA22F);
            code.Pop();
            code.B(0x6B);
            return Emit(code, "CrystalWalletText");
        }

        private void InstallCrystalWorkshop(byte[] original)
        {
            ctx.eventHackMgr.EnsureTextDispatchSpace = true;
            byte balance = CrystalCommand("Crystal balance", CrystalFormat(CrystalBalance, n => n.ToString(), 80, "CrystalBalanceText"), true);
            byte name = CrystalCommand("Crystal weapon name", CrystalFormat(Selected, n => Weapons[n], 7, "CrystalWeaponName"), true);
            byte wallet = CrystalCommand("Workshop wallet", CrystalWalletText(), true);
            string[][] labels = CrystalRingLabels();
            string[] enemyIcons = CrystalGlyphLabels()[4];
            var streams = new List<int>();
            int Panel(byte[] heading)
            {
                var panel = new List<byte> { 0x7F, 0x52 };
                panel.AddRange(heading);
                panel.AddRange(VanillaEventUtil.getBytes("\nCrystals: "));
                panel.AddRange(new byte[] { 0x57, balance });
                panel.AddRange(VanillaEventUtil.getBytes(" GP: "));
                panel.AddRange(new byte[] { 0x57, wallet, 0 });
                return Data(panel.ToArray());
            }
            int StandardPanel(byte title, params byte[] suffix) => Panel(new byte[] { 0x57, title }.Concat(suffix).ToArray());
            streams.Add(StandardPanel(name));
            byte attributeTotal = CrystalCommand("Crafting attribute progress",
                CrystalFormat(0, n => n + "/3 " + (n == 3 ? "Limit" :
                    CrystalCraftingState.Describe(CraftingCategory.Attribute).Prices[n] + "GP"),
                    3, "CrystalAttributeProgress", true, CraftingCategory.Attribute, 6), true);
            byte attributeBonus = CrystalCommand("Crafting selected attribute bonus", CrystalAttributeBonus(), true);
            byte categoryStatus = CrystalCommand("Crafting stage", CrystalCategoryStatus(), true);
            for (int ring = 0; ring < labels.Length; ring++)
            {
                string[] entries = labels[ring];
                if (ring == 4)
                {
                    var species = CrystalCraftingState.SpeciesNames.Skip(1).Select(groupName => groupName.Split('/')).ToArray();
                    byte first = CrystalCommand("Enemy group", CrystalFormat(Detail, n => species[n][0], 7, "CrystalEnemyGroup"), true);
                    byte second = CrystalCommand("Enemy subgroup", CrystalFormat(Detail,
                        n => species[n].Length == 2 ? "/" + species[n][1] : "", 7, "CrystalEnemySubgroup"), true);
                    byte installed = CrystalCommand("Installed enemy type", CrystalFormat(0,
                        n => n == 0 ? "-" : enemyIcons[n - 1], 8, "CrystalInstalledEnemyType",
                        true, CraftingCategory.EnemyType), true);
                    streams.Add(StandardPanel(first, 0x57, second, VanillaEventUtil.getByte(' '),
                        VanillaEventUtil.getByte('/'), VanillaEventUtil.getByte(' '), 0x57, installed));
                    continue;
                }
                byte title = CrystalCommand("Crafting option", CrystalFormat(Detail, n => ring == 3
                    ? entries[n] + " " + CrystalCraftingState.StatusRates[n + 1] + "%" : entries[n],
                    entries.Length - 1, "CrystalRingOption" + ring), true);
                if (ring == 1)
                    streams.Add(StandardPanel(title, VanillaEventUtil.getByte(' '), 0x57, attributeBonus,
                        VanillaEventUtil.getByte(' '), 0x57, attributeTotal));
                else if (ring >= 2)
                {
                    var category = (CraftingCategory)(ring - 1);
                    byte installed = CrystalCommand("Current " + category, CrystalFormat(0,
                        n => n == 0 ? "-" : CrystalOption(category, n, true),
                        CrystalCraftingState.Describe(category).Maximum, "CrystalCurrent" + category, true, category), true);
                    streams.Add(StandardPanel(title, VanillaEventUtil.getByte(' '), VanillaEventUtil.getByte('/'),
                        VanillaEventUtil.getByte(' '), 0x57, installed));
                }
                else streams.Add(StandardPanel(title, VanillaEventUtil.getByte(' '), 0x57, categoryStatus));
            }
            infoStreams = streams.ToArray();
            crystalQuoteStream = Panel(VanillaEventUtil.getBytes("B again: ")
                .Concat(new byte[] { 0x57, CrystalPriceText() })
                .Concat(VanillaEventUtil.getBytes(" GP, 1 crystal")).ToArray());
            byte feedback = CrystalCommand("Crafting feedback", CrystalFormat(CrystalNotice,
                n => new[] { "", "Unowned", "Limit", "Need more GP", "Seal Seed", "Disabled", "Need crystal" }[n],
                6, "CrystalNoticeText"), true);
            crystalNoticeStream = Panel(new byte[] { 0x57, feedback });
            crystalNoSeedsStream = Panel(VanillaEventUtil.getBytes("Seal a Mana Seed first").ToArray());
            byte infusion = CrystalCommand("Installed infusion",
                CrystalFormat(0, n => n == 0 ? "-" : CrystalOption(CraftingCategory.Element, n, true),
                    8, "CrystalInstalledElement", true, CraftingCategory.Element), true);
            crystalInfusedStream = Panel(VanillaEventUtil.getBytes("Infused: ")
                .Concat(new byte[] { 0x57, infusion })
                .Concat(VanillaEventUtil.getBytes(" Limit")).ToArray());
            crystalBlinkStart = CrystalBlinkRoutine(0xC0794A);
            crystalBlinkStop = CrystalBlinkRoutine(0xC07908);
            crystalElementAvailability = BuildCrystalElementAvailability();
            crystalInlineInput = BuildCrystalInlineInput();
            InstallRingHooks(original);
            InstallCrystalLetterIcons(original);
            InstallCrystalLetterPalettes();
            InstallCrystalBonusRings(original, labels);
            var free = new Queue<int>(Enumerable.Range(0x600, 0x1C0).Where(i =>
                !ctx.replacementEvents.ContainsKey(i) && VanillaEventUtil.getVanillaEvent(original, i).SequenceEqual(new byte[] { 0 })));
            int Next()
            {
                if (free.Count == 0) throw new InvalidOperationException("Crystal workshop event capacity exceeded.");
                int id = free.Dequeue();
                ctx.replacementEvents[id] = new List<byte> { 0 };
                return id;
            }
            void Put(int id, EventScript script) { script.End(); ctx.replacementEvents[id] = script; }
            void JumpOn(EventScript script, int value, int target) =>
                script.Logic(0x0F, (byte)value, (byte)value, EventScript.GetJumpCmd(target));
            void Options(EventScript script, string caption, (string name, int target)[] options, int back, bool opened = false)
            {
                int x = 1;
                var positions = new List<byte>();
                foreach (var option in options) { positions.Add((byte)x); x += option.name.Length + 2; }
                if (x - 2 > 30) throw new InvalidOperationException("Crystal workshop choices exceed dialogue width.");
                if (!opened) script.OpenDialogueBox();
                script.AddDialogueWithChoices(caption, positions.ToArray(), options.Select(option => option.name).ToArray(),
                    options.Select(option => EventScript.GetJumpCmd(option.target)).ToArray(), EventScript.GetJumpCmd(back));
            }
            int forge = Next(), weapons = Next(), leave = Next(), categories = Next();
            int[] categoryMenus = Enumerable.Range(0, 4).Select(_ => Next()).ToArray();
            var e = new EventScript();
            e.Add(EventCommandEnum.OPEN_GP.Value, 0x5F, EventCommandEnum.WEAPON_UPGRADE_MENU.Value, EventCommandEnum.CLOSE_GP.Value);
            e.Jump(0x1B7);
            Put(forge, e);
            e = new EventScript();
            Options(e, "Watts: Weapon Workshop\n", new[] { ("Forge", forge), ("Craft", weapons) }, leave);
            Put(0x1B7, e);
            e = new EventScript();
            e.Add(EventCommandEnum.CLOSE_GP.Value);
            Put(leave, e);
            e = new EventScript();
            e.Jsr(0x480);
            e.Jump(0x1B7);
            Put(0x378, e);
            e = new EventScript();
            CrystalCall(e, CrystalCommand("Crystal weapon ring", OpenRing(0)));
            JumpOn(e, 15, leave);
            e.Jump(categories);
            Put(weapons, e);

            e = new EventScript();
            CrystalCall(e, CrystalCommand("Crafting categories", OpenRing(CrystalCategoryRing)));
            for (int n = 0; n < categoryMenus.Length; n++) JumpOn(e, n, categoryMenus[n]);
            e.Jump(weapons);
            Put(categories, e);

            for (int n = 0; n < categoryMenus.Length; n++)
            {
                e = new EventScript();
                CrystalCall(e, CrystalCommand("Crafting " + (CraftingCategory)n, OpenRing(CrystalFirstBonusRing + n)));
                e.Jump(categories);
                Put(categoryMenus[n], e);
            }
            ctx.workingData.setIntArray(Prefix + "Events", new[] { forge, leave, weapons, categories }.Concat(categoryMenus).ToArray());
        }

        private string CrystalOption(CraftingCategory category, int option, bool compact = false)
        {
            switch (category)
            {
                case CraftingCategory.Attribute: return compact ? Abbreviations[option] : Attributes[option] + " up 5";
                case CraftingCategory.Element: return SomVanillaValues.elementOrbByteToName((byte)(0x80 + option), true);
                case CraftingCategory.Status: return CrystalCraftingState.StatusNames[option];
                case CraftingCategory.EnemyType:
                    return compact ? new[] { "None", "Humanoid", "Plant/Aqua", "Insect/Mech", "Beast/Bird",
                        "Slime/Rept.", "Undead", "Spirit/Gigas", "Dragon" }[option] : CrystalCraftingState.SpeciesNames[option];
                case CraftingCategory.Accuracy: return CrystalCraftingState.AccuracyNames[option];
                case CraftingCategory.Critical: return CrystalCraftingState.CriticalNames[option];
                default: throw new ArgumentOutOfRangeException(nameof(category));
            }
        }

        private byte CrystalPriceText()
        {
            // Decode only the approved GP amounts from the displayed quote.
            var code = new Code();
            code.Push();
            code.W(0xA2, 0);
            var prices = Enum.GetValues(typeof(CraftingCategory)).Cast<CraftingCategory>()
                .SelectMany(c => CrystalCraftingState.Describe(c).Prices).Distinct();
            foreach (int price in prices)
            {
                code.L(0xAF, CrystalQuotedPrice);
                code.W(0xC9, price);
                code.If(0xD0, "price" + price);
                code.B(0xE2, 0x20);
                CrystalText(code, price.ToString());
                code.Jump("end");
                code.Label("price" + price);
            }
            code.B(0xE2, 0x20);
            code.Label("end");
            code.B(0xA9, 0);
            code.L(0x9F, 0x7EA22F);
            code.Pop();
            code.B(0x6B);
            return CrystalCommand("Crystal quote price", Emit(code), true);
        }

    }
}
