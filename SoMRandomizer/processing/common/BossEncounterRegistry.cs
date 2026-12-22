using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using static SoMRandomizer.processing.common.SomVanillaValues;
using Slot = SoMRandomizer.processing.common.VanillaBossMaps.VanillaBossMap;

namespace SoMRandomizer.processing.common
{
    public enum BossExecutionKind { Native, Direct, DonorCopy, Specialized, DestinationCopy }
    public enum BossCapabilityStatus { Unsupported, Implemented, ManualPilot }

    /// <summary>Immutable description, NOT a replacement runtime death handler.</summary>
    public sealed class BossEncounterBinding
    {
        public string Destination { get; }
        public int DestinationMap { get; }
        public byte SelectedEncounter { get; }
        public BossExecutionKind Execution { get; }
        public BossCapabilityStatus Capability { get; }
        public string Adapter { get; }
        public int PhysicalMap { get; }
        public int TemplateMap { get; }
        public int DestinationCompletionEvent { get; }
        public int EncounterCompletionEvent { get; }
        public ReadOnlyCollection<int> EntryDoors { get; }
        public ReadOnlyCollection<int> EntryEvents { get; }
        public string CompletionCondition { get; }
        public string DestinationContinuation { get; }
        public string ReentryContract { get; }
        // Named ownership groups intentionally allow the two directions of an
        // existing adapter to SHARE its already-reserved block. Stage 2 will
        // add transactional multi-binding allocation; these are not free spans.
        public ReadOnlyCollection<string> Resources { get; }

        internal BossEncounterBinding(Slot slot, byte boss, BossExecutionKind kind,
            BossCapabilityStatus status, string adapter, int physical, int template,
            int destinationEvent, int encounterEvent, IEnumerable<int> doors,
            IEnumerable<int> events, string condition, string continuation,
            string reentry, IEnumerable<string> resources)
        {
            Destination = slot.name; DestinationMap = slot.originalMapNum;
            SelectedEncounter = boss; Execution = kind; Capability = status;
            Adapter = adapter; PhysicalMap = physical; TemplateMap = template;
            DestinationCompletionEvent = destinationEvent; EncounterCompletionEvent = encounterEvent;
            EntryDoors = Array.AsReadOnly(doors.ToArray()); EntryEvents = Array.AsReadOnly(events.ToArray());
            CompletionCondition = condition; DestinationContinuation = continuation;
            ReentryContract = reentry; Resources = Array.AsReadOnly(resources.ToArray());
        }
    }

    /// <summary>
    /// One snapshot of the EXISTING selector's assignments per generation.
    /// Capability queries delegate in the original order, with no RNG/ROM writes.
    /// Existing adapters still own construction, event edits and collision checks.
    /// </summary>
    public sealed class BossEncounterRegistry
    {
        public ReadOnlyCollection<BossEncounterBinding> Bindings { get; }
        private BossEncounterRegistry(IEnumerable<BossEncounterBinding> bindings)
        { Bindings = Array.AsReadOnly(bindings.ToArray()); }

        public static Slot[] Destinations()
        {
            return VanillaBossMaps.BY_VANILLA_BOSS_ID.Values
                .Concat(new[] { VanillaBossMaps.DOPPELGANGERS }).ToArray();
        }

