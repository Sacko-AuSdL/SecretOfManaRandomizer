using System;

namespace SoMRandomizer.processing.openworld
{
    public enum CraftingCategory { Attribute, Element, Status, EnemyType, Accuracy, Critical }

    /// <summary>Phase 1 save layout and purchase rules. Option zero means no selection.</summary>
    public sealed class CrystalCraftingState
    {
        public const int WeaponCount = 8, WeaponBytes = 4, BalanceOffset = WeaponCount * WeaponBytes;
        public const int ClaimOffset = BalanceOffset + 1, ClaimBytes = 10, ClaimCapacity = ClaimBytes * 8;
        public const int PayloadSize = 48, AttributeBonus = 5, CrystalCost = 1;
        private readonly byte[] payload = new byte[PayloadSize];

        private static readonly int[] AttributePrices = { 500, 1500, 3000 };
        private static readonly int[] StagePrices = { 500, 1500 }, SelectionPrices = { 500 };
        private static readonly int[] Accuracy = { 75, 85, 100 }, Critical = { 0, 16, 32 };
        internal static readonly int[] StatusMasks = { 0, 0x2000, 0x0004, 0x4000 };
        internal static readonly int[] StatusRates = { 0, 30, 20, 20 };
        internal static readonly string[] StatusNames = { "None", "Poison", "Slow", "Engulf" };
        internal static readonly string[] SpeciesNames =
            { "None", "Humanoid", "Plant/Aqua", "Insect/Mech", "Beast/Bird", "Slime/Reptile", "Undead", "Spirit/Gigas", "Dragon" };
        internal static readonly string[] AccuracyNames = { "Base Accuracy", "Increased Accuracy", "Maximum Accuracy" };
        internal static readonly string[] CriticalNames = { "Base Critical", "Increased Critical Rate", "High Critical Rate" };
        internal static int AccuracyValue(int stage) => Accuracy[stage];
        internal static int CriticalValue(int stage) => Critical[stage];

        internal readonly struct Field
        {
            public readonly int Shift, Width, Maximum;
            public readonly int[] Prices;
            public int Offset => Shift / 8;
            public int Bit => Shift % 8;
            public int Mask => (1 << Width) - 1;
            public Field(int shift, int width, int maximum, int[] prices)
            {
                Shift = shift;
                Width = width;
                Maximum = maximum;
                Prices = prices;
            }
        }

        internal static Field Describe(CraftingCategory category, int attribute = 0)
        {
            switch (category)
            {
                case CraftingCategory.Attribute: return new Field(AttributeShift(attribute), 2, 3, AttributePrices);
                case CraftingCategory.Element: return new Field(10, 4, 8, SelectionPrices);
                case CraftingCategory.Status: return new Field(14, 4, StatusMasks.Length - 1, SelectionPrices);
                case CraftingCategory.EnemyType: return new Field(18, 4, SpeciesNames.Length - 1, SelectionPrices);
                case CraftingCategory.Accuracy: return new Field(22, 2, Accuracy.Length - 1, StagePrices);
                case CraftingCategory.Critical: return new Field(24, 2, Critical.Length - 1, StagePrices);
                default: throw new ArgumentOutOfRangeException(nameof(category));
            }
        }

        internal static bool IsSelection(CraftingCategory category) => category == CraftingCategory.Element
            || category == CraftingCategory.Status || category == CraftingCategory.EnemyType;

        public int Balance => payload[BalanceOffset];
        public byte[] GetPayload() => (byte[])payload.Clone();
        public int AccuracyStage(int weapon) => Read(weapon, 22, 3);
        public int CriticalStage(int weapon) => Read(weapon, 24, 3);
        public int AccuracyByte(int weapon) => Accuracy[AccuracyStage(weapon)];
        public int CriticalByte(int weapon) => Critical[CriticalStage(weapon)];
        public int AttributeCount(int weapon, int attribute) => Read(weapon, AttributeShift(attribute), 3);
        public int Element(int weapon) => Read(weapon, 10, 15);
        public int Status(int weapon) => Read(weapon, 14, 15);
        public int EnemyType(int weapon) => Read(weapon, 18, 15);

        private static int AttributeShift(int attribute)
        {
            if (attribute < 0 || attribute >= 5) throw new ArgumentOutOfRangeException(nameof(attribute));
            return attribute * 2;
        }

        private int Read(int weapon, int shift, int mask)
        {
            if (weapon < 0 || weapon >= WeaponCount) throw new ArgumentOutOfRangeException(nameof(weapon));
            int offset = weapon * WeaponBytes;
            uint packed = (uint)(payload[offset] | payload[offset + 1] << 8 |
                payload[offset + 2] << 16 | payload[offset + 3] << 24);
            return (int)(packed >> shift) & mask;
        }

        private void Write(int weapon, int shift, int value)
        {
            // Purchases only increment stages or fill an empty selection. Clear
            // the field before storing the new value, including any crossed byte.
            int width = shift >= 10 && shift < 22 ? 4 : 2;
            for (int bit = 0; bit < width; bit++)
            {
                int position = shift + bit, mask = 1 << (position % 8);
                int offset = weapon * WeaponBytes + position / 8;
                payload[offset] = (byte)((payload[offset] & ~mask) | ((value >> bit & 1) != 0 ? mask : 0));
            }
        }

        public bool TryClaim(int claim)
        {
            if (claim < 0 || claim >= ClaimCapacity) throw new ArgumentOutOfRangeException(nameof(claim));
            int offset = ClaimOffset + claim / 8, mask = 1 << (claim % 8);
            if ((payload[offset] & mask) != 0) return false;
            payload[offset] |= (byte)mask;
            payload[BalanceOffset]++;
            return true;
        }

        // Selection indices are storage IDs. The eventual menu owns the status
        // and enemy-type catalogues and checks eligibility before a transaction.
        public bool TryPurchase(int weapon, bool owned, CraftingCategory category, int option, ref int gold)
        {
            if (!owned || weapon < 0 || weapon >= WeaponCount || Balance < CrystalCost) return false;
            if (category < CraftingCategory.Attribute || category > CraftingCategory.Critical ||
                (category == CraftingCategory.Attribute && (option < 0 || option >= 5))) return false;
            Field field = Describe(category, category == CraftingCategory.Attribute ? option : 0);
            int current = Read(weapon, field.Shift, field.Mask);
            int used = category == CraftingCategory.Attribute ? AttributeTotal(weapon) :
                IsSelection(category) ? (current == 0 ? 0 : 1) : current;
            int next = IsSelection(category) ? option : current + 1;
            if (next < 1 || next > field.Maximum || used >= field.Prices.Length || gold < field.Prices[used]
                || (category == CraftingCategory.Accuracy || category == CraftingCategory.Critical) && option != next) return false;
            Write(weapon, field.Shift, next);
            gold -= field.Prices[used];
            payload[BalanceOffset] -= CrystalCost;
            return true;
        }

        private int AttributeTotal(int weapon)
        {
            int total = 0;
            for (int attribute = 0; attribute < 5; attribute++) total += AttributeCount(weapon, attribute);
            return total;
        }
    }
}
