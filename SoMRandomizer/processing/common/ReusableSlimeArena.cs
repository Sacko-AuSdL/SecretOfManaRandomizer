using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.processing.common.structure;
using SoMRandomizer.processing.openworld;
using SoMRandomizer.util;
using SoMRandomizer.config.settings;

namespace SoMRandomizer.processing.common
{
    // Instance layer over the EXISTING crystal arena copies. Production repeats
    // are limited to the manually accepted Mantis/Tropicallo Lime/Dread recipes.
    // Each species still owns one physical native arena. Locations own all
    // progression, rewards and returns; a persisted nibble selects their tail.
    public static class ReusableSlimeArena
    {
        public const byte ContextFlag = EventFlags.UNUSED_CHEST_VISIBILITY_FLAG_E4;
        public const int LimeDispatcher = 0x6BF, DreadDispatcher = 0x6C0;
        // Two reviewed foreign owners, plus the unchanged original native rooms.
        public const int ProductionForeignCapacity = 2;
        static readonly int[] Maps = { 260, 166, 290, 143, 100, 238, 237, 364, 495 };
        static readonly int[] Entries = { 0x10C, 0x16D, 0x1BE, 0x084, 0x52E, 0x4B3, 0x4A3, 0x66B, 0x236 };
        static readonly int[] Doors = { 0x08D, 0x032, 0x051, 0x0A0, 0x35D, 0x358, 0x3F6, 0x2CA, 0x14B };
        const string BoundKey = "ReusableSlimeArenaBound", LevelRoutineKey = "ReusableSlimeLogicalMapRoutine";

        public sealed class Instance
        {
            public int SourceMap, EntryEvent, EntryDoor, DeathEvent, Context, Wrapper;
            public byte Species, ClearFlag, Completed;
            public int PhysicalMap { get { return Species == 0x6A ? LimeSlimeBossArenaRedirect.LIME_IN_FOREIGN_SLOT_MAP_ID : DreadSlimeBossArenaRedirect.DREAD_MAP_ID; } }
            public int Dispatcher { get { return Species == 0x6A ? LimeDispatcher : DreadDispatcher; } }
        }

        public static Instance[] Instances(RandoContext c) { return c.reusableSlimeInstances.ToArray(); }
        public static bool Multiple(RandoContext c, int species)
        { return c != null && (c.reusableSlimeArenaPilot || c.reusableSlimeArenaProduction) && c.reusableSlimeInstances.Count(i => i.Species == species) > 1; }
        public static bool Active(RandoContext c) { return Multiple(c, 0x6A) || Multiple(c, 0x7C); }
        internal static void Reset(RandoContext c) { c.reusableSlimeInstances.Clear(); }
        internal static void Configure(RandoSettings settings, RandoContext c)
        {
            string growth = settings.get(OpenWorldSettings.PROPERTYNAME_ENEMY_STAT_GROWTH);
            string goal = c.workingData.get(OpenWorldGoalProcessor.GOAL_SHORT_NAME);
            c.reusableSlimeArenaProduction = goal != OpenWorldGoalProcessor.GOAL_GIFTMODE && goal != OpenWorldGoalProcessor.GOAL_REINDEER
                && new[] { "player", "timed", "bosses", "nofuture" }.Any(growth.Contains);
        }
        internal static bool Registers(RandoContext c, int map, int species)
        { return c.reusableSlimeArenaPilot || c.reusableSlimeArenaProduction && (species == 0x6A || species == 0x7C) && (map == 260 || map == 290); }
        internal static bool CanRepeatLime(RandoContext c, VanillaBossMaps.VanillaBossMap slot,
            IEnumerable<VanillaBossMaps.VanillaBossMap> assigned, IDictionary<VanillaBossMaps.VanillaBossMap, byte> bosses)
        {
            return CanRepeatSlime(c, slot, 0x6A, assigned, bosses);
        }
        internal static bool CanRepeatSlime(RandoContext c, VanillaBossMaps.VanillaBossMap slot, byte species,
            IEnumerable<VanillaBossMaps.VanillaBossMap> assigned, IDictionary<VanillaBossMaps.VanillaBossMap, byte> bosses)
        {
            int native = species == 0x6A ? 489 : 488;
            return (species == 0x6A || species == 0x7C) && c.reusableSlimeArenaProduction
                && (slot.originalMapNum == native || Registers(c, slot.originalMapNum, species))
                && assigned.Where(m => bosses[m] == species).All(m => m.originalMapNum == native || Registers(c, m.originalMapNum, species));
        }
        internal static void ValidatePlans(RandoContext c, IEnumerable<VanillaBossMaps.VanillaBossMap> planned,
            IDictionary<VanillaBossMaps.VanillaBossMap, byte> bosses)
        {
            if (c.reusableSlimeArenaPilot) return;
            foreach (byte species in new byte[] { 0x6A, 0x7C })
            {
                var foreign = planned.Where(m => bosses[m] == species && m.originalMapNum != (species == 0x6A ? 489 : 488)).ToArray();
                if (foreign.Length > 1 && (!c.reusableSlimeArenaProduction || foreign.Any(m => !Registers(c, m.originalMapNum, species))))
                    throw new InvalidOperationException("Repeated slime plando requires the accepted scaled Mantis/Tropicallo Lime/Dread instances; other destinations, Christmas and unscaled stats remain gated.");
            }
        }

