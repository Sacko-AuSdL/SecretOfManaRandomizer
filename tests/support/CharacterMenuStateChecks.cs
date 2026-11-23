using System;
using System.Linq;
using System.Reflection;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.hacks.openworld;
using SoMRandomizer.processing.openworld;

public static class CharacterMenuStateChecks
{
    static void Check(bool b, string s) { if (!b) throw new Exception(s); }
    static int Hook(byte[] r, int at) { Check(r[at] == 0x22, "Missing ring hook at " + at.ToString("X")); return r[at + 1] | r[at + 2] << 8 | r[at + 3] << 16; }
    static SpellShuffleMachine Machine(byte[] r, int slot, bool eight = true)
    {
        var m = new SpellShuffleMachine(r) { P = eight ? 0x21 : 1, A = 0xAB01, X = 0x1234, Y = 0x5678, DB = 0x7E, DP = 0, S = 0x1FFF };
        m.Write(0x7E1808, slot, 1); return m;
    }
    public static string Run(byte[] original)
    {
        int cases = 0;
        foreach (string a in new[] { "OGboy", "OGgirl", "OGsprite" }) foreach (string b in new[] { "OGboy", "OGgirl", "OGsprite" }) foreach (string d in new[] { "OGboy", "OGgirl", "OGsprite" })
        {
            var r = new byte[0x400000]; Array.Copy(original, r, original.Length);
            var c = new RandoContext { workingOffset = 0x300000, originalRom = original, outputRom = r };
            c.workingData.set(OpenWorldClassSelection.BOY_CLASS, a); c.workingData.set(OpenWorldClassSelection.GIRL_CLASS, b); c.workingData.set(OpenWorldClassSelection.SPRITE_CLASS, d);
            var s = new OpenWorldSettings(new CommonSettings());
            typeof(CharacterClasses).GetMethod("process", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(new CharacterClasses(), new object[] { original, r, "ring", s, c });
            if (a == "OGboy" && b == "OGgirl" && d == "OGsprite")
            { Check(r.SequenceEqual(original.Concat(new byte[r.Length - original.Length])), "Native roles changed."); continue; }
            int init = Hook(r, 0x6451), elem = c.workingData.getInt("SlotRingElement8");
            var reset = Machine(r, 0); reset.X = 0x0123;
            for (int i = 0; i < CharacterMenuState.Length; i++) reset.Write(CharacterMenuState.Items + i, 0xFF, 1);
            reset.Run(init);
            Check(Enumerable.Range(0, CharacterMenuState.Length).All(i => reset.Read(CharacterMenuState.Items + i, 1) == 0), "New/load ring initialization leaves stale cursor state.");
            Check(reset.X == 0x123 && reset.S == 0x1FFF && (reset.A & 255) == 3, "Initialization clobbered native category contract.");
            for (int slot = 0; slot < 3; slot++)
            {
                foreach (int category in new[] { 0x1873, 0x1874, 0x1875, 0x1876 })
                {
                    var m = Machine(r, slot); m.X = category; m.Write(0x7E1835, slot + 2, 1); m.Run(Hook(r, 0x6BCD));
                    int address = category == 0x1873 ? CharacterMenuState.Items : category == 0x1876 ? CharacterMenuState.Armor : CharacterMenuState.Elements;
                    Check(m.Read(address + slot, 1) == slot + 2 && Enumerable.Range(0, 3).Where(x => x != slot).All(x => m.Read(address + x, 1) == 0), "Cursor store escaped physical slot.");
                    Check(m.Read(0x7E0000 + category, 1) == slot + 2 && m.X == category && m.S == 0x1FFF && m.Y == 0x5678, "Native cursor mirror/register contract changed.");
                }
                var read = Machine(r, slot); read.Write(CharacterMenuState.Elements, 1, 1); read.Write(CharacterMenuState.Elements + 1, 3, 1); read.Write(CharacterMenuState.Elements + 2, 6, 1);
                read.Write(0x7E1874, 7, 1); read.Write(0x7E1875, 7, 1); read.Run(elem);
                Check((read.A & 255) == new[] { 1, 3, 6 }[slot] && (read.A & 0xFF00) == 0xAB00 && read.X == 0x1234 && read.S == 0x1FFF, "Element read aliases another role/slot or damages caller.");
                foreach (int spirit in Enumerable.Range(0, 8)) foreach (int site in new[] { 0x10CEA7, 0x10CE84, 0x10D008, 0x10D019 })
                {
                    bool eight = site != 0x10D008 && site != 0x10D019;
                    var m = Machine(r, slot, eight); m.X = spirit;
                    for (int player = 0; player < 3; player++) for (int n = 0; n < 8; n++) m.Write(CharacterMenuState.Spells + player * 8 + n, 0x10 * player + n % 3, 1);
                    m.Run(Hook(r, site)); int value = 0x10 * slot + spirit % 3;
                    int expected = site == 0x10CE84 ? value >> 1 : site == 0x10D008 ? value & 0xF0 : site == 0x10D019 ? value & 15 : value & 3;
                    Check((m.A & (eight ? 255 : 65535)) == expected && m.X == spirit && m.Y == 0x5678 && m.S == 0x1FFF, "Per-spirit cursor aliases another member.");
                }
                foreach (int spirit in Enumerable.Range(0, 8)) foreach (int site in new[] { 0x6BA3, 0x6BC0 })
                {
                    byte pushed = site == 0x6BA3 ? (byte)0x20 : (byte)2;
                    byte old = site == 0x6BA3 ? (byte)0x12 : (byte)0x21;
                    int at = 0x3F0000;
                    Array.Copy(new byte[] { 0xA9, pushed, 0x48, 0x5C, (byte)site, (byte)(site >> 8), 0xC0 }, 0, r, at, 7);
                    var m = Machine(r, slot); m.X = spirit;
                    for (int player = 0; player < 3; player++) m.Write(CharacterMenuState.Spells + player * 8 + spirit, old, 1);
                    m.Run(at + 0xC00000);
                    Check(m.Read(CharacterMenuState.Spells + slot * 8 + spirit, 1) == 0x22 &&
                        Enumerable.Range(0, 3).Where(x => x != slot).All(x => m.Read(CharacterMenuState.Spells + x * 8 + spirit, 1) == old),
                        "Native Girl/Sprite branch tail lost or shared the selected spell.");
                    Check(m.X == spirit && m.S == 0x1FFF, "Native spell store unbalanced the caller stack.");
                }
                foreach (int site in new[] { 0x10D193, 0x10D11E, 0x10D1C5 })
                {
                    var m = Machine(r, slot, false); int address = site == 0x10D193 ? CharacterMenuState.Elements : site == 0x10D11E ? CharacterMenuState.Items : CharacterMenuState.Armor;
                    m.Write(address + slot, slot + 1, 1); m.Run(Hook(r, site)); Check(m.A == slot + 1 && m.X == 0x1234, "Ring reopen did not restore selected member.");
                }
            }
            cases++;
        }
        return "PASS all 27 role assignments; duplicate and distinct roles, all three physical slots, item/armor/spirit cursors, all 8 spell cursors, register/stack preservation, new-game/load initialization and untouched vanilla path (26 installed mappings).";
    }
}
