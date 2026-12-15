using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using SoMRandomizer.config.settings;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.common
{
    // A 32-bit display fingerprint, not a cryptographic ROM identity. No RNG calls.
    public static class SeedChecksum
    {
        // Discover the settings registries, including inactive modes. New settings
        // and modes automatically participate; there is no option inclusion list.
        public static StringValueSettings[] Registries()
        {
            var common = new CommonSettings();
            return new StringValueSettings[] { common }.Concat(typeof(RandoSettings).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(RandoSettings).IsAssignableFrom(t))
                .OrderBy(t => t.FullName, StringComparer.Ordinal)
                .Select(t => (StringValueSettings)Activator.CreateInstance(t, common))).ToArray();
        }

        public static SortedDictionary<string, string> Values(RandoSettings settings)
        { SortedDictionary<string, string> conflicts; return Resolve(settings, out conflicts); }

        static SortedDictionary<string, string> Resolve(RandoSettings settings, out SortedDictionary<string, string> conflicts)
        {
            conflicts = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var requested = new Dictionary<string, string>(StringComparer.Ordinal);
            var owners = new Dictionary<string, StringValueSettings>(StringComparer.Ordinal);
            foreach (var registry in Registries())
            foreach (var p in registry.canonicalValues())
            {
                if (result.ContainsKey(p.Key) && result[p.Key] != p.Value)
                    throw new InvalidOperationException("Conflicting registered defaults for " + p.Key);
                result[p.Key] = p.Value;
                owners[p.Key] = registry;
            }
            // The UI serializes nondefault options from inactive modes too. The
            // raw request text is only a wrapper: include its parsed values, not
            // its order, whitespace or omitted/default spelling.
            foreach (string token in settings.Common.get(CommonSettings.PROPERTYNAME_ALL_ENTERED_OPTIONS)
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int equals = token.IndexOf('=');
                if (equals < 1) throw new ArgumentException("Invalid serialized option: " + token);
                string key = token.Substring(0, equals);
                if (settings.Common.isApplicationLocal(key) || settings.isApplicationLocal(key)) continue;
                string value = token.Substring(equals + 1);
                StringValueSettings owner;
                result[key] = requested[key] = owners.TryGetValue(key, out owner) ? owner.canonicalValue(key, value) : value;
            }
            // Effective active/common values are authoritative if an API caller
            // retained a stale request string. Inactive-mode values come from
            // the complete serialized UI request above.
            var actual = settings.canonicalValues();
            foreach (var p in settings.Common.canonicalValues()) actual[p.Key] = p.Value;
            foreach (var p in actual)
            {
                StringValueSettings owner;
                string value = owners.TryGetValue(p.Key, out owner) ? owner.canonicalValue(p.Key, p.Value) : p.Value;
                string input;
                if (requested.TryGetValue(p.Key, out input))
                {
                    string a = p.Key == OpenWorldSettings.PROPERTYNAME_PLANDO ? CanonicalPlando(input) : input;
                    string b = p.Key == OpenWorldSettings.PROPERTYNAME_PLANDO ? CanonicalPlando(value) : value;
                    if (a != b) conflicts[p.Key] = a;
                }
                result[p.Key] = value;
            }
            foreach (string key in result.Keys.ToArray())
            {
                StringValueSettings owner;
                if (owners.TryGetValue(key, out owner)) result[key] = owner.canonicalValue(key, result[key]);
            }
            string plando;
            if (result.TryGetValue(OpenWorldSettings.PROPERTYNAME_PLANDO, out plando))
                result[OpenWorldSettings.PROPERTYNAME_PLANDO] = CanonicalPlando(plando);
            return result;
        }

        static string CanonicalPlando(string value)
        {
            if (value.StartsWith("#", StringComparison.Ordinal)) value = DataUtil.Base64Decode(value.Substring(1));
            var groups = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (string token in value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int colon = token.IndexOf(':');
                string key = colon < 0 ? token : token.Substring(0, colon);
                List<string> entries;
                if (!groups.TryGetValue(key, out entries)) groups[key] = entries = new List<string>();
                // Preserve repeated-key value order and even ignored/unknown
                // content; do not silently discard serialized configuration.
                entries.Add(colon < 0 ? "0" + token : "1" + token.Substring(colon + 1));
            }
            return Pack(w => { foreach (var p in groups) { w.Write(p.Key); w.Write(p.Value.Count); foreach (string v in p.Value) w.Write(v); } });
        }

        static string Pack(Action<BinaryWriter> write)
        {
            using (var stream = new MemoryStream())
            {
                using (var writer = new BinaryWriter(stream, Encoding.UTF8, true)) write(writer);
                return Convert.ToBase64String(stream.ToArray());
            }
        }

        public static string Serialize(RandoSettings settings)
        {
            SortedDictionary<string, string> conflicts;
            var values = Resolve(settings, out conflicts);
            return Pack(w => {
                w.Write(values.Count); foreach (var p in values) { w.Write(p.Key); w.Write(p.Value); }
                // Inconsistent API requests still cover BOTH the effective value
                // and every serialized value; nothing is silently exempted.
                w.Write(conflicts.Count); foreach (var p in conflicts) { w.Write(p.Key); w.Write(p.Value); }
            });
        }

        public static string Compute(string seed, string canonicalSettings, uint rngVerification)
        {
            string input = Pack(w => { w.Write("SoM-settings-check-v1"); w.Write(seed); w.Write(canonicalSettings); w.Write(rngVerification); });
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Convert.FromBase64String(input));
                uint value = ((uint)hash[0] << 24) | ((uint)hash[1] << 16) | ((uint)hash[2] << 8) | hash[3];
                return value.ToString("X8", System.Globalization.CultureInfo.InvariantCulture);
            }
        }
    }
}
