using System;
using System.Collections.Generic;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.common
{
    // Vanilla's category is slot-owned ($1870..72), but its spirit and spell
    // cursors are Girl/Sprite-owned. Class changes must not alias those fields.
    // Like the native ring scratch, this memory is reset by ring initialization
    // on new game/load; it is deliberately not new persistent save data.
    public static class CharacterMenuState
    {
        public const int Items = CustomRamOffsets.CHARACTER_RING_STATE, Armor = Items + 3, Elements = Armor + 3;
        public const int Spells = Elements + 3, Length = 33;
        const string Element8 = "SlotRingElement8";
        sealed class Code
        {
            public List<byte> B = new List<byte>();
            readonly Dictionary<string, int> labels = new Dictionary<string, int>();
            readonly List<Tuple<int, string>> branches = new List<Tuple<int, string>>();
            public void E(params byte[] b) { B.AddRange(b); }
            public void Long(byte op, int at) { E(op, (byte)at, (byte)(at >> 8), (byte)(at >> 16)); }
            public void Label(string name) { labels.Add(name, B.Count); }
            public void Branch(byte op, string name) { E(op, 0); branches.Add(Tuple.Create(B.Count - 1, name)); }
            public int Save(byte[] rom, RandoContext c)
            {
                foreach (var p in branches) { int d = labels[p.Item2] - p.Item1 - 1; if (d < -128 || d > 127) throw new InvalidOperationException("Ring branch overflow."); B[p.Item1] = (byte)d; }
                CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset, B.Count);
                int at = c.workingOffset; B.CopyTo(rom, at); c.workingOffset += B.Count; return at + 0xC00000;
            }
        }
        static void Hook(byte[] original, byte[] rom, int at, int routine, params byte[] expected)
        {
            for (int i = 0; i < expected.Length; i++) if (original[at + i] != expected[i]) throw new InvalidOperationException("Native ring contract changed at " + at.ToString("X6"));
            rom[at] = 0x22; rom[at + 1] = (byte)routine; rom[at + 2] = (byte)(routine >> 8); rom[at + 3] = (byte)(routine >> 16);
            for (int i = 4; i < expected.Length; i++) rom[at + i] = 0xEA;
        }
        // All these callers have 16-bit X. Preserve its spirit index, A's high
        // byte in 8-bit mode, and native flags other than LDA's N/Z result.
        static int Reader(byte[] rom, RandoContext c, int address, bool packed, bool eight)
        {
            var a = new Code(); if((address==Spells||address==Elements)&&SoMRandomizer.processing.openworld.SpellAvailability.HasRemoval(c))a.Long(0x22,c.workingData.getInt(SoMRandomizer.processing.hacks.openworld.SpellRemovalRuntime.SanitizeRoutine));a.E(0x08, 0xC2, 0x30, 0xDA, 0x48, 0xAD, 8, 0x18, 0x29, 0xFF, 0);
            if (packed) a.E(0x0A, 0x0A, 0x0A, 0x48, 0x8A, 0x18, 0x63, 1, 0xAA, 0x68);
            else a.E(0xAA);
            if (eight) a.E(0xE2, 0x20);
            a.Long(0xBF, address);
            if (!packed && !eight) a.E(0x29, 0xFF, 0);
            a.E(0x83, 1, 0xC2, 0x20, 0x68, 0xFA, 0x28, 0x09, 0);
            if (!eight) a.E(0);
            a.E(0x6B); return a.Save(rom, c);
        }
        public static void EmitElementRead8(byte[] rom, RandoContext c)
        {
            int at = c.workingData.getInt(Element8); rom[c.workingOffset++] = 0x22;
            rom[c.workingOffset++] = (byte)at; rom[c.workingOffset++] = (byte)(at >> 8); rom[c.workingOffset++] = (byte)(at >> 16);
        }
        public static void Install(byte[] original, byte[] rom, RandoContext c)
        {
            int element8 = Reader(rom, c, Elements, false, true), element16 = Reader(rom, c, Elements, false, false);
            c.workingData.setInt(Element8, element8);
            int packed8 = Reader(rom, c, Spells, true, true), packed16 = Reader(rom, c, Spells, true, false);
            var store = new Code();
            store.E(0x08, 0xC2, 0x30, 0xDA, 0x48, 0xAD, 8, 0x18, 0x29, 0xFF, 0, 0x0A, 0x0A, 0x0A, 0x48, 0x8A, 0x18, 0x63, 1, 0xAA, 0x68, 0xE2, 0x20, 0xA3, 1);
            store.Long(0x9F, Spells); store.E(0xC2, 0x20, 0x68, 0xFA, 0x28, 0x9D, 0x78, 0x18, 0x6B);
            int storePacked = store.Save(rom, c);
            var mask3 = new Code(); mask3.Long(0x22, packed8); mask3.E(0x29, 3, 0x6B);
            int readMask3 = mask3.Save(rom, c);
            // Girl's native BRA lands inside the shared Sprite tail ($6BC5).
            // Commit its nibble BEFORE that branch; the overwritten tail is NOPs.
            var girlCombine = new Code(); girlCombine.Long(0x22, packed8); girlCombine.E(0x29, 3, 0x03, 4); girlCombine.Long(0x22, storePacked); girlCombine.E(0x6B);
            Hook(original, rom, 0x6BA3, girlCombine.Save(rom, c), 0xBD, 0x78, 0x18, 0x29, 3);
            var combine = new Code(); combine.Long(0x22, packed8); combine.E(0x29, 0x30, 0x03, 4); combine.Long(0x22, storePacked); combine.E(0x6B);
            Hook(original, rom, 0x6BC0, combine.Save(rom, c), 0xBD, 0x78, 0x18, 0x29, 0x30, 0x03, 1, 0x9D, 0x78, 0x18);
            var shift = new Code(); shift.Long(0x22, packed8); shift.E(0x4A, 0x6B);
            Hook(original, rom, 0x10CE84, shift.Save(rom, c), 0xBD, 0x78, 0x18, 0x4A);
            Hook(original, rom, 0x10CEA7, readMask3, 0xBD, 0x78, 0x18, 0x29, 3);
            foreach (int at in new[] { 0x10D008, 0x10D019 })
            {
                byte mask = at == 0x10D008 ? (byte)0xF0 : (byte)15;
                var read = new Code(); read.Long(0x22, packed16); read.E(0x29, mask, 0, 0x6B);
                Hook(original, rom, at, read.Save(rom, c), 0xBD, 0x78, 0x18, 0x29, mask, 0);
            }
            Hook(original, rom, 0x10D193, element16, 0xAD, 0x74, 0x18, 0xAA, 0xAD, 8, 0x18, 0x29, 0xFF, 0, 0xC9, 1, 0, 0xF0, 4, 0xAD, 0x75, 0x18, 0xAA, 0x8A);
            Hook(original, rom, 0x10D11E, Reader(rom, c, Items, false, false), 0xAD, 0x73, 0x18, 0x29, 0xFF, 0);
            Hook(original, rom, 0x10D1C5, Reader(rom, c, Armor, false, false), 0xAD, 0x76, 0x18, 0x29, 0xFF, 0);
            var selection = new Code(); selection.E(0xAD, 0x35, 0x18, 0x95, 0, 0x08, 0xC2, 0x30, 0xDA, 0x48, 0xAD, 8, 0x18, 0x29, 0xFF, 0, 0xAA, 0xA3, 3, 0xC9, 0x73, 0x18);
            selection.Branch(0xF0, "item"); selection.E(0xC9, 0x76, 0x18); selection.Branch(0xF0, "armor");
            selection.E(0xE2, 0x20, 0xA3, 1); selection.Long(0x9F, Elements); selection.Branch(0x80, "done");
            selection.Label("item"); selection.E(0xE2, 0x20, 0xA3, 1); selection.Long(0x9F, Items); selection.Branch(0x80, "done");
            selection.Label("armor"); selection.E(0xE2, 0x20, 0xA3, 1); selection.Long(0x9F, Armor);
            selection.Label("done"); selection.E(0xC2, 0x20, 0x68, 0xFA, 0x28, 0x6B);
            Hook(original, rom, 0x6BCD, selection.Save(rom, c), 0xAD, 0x35, 0x18, 0x95, 0);
            var init = new Code(); init.E(0x08, 0xC2, 0x30, 0xDA, 0x48, 0xA2, Length - 1, 0, 0xE2, 0x20, 0xA9, 0);
            init.Label("zero"); init.Long(0x9F, Items); init.E(0xCA); init.Branch(0x10, "zero");
            init.E(0xC2, 0x20, 0x68, 0xFA, 0x28, 0xA9, 3, 0x8D, 0x70, 0x18, 0x6B);
            Hook(original, rom, 0x6451, init.Save(rom, c), 0xA9, 3, 0x8D, 0x70, 0x18);
        }
    }
}