        public static byte[] GetRandomPool(Slot slot)
        {
            var pool = DoppelgangerBossArenaRedirect.getOpenWorldRandomPool(slot);
            pool = pool.Concat(NativeBlackSlimePlacements.Candidates(slot.originalMapNum)).Distinct().ToArray();
            pool = pool.Concat(NativeWallArenaPlacements.Candidates(slot.originalMapNum)).Distinct().ToArray();
            pool = pool.Concat(NativeAdditionalBg2Placements.Candidates(slot.originalMapNum)).Distinct().ToArray();
            pool = pool.Concat(NativeAdditionalLandingPlacements.Candidates(slot.originalMapNum)).Distinct().ToArray();
            pool = pool.Concat(AcceptedBlueSpikePlacements.Candidates(slot.originalMapNum)).Distinct().ToArray();
            pool = pool.Concat(NativeAdditionalBurrowPlacements.Candidates(slot.originalMapNum)).Distinct().ToArray();
            if(NativeTrioPlacements.Supports(slot.originalMapNum,0x80))pool=pool.Concat(new byte[]{0x80}).Distinct().ToArray();
            if(NativeTrioPlacements.AdmitsShadows(slot.originalMapNum)&&NativeTrioPlacements.Supports(slot.originalMapNum,0x81))pool=pool.Concat(new byte[]{0x81}).Distinct().ToArray();
            // These native layer-1 rooms use the ordinary single-actor death
            // callback. Vampire/Buffy share controller 4 and resource 15; their
            // initialization preserves these rooms' active scenery/collision.
            // Keep this admission Open World-only: Vanilla Rando's historical
            // roster-preserving compatibility arrays are intentionally unchanged.
            if(slot==VanillaBossMaps.HYDRA)
                return pool.Concat(new byte[]{0x73,0x75,0x77,0x6E,0x79}.Where(b=>NativeSlimeArenaRendering.Supports(434,b))).Distinct().ToArray();
            if(slot==VanillaBossMaps.THUNDERGIGAS)
                return pool.Concat(new byte[]{0x73,0x75,0x77,0x6E,0x79}.Where(b=>NativeSlimeArenaRendering.Supports(226,b))).Distinct().ToArray();
            if(slot==VanillaBossMaps.FIREGIGAS)
                return pool.Concat(new byte[]{0x79,0x73,0x75,0x77,0x6E}.Where(b=>NativeSlimeArenaRendering.Supports(495,b))).Distinct().ToArray();
            if(slot==VanillaBossMaps.MECHRIDER2)
                return pool.Concat(new byte[]{BOSSID_VAMPIRE,BOSSID_BUFFY,0x73,0x75,0x77,0x6E,0x79}).Distinct().ToArray();
            if(slot==VanillaBossMaps.MANTISANT||slot==VanillaBossMaps.BOREAL)
                return pool.Concat(new byte[]{0x73,0x75,0x77,0x6E,0x79}).Distinct().ToArray();
            if(slot==VanillaBossMaps.TONPOLE)
                return pool.Concat(new byte[]{0x73,0x75,0x77,0x6E,0x79}).Distinct().ToArray();
            if(slot==VanillaBossMaps.KILROY||slot==VanillaBossMaps.KETTLEKIN)
                return pool.Concat(slot==VanillaBossMaps.KILROY?new byte[]{BOSSID_VAMPIRE,BOSSID_BUFFY,0x73,0x75,0x77,0x6E,0x79}:new byte[]{0x73,0x75,0x77,0x6E,0x79}).Distinct().ToArray();
            if(slot==VanillaBossMaps.MINOTAUR)
                return pool.Concat(new byte[]{0x73,0x75,0x77,0x6E,0x79}).Distinct().ToArray();
            if(slot==VanillaBossMaps.MECHRIDER3||slot==VanillaBossMaps.BUFFY)
                return pool.Concat(new byte[]{BOSSID_VAMPIRE,BOSSID_BUFFY,0x73,0x75,0x77,0x6E,0x79}).Distinct().ToArray();
            if (slot == VanillaBossMaps.MECHRIDER2 || slot == VanillaBossMaps.MECHRIDER3
                || slot == VanillaBossMaps.KILROY)
                return pool.Concat(new[] { BOSSID_VAMPIRE, BOSSID_BUFFY }).Distinct().ToArray();
            if(slot==VanillaBossMaps.METALMANTIS)
                return pool.Concat(new[]{BOSSID_DOOMSWALL,BOSSID_REDDRAGON,BOSSID_BLUEDRAGON,BOSSID_DARKLICH,BOSSID_WATERMELON}).Distinct().ToArray();
            if(slot==VanillaBossMaps.FROSTGIGAS)
                return pool.Concat(new byte[]{0x73,0x75,0x79,0x6E}).Distinct().ToArray();
            if(slot==VanillaBossMaps.LIMESLIME)
                return pool.Concat(new[]{BOSSID_WALLFACE}).Distinct().ToArray();
            if(slot==VanillaBossMaps.DREADSLIME)
                return pool.Concat(new[]{BOSSID_WALLFACE}).Distinct().ToArray();
            if(slot==VanillaBossMaps.TRIPLE_TONPOLE)
                return pool.Concat(new[]{DoppelgangerBossArenaRedirect.BOSS_ID,(byte)0x73,(byte)0x77,(byte)0x79,(byte)0x6E}).Distinct().ToArray();
            return pool;
        }