        internal static void Create(byte[] rom, RandoContext c, VanillaBossMaps.VanillaBossMap slot, byte species, ushort death)
        {
            int index = Array.IndexOf(Maps, slot.originalMapNum);
            if (!Registers(c, slot.originalMapNum, species) || index < 0 || (species != 0x6A && species != 0x7C)
                || !c.reusableSlimeArenaPilot && c.reusableSlimeInstances.Count >= ProductionForeignCapacity
                || c.reusableSlimeInstances.Any(i => i.SourceMap == slot.originalMapNum))
                throw new InvalidOperationException("Invalid crystal-arena instance allocation.");
            bool first = !c.reusableSlimeInstances.Any(i => i.Species == species);
            if (first)
            {
                if (species == 0x6A) LimeSlimeBossArenaRedirect.createLimeInForeignSlot(rom, c, slot, death);
                else DreadSlimeBossArenaRedirect.createDreadInForeignSlot(rom, c, slot, death);
            }
            else
            {
                // Reuse the already allocated native header/objects/pieces and
                // exact entry camera contract. Never create another map copy.
                var door = VanillaDoorUtil.getDoor(c.originalRom, species == 0x6A ? 0x03A : 0x152);
                door.setTargetMap((ushort)(species == 0x6A ? 0x1FA : 0x1F6)); c.replacementDoors[Doors[index]] = door;
            }
            var destination = DoppelgangerEncounterExpansion.ShadowDestinations.Single(d => d.Map == slot.originalMapNum);
            if (destination.Death != death) throw new InvalidOperationException("Crystal location completion contract changed.");
            c.reusableSlimeInstances.Add(new Instance { SourceMap = slot.originalMapNum, Species = species, Context = index + 1,
                EntryEvent = Entries[index], EntryDoor = Doors[index], DeathEvent = death,
                ClearFlag = (byte)destination.Flag, Completed = (byte)destination.Completed,
                Wrapper = 0x6A0 + index });
        }

