using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.common
{
    // Reviewed low-BG1 scenes only; production callers provide validated definitions.
    // Only suitable for validated flattened scenes without high BG1 foreground.
    public static class WallForegroundPriority
    {
        public const int HookOffset = 0xE6A5;
        public const int VisibleBottomOffset = 40; // native 28x11 BG2 frame: -48 + 11*8
        static readonly byte[] Original = { 0xBD, 2, 0, 0x99, 2, 8 };

        sealed class Code
        {
            public readonly List<byte> Bytes = new List<byte>();
            readonly Dictionary<string, int> labels = new Dictionary<string, int>();
            readonly List<Tuple<int, string>> branches = new List<Tuple<int, string>>();
            public void E(params int[] bytes) { foreach (int b in bytes) Bytes.Add((byte)b); }
            public void Mark(string label) { labels.Add(label, Bytes.Count); }
            public void If(int branch, string label)
            {
                E(branch ^ 0x20, 3, 0x82); // opposite condition skips BRL
                branches.Add(Tuple.Create(Bytes.Count, label)); E(0, 0);
            }
            public void Jump(string label) { E(0x82); branches.Add(Tuple.Create(Bytes.Count, label)); E(0, 0); }
            public byte[] Finish()
            {
                foreach (var b in branches) {
                    int delta = labels[b.Item2] - b.Item1 - 2;
                    Bytes[b.Item1] = (byte)delta; Bytes[b.Item1 + 1] = (byte)(delta >> 8);
                }
                return Bytes.ToArray();
            }
        }

        // The caller must supply the exact BG1 definitions uploaded by its scene
        // compositor. Raising OBJ above BG2 would also cover high BG1 scenery;
        // reject that contract rather than applying a general foreground override.
        public static int Install(byte[] rom, RandoContext context, int map, byte[] bg1Definitions, bool completeBody = false, bool coherentWeapons = false)
        { return Install(rom,context,new Dictionary<int,byte[]>{{map,bg1Definitions}},completeBody,coherentWeapons); }

        public static int Install(byte[] rom,RandoContext context,IDictionary<int,byte[]> scenes,bool completeBody=true,bool coherentWeapons=true)
        {
            if(scenes.Count==0)throw new InvalidOperationException("No reviewed wall scenes.");
            foreach(var scene in scenes){int map=scene.Key;byte[] bg1Definitions=scene.Value;
            if (coherentWeapons && !completeBody)
                throw new InvalidOperationException("Coherent weapon rendering requires complete body priority.");
            if (map != 489 && map != 364 && map != SomVanillaValues.MAPNUM_SNOWDRAGON_ARENA && !NativeWallArenaPlacements.Has(context,map))
                throw new InvalidOperationException("Wall foreground scene has not been reviewed.");
            if (bg1Definitions == null || bg1Definitions.Length != 1536 ||
                Enumerable.Range(0, bg1Definitions.Length / 2).Any(i => (bg1Definitions[i * 2 + 1] & 0x20) != 0))
                throw new InvalidOperationException("Wall foreground requires an entirely low-priority BG1 scene.");
            }
            if (!rom.Skip(HookOffset).Take(Original.Length).SequenceEqual(Original))
                throw new InvalidOperationException("Final party OAM hook is already owned.");

            var c = new Code();
            // Native C0:E6A5 contract: M=16, X/Y=16, DB=7E, D=0.
            // Save the flags produced by the displaced LDA, not the caller's old N/Z.
            c.E(0xBD, 2, 0, 8, 0xDA, 0x5A, 0x48);
            MapGate(c,scenes.Keys,"restore");
            c.E(0xAF, 0x29, 0, 0x7E, 0x29, 0x0F, 0, 0xC9, 9, 0); c.If(0xD0, "restore");
            c.E(0xAF, 0x21, 0, 0x7E, 0x29, 0x12, 0, 0xC9, 0x12, 0); c.If(0xD0, "restore");
            // Keep the Fix3 encoding reproducible for its accepted control.
            // Fix4 must also include native low-priority BODY cells: C0:F645
            // derives per-cell attributes from E08A/E08E and can emit a mixture
            // of priorities 1/2. Selecting only priority 2 leaves holes in a
            // character. Owner, packet and world-depth gates below still apply.
            if (!completeBody) {
                c.E(0xA3, 1, 0x29, 0, 0x30, 0xC9, 0, 0x20); c.If(0xD0, "restore");
            }
            c.E(0xA5, 0x14, 0xC9, 0, 0); c.If(0xF0, "owner");
            c.E(0xC9, 0, 2); c.If(0xF0, "owner");
            c.E(0xC9, 0, 4); c.If(0xD0, "restore"); c.Mark("owner");
            // Body packets only. Weapons/effects begin at E0D0, and must retain
            // their native priority, palette and OAM order.
            c.E(0x8A, 0x38, 0xE5, 0x14, 0xC9, 0x90, 0xE0); c.If(0x90, "restore");
            if (!coherentWeapons) {
                c.E(0xC9, 0xD0, 0xE0); c.If(0xB0, "restore");
            } else {
                c.E(0xC9, 0xD0, 0xE0); c.If(0x90, "packetReady");
                c.E(0xC9, 0xF8, 0xE0); c.If(0xB0, "restore");
                // Only a live normal-weapon packet, not spell/charge/status
                // animation packets which also temporarily use the D0 buffer.
                c.E(0xA4, 0x14, 0xB9, 0x60, 0xE0, 0x29, 0xFF, 0); c.If(0xD0, "restore");
                c.E(0xB9, 0x16, 0xE1, 0x29, 0xFF, 0); c.If(0xD0, "restore");
                c.E(0xB9, 0x84, 0xE0, 0x29, 0x0F, 0, 0x0A, 0x0A, 0x18, 0x65, 0x14, 0x69, 0xD0, 0xE0, 0x48);
                c.E(0x8A, 0xC3, 1); c.If(0xB0, "weaponEndFail"); c.E(0x68);
                // A lower-priority weapon chosen before a priority-3 body wins
                // OBJ selection, then loses to BG2: the body cannot be recovered.
                // Raise only weapon CELLS overlapping their owner's body cells.
                c.E(0xBD, 0, 0, 0x29, 0xFF, 0, 0x89, 0x80, 0); c.If(0xF0, "weaponX"); c.E(0x09, 0, 0xFF); c.Mark("weaponX"); c.E(0x48);
                c.E(0xBD, 1, 0, 0x29, 0xFF, 0, 0x89, 0x80, 0); c.If(0xF0, "weaponY"); c.E(0x09, 0, 0xFF); c.Mark("weaponY"); c.E(0x48);
                c.E(0xB9, 0x83, 0xE0, 0x29, 0x0F, 0); c.If(0xF0, "weaponNoOverlap"); c.E(0xAA);
                c.E(0x98, 0x18, 0x69, 0x90, 0xE0, 0xA8); c.Mark("weaponBodyLoop");
                c.E(0xB9, 0, 0, 0x29, 0xFF, 0, 0x89, 0x80, 0); c.If(0xF0, "bodyX"); c.E(0x09, 0, 0xFF); c.Mark("bodyX");
                c.E(0x38, 0xE3, 3, 0x18, 0x69, 15, 0, 0xC9, 31, 0); c.If(0xB0, "weaponNextBody");
                c.E(0xB9, 1, 0, 0x29, 0xFF, 0, 0x89, 0x80, 0); c.If(0xF0, "bodyY"); c.E(0x09, 0, 0xFF); c.Mark("bodyY");
                c.E(0x38, 0xE3, 1, 0x18, 0x69, 15, 0, 0xC9, 31, 0); c.If(0x90, "weaponOverlap");
                c.Mark("weaponNextBody"); c.E(0xC8, 0xC8, 0xC8, 0xC8, 0xCA); c.If(0xD0, "weaponBodyLoop");
                c.Mark("weaponNoOverlap"); c.E(0x68, 0x68); c.Jump("restore");
                c.Mark("weaponOverlap"); c.E(0x68, 0x68, 0xA3, 5, 0xAA); c.Jump("packetReady");
                c.Mark("weaponEndFail"); c.E(0x68); c.Jump("restore");
                c.Mark("packetReady");
            }
            c.E(0xA4, 0x14, 0xB9, 4, 0xE0, 0x48); // temporary party world Y on stack
            // Native main-object slots; helpers are not wall cores. The active
            // allocation bitmap is 0E60, NOT the coordinate data at E600.
            for (int slot = 0; slot < 3; slot++) {
                string next = "next" + slot, wall = "wall" + slot;
                int hi = 0xE6 + slot * 2;
                c.E(0xAD, 0x60 + slot, 0x0E, 0x29, 0xFF, 0); c.If(0xF0, next);
                c.E(0xAD, 0x8E, hi, 0xC9, 0xF4, 0x7A); c.If(0xD0, next);
                c.E(0xAD, 0x1E, hi, 0xC9, 6, 0); c.If(0xD0, next);
                c.E(0xAD, 0x80, hi + 1, 0x29, 0xFF, 0, 0xC9, 0x58, 0); c.If(0xF0, wall);
                c.E(0xC9, 0x61, 0); c.If(0xD0, next); c.Mark(wall);
                // Screen-height/terrain offsets affect the visible head, but
                // depth remains the world anchor relative to the moving BG2 edge.
                c.E(0xA3, 1, 0xCD, 0x32, hi); c.If(0x90, "depthDone");
                c.E(0x38, 0xED, 0x32, hi, 0xC9, VisibleBottomOffset, 0); c.If(0x90, "depthDone");
                c.E(0xA3, 3, 0x09, 0, 0x30, 0x83, 3); c.If(0xB0, "depthDone"); // ORA preserves SEC
                c.Mark(next);
            }
            c.Mark("depthDone"); c.E(0x68); // discard temporary world Y
            c.Mark("restore"); c.E(0x68, 0x7A, 0xFA, 0x28, 0x99, 2, 8, 0x6B);
            byte[] code = c.Finish();
            CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset, code.Length);
            int at = context.workingOffset, cpu = at + 0xC00000;
            Array.Copy(code, 0, rom, at, code.Length); context.workingOffset += code.Length;
            rom[HookOffset] = 0x22; rom[HookOffset + 1] = (byte)cpu;
            rom[HookOffset + 2] = (byte)(cpu >> 8); rom[HookOffset + 3] = (byte)(cpu >> 16);
            rom[HookOffset + 4] = rom[HookOffset + 5] = 0xEA;
            return cpu;
        }

        static void MapGate(Code c,IEnumerable<int> maps,string fail){
            int[] all=maps.OrderBy(m=>m).ToArray();c.E(0xAF,0xDC,0,0x7E);
            for(int i=0;i<all.Length;i++){c.E(0xC9,all[i],all[i]>>8);c.If(i==all.Length-1?0xD0:0xF0,i==all.Length-1?fail:"reviewedMap");}
            if(all.Length>1)c.Mark("reviewedMap");
        }
        public static int InstallEyeTargets(byte[] rom, RandoContext context, int map)
        {return InstallEyeTargets(rom,context,new[]{map});}
        public static int InstallEyeTargets(byte[] rom,RandoContext context,IEnumerable<int> maps)
        {
            int[] reviewed=maps.ToArray();
            if (reviewed.Length==0 || reviewed.Any(map=>map != 489 && map != 364 && !NativeWallArenaPlacements.Has(context,map))) throw new InvalidOperationException("Unreviewed wall target scene.");
            const int hook = 0x21E12;
            if (!rom.Skip(hook).Take(5).SequenceEqual(new byte[] { 0xB7, 0x79, 0x9D, 0xC8, 0 }))
                throw new InvalidOperationException("Native target rectangle decoder is already owned.");
            var c = new Code(); c.E(0xB7, 0x79, 8, 0xDA, 0x5A, 0x48);
            MapGate(c,reviewed,"done");
            c.E(0xBD, 0x8E, 0, 0xC9, 0xC3, 0x7E); c.If(0xF0, "eye");
            c.E(0xC9, 9, 0x80); c.If(0xD0, "done"); c.Mark("eye");
            c.E(0xBD, 0xCA, 0, 0xC9, 8, 8); c.If(0xD0, "done");
            c.E(0xA3, 1, 0xC9, 16, 0); c.If(0xD0, "done");
            c.E(0xBC, 0xB0, 0);
            if(reviewed.Any(map=>NativeWallArenaPlacements.Has(context,map))){
                // Native destinations may retain objects before the boss. The
                // helper must point to an aligned enemy slot, then pass the
                // existing wall-driver/species checks below; never a player.
                c.E(0x98,0x38,0xE9,0,0xE6,0xC9,0,0x12);c.If(0xB0,"done");
                c.E(0x29,0xFF,1);c.If(0xD0,"done");
            }else{
                c.E(0xC0, 0, 0xE6); c.If(0xF0, "parent");
                c.E(0xC0, 0, 0xE8); c.If(0xF0, "parent"); c.E(0xC0, 0, 0xEA); c.If(0xD0, "done");
            }
            c.Mark("parent");
            c.E(0xB9, 0x8E, 0, 0xC9, 0xF4, 0x7A); c.If(0xD0, "done");
            c.E(0xB9, 0x80, 1, 0x29, 0xFF, 0, 0xC9, 0x58, 0); c.If(0xF0, "shift");
            c.E(0xC9, 0x61, 0); c.If(0xD0, "done"); c.Mark("shift");
            // Before native horizontal mirroring: +16 -> +24 for the left
            // eye; the native mirror produces -24 for the right eye. Keep 8x8.
            c.E(0xA3, 1, 0x18, 0x69, 8, 0, 0x83, 1);
            c.Mark("done"); c.E(0x68, 0x7A, 0xFA, 0x28, 0x9D, 0xC8, 0, 0x6B);
            byte[] code = c.Finish(); CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset, code.Length);
            int at = context.workingOffset, cpu = at + 0xC00000;
            Array.Copy(code, 0, rom, at, code.Length); context.workingOffset += code.Length;
            rom[hook] = 0x22; rom[hook + 1] = (byte)cpu; rom[hook + 2] = (byte)(cpu >> 8); rom[hook + 3] = (byte)(cpu >> 16); rom[hook + 4] = 0xEA;
            return cpu;
        }
    }
}
