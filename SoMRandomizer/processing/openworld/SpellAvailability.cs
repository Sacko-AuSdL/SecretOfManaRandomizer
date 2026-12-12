using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.config.settings;
using SoMRandomizer.logging;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.hacks.common.util;

namespace SoMRandomizer.processing.openworld
{
    // One entry is one physical caster's destination spell slot. Party Shuffle
    // can duplicate effects; removing one copy never removes another implicitly.
    public sealed class SpellAvailability : RandoProcessor
    {
        public const string Resolved = "spellRemovalResolved", RemovedPrefix = "spellRemovalSlots", Count = "spellRemovalCount";
        public static readonly string[] Slots = { "boy", "girl", "sprite" };
        public sealed class Entry
        {
            public int CharacterSlot { get; private set; }
            public int DestinationId { get; private set; }
            public int SpellId { get; private set; }
            public byte Element { get; private set; }
            public string UnlockSpirit { get { return SomVanillaValues.elementOrbByteToName(Element,false)+" spells"; } }
            public bool RequiresManaMagicUnlock { get { return SpellId==0x20||SpellId==0x23; } }
            internal Entry(int slot,int destination,int actual){CharacterSlot=slot;DestinationId=destination;SpellId=actual;Element=SpellShuffleAssignments.getSpiritFamily(destination);}
        }
        public static bool Enabled(RandoSettings s){return s.get(CommonSettings.PROPERTYNAME_MODE)==OpenWorldSettings.MODE_KEY&&s.get(OpenWorldSettings.PROPERTYNAME_SPELL_REMOVAL)!="off";}
        public static bool HasRemoval(RandoContext c){return c.workingData.hasSetting(Resolved)&&c.workingData.getBool(Resolved);}
        public static int[] RemovedSlots(RandoContext c,int slot){return !HasRemoval(c)||c.workingData.get(RemovedPrefix+slot).Length==0?new int[0]:c.workingData.getIntArray(RemovedPrefix+slot);}
        public static bool IsAvailable(RandoContext c,int slot,int destination){return !RemovedSlots(c,slot).Contains(destination);}
        public static IReadOnlyList<Entry> Entries(RandoContext c,bool includeRemoved=false)
        {
            var result=new List<Entry>();
            for(int slot=0;slot<3;slot++){
                if(!c.workingData.getBool(Slots[slot]+"Exists"))continue;
                int[] row=SpellShuffleAssignments.getRow(c,slot);
                foreach(int destination in SpellShuffleAssignments.getRoleSpellIds(c.workingData.get(Slots[slot]+"Class")))
                    if(includeRemoved||IsAvailable(c,slot,destination))result.Add(new Entry(slot,destination,row==null?destination:row[destination]));
            }
            return result.AsReadOnly();
        }
        // Future crafting can ask for usable effective elements without assuming
        // that acquiring a spirit grants a surviving spell. Caller supplies its
        // actual joined characters/spirits and late Mana Magic unlock state.
        public static bool CanCastElement(RandoContext c,int slot,byte element,IEnumerable<string> ownedSpirits,bool manaMagicUnlocked=false)
        {return Entries(c).Any(e=>e.CharacterSlot==slot&&e.Element==element&&ownedSpirits.Contains(e.UnlockSpirit)&&(!e.RequiresManaMagicUnlock||manaMagicUnlocked));}
        public static byte LearnedMask(RandoContext c,int slot,int spirit)
        {return (byte)Entries(c).Where(e=>e.CharacterSlot==slot&&SpellShuffleAssignments.getSpiritIndex(e.DestinationId)==spirit).Aggregate(0,(mask,e)=>mask|SpellShuffleAssignments.getLearnedMask(e.DestinationId));}
        // Integer nearest rounding, with exact halves upward; no RNG or floating point.
        public static int PercentageCount(int eligible,int percent){if(eligible<0||eligible>63||percent<0||percent>100)throw new ArgumentException("Spell Removal percentage must be an integer from 0 through 100.");return (eligible*percent+50)/100;}
        protected override string getName(){return "Seeded individual Spell Removal";}
        protected override bool process(byte[] original,byte[] output,string seed,RandoSettings s,RandoContext c)
        {
            if(!Enabled(s))return false;
            if(HasRemoval(c))return false;
            string mode=s.get(OpenWorldSettings.PROPERTYNAME_SPELL_REMOVAL),distribution=s.get(OpenWorldSettings.PROPERTYNAME_SPELL_REMOVAL_DISTRIBUTION);
            if(mode!="fixed"&&mode!="random"&&mode!="percentage")throw new ArgumentException("Unknown Spell Removal mode.");
            if(distribution!="random"&&distribution!="balanced")throw new ArgumentException("Unknown Spell Removal distribution.");
            SpellShuffleAssignments.resolveAndStore(s,c,output);
            var candidates=Entries(c,true).Where(e=>s.getBool(OpenWorldSettings.PROPERTYNAME_SPELL_REMOVAL_MANA)||!e.RequiresManaMagicUnlock).ToList();
            int count;
            if(mode=="percentage"){
                int percent=s.getInt(OpenWorldSettings.PROPERTYNAME_SPELL_REMOVAL_PERCENT);
                count=PercentageCount(candidates.Count,percent);
            }else{
                int maximum=s.getInt(OpenWorldSettings.PROPERTYNAME_SPELL_REMOVAL_AMOUNT);
                if(maximum<1||maximum>63||maximum>candidates.Count)throw new ArgumentException("Spell Removal amount/max "+maximum+" exceeds this party's eligible pool of "+candidates.Count+" spell entries (Mana Magic protection included). Choose a smaller amount or different party roles.");
                count=mode=="random"?1+c.randomFunctional.Next(maximum):maximum;
            }
            var removed=new List<Entry>();var perSpirit=new int[8];
            for(int n=0;n<count;n++){
                var eligible=candidates;
                if(distribution=="balanced"){
                    var spirits=candidates.Select(e=>SpellShuffleAssignments.getSpiritIndex(e.DestinationId)).Distinct().ToArray();int minimum=spirits.Min(i=>perSpirit[i]);
                    var lowest=spirits.Where(i=>perSpirit[i]==minimum).ToArray();int spirit=lowest[c.randomFunctional.Next(lowest.Length)];
                    eligible=candidates.Where(e=>SpellShuffleAssignments.getSpiritIndex(e.DestinationId)==spirit).ToList();
                }
                var chosen=eligible[c.randomFunctional.Next(eligible.Count)];removed.Add(chosen);candidates.Remove(chosen);perSpirit[SpellShuffleAssignments.getSpiritIndex(chosen.DestinationId)]++;
            }
            for(int slot=0;slot<3;slot++)c.workingData.setIntArray(RemovedPrefix+slot,removed.Where(e=>e.CharacterSlot==slot).Select(e=>e.DestinationId).OrderBy(n=>n).ToArray());
            c.workingData.setInt(Count,count);c.workingData.setBool(Resolved,true);
            Logging.log("Spell Removal: "+count+" physical spell entries ("+distribution+")", "spoiler");
            foreach(var e in removed){string name=c.namesOfThings==null?e.SpellId.ToString("X2"):c.namesOfThings.getOriginalName(NamesOfThings.INDEX_SPELLS_START+e.SpellId);Logging.log("  Removed: "+Slots[e.CharacterSlot]+" / "+SomVanillaValues.elementOrbByteToName(e.Element,true)+" / "+name,"spoiler");}
            return true;
        }
    }
}