        internal static void Bind(byte[] rom, RandoContext c)
        {
            if (!Active(c)) return;
            if (c.workingData.hasSetting(BoundKey)) throw new InvalidOperationException("Crystal instances already bound.");
            if (c.workingData.hasSetting(OpenWorldDifficultyProcessor.ENEMY_LEVEL_TYPE)
                && c.workingData.get(OpenWorldDifficultyProcessor.ENEMY_LEVEL_TYPE) == OpenWorldDifficultyProcessor.ENEMY_LEVEL_TYPE_NO_SCALING)
                throw new InvalidOperationException("Repeated crystal-arena pilot requires scaled enemy stats; fixed species rows are shared.");
            string goal = c.workingData.get(OpenWorldGoalProcessor.GOAL_SHORT_NAME);
            if (goal == OpenWorldGoalProcessor.GOAL_REINDEER || goal == OpenWorldGoalProcessor.GOAL_GIFTMODE)
                throw new InvalidOperationException("Repeated crystal-arena pilot has not allocated Christmas event ownership.");
            if (EventFlags.OPENWORLD_ORB_FLAGS.Contains(ContextFlag) || EventFlags.OPENWORLD_GOLD_FLAGS.Contains(ContextFlag)
                || EventFlags.XMAS_EXTRA_FLAGS.Contains(ContextFlag)) throw new InvalidOperationException("Crystal context flag is already in a prize/goal pool.");
            foreach (int species in new[] { 0x6A, 0x7C }) if (Multiple(c, species))
            {
                var instances = c.reusableSlimeInstances.Where(i => i.Species == species).ToArray();
                BossArenaGeometry.RequireUnusedEvents(c.originalRom, c, new[] { instances[0].Dispatcher }.Concat(instances.Select(i => i.Wrapper)).ToArray());
                var dispatch = new EventScript();
                foreach (var i in instances)
                {
                    // Entry's own clear guard also protects direct guarded-entry
                    // replay, not merely its original NPC/doorway caller.
                    var entry = c.replacementEvents[i.EntryEvent]; int at = Find(entry, new byte[] { (byte)(0x18 + (i.EntryDoor >> 8)), (byte)i.EntryDoor });
                    if (at < 0) throw new InvalidOperationException("Crystal entry door missing.");
                    var prefix = new EventScript(); prefix.Logic(i.ClearFlag, i.Completed, 15, EventScript.GetJumpCmd(0)); prefix.SetFlag(ContextFlag, (byte)i.Context);
                    entry.InsertRange(at, prefix); at += prefix.Count;
                    if (!entry.Skip(at + 2).Take(3).SequenceEqual(new byte[] { 0x30, 0x0B, 15 }))
                        entry.InsertRange(at + 2, new byte[] { 0x30, 0x0B, 15 });

                    var death = c.replacementEvents[i.DeathEvent];
                    // The first instance was already patched by its original
                    // adapter. Other tails reuse that SAME cleanup boundary.
                    if (Find(death, new byte[] { 0x30, 0x0B, 2, 0x19, 0x0B }) < 0)
                    {
                        int boundary = -1;
                        for (int p = 0; p + 1 < death.Count; p++) if (death[p] == 0x25 && death[p + 1] <= 7) { boundary = p; break; }
                        if (boundary < 0) throw new InvalidOperationException("Crystal instance lacks a fixed-orb cleanup boundary.");
                        death.InsertRange(boundary, LimeSlimeBossArenaRedirect.getNeutralRewardStagingTransition());
                    }
                    var wrapper = new EventScript(); wrapper.SetFlag(ContextFlag, 0); // claim before any asynchronous death can repeat
                    wrapper.Logic(i.ClearFlag, i.Completed, 15, EventScript.GetJumpCmd(0)); wrapper.Jump(i.DeathEvent); wrapper.End();
                    c.replacementEvents[i.Wrapper] = wrapper;
                    dispatch.Logic(ContextFlag, (byte)i.Context, (byte)i.Context, EventScript.GetJumpCmd(i.Wrapper));
                }
                dispatch.End(); c.replacementEvents[instances[0].Dispatcher] = dispatch;
                var actor = VanillaMapUtil.getObjects(rom, instances[0].PhysicalMap).Single(); actor.setEvent((ushort)instances[0].Dispatcher);
                VanillaMapUtil.putObject(rom, actor, instances[0].PhysicalMap, 0);
            }
            c.workingData.setBool(BoundKey, true);
        }

        static int Find(IList<byte> bytes, byte[] pattern)
        { for (int at = 0; at + pattern.Length <= bytes.Count; at++) if (pattern.Where((b, i) => bytes[at + i] != b).Count() == 0) return at; return -1; }

        // Called only by the scaled min/max lookup, AFTER REP20. Preserve X/Y,
        // DB/DP and P. Resolve the logical location while inside a shared arena;
        // native arenas and every unrelated map retain the original DC value.
        public static int LevelMapRoutine(byte[] rom, RandoContext c)
        {
            if (!Active(c)) throw new InvalidOperationException("No shared crystal instance owner.");
            if (c.workingData.hasSetting(LevelRoutineKey)) return c.workingData.getInt(LevelRoutineKey);
            var code = new List<byte> { 0x08, 0xC2, 0x20, 0xAF, 0xDC, 0, 0x7E };
            var branches = new List<Tuple<int, int>>();
            foreach (int species in new[] { 0x6A, 0x7C }) if (Multiple(c, species))
            {
                int map = species == 0x6A ? 0x1FA : 0x1F6;
                code.AddRange(new byte[] { 0xC9, (byte)map, (byte)(map >> 8), 0xF0, 0 });
                branches.Add(Tuple.Create(code.Count - 1, species));
            }
            code.AddRange(new byte[] { 0x28, 0x6B });
            foreach (var branch in branches)
            {
                int delta = code.Count - branch.Item1 - 1;
                if (delta > 127) throw new InvalidOperationException("Crystal logical-map branch exceeds its audited bound.");
                code[branch.Item1] = (byte)delta;
                code.AddRange(new byte[] { 0xAF, ContextFlag, 0xCF, 0x7E, 0x29, 15, 0 });
                foreach (var i in c.reusableSlimeInstances.Where(i => i.Species == branch.Item2))
                    code.AddRange(new byte[] { 0xC9, (byte)i.Context, 0, 0xD0, 5, 0xA9, (byte)i.SourceMap, (byte)(i.SourceMap >> 8), 0x28, 0x6B });
                code.AddRange(new byte[] { 0xAF, 0xDC, 0, 0x7E, 0x28, 0x6B });
            }
            CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset, code.Count); int at = c.workingOffset;
            Array.Copy(code.ToArray(), 0, rom, at, code.Count); c.workingOffset += code.Count; c.workingData.setInt(LevelRoutineKey, at + 0xC00000);
            return at + 0xC00000;
        }
    }
}