        // Separate evidence from public admission and from the selected physical
        // binding. A manually accepted harness must not silently become a pool entry.




        public static BossCapabilityStatus Capability(Slot slot, byte boss)
        {
            return GetRandomPool(slot).Contains(boss)
                ? BossCapabilityStatus.Implemented : BossCapabilityStatus.Unsupported;
        }

        internal static bool AllowsManualPilot(RandoContext context, Slot slot, byte boss)
        {
            return context.frostJehkManualPilot && slot == VanillaBossMaps.DOPPELGANGERS
                && boss == BOSSID_FROSTGIGAS || slot==VanillaBossMaps.DOOMSWALL && context.nativeDoomArenaManualBoss==boss
                || NativeSlimeArenaRendering.IsManualPrototype(context,slot.originalMapNum,boss)
                || NativeTrioPlacements.Prototype(context,slot.originalMapNum,boss) || NativeBlackSlimePlacements.Pilot(context,slot.originalMapNum,boss);
        }

        internal static void Capture(RandoContext context, byte[] originalRom, IDictionary<Slot, byte> assignments)
        {
            context.bossEncounters = new BossEncounterRegistry(Destinations().Select(slot =>
                Describe(originalRom, slot, assignments == null ? slot.getOriginalBossId(originalRom) : assignments[slot], context)));
            if(assignments!=null)BossEntryDelay.Prepare(context,context.bossEncounters.Bindings.Where(b=>b.SelectedEncounter==0x81
                || b.DestinationMap==361&&b.SelectedEncounter!=0x80
                || AcceptedBlueSpikePlacements.Supports(b.DestinationMap,b.SelectedEncounter)).Select(b=>b.PhysicalMap));
        }

