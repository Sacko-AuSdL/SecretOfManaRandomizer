using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.common
{
    // Repeated legacy bosses keep their configuration in ROM, keyed by their
    // real combat map. Singles and the independently guarded adapters retain
    // their established operands and readers.
    internal sealed class BossCoordinateOwners
    {
        sealed class Encounter
        {
            public byte Species;
            public readonly SortedDictionary<int, int> Words = new SortedDictionary<int, int>();
        }

        readonly SortedDictionary<int, Encounter> destinations = new SortedDictionary<int, Encounter>();

        internal static bool UsesCoordinates(byte boss)
        {
            return boss == 0x59 || boss == 0x68 || boss == 0x5B || boss == 0x6B || boss == 0x5D || boss == 0x76;
        }

        internal static bool CanRepeatLegacy(VanillaBossMaps.VanillaBossMap slot, byte boss,
            IEnumerable<VanillaBossMaps.VanillaBossMap> assigned,
            IDictionary<VanillaBossMaps.VanillaBossMap, byte> selections)
        {
            return UsesCoordinates(boss) && !UsesExclusiveAdapter(slot.originalMapNum, boss)
                && assigned.Where(map => selections[map] == boss)
                    .All(map => !UsesExclusiveAdapter(map.originalMapNum, boss));
        }

        static bool UsesExclusiveAdapter(int map, byte boss)
        {
            // These accepted routes still own shared native operands outside
            // the legacy writer. The final adapter guards also remain active
            // for explicit plans.
            if (NativeArenaLandings.Supports(map, boss) || AcceptedBlueSpikePlacements.Supports(map, boss)
                || NativeAdditionalBurrowPlacements.Candidates(map).Contains(boss))
                return true;

            bool burrow = boss == 0x59 || boss == 0x68;
            switch (map)
            {
                case 72: return burrow || boss == 0x5B || boss == 0x5D;
                case 277: return boss == 0x59 || boss == 0x5B || boss == 0x5D;
                case 361: return boss == 0x68 || boss == 0x76;
                case 407: return burrow || boss == 0x5B;
                case 488:
                case 489: return burrow;
                default: return false;
            }
        }

        internal void Add(int destination, byte boss, int offset, int coordinate)
        {
            if (!destinations.TryGetValue(destination, out var owner))
            {
                owner = new Encounter { Species = boss };
                destinations.Add(destination, owner);
            }
            if (owner.Species != boss) throw new InvalidOperationException("Incompatible boss coordinate owners.");
            owner.Words.Add(offset, coordinate);
        }

        sealed class Code
        {
            readonly List<byte> bytes = new List<byte>();
            public void Emit(params int[] data) { foreach (int value in data) bytes.Add((byte)value); }
            public void Word(int op, int value) { Emit(op, value, value >> 8); }
            public void Long(int op, int value) { Emit(op, value, value >> 8, value >> 16); }
            public int BranchUnless(int condition)
            {
                Emit(condition, 3, 0x82, 0, 0);
                return bytes.Count - 2;
            }
            public void EndBranch(int operand)
            {
                int distance = bytes.Count - operand - 2;
                bytes[operand] = (byte)distance;
                bytes[operand + 1] = (byte)(distance >> 8);
            }
            public int Store(byte[] rom, RandoContext context)
            {
                CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset, bytes.Count);
                int offset = context.workingOffset;
                bytes.CopyTo(rom, offset);
                context.workingOffset += bytes.Count;
                return offset + 0xC00000;
            }
        }

        // A is the effective 16-bit operand address in the selected ROM bank.
        // $87 is the native current actor, and the original plant helper uses
        // it as the parent before assigning the child coordinates. The key
        // therefore follows the encounter even while X holds a table index.
        static int Resolver(byte[] rom, RandoContext context, SortedDictionary<int, Encounter> maps,
            Func<int, bool> contains, int helperBase = 0)
        {
            var code = new Code();
            foreach (var map in maps)
            {
                var words = map.Value.Words.Where(p => contains(p.Key)).ToArray();
                if (words.Length == 0) continue;
                code.Emit(0x48);                               // PHA effective operand
                code.Long(0xAF, 0x7E00DC);                    // physical map
                code.Word(0xC9, map.Key);
                var otherMap = code.BranchUnless(0xF0);
                code.Emit(0x5A, 0xA4, 0x87);                 // PHY / LDY current actor
                code.Word(0xB9, 0x0180);
                code.Word(0x29, 0x00FF);
                code.Word(0xC9, map.Value.Species);
                var otherActor = code.BranchUnless(0xF0);
                code.Emit(0x7A, 0x68);                        // PLY / PLA operand
                if (helperBase != 0)
                {
                    // The native helper adds the plant's live pattern byte to
                    // the offset. Child choices are indices 0/4. Use the
                    // actual parent's species for the table half.
                    code.Word(0x29, 4);
                    code.Emit(0x18);
                    code.Word(0x69, helperBase + (map.Value.Species == 0x68 ? 8 : 0));
                }
                foreach (var word in words)
                {
                    code.Word(0xC9, word.Key);
                    var otherOperand = code.BranchUnless(0xF0);
                    code.Word(0xA9, word.Value);
                    code.Emit(0x38, 0x6B);                    // SEC: coordinate found
                    code.EndBranch(otherOperand);
                }
                code.Emit(0x18, 0x6B);
                code.EndBranch(otherActor);
                code.Emit(0x7A);
                code.EndBranch(otherMap);
                code.Emit(0x68);
            }
            code.Emit(0x18, 0x6B);
            return code.Store(rom, context);
        }

        static bool Inline(int offset) { return offset >= 0x2DCBA && offset <= 0x2E57E; }
        static bool Plant(int offset) { return offset >= 0x24643 && offset <= 0x24A61; }
        static bool BirdTable(int offset) { return offset >= 0x1CE398 && offset <= 0x1CE3DE; }

        readonly Dictionary<int, int> previousHelper = new Dictionary<int, int>();

        internal void CaptureHelperReaders(byte[] rom)
        {
            foreach (int site in new[] { 0x24634, 0x2463A })
                if (rom[site] == 0x22)
                    previousHelper.Add(site, rom[site + 1] | rom[site + 2] << 8 | rom[site + 3] << 16);
        }

        internal void Install(byte[] rom, RandoContext context)
        {
            if (destinations.Count == 0) return;
            var maps = new SortedDictionary<int, Encounter>();
            foreach (var destination in destinations)
            {
                var binding = context.bossEncounters.Bindings.Single(b => b.DestinationMap == destination.Key);
                if (binding.SelectedEncounter != destination.Value.Species || maps.ContainsKey(binding.PhysicalMap))
                    throw new InvalidOperationException("Incompatible physical boss coordinate owners.");
                maps.Add(binding.PhysicalMap, destination.Value);
            }

            var offsets = maps.Values.SelectMany(m => m.Words.Keys).ToArray();
            if (offsets.Any(offset => !Inline(offset) && !Plant(offset) && !BirdTable(offset)))
                throw new InvalidOperationException("Missing native boss coordinate consumer: " + string.Join(", ", offsets.Where(offset => !Inline(offset) && !Plant(offset) && !BirdTable(offset)).Select(offset => offset.ToString("X6"))));

            if (offsets.Any(Inline))
            {
                int target = Resolver(rom, context, maps, Inline);
                var script = new Code();
                // Native opcode $11 reads a 16-bit value through [$30],Y and
                // advances Y twice. Restrict lookup to the native C2 scripts,
                // using the effective operand address, not the opcode address.
                script.Emit(0x08, 0xA5, 0x32);
                script.Word(0x29, 0x00FF);
                script.Word(0xC9, 0x00C2);
                var otherBank = script.BranchUnless(0xF0);
                script.Emit(0x98, 0x18, 0x65, 0x30);
                script.Word(0xC9, 0xDCBA);
                var belowCoordinates = script.BranchUnless(0xB0);
                script.Word(0xC9, 0xE57F);
                var aboveCoordinates = script.BranchUnless(0x90);
                script.Long(0x22, target);
                var native = script.BranchUnless(0xB0);
                script.Emit(0x28, 0xC8, 0xC8, 0x6B);
                script.EndBranch(otherBank);
                script.EndBranch(belowCoordinates);
                script.EndBranch(aboveCoordinates);
                script.EndBranch(native);
                script.Emit(0x28, 0xB7, 0x30, 0xC8, 0xC8, 0x6B);
                InstallAt(rom, context, 0x2392D, script, new byte[] { 0xB7, 0x30, 0xC8, 0xC8 });
            }

            if (offsets.Any(Plant))
            {
                int target = Resolver(rom, context, maps, Plant);
                InstallTableReader(rom, context, 0x249D9, target);
                InstallTableReader(rom, context, 0x249DF, target);
                foreach (var axis in new[] { (Site: 0x24634, Base: 0x4643), (Site: 0x2463A, Base: 0x4645) })
                {
                    int helper = Resolver(rom, context, maps,
                        offset => offset >= 0x24643 && offset <= 0x24651, axis.Base);
                    InstallTableReader(rom, context, axis.Site, helper, helperIndex: true);
                }
            }

            if (offsets.Any(BirdTable))
            {
                int target = Resolver(rom, context, maps, BirdTable);
                // Both target selection and physical relocation consume these
                // center, ordinary-jump and podium tables.
                foreach (int site in new[] {
                    0x267F8, 0x267FE, 0x26810, 0x26816, 0x26825, 0x2682B,
                    0x2683B, 0x26841, 0x26853, 0x26859, 0x26868, 0x2686E,
                    0x2690E, 0x26915, 0x26928, 0x2692E, 0x26947, 0x2694D,
                    0x26967, 0x2696E, 0x26981, 0x26987, 0x269A0, 0x269A6 })
                    InstallTableReader(rom, context, site, target);
            }
        }

        void InstallTableReader(byte[] rom, RandoContext context, int site, int target, bool helperIndex = false)
        {
            var original = context.originalRom.Skip(site).Take(4).ToArray();
            int address = original[1] | original[2] << 8;
            if (original[0] != 0xAF && original[0] != 0xBF)
                throw new InvalidOperationException("Unexpected boss coordinate table instruction.");
            var code = new Code();
            code.Emit(0x08);                                  // preserve C/V across the lookup
            if (helperIndex) code.Emit(0x8A);
            else if (original[0] == 0xBF)
            {
                code.Emit(0x8A, 0x18);                        // effective address = base + X
                code.Word(0x69, address);
            }
            else code.Word(0xA9, address);
            code.Long(0x22, target);
            var native = code.BranchUnless(0xB0);
            code.Emit(0x28);
            code.Word(0x09, 0);                               // LDA's N/Z, original C/V
            code.Emit(0x6B);
            code.EndBranch(native);
            code.Emit(0x28);
            if (previousHelper.TryGetValue(site, out int prior))
            {
                code.Long(0x22, prior);
                original = new byte[] { 0x22, (byte)prior, (byte)(prior >> 8), (byte)(prior >> 16) };
            }
            else code.Emit(original.Select(v => (int)v).ToArray());
            code.Emit(0x6B);
            InstallAt(rom, context, site, code, original);
        }

        static void InstallAt(byte[] rom, RandoContext context, int site, Code code, byte[] expected)
        {
            if (!rom.Skip(site).Take(4).SequenceEqual(expected))
                throw new InvalidOperationException("Boss coordinate reader is already owned at " + site.ToString("X6"));
            int target = code.Store(rom, context);
            rom[site] = 0x22;
            rom[site + 1] = (byte)target;
            rom[site + 2] = (byte)(target >> 8);
            rom[site + 3] = (byte)(target >> 16);
        }
    }
}
