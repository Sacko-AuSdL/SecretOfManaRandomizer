
namespace SoMRandomizer.processing.common
{
    /// <summary>
    /// Custom RAM locations where rando keeps data.
    /// </summary>
    /// 
    /// <remarks>Author: Moppleton</remarks>
    public class CustomRamOffsets
    {
        // /////////////////////
        // Ancient cave statistics
        // /////////////////////
        // block seems untouched; 0x55 forever; can probably use for whatever
        public static int STATISTICS_BASE_OFFSET = 0x7E0400;

        // 00
        public static int PLAYER_KILLS_OFFSET_16BIT = STATISTICS_BASE_OFFSET + 0;
        // 02
        public static int ENEMY_KILLS_OFFSET_16BIT = STATISTICS_BASE_OFFSET + 2;
        // 04
        public static int NUM_CHESTS_OFFSET_16BIT = STATISTICS_BASE_OFFSET + 4;
        // 06
        public static int MOVE_DIST_32BIT = STATISTICS_BASE_OFFSET + 6;
        // 0a
        public static int TOTAL_DAMAGE_DEALT_32BIT = STATISTICS_BASE_OFFSET + 10;
        // 0e
        public static int TOTAL_P_DAMAGE_DEALT_32BIT = STATISTICS_BASE_OFFSET + 14;
        // 12
        public static int TOTAL_M_DAMAGE_DEALT_32BIT = STATISTICS_BASE_OFFSET + 18;
        // 16
        public static int TOTAL_DAMAGE_TAKEN_32BIT = STATISTICS_BASE_OFFSET + 22;
        // 1a
        public static int TOTAL_P_DAMAGE_TAKEN_32BIT = STATISTICS_BASE_OFFSET + 26;
        // 1e
        public static int TOTAL_M_DAMAGE_TAKEN_32BIT = STATISTICS_BASE_OFFSET + 30;

        // 22
        public static int FREE_MOVE_PLAYER_SELECT_BYTE = STATISTICS_BASE_OFFSET + 34;
        public static int FREE_MOVE_PLAYER1_COUNTER_16BIT = STATISTICS_BASE_OFFSET + 35;
        public static int FREE_MOVE_PLAYER2_COUNTER_16BIT = STATISTICS_BASE_OFFSET + 37;
        public static int FREE_MOVE_PLAYER3_COUNTER_16BIT = STATISTICS_BASE_OFFSET + 39;

        // x3, one per character
        public static int STATUSGLOW_STATUS_BYTE_1 = STATISTICS_BASE_OFFSET + 41;
        // x3, one per character
        public static int STATUSGLOW_STATUS_BYTE_2 = STATISTICS_BASE_OFFSET + 44;

