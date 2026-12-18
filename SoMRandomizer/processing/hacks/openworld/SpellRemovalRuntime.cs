using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.openworld;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.hacks.openworld
{
    // Seed-constant physical-slot masks. Native learned bytes remain the source
    // of unlocks and save data; no spell/effect tables or enemy state are changed.
    public static class SpellRemovalRuntime
    {
        public const string SanitizeRoutine="spellRemovalSanitizeRoutine";
        sealed class Code
        {
            public List<byte>B=new List<byte>();readonly Dictionary<string,int>L=new Dictionary<string,int>();readonly List<Tuple<int,string>>J=new List<Tuple<int,string>>();
            public void E(params int[] b){foreach(int n in b)B.Add((byte)n);}public void Long(int op,int at){E(op,at,at>>8,at>>16);}public void Label(string s){L.Add(s,B.Count);}
            public void If(int op,string s){E(op^0x20,3,0x82);J.Add(Tuple.Create(B.Count,s));E(0,0);}public void Jump(string s){E(0x82);J.Add(Tuple.Create(B.Count,s));E(0,0);}
            public byte[] Bytes(){foreach(var j in J){int n=L[j.Item2]-j.Item1-2;B[j.Item1]=(byte)n;B[j.Item1+1]=(byte)(n>>8);}return B.ToArray();}
        }
        public static void EmitSanitize(byte[] r,RandoContext c)
        {
            if(!SpellAvailability.HasRemoval(c))return;int at=c.workingData.getInt(SanitizeRoutine);
            foreach(int b in new[]{0x22,at,at>>8,at>>16})r[c.workingOffset++]=(byte)b;
        }
        public static void Install(byte[] r,RandoContext c)
        {
            if(!SpellAvailability.HasRemoval(c))return;
            var a=new Code();a.E(8,0xC2,0x30,0x48,0xDA,0x5A,0xE2,0x20);
            for(int slot=0;slot<3;slot++){
                string role=c.workingData.get(SpellAvailability.Slots[slot]+"Class");
                if(!c.workingData.getBool(SpellAvailability.Slots[slot]+"Exists")||role=="OGboy")continue;
                bool girl=role=="OGgirl";a.E(0xA2,0,0);
                for(int spirit=0;spirit<8;spirit++){
                    int learned=0x7EE1C8+slot*512+spirit,cursor=CharacterMenuState.Spells+slot*8+spirit;string key=slot+"_"+spirit;
                    a.Long(0xAF,learned);a.E(0x29,SpellAvailability.LearnedMask(c,slot,spirit));a.Long(0x8F,learned);
                    a.If(0xF0,"empty"+key);a.E(0xE8,0xA0,0,0);
                    // Native navigation stores a compact ordinal. Count the visible entries
                    // and clamp only an out-of-range ordinal, independently of slot holes.
                    for(int bit=0;bit<3;bit++){
                        a.E(0x89,1<<(bit+(girl?3:0)),0xF0,1,0xC8);
                    }
                    a.E(0x5A);
                    a.Long(0xAF,cursor);a.E(0x29,girl?0x30:3);
                    if(girl)a.E(0x4A,0x4A,0x4A,0x4A);
                    a.E(0xC3,1,0x7A);
                    a.If(0x90,"done"+key);
                    a.Label("empty"+key);a.E(0xA9,0);a.Long(0x8F,cursor);
                    a.Label("done"+key);
                }
                // Clamp only an invalid spirit ordinal; preserve valid native
                // remembered selections and all unrelated menu categories.
                a.E(0xC2,0x20);a.Long(0xAF,CharacterMenuState.Elements+slot);a.E(0x29,255,0,0xDA,0xC3,1);a.If(0x90,"elementOK"+slot);a.E(0xE2,0x20,0xA9,0);a.Long(0x8F,CharacterMenuState.Elements+slot);a.E(0xC2,0x20);a.Label("elementOK"+slot);a.E(0xFA,0xE2,0x20);
            }
            a.E(0xC2,0x30,0x7A,0xFA,0x68,0x28,0x6B);byte[] bytes=a.Bytes();CodeGenerationUtils.ensureSpaceInBank(ref c.workingOffset,bytes.Length);int at=c.workingOffset;bytes.CopyTo(r,at);c.workingOffset+=bytes.Length;c.workingData.setInt(SanitizeRoutine,at+0xC00000);
        }
        // Attach after the two native cursor readers have been installed. Ring
        // construction keeps compact ordinals and walks all three learned bits.
        // Only selection translates the ordinal back to an original spell slot.
        internal static void InstallSelection(byte[] rom, RandoContext context)
        {
            if (!SpellAvailability.HasRemoval(context)) return;
            CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset, 256);
            int table = context.workingOffset + 0xC00000;
            for (int mask = 0; mask < 8; mask++)
            {
                var slots = Enumerable.Range(0, 3).Where(slot => (mask & (1 << slot)) != 0).ToArray();
                for (int ordinal = 0; ordinal < 4; ordinal++)
                    rom[context.workingOffset++] = (byte)(ordinal < slots.Length ? slots[ordinal] : slots.FirstOrDefault());
            }
            foreach (bool girl in new[] { false, true })
            {
                int hook = girl ? 0x10CE84 : 0x10CEA7;
                int reader = rom[hook+1] | rom[hook+2]<<8 | rom[hook+3]<<16;
                var code = new Code();
                code.Long(0x22, reader);
                if (girl) code.E(0x4A,0x4A,0x4A); // existing reader has already shifted the packed nibble once
                code.E(0x29,3,0x08,0xC2,0x30,0x48,0xDA);
                // X is the resolved spirit. Combine it with the physical menu owner's
                // actor stride before reading that actor's role-specific learned bits.
                code.Long(0xAF,0x7E1808);
                code.E(0x29,0xFF,0,0xEB,0x0A,0x18,0x63,1,0xAA);
                code.Long(0xBF,0x7EE1C8);
                code.E(0x29,girl?0x38:7,0);
                if (girl) code.E(0x4A,0x4A,0x4A);
                code.E(0x0A,0x0A,0xE2,0x20,0x03,3,0xC2,0x20,0x29,0xFF,0,0xAA);
                code.Long(0xBF,table);
                code.E(0xE2,0x20);
                if (girl) code.E(0x0A,0x0A,0x0A); // native caller still shifts right three times
                code.E(0x83,3,0xC2,0x30,0xFA,0x68,0x28,0x6B);
                int address = context.workingOffset + 0xC00000;
                byte[] bytes = code.Bytes();
                bytes.CopyTo(rom,context.workingOffset);
                context.workingOffset += bytes.Length;
                rom[hook+1]=(byte)address;
                rom[hook+2]=(byte)(address>>8);
                rom[hook+3]=(byte)(address>>16);
            }
        }

        // Native element loader callers enter A16/X16. No icons must return
        // carry set, exactly like the existing no-magic-role path.
        public static void EmitElementGuard(byte[] r,RandoContext c,int slot)
        {
            if(!SpellAvailability.HasRemoval(c))return;EmitSanitize(r,c);var a=new Code();a.E(0xE2,0x20);a.Long(0xAF,0x7EE1C8+slot*512);for(int spirit=1;spirit<8;spirit++)a.Long(0x0F,0x7EE1C8+slot*512+spirit);a.E(0xC2,0x20,0x29,255,0);a.If(0xD0,"spells");a.E(0x38,0x6B);a.Label("spells");byte[] bytes=a.Bytes();bytes.CopyTo(r,c.workingOffset);c.workingOffset+=bytes.Length;
        }
    }
}
