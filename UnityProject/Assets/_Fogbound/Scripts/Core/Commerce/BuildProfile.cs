#nullable enable
using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Fogbound.Core
{
    public enum BuildChannel { Release, Internal, Dev }

    public enum CommerceMode
    {
        /// <summary>Shop closed. The free game is complete.</summary>
        Unavailable,
        /// <summary>The platform store plus the receipt server.</summary>
        Live,
        /// <summary>The scripted store. Editor and explicit dev builds only.</summary>
        Scripted,
    }

    /// <summary>
    /// What this binary is allowed to do, read from StreamingAssets/build_profile.json (written by the build script).
    /// Anything missing or malformed resolves to the safest reading: a release build without commerce and without AI.
    /// </summary>
    public sealed record BuildProfile(BuildChannel Channel, string CommerceUrl = "", string AiUrl = "", string Version = "", int Build = 0, string Commit = "",
        string PrivacyUrl = "", string SupportUrl = "")
    {
        public const string FileName = "build_profile.json";
        public const int Schema = 1;

        public static readonly BuildProfile Safe = new BuildProfile(BuildChannel.Release);

        public static BuildProfile Parse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return Safe;
            try
            {
                var o = JObject.Parse(json!);
                if ((int?)o["schema"] != Schema) return Safe;
                var channel = (string?)o["channel"] switch
                {
                    "dev" => BuildChannel.Dev,
                    "internal" => BuildChannel.Internal,
                    _ => BuildChannel.Release,
                };
                return new BuildProfile(channel, Text(o, "commerceUrl"), Text(o, "aiUrl"), Text(o, "version"), (int?)o["build"] ?? 0, Text(o, "commit"),
                    WebPage(o, "privacyUrl"), WebPage(o, "supportUrl"));
            }
            catch (Exception e) when (e is JsonException || e is FormatException || e is OverflowException || e is ArgumentException || e is InvalidCastException)
            {
                return Safe;
            }
        }

        public CommerceMode Commerce(bool inEditor)
        {
            if (inEditor) return CommerceMode.Scripted;
            if (Reachable(CommerceUrl)) return CommerceMode.Live;
            return Channel == BuildChannel.Dev && CommerceUrl.Length == 0 ? CommerceMode.Scripted : CommerceMode.Unavailable;
        }

        /// <summary>Live AI needs its own server address. Without one the scripted witnesses answer on the device.</summary>
        public bool LiveAi => Reachable(AiUrl);

        /// <summary>https anywhere; plain http only to this machine and only in a dev build.</summary>
        private bool Reachable(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || url.Contains("REPLACE_WITH")) return false;
            if (u.Scheme == Uri.UriSchemeHttps) return Channel == BuildChannel.Dev || !u.IsLoopback;
            return Channel == BuildChannel.Dev && u.Scheme == Uri.UriSchemeHttp && u.IsLoopback;
        }

        /// <summary>A link the player may open, or "" (the button is then hidden).</summary>
        private static string WebPage(JObject o, string key) =>
            Uri.TryCreate(Text(o, key), UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps && !Text(o, key).Contains("REPLACE_WITH") ? u.AbsoluteUri : "";

        private static string Text(JObject o, string key) => ((string?)o[key] ?? "").Trim();
    }
}