        public static int MUSICRANDO_LASTSONG_BYTE = STATISTICS_BASE_OFFSET + 47;
        // next: +48
        public static int LEVELMATCH_CURRENT_MAX_LEVEL_OFFSET_A_16BIT = STATISTICS_BASE_OFFSET + 48;
        // next: +50
        public static int LEVELMATCH_CURRENT_MAX_LEVEL_OFFSET_B_16BIT = STATISTICS_BASE_OFFSET + 50;
        // next: +52
        public static int LEVELMATCH_CURRENT_MAX_LEVEL_8BIT = STATISTICS_BASE_OFFSET + 52;
        // next: +53
        public static int TOP_OF_SCREEN_DIALOGUE_LOCATION_24BIT = STATISTICS_BASE_OFFSET + 53;
        // next: +56
        public static int TIMED_LEVEL_VALUE_8BIT = STATISTICS_BASE_OFFSET + 56;
        // next: +57
        public static int DONT_AUTOSAVE = STATISTICS_BASE_OFFSET + 57;
        // next: +58
        public static int X_SCREEN_TEMP_LOCATION = STATISTICS_BASE_OFFSET + 58; // for FreeTargetting
        // next: +59
        public static int Y_SCREEN_TEMP_LOCATION = STATISTICS_BASE_OFFSET + 59;
        // next: +60
        public static int CONSUMABLE_BUY_MAX = STATISTICS_BASE_OFFSET + 60;
        // next: +61
        public static int CONSUMABLE_BUY_CURRENT = STATISTICS_BASE_OFFSET + 61;
        // next: +62
        public static int CONSUMABLE_INPUT_TIMER = STATISTICS_BASE_OFFSET + 62;
        // next: +63
        public static int BUYING_MULTIPLE_ITEMS = STATISTICS_BASE_OFFSET + 63;
        // next: +64
        public static int OPENWORLD_CURRENT_ENEMY_LEVEL = STATISTICS_BASE_OFFSET + 64;
        // next: +65
        public static int CRYSTAL_ORB_PENDING_STATE = STATISTICS_BASE_OFFSET + 65;
        // next: +66
        public static int CRYSTAL_ORB_PENDING_TARGET_16BIT = STATISTICS_BASE_OFFSET + 66;
        // next: +68
        public static int CRYSTAL_ORB_PENDING_MAP_16BIT = STATISTICS_BASE_OFFSET + 68;
        // next: +70
        // SaveMusicRestoration: effective (post-randomization) gameplay request.
        public const int SAVED_MUSIC_VALID = 0x7E0446;
        public const int SAVED_MUSIC_REQUEST = 0x7E0447; // three bytes: song, parameter 1, parameter 2
        public const int SAVED_MUSIC_EVENT_CAPTURE = 0x7E044A;
        public const int SAVED_MUSIC_REPLAY = 0x7E044B;
        public const int SAVED_MUSIC_PENDING = 0x7E044C;
        public const int SAVED_MUSIC_MAP_16BIT = 0x7E044D;
        public const int SAVED_MUSIC_SLOT_16BIT = 0x7E044F;
        public const int SAVED_MUSIC_SCRATCH_16BIT = 0x7E0451;
        // SpellShuffle: one confirmed-magic context per actor, not a global last-menu value.
        // 12 records x 8 bytes: state, family, actual spell, caster slot, map word, event word.
        // State 1 is a normal shuffled hit; Analyze uses 2 (pending) then 3
        // (validated Sylphid pass). The event word binds Analyze to its Orb.
        // Cleared on every map load; never serialized into the immutable seed assignment.
        public const int SPELL_SHUFFLE_ORB_CONTEXT = 0x7E0453;
        public const int SPELL_SHUFFLE_ORB_CONTEXT_LENGTH = 96;
        // Volatile Ring cursors: 3 items + 3 armor + 3 spirits + 3x8 spells.
        // Initialized alongside native ring scratch; never added to SRAM.
        public const int CHARACTER_RING_STATE = 0x7E04B3;
        // Volatile encounter startup: FF waits for entry/control restoration,
        // 60..1 is reaction time, zero permanently releases this map visit.
        public const int BOSS_ENTRY_DELAY = 0x7E04D4;
        // Diagnostic spell-palette ownership: 12 active words +12 pending bytes.
        // Active: family*64 + actual effect; pending: family. FF = unowned.
        // Queue and startup are separate; cleared on every map load. No SRAM.
        public const int SPELL_ANIMATION_PALETTE_CONTEXT = 0x7E04D5;
        public const int SPELL_ANIMATION_PALETTE_CONTEXT_LENGTH = 36;
        // next: +249

        // /////////////////////
        // Open world enemy level stuff
        // /////////////////////

        // note the handling for this also corrupts x81
        public static int LEVELMATCH_BOSSES_KILLED = 0x7ECF80; // event flag 0x80
        public static int LEVELMATCH_TIMER_FRAMES = 0x7ECF82; // event flag 0x82
        public static int LEVELMATCH_TIMER_SECONDS_LOW = 0x7ECF84; // event flag 0x84
        public static int LEVELMATCH_TIMER_SECONDS_HIGH = 0x7ECF86; // event flag 0x86

        public static int MESSAGE_TEMPORARY_BUFFER = 0x7E0AC0; // idk looks empty

    }
}
