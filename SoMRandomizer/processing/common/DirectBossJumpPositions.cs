using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace SoMRandomizer.processing.common
{
    /// <summary>
    /// Audited opcode11 actor-relative X/Y landing scripts (C2:3922), not a
    /// generic flying/jumping compatibility certificate. Owns existing operands,
    /// never adds/changes AI instructions. Requires exclusive species selection.
    /// </summary>
    public sealed class DirectBossJumpPositions
    {
        public ReadOnlyCollection<DirectBossSpawn> Landings { get; }
        public ReadOnlyCollection<int> ScriptOffsets { get; }
        public int ClearanceRadius { get; }
        internal DirectBossJumpPositions(DirectBossSpawn[] landings, int[] scripts, int clearanceRadius)
        {
            if (landings.Length != 3 || scripts.Length != 3 || clearanceRadius < 0) throw new ArgumentException("Three landing scripts required.");
            Landings = Array.AsReadOnly((DirectBossSpawn[])landings.Clone());
            ScriptOffsets = Array.AsReadOnly((int[])scripts.Clone()); ClearanceRadius = clearanceRadius;
        }
        public void RequireGeometry(DirectBossFloor floor, int entryX, int entryY, byte ground, byte foreground)
        {
            foreach (var landing in Landings) floor.RequirePocket(landing.X, landing.Y, ClearanceRadius, ground, foreground);
            floor.RequireConnected(entryX, entryY, Landings, ground, foreground);
            // Check the entire straight world-space corridor with the same
            // clearance, not just endpoints or a connected (possibly winding) BFS.
            // Height/animation/projectile envelopes still require Mesen.
            foreach (var from in Landings)
                foreach (var to in Landings)
                {
                    int steps = Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y)) * 16;
                    for (int i = 0; i <= steps; i++)
                    {
                        double t = steps == 0 ? 0 : (double)i / steps;
                        double x = from.X + (to.X - from.X) * t, y = from.Y + (to.Y - from.Y) * t;
                        // Both sides of fractional tile boundaries; conservative
                        // supercover rather than rounding away an obstacle.
                        foreach (int tx in new[] { (int)Math.Floor(x), (int)Math.Ceiling(x) })
                            foreach (int ty in new[] { (int)Math.Floor(y), (int)Math.Ceiling(y) })
                                floor.RequirePocket(tx, ty, ClearanceRadius, ground, foreground);
                    }
                }
        }
        public void RequireScriptOwnership(byte[] original, byte[] output)
        {
            foreach (int at in ScriptOffsets)
            {
                byte[] bytes = original.Skip(at).Take(19).ToArray();
                if (bytes.Length != 19 || bytes[0] != 0x11 || bytes[1] != 0x2B || bytes[2] != 0
                    || bytes[5] != 0x11 || bytes[6] != 0x32 || bytes[7] != 0
                    || bytes[10] != 0x11 || bytes[11] != 0x7E || bytes[12] != 0
                    || bytes[15] != 5 || bytes[16] != 1 || bytes[17] != 0 || bytes[18] != 0xFF
                    || !bytes.SequenceEqual(output.Skip(at).Take(19)))
                    throw new InvalidOperationException("Landing script already owned or native opcode contract changed.");
            }
        }
        public void ApplyCoordinates(byte[] original, byte[] output)
        {
            RequireScriptOwnership(original, output); // all scripts before any writes
            for (int i = 0; i < 3; i++)
            {
                int at = ScriptOffsets[i];
                Word(output, at + 3, Landings[i].X * 16); Word(output, at + 8, Landings[i].Y * 16);
            }
        }
        static void Word(byte[] rom, int at, int value) { rom[at] = (byte)value; rom[at + 1] = (byte)(value >> 8); }
    }
}
