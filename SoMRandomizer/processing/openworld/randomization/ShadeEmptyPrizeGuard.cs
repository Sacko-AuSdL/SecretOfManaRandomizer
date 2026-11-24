using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;

namespace SoMRandomizer.processing.openworld.randomization
{
    // Shade's two independent checks can include an intentionally empty first
    // prize. Empty PrizeItems have no item flag; do not replay that dialogue
    // before the second prize's already-collected guard on every interaction.
    public static class ShadeEmptyPrizeGuard
    {
        // Not in the gold/orb flag pools. Reindeer mode owns this flag instead;
        // leave both Christmas event architectures unchanged below.
        public const byte EmptyCollectedFlag = 0x2A;
        public static void Apply(IDictionary<PrizeLocation, PrizeItem> placements, RandoContext context)
        {
            string goal = context.workingData.get(OpenWorldGoalProcessor.GOAL_SHORT_NAME);
            if (goal == OpenWorldGoalProcessor.GOAL_REINDEER || goal == OpenWorldGoalProcessor.GOAL_GIFTMODE) return;
            var slots = placements.Where(p => p.Key.eventNum == 0x586).ToArray();
            if (slots.Length == 0) return;
            var first = slots.Single(p => p.Key.eventReplacementIndex == 0).Value;
            var second = slots.Single(p => p.Key.eventReplacementIndex == 1).Value;
            if (first.prizeName != "nothing") return;
            context.replacementEvents[0x586] = Build(context.replacementEvents[0x586], first, second);
        }

        public static List<byte> Build(IList<byte> original, PrizeItem first, PrizeItem second)
        {
            if (first.prizeName != "nothing" || first.gotItemEventFlag != 0)
                throw new InvalidOperationException("Shade empty-prize contract changed.");
            int open = original.IndexOf(EventCommandEnum.OPEN_DIALOGUE.Value);
            if (open != 0 && open != 5)
                throw new InvalidOperationException("Unexpected Shade seed/dialogue prefix.");
            int length = first.eventData.Length;
            if (!original.Skip(open + 1).Take(length).SequenceEqual(first.eventData)
                || original[open + 1 + length] != 0x28 || original[open + 2 + length] != 0
                || original[open + 3 + length] != 0x52)
                throw new InvalidOperationException("Unexpected Shade first-prize dialogue boundary.");
            var result = original.Take(open + 1).ToList();
            if (second.prizeName != "nothing") {
                byte[] guard = second.eventData.Take(5).ToArray();
                if (guard.Length != 5 || guard[0] != 0x42 || guard[1] != second.gotItemEventFlag
                    || second.gotItemEventFlag == 0 || guard[3] != 0x13 || guard[4] != 0x96)
                    throw new InvalidOperationException("Shade genuine-prize guard is not recognized.");
                // Existing saves with the genuine prize collected reach Already
                // immediately, even though the old empty slot had no saved flag.
                result.AddRange(guard);
                // An interrupted/saved empty check must still allow the genuine
                // second prize. Skip only the empty text, never the real prize.
                int skip = 3 + length + 3;
                if (skip > 255) throw new InvalidOperationException("Shade empty dialogue exceeds native jump range.");
                result.AddRange(new byte[] { 0x42, EmptyCollectedFlag, 0x1F, 0x0B, (byte)skip });
            } else {
                // Both checks are intentionally empty: show their original
                // messages once, without inventing an item or item flag.
                result.AddRange(new byte[] { 0x42, EmptyCollectedFlag, 0x1F, 0x13, 0x96 });
            }
            result.AddRange(new byte[] { 0x30, EmptyCollectedFlag, 1 });
            result.AddRange(original.Skip(open + 1));
            return result;
        }
    }
}
