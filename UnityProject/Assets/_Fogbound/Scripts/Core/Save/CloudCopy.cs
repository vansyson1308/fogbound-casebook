#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    /// <summary>
    /// What may leave the device as a cloud save: progress only. Words the player typed or spoke, model replies and
    /// purchase rights stay here (rights come back from the store, which knows who paid).
    /// </summary>
    public static class CloudCopy
    {
        /// <summary>The text to upload for a storage key, or null when nothing may be uploaded.</summary>
        public static string? Outgoing(string key, string json)
        {
            if (key != SaveData.StorageKey) return null;
            try
            {
                return SaveCodec.ToJson(Strip(SaveCodec.FromJson(json)));
            }
            catch (SaveFormatException)
            {
                return null;
            }
        }

        public static SaveData Strip(SaveData save) => save with
        {
            OwnedPacks = Array.Empty<string>(),
            HintsOwned = 0,
            Entitlements = new Dictionary<string, EntitlementRecord>(),
            Cases = save.Cases.ToDictionary(kv => kv.Key, kv => kv.Value with
            {
                Transcript = kv.Value.Transcript.Select(Strip).Where(e => e.QuestionKey != null || e.AnswerKey != null).ToArray(),
            }),
        };

        private static TranscriptEntry Strip(TranscriptEntry e) => e.Source switch
        {
            // Written by us: the chip's own label and the scripted answer.
            TurnSource.Chip => e,
            TurnSource.IntentMatch => e with { QuestionText = null },
            TurnSource.ActorTopic => e with { QuestionText = null },
            TurnSource.Actor => e with { QuestionText = null, AnswerText = e.AnswerKey == null ? "" : e.AnswerText },
            _ => e,
        };
    }
}
