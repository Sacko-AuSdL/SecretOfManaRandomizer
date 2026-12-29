using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.hacks.openworld;
using static SoMRandomizer.processing.openworld.randomization.OpenWorldSimulator;

namespace SoMRandomizer.processing.openworld.randomization
{
    internal static class CraftingCrystalPrizes
    {
        internal const string ClaimRoster = "craftingCrystalPhase1Roster";
        internal const string PrizeName = "Crafting Crystal";

        internal static bool IsActive(RandoSettings settings) =>
            settings.getBool(OpenWorldSettings.PROPERTYNAME_WEAPON_CRAFTING);

        internal static PrizeLocation[] Select(Dictionary<PrizeLocation, PrizeItem> placements, SimResult result,
            Dictionary<int, List<byte>> events)
        {
            // Validation bypass has synthetic spheres and no verified reachable locations.
            if (result.crystalExcludedPlandoLocations == null) return new PrizeLocation[0];
            var reachable = new HashSet<string>(result.collectionCycles.SelectMany(cycle => cycle));
            var pinned = new HashSet<string>(result.crystalExcludedPlandoLocations);
            var selected = placements.Where(pair =>
            {
                PrizeLocation location = pair.Key;
                string name = location.locationName;
                return pair.Value.prizeName == "nothing" && pair.Value.gotItemEventFlag == 0
                    && location.mapNum == -1 && events.ContainsKey(location.eventNum)
                    && location.eventNum != 0x399 && location.eventNum != 0x586
                    && !name.StartsWith("starter weapon", StringComparison.Ordinal)
                    && name != "watts (axe)" && name != "sandship captain"
                    && reachable.Contains(name) && !pinned.Contains(name);
            }).Select(pair => pair.Key).OrderBy(loc => loc.eventNum).ThenBy(loc => loc.eventReplacementIndex).ToArray();
            if (selected.Length > CrystalCraftingState.ClaimCapacity)
                throw new InvalidOperationException("Crafting Crystal seed needs " + selected.Length
                    + " independent claims. The save format supports " + CrystalCraftingState.ClaimCapacity + ".");
            if (selected.GroupBy(loc => new { loc.eventNum, loc.eventReplacementIndex }).Any(group => group.Count() > 1))
                throw new InvalidOperationException("Multiple Crafting Crystal checks own the same prize event slot.");
            return selected;
        }

        internal static Dictionary<PrizeLocation, PrizeItem> Allocate(byte[] rom,
            Dictionary<PrizeLocation, PrizeItem> placements, SimResult result, RandoContext context)
        {
            var locations = Select(placements, result, context.replacementEvents);
            context.eventHackMgr.EnsureTextDispatchSpace = locations.Length != 0;
            context.workingData.set(ClaimRoster, string.Join(",", locations.Select(
                loc => loc.eventNum.ToString("X3") + "/" + loc.eventReplacementIndex.ToString("X2"))));
            context.workingData.setInt(ClaimRoster + "Count", locations.Length);
            var prizes = new Dictionary<PrizeLocation, PrizeItem>(placements);
            for (int id = 0; id < locations.Length; id++)
            {
                byte command = WeaponCraftingNative.EmitCrystalClaim(rom, context, id);
                prizes[locations[id]] = new PrizeItem(PrizeName, "crafting crystal", new byte[] { 0x57, command },
                    PrizeName, 0, placements[locations[id]].value) { crystalClaim = id };
            }
            return prizes;
        }
    }
}
