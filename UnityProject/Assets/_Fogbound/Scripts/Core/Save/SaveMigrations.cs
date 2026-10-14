#nullable enable
using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Fogbound.Core
{
    /// <summary>
    /// Save upgrades keyed on "v". Each step turns version n into n+1 on a copy; the input is never mutated.
    /// Add a step here (and a test) whenever SaveData changes shape.
    /// </summary>
    public static class SaveMigrations
    {
        public const int CurrentVersion = 1;

        private static readonly IReadOnlyDictionary<int, Func<JObject, JObject>> Steps = new Dictionary<int, Func<JObject, JObject>>
        {
            // v0 = a save written before versioning existed: same shape as v1.
            [0] = o => WithVersion(o, 1),
        };

        public static string Upgrade(string json)
        {
            JObject root;
            try
            {
                root = JObject.Parse(json);
            }
            catch (JsonException e)
            {
                throw new SaveFormatException($"Save JSON is malformed: {e.Message}", e);
            }

            var version = root.Value<int?>("v") ?? 0;
            if (version > CurrentVersion)
                throw new SaveFormatException($"Save version {version} is newer than this build ({CurrentVersion}).");

            var current = (JObject)root.DeepClone();
            while (version < CurrentVersion)
            {
                if (!Steps.TryGetValue(version, out var step))
                    throw new SaveFormatException($"No migration from save version {version}.");
                current = step(current);
                version = current.Value<int>("v");
            }
            return current.ToString(Formatting.None);
        }

        private static JObject WithVersion(JObject o, int v)
        {
            var copy = (JObject)o.DeepClone();
            copy["v"] = v;
            return copy;
        }
    }
}