        private static BossEncounterBinding Describe(byte[] originalRom, Slot slot, byte boss, RandoContext context = null)
        {
            byte native = slot.getOriginalBossId(originalRom);
            var kind = native == boss ? BossExecutionKind.Native : BossExecutionKind.Direct;
            int physical = slot.originalMapNum, template = physical;
            int destinationEvent = slot == VanillaBossMaps.DOPPELGANGERS ? 0x4E5
                : slot == VanillaBossMaps.TRIPLE_TONPOLE ? 0x66A
                : VanillaMapUtil.getObjects(originalRom, physical)[slot.originalObjNum].getEvent();
            int encounterEvent = destinationEvent;
            string adapter = "Native/direct", condition = "Native actor death callback; existing slot event guards";
            string continuation = "Original destination event/prize/progression/return (including NPC handoffs), never donor story";
            string reentry = "Existing destination visibility/completion flags and entry guards";
            var doors = new List<int>();
            for (int door = 0; door < 0x400; door++)
                if (VanillaDoorUtil.getDoor(originalRom, door).getTargetMap() == physical) doors.Add(door);
            var entries = VanillaMapUtil.getTriggers(originalRom, physical).Where(e => e < 0x800).Select(e => (int)e).Distinct().ToList();
            var resources = new List<string>();

            if (NativeTrioPlacements.Supports(physical,boss)||NativeTrioPlacements.Prototype(context,physical,boss))
            {
                adapter="NativeTrioPlacements";kind=BossExecutionKind.Direct;encounterEvent=boss==0x80?NativeTrioPlacements.Completion(context,physical):RepeatedDoppelgangerEncounters.Completion(context,physical);
                condition=boss==0x80?(NativeTrioPlacements.IndependentTriple(context,physical)?"Three native terminal-death statuses; independent location completion; controlled living owner":"Three native terminal deaths; E3 reset before native door"):"Native all-three shadow status gate; controlled living event owner";
                resources.Add("Three native actors; Jabber reuses three alternate-state records, Tropicallo expands to five preserving two NPCs, other maps add16 bytes; prefix capacity bounded to two singleton owners; native scenery/doors and original destination completion");
            }
            else if (slot == VanillaBossMaps.DOOMSWALL && (boss == 0x80 || boss == 0x81))
            {
                adapter="NativeDoomTrio"; kind=BossExecutionKind.Direct;
                encounterEvent=boss==0x80?0x6D2:RepeatedDoppelgangerEncounters.Completion(context,physical);
                entries=new List<int>{0x54D,0x54E}; doors=new List<int>{0x14F,0x150};
                condition="All three final deaths -> destination553; flag2D=5 exactly once";
                reentry="Cleared native map410 and original northern progression doors";
                resources.Add("Native map407; independently owned 16-byte prefix expansion; E3/6D2 for Triple or controller-owned6D6 for shadows; singleton unchanged");
            }
            else if (slot == VanillaBossMaps.DOPPELGANGERS || boss == DoppelgangerBossArenaRedirect.BOSS_ID)
            {
                adapter = "DoppelgangerBossArenaRedirect";
                bool reverse = slot == VanillaBossMaps.DOPPELGANGERS && boss != native;
                condition = "Native all-three actor $4A status gate";
                if (reverse)
                {
                    kind = BossExecutionKind.DonorCopy; physical = DoppelgangerBossArenaRedirect.MANTIS_MAP;
                    template = boss == BOSSID_FROSTGIGAS ? MAPNUM_FROSTGIGAS_ARENA : MAPNUM_MANTISANT_ARENA;
                    encounterEvent = DoppelgangerBossArenaRedirect.JEHK_DEATH_EVENT;
                    entries = new List<int> { 0x3DB }; doors = new List<int> { 0x304 };
                    condition = "Real bound actor death -> 6BB -> Jehk flag 3F=5 -> guarded 4E5";
                    continuation = "4E5 Jehk prize/3F=6 -> Door038 -> 41B HP/status -> 2F84 MP";
                    reentry = "3F>=6 -> 6BA Door038 only; no spawn/prize";
                }
                else if (boss != native)
                {
                    kind = BossExecutionKind.Specialized; physical = DoppelgangerBossArenaRedirect.SHADOW_MAP;
                    template = MAPNUM_DOPPEL_ARENA; encounterEvent = DoppelgangerBossArenaRedirect.COMPLETION_EVENT;
                    entries = new List<int> { DoppelgangerBossArenaRedirect.ENTRY_EVENT }; doors = new List<int> { 0x08D };
                    condition += " -> Potos=C -> 112"; reentry = "Potos>=C -> 6B9 Door08E only";
                }
                if (boss != native)
                    resources.Add("Doppelganger shared: maps1F1-1F3; ROM08FF50-08FFA3; events6D5/6D6/6B9/6BA/6BB; existing Potos/Jehk flags");
                // Static assessments describe the production contract, not the
                // retained historical donor harness. Capture below additionally
                // records the actual immutable per-seed construction binding.
                if (context == null && reverse && (DoppelgangerEncounterExpansion.JehkBosses.Contains(boss) || NativeBlackSlimePlacements.Supports(72,boss) || NativeWallArenaPlacements.Supports(72,boss)))
                {
                    kind = DoppelgangerEncounterExpansion.IsDirectJehk(boss) ? BossExecutionKind.Direct : BossExecutionKind.DonorCopy;
                    physical = kind == BossExecutionKind.Direct ? MAPNUM_DOPPEL_ARENA : DoppelgangerBossArenaRedirect.MANTIS_MAP;
                    template = kind == BossExecutionKind.Direct ? MAPNUM_DOPPEL_ARENA : VanillaBossMaps.BY_VANILLA_BOSS_ID[boss].originalMapNum;
                }
                if (context == null && boss == DoppelgangerBossArenaRedirect.BOSS_ID && slot != VanillaBossMaps.DOPPELGANGERS
                    && slot != VanillaBossMaps.MANTISANT && DoppelgangerEncounterExpansion.SupportsShadows(slot))
                {
                    template = DoppelgangerEncounterExpansion.UsesDestinationGeometry(slot) ? slot.originalMapNum : MAPNUM_DOPPEL_ARENA;
                    if (slot == VanillaBossMaps.DRAGONWORM) kind = BossExecutionKind.DestinationCopy;
                    doors = DoppelgangerEncounterExpansion.ShadowDestinations.Single(d => d.Map == slot.originalMapNum).Doors.ToList();
                    condition = "Bound all-three native status gate -> destination completion";
                    reentry = "Destination completion flag -> guarded destination return";
                }
                var expanded = context == null ? null : context.doppelgangerExpansion;
                if (expanded != null && reverse)
                {
                    kind = expanded.DirectJehk ? BossExecutionKind.Direct : BossExecutionKind.DonorCopy;
                    physical = expanded.DirectJehk ? MAPNUM_DOPPEL_ARENA : DoppelgangerBossArenaRedirect.MANTIS_MAP;
                    template = expanded.DirectJehk ? MAPNUM_DOPPEL_ARENA : VanillaBossMaps.BY_VANILLA_BOSS_ID[boss].originalMapNum;
                    continuation += " -> explicit JSR626 destination music after return";
                }
                else if (expanded != null && slot == expanded.ForeignSlot)
                {
                    kind = expanded.PreservesDestinationTraversal ? BossExecutionKind.DestinationCopy : BossExecutionKind.Specialized; physical = DoppelgangerBossArenaRedirect.SHADOW_MAP;
                    template = expanded.UsesDonor ? MAPNUM_DOPPEL_ARENA : slot.originalMapNum;
                    encounterEvent = 0x6D6; doors = expanded.Destination.Doors.ToList();
                    entries = new List<int> { 0x6D5 };
                    condition = "Bound map/species/native death-status + living party -> safe deferred all-three 4A -> destination event";
                    continuation = expanded.Completion.ToString("X3") + " unchanged destination rewards/flags/return/music";
                    reentry = expanded.PreservesDestinationTraversal
                        ? "Destination flag >= completed -> area music only; stay on clearing with native upper/lower exits; no repeated prize"
                        : "Destination flag >= completed -> 6B9 destination return only; no repeated prize";
                }
                if (expanded != null && boss != native)
                {
                    resources.Clear();
                    resources.Add("Doppelganger shared transactional reserve: maps1F1-1F3; ROM08FF50-08FFB8; events6D5/6D6/6B9/6BA/6BB; optional pieces3E2/3B8; chained idleB6A4");
                }
            }
            else if (NativeBlackSlimePlacements.Supports(slot.originalMapNum,boss)||NativeBlackSlimePlacements.Has(context,slot.originalMapNum)) {
                adapter="NativeBlackSlimePlacements";kind=BossExecutionKind.Direct;physical=template=slot.originalMapNum;
                var room=NativeBlackSlimePlacements.Rooms[physical];entries=room.Entry<0?new List<int>():new List<int>{room.Entry};doors=new List<int>{room.Door};
                condition=NativeBlackSlimePlacements.NativePresentation(physical)?"Native Mode7 parent death0F -> unchanged crystal destination callback and original pre-reward return":"Native Mode7 parent death0F -> original guarded destination callback -> existing neutral reward stage";
                continuation="Original destination Orb/prize/flags and native return; no donor combat map";
                resources.Add("Native Mode7 resources; original layer1 collision/map pieces/doors; six native helpers within nine slots; bounded independent owner maps");
            }
            else if (NativeSlimeArenaRendering.Supports(slot.originalMapNum,boss)||NativeSlimeArenaRendering.IsManualPrototype(context,slot.originalMapNum,boss))
            {
                adapter="NativeSlimeArenaRendering";kind=BossExecutionKind.Direct;
                resources.Add("Accepted native scene; one cache/upload/finish owner; expanded allocation; no native pointer relocation");
                entries=new List<int>{slot==VanillaBossMaps.THUNDERGIGAS?0x5F4:slot==VanillaBossMaps.FIREGIGAS?0x236:slot==VanillaBossMaps.MECHRIDER2?0x52E:slot==VanillaBossMaps.FROSTGIGAS?0x66B:slot==VanillaBossMaps.METALMANTIS?0x51D:slot==VanillaBossMaps.LIMESLIME?0x543:0x424};
                continuation=slot==VanillaBossMaps.THUNDERGIGAS?"5F5 native Orb/prize, flag46=5; refresh native room226, original progression exits; 62A native music":slot==VanillaBossMaps.FIREGIGAS?"237 native Gnome Orb/prize, flag18=6 -> Door0DE native return314":slot==VanillaBossMaps.MECHRIDER2?"52F native Orb/prize, flag35=8; native town return or Flammie":slot==VanillaBossMaps.FROSTGIGAS?"66D native Frost completion; destination reward and exits":slot==VanillaBossMaps.METALMANTIS?"527 native Metal completion/flag58 -> destination prize and exits":slot==VanillaBossMaps.LIMESLIME?"544 Shade progression -> Door286 -> Shade NPC586 prize":"425 -> Door0C0 -> prize -> Door0C0 -> 42C";
                if(slot==VanillaBossMaps.HYDRA){doors=new List<int>{0x31A};entries.Clear();continuation="59B native Hydra location reward and flag40 progression; Door31B to435; original NPC/cleared phases3/4 retained";}
            }
            else if (slot == VanillaBossMaps.LIMESLIME && boss != native || boss == BOSSID_LIMESLIME && boss != native)
            {
                adapter = "LimeSlimeBossArenaRedirect";
                bool reverse = slot == VanillaBossMaps.LIMESLIME;
                kind = reverse ? BossExecutionKind.DonorCopy : BossExecutionKind.Specialized;
                physical = reverse ? LimeSlimeBossArenaRedirect.FOREIGN_IN_SHADE_SLOT_MAP_ID : LimeSlimeBossArenaRedirect.LIME_IN_FOREIGN_SLOT_MAP_ID;
                template = reverse ? VanillaBossMaps.BY_VANILLA_BOSS_ID[boss].originalMapNum : MAPNUM_LIMESLIME_ARENA;
                if (reverse) { doors = new List<int> { 0x03A }; entries = new List<int> { 0x543 }; }
                resources.Add("Lime shared: maps1FA-1FD; ROM08E080-08E0A7/08FFBA-08FFDD; empty triggers088FEE; pieces3E4/3E5/3E6/3DA/0E9; stage Door10B");
                condition = reverse ? condition : "Mode7 death0F -> death02/neutral1FB/dialogue reset -> destination callback";
                if (reverse) continuation = "544 Shade progression -> Door286/orb -> 542 -> Shade NPC586 prize";
            }
            else if (slot == VanillaBossMaps.DREADSLIME && boss != native || boss == BOSSID_DREADSLIME && boss != native)
            {
                adapter = "DreadSlimeBossArenaRedirect";
                bool reverse = slot == VanillaBossMaps.DREADSLIME;
                kind = reverse ? BossExecutionKind.DonorCopy : BossExecutionKind.Specialized;
                physical = reverse ? DreadSlimeBossArenaRedirect.FORTRESS_MAP_ID : DreadSlimeBossArenaRedirect.DREAD_MAP_ID;
                template = reverse ? VanillaBossMaps.BY_VANILLA_BOSS_ID[boss].originalMapNum : MAPNUM_DREADSLIME_ARENA;
                if (reverse) { doors = new List<int> { 0x152 }; entries = new List<int> { 0x424 }; }
                resources.Add("Dread: maps1F6-1F9; ROM08FEE0-08FF17; pieces1B7/3D3/3D4; shared Lime neutral stage");
                condition = reverse ? condition : "Mode7 death0F -> death02/neutral1FB/dialogue reset -> destination callback";
                if (reverse) continuation = "425 Fortress progression/731 -> Door0C0 -> prize -> Door0C0 -> 42C";
            }
            else if (boss == TripleTonpoleBossArenaRedirect.BOSS_ID || slot == VanillaBossMaps.TRIPLE_TONPOLE)
            {
                adapter = "TripleTonpoleBossArenaRedirect";
                if (boss == TripleTonpoleBossArenaRedirect.BOSS_ID && boss != native)
                {
                    kind = BossExecutionKind.Specialized; physical = TripleTonpoleBossArenaRedirect.MAP_ID;
                    template = MAPNUM_TRIPLETONPOLE_ARENA; encounterEvent = TripleTonpoleBossArenaRedirect.DEATH_EVENT;
                    entries = new List<int> { TripleTonpoleBossArenaRedirect.ENTRY_EVENT };
                    condition = "Three real Tonpole/transformed deaths; E3 exact-three guard -> destination callback";
                    resources.Add("Triple: maps1F4/1F5; ROM08FF20-08FF4D; pieces1D7/1D8; events6D2/6D3/6D4; flagE3");
                }
                else condition = boss == native ? "Native exact-three callback -> 66A" : "One bound actor -> 66A; extra Ice actors hidden";
            }
            if (slot == VanillaBossMaps.MECHRIDER1 && boss == TripleTonpoleBossArenaRedirect.BOSS_ID
                && (context == null || TripleTonpoleBossArenaRedirect.isDirectSandship(context)))
            {
                kind=BossExecutionKind.Direct; physical=template=340; adapter="AcceptedDirectBossPlacements";
                entries=new List<int>{0x28A}; doors=new List<int>{0x193};
                resources.Clear(); resources.Add("Independent native map340 prefix16; reserve088FE0-088FFF; rebased native pointers; E3/events6D2; Triple guarded physical map340");
                continuation="2A1 fixed Spear Orb/28=F/Door1FF/crew; Captain2A3 owns independent prize";
                reentry="28=F -> 2A8 crew bypass; E3 reset only before uncleared encounter";
            }
            if(slot==VanillaBossMaps.MECHRIDER1 && boss==0x81){
                adapter="AcceptedSandshipDoppelgangers";kind=BossExecutionKind.Direct;physical=template=340;encounterEvent=0x6D6;
                entries=new List<int>{0x28A};doors=new List<int>{0x193};resources.Clear();
                resources.Add("Independent native Sandship prefix16; reserve088FE0-088FFF; guarded all-three event6D6; chained idleB6A4; independent flag28; singleton selection retained");
                condition="Native shadow slots4/5/6 status80 -> 6D6 -> 2A1; no individual death callback";
                continuation="2A1 Spear Orb -> crew; Captain2A3 independent prize";reentry="28=F -> 2A8 crew bypass";
            }
            if(slot==VanillaBossMaps.TRIPLE_TONPOLE && (boss==BOSSID_REDDRAGON||boss==BOSSID_AXEBEAK||boss==BOSSID_BLUESPIKE)){
                adapter="AcceptedDirectBossPlacements";kind=BossExecutionKind.Direct;physical=template=361;entries=new List<int>{0x669};doors=new List<int>{0x2C2};
                resources.Clear();resources.Add(boss==BOSSID_REDDRAGON?"Accepted native Ice Red Dragon spawn11,14 and dragon scroll/display; no shared AI operands":boss==BOSSID_BLUESPIKE?"Accepted native Ice Blue Spike spawn11,16; three exclusive landing setters; entry/control-bound enemy startup delay":"Accepted native Ice Axe Beak eleven exclusive X/Y landing operands; native source AI");
                condition="One native actor callback66A; extra Ice records hidden";continuation="Established single-boss Ice reward/flags/return; native reentry and autosave";
            }
            if (slot == VanillaBossMaps.TONPOLE && boss == BOSSID_SPIKEY)
            {
                adapter="AcceptedDirectBossPlacements"; kind=BossExecutionKind.Direct;
                resources.Add("Exclusive Spikey center/side operands 02DCBA/BF,02DCCD/D2,02DCE0/E5; native Undine objects/geometry");
                continuation="233 fixed Orb/A0/music; NPC581 owns two independent prizes; native Doors143/146/147";
            }
            if ((slot==VanillaBossMaps.MECHRIDER1 && boss==BOSSID_SNOWDRAGON) || (slot==VanillaBossMaps.TONPOLE && boss==BOSSID_SPRINGBEAK))
            {
                adapter="AcceptedDirectBossPlacements";kind=BossExecutionKind.Direct;
                resources.Add(boss==BOSSID_SNOWDRAGON ? "Destination-only native dragon scroll14/display0; no shared coordinate writes" : "Exclusive Spring Beak eleven native X/Y operands; accepted Fix2 landings; native Undine flags/doors");
            }
            if(slot==VanillaBossMaps.MECHRIDER1 && AcceptedDirectBossPlacements.SandshipOrdinaryBosses.Contains(boss))
            {
                adapter="AcceptedDirectBossPlacements";kind=BossExecutionKind.Direct;physical=template=340;
                entries=new List<int>{0x28A};doors=new List<int>{0x193};
                resources.Add(boss==BOSSID_HYDRA ? "Accepted Hydra Fix2: map340/species/valid shadow-owner scoped C2200D/C2202D selector; expanded immutable routine; no AI/world/reward changes" : "Accepted native Sandship single-actor recipe; no shared AI operands or new allocation");
                continuation="2A1 fixed Spear Orb/28=F/Door1FF/crew; Captain2A3 independent prize";
                reentry="28=F -> 2A8 crew bypass; no repeated boss or Orb";
            }
            if(slot==VanillaBossMaps.FROSTGIGAS && boss==BOSSID_BLUEDRAGON)
            {
                adapter="AcceptedDirectBossPlacements";kind=BossExecutionKind.Direct;
                resources.Add("Native Frost map364 actor/header only; accepted Blue Dragon (10,14), scroll2E/display0; no shared AI operands");
                reentry="26>=4: native Santa-room clear guard; no empty boss-room entry";
            }
            if(slot==VanillaBossMaps.TRIPLE_TONPOLE && boss==BOSSID_BOREAL)
            {
                adapter="AcceptedDirectBossPlacements";kind=BossExecutionKind.Direct;physical=template=361;
                resources.Add("Exclusive Boreal burrows024A33-024A61 and helper coordinates02464B-024651; native Ice map/doors/events; native Brambler indexing retained");
            }
            if(boss==BOSSID_HYDRA && AcceptedHydraDestinations.Supports(slot.originalMapNum)){
                kind=BossExecutionKind.Direct;adapter="AcceptedHydraDestinations";physical=template=slot.originalMapNum;
                resources.Add("Accepted Fix3 OBJ display25; per-map immutable Hydra body/shadow selector leaves with bounded shared dispatch; native geometry/AI/events unchanged");
            }
            if(slot==VanillaBossMaps.DOOMSWALL && boss<0x80 && AcceptedNativeDoomArena.Supports(boss)){
                kind=BossExecutionKind.Direct;adapter="AcceptedNativeDoomArena";physical=template=407;
                entries=new List<int>{0x54D,0x54E};doors=new List<int>{0x14F,0x150};resources.Clear();
                resources.Add("Native map407/410; guarded private portals6BC-6BE; native doors314/315/317; optional exclusive cat operands or shared per-map Hydra renderer");
                condition="Native actor553 -> once-only Orb/prize and 2D=5; no victory teleport";
                continuation="Walk through original north doors314/315 or south317 after victory";
                reentry="Native clear doors312/313/316 -> empty native room410; saved flag2D";
            }
            if (context != null && ReusableSlimeArena.Multiple(context, boss)
                && context.reusableSlimeInstances.Any(i => i.SourceMap == slot.originalMapNum && i.Species == boss))
            {
                adapter = "ReusableSlimeArena"; kind = BossExecutionKind.DonorCopy;
                encounterEvent = boss == 0x6A ? ReusableSlimeArena.LimeDispatcher : ReusableSlimeArena.DreadDispatcher;
                resources.Add("Diagnostic-only shared native crystal arena; persisted E4 location context; claimed once before destination-owned reward/return; public singleton unchanged");
            }
            var capability = Capability(slot, boss);
            if (context != null && AllowsManualPilot(context, slot, boss)) capability = BossCapabilityStatus.ManualPilot;
            // Legacy ordinary plando is not uniform admission. Describe it, but
            // never label an unsupported forced value as an approved capability.
            return new BossEncounterBinding(slot, boss, kind, capability, adapter, physical,
                template, destinationEvent, encounterEvent, doors, entries, condition, continuation, reentry, resources);
        }
    }
}
