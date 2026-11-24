using static SoMRandomizer.processing.common.SomVanillaValues;

namespace SoMRandomizer.processing.common
{
    /// <summary>
    /// Shared boss-pool constants and reserved legacy offsets. All currently
    /// admitted Doom-slot replacements use the accepted native map407 adapter;
    /// the superseded donor-map constructor is no longer part of production.
    /// </summary>
    public static class DoomWallBossArenaRedirect
    {
        public const string PROPERTY_ENABLED = "DoomWallBossArenaRedirectEnabled";

        // Map 510 is an empty final map slot.  Using the last real slot also lets
        // FullMapReplacer update its 511 sentinel without disturbing another map.
        public const int GENERATED_MAP_ID = 0x1FE;

        // These two map-piece IDs are unreferenced by all 512 vanilla full maps.
        public const int GENERATED_BG_PIECE_ID = 0x3ED;
        public const int GENERATED_FG_PIECE_ID = 0x3F5;

        // Vanilla map 511's sentinel pointers show the end of each bank-8 data
        // set.  Piece/trigger data can share the gap before object data begins at
        // $089000; object data can append after its own $08E068 sentinel.
        public const int GENERATED_PIECE_DATA_OFFSET = 0x88FA8;
        public const int GENERATED_TRIGGER_DATA_OFFSET = 0x88FB4;
        public const int GENERATED_OBJECT_DATA_OFFSET = 0x8E068;

        public const int DOOM_SLOT_ENTRY_EVENT = 0x552;
        public const int DOOM_SLOT_DEATH_EVENT = 0x553;
        public const int DOOM_SLOT_LEFT_ENTRY_DOOR = 0x14F;
        public const int DOOM_SLOT_RIGHT_ENTRY_DOOR = 0x150;
        public const int DOOM_SLOT_RETURN_DOOR = 0x314;

        // Every ordinary species already supported by Open World BossSwaps.
        // Walls retain map 407; Mode-7 slimes, Triple Tonpole, Mana Beast, and
        // child species remain deliberately excluded.
        public static readonly byte[] REDIRECTABLE_BOSSES = new byte[]
        {
            BOSSID_MANTISANT, BOSSID_TROPICALLO, BOSSID_MINOTAUR, BOSSID_SPIKEY,
            BOSSID_JABBER, BOSSID_SPRINGBEAK, BOSSID_FROSTGIGAS, BOSSID_SNAPDRAGON,
            BOSSID_MECHRIDER1, BOSSID_VAMPIRE, BOSSID_METALMANTIS, BOSSID_MECHRIDER2,
            BOSSID_KILROY, BOSSID_GORGON, BOSSID_BOREAL, BOSSID_GREATVIPER,
            BOSSID_BLUESPIKE, BOSSID_HYDRA, BOSSID_WATERMELON, BOSSID_HEXAS,
            BOSSID_KETTLEKIN, BOSSID_TONPOLE, BOSSID_MECHRIDER3, BOSSID_SNOWDRAGON,
            BOSSID_FIREGIGAS, BOSSID_REDDRAGON, BOSSID_AXEBEAK, BOSSID_BLUEDRAGON,
            BOSSID_BUFFY, BOSSID_DARKLICH, BOSSID_DRAGONWORM, BOSSID_THUNDERGIGAS,
        };

        public static readonly byte[] DOOM_SLOT_RANDOM_BOSSES = new byte[]
        {
            BOSSID_MANTISANT, BOSSID_WALLFACE, BOSSID_TROPICALLO, BOSSID_MINOTAUR,
            BOSSID_SPIKEY, BOSSID_JABBER, BOSSID_SPRINGBEAK, BOSSID_FROSTGIGAS,
            BOSSID_SNAPDRAGON, BOSSID_MECHRIDER1, BOSSID_DOOMSWALL, BOSSID_VAMPIRE,
            BOSSID_METALMANTIS, BOSSID_MECHRIDER2, BOSSID_KILROY, BOSSID_GORGON,
            BOSSID_BOREAL, BOSSID_GREATVIPER, BOSSID_BLUESPIKE, BOSSID_HYDRA,
            BOSSID_WATERMELON, BOSSID_HEXAS, BOSSID_KETTLEKIN, BOSSID_TONPOLE,
            BOSSID_MECHRIDER3, BOSSID_SNOWDRAGON, BOSSID_FIREGIGAS, BOSSID_REDDRAGON,
            BOSSID_AXEBEAK, BOSSID_BLUEDRAGON, BOSSID_BUFFY, BOSSID_DARKLICH,
            BOSSID_DRAGONWORM, BOSSID_THUNDERGIGAS,
        };

    }
}
