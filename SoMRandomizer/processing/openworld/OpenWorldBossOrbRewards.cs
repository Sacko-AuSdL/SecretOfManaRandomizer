using System;

using System.Collections.Generic;

using System.Linq;

using SoMRandomizer.config.settings;

using SoMRandomizer.logging;

using SoMRandomizer.processing.common;

using SoMRandomizer.processing.common.structure;

using SoMRandomizer.util;

using SoMRandomizer.util.rng;



namespace SoMRandomizer.processing.openworld

{

    /// <summary>Native orb callbacks are owned by encounter destinations, including through boss redirects.</summary>

    internal static class OpenWorldBossOrbRewards

    {

        internal const string FamilyKey = "openWorldBossOrbFamily";

        private const string DestinationFamiliesKey = "openWorldBossOrbDestinations";



        // Reviewed destination callbacks and original $500..507 orb identities.

        // Where a boss has no randomized check, use a downstream check whose

        // existing dependencies conservatively prove access to that encounter.

        static readonly int[,] Sources = {

            {0x112,1,0x112},{0x16E,5,0x16E},{0x1B9,3,0x1B9},{0x2CA,7,0x589},

            {0x1E2,6,0x689},{0x20C,5,0x132},{0x251,6,0x4E2},{0x66D,6,0x66D},

            {0x4B8,7,0x4B4},{0x2A1,4,0x2A3},{0x553,4,0x553},{0x559,6,0x559},

            {0x527,0,0x527},{0x52F,7,0x52F},{0x36A,7,0x36A},{0x5A5,5,0x587},

            {0x381,5,0x38C},{0x282,1,0x4E4},{0x544,7,0x586},{0x5A2,6,0x587},

            {0x59B,4,0x691},{0x4B4,3,0x4B4},{0x4A2,4,0x4A2},{0x4CA,5,0x4CA},

            {0x233,0,0x581},{0x4A4,3,0x4A4},{0x5EF,5,0x5EF},{0x237,2,0x22E},

            {0x5F3,0,0x5F3},{0x5F1,7,0x5F1},{0x5F7,6,0x5F7},{0x5ED,2,0x5ED},{0x5F5,1,0x5F5}

        };



        internal static bool IsFullyRandomized(RandoSettings settings)

        {

            return settings.get(OpenWorldSettings.PROPERTYNAME_WEAPON_ORB_SHUFFLE) == "full";

        }



        internal static void Shuffle(string seed, RandoSettings settings, RandoContext context)

        {

            if (!IsFullyRandomized(settings)) return;



            // Shuffle the calls to the existing shared reward scripts. Their

            // types already map to this seed's normal reward pool.

            int count = Sources.GetLength(0);

            var assigned = Enumerable.Range(0, count).Select(i => Sources[i, 1]).ToArray();

            var random = new DotNet110Random(HashcodeUtil.GetDeterministicHashCode(seed + "_bossOrbDestinations"));

            for (int i = count - 1; i > 0; i--)

            {

                int j = random.Next(i + 1);

                int family = assigned[i];

                assigned[i] = assigned[j];

                assigned[j] = family;

            }



            var replacements = new List<byte>[count];

            for (int i = 0; i < count; i++)

            {

                var body = new List<byte>(GetCallbackScript(context, i));

                body[FindCallback(body, i) + 1] = (byte)assigned[i];

                replacements[i] = body;

            }

            for (int i = 0; i < count; i++)

            {

                int eventId = Sources[i, 0];

                context.replacementEvents[eventId] = replacements[i];

                string weapon = SomVanillaValues.weaponByteToName(GetWeaponId(context, assigned[i]));

                Logging.log($"Native boss orb at destination event ${eventId:X3}: {weapon}", "spoiler");

            }

            context.workingData.setIntArray(DestinationFamiliesKey, assigned);

        }



        internal static byte GetDestinationFamily(RandoContext context, int eventId, byte nativeFamily)
        {
            if (!context.workingData.hasSetting(DestinationFamiliesKey)) return nativeFamily;
            var assigned = context.workingData.getIntArray(DestinationFamiliesKey);
            for (int i = 0; i < Sources.GetLength(0); i++)
                if (Sources[i, 0] == eventId && Sources[i, 1] == nativeFamily)
                    return (byte)assigned[i];
            throw new InvalidOperationException($"Orb callback at destination event ${eventId:X3} is not registered.");
        }

        private static int GetWeaponId(RandoContext context, int family)

        {

            int weapon = context.workingData.getInt(FamilyKey + family);

            if (weapon < 0 || weapon > 7) throw new InvalidOperationException("Invalid destination orb identity");

            return weapon;

        }



        private static List<byte> GetCallbackScript(RandoContext context, int slot)

        {

            int eventId = Sources[slot, 0];

            return context.replacementEvents.TryGetValue(eventId, out List<byte> script)

                ? script : VanillaEventUtil.getVanillaEvent(context.originalRom, eventId);

        }



        private static int FindCallback(List<byte> script, int slot)

        {

            int family = Sources[slot, 1];

            int[] calls = Enumerable.Range(0, Math.Max(0, script.Count - 1)).Where(i =>

                script[i] == EventCommandEnum.JUMP_SUBR_BASE.Value + 5 && script[i + 1] == family).ToArray();

            if (calls.Length != 1)

                throw new InvalidOperationException($"Unreviewed destination orb callback ${Sources[slot, 0]:X3}");

            return calls[0];

        }

    }

}

