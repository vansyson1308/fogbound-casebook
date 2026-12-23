#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace Fogbound.Services
{
    /// <summary>No speech recogniser in the Editor: the mic button must stay hidden (never show a dead mic).</summary>
    public sealed class MockSpeech : ISpeech
    {
        public bool Available => false;

        public void Start(string lang, Action<string> partial, Action<string> final, Action<string> error) =>
            throw new InvalidOperationException("Speech is unavailable; check ISpeech.Available before showing the mic.");

        public void Stop() { }
    }

    /// <summary>Editor/test stand-in for Steam / Game Center / Play Games achievements: records and logs unlocks.</summary>
    public sealed class MockPlatformAchievements : IPlatformAchievements
    {
        private readonly List<string> _unlocked = new List<string>();

        public IReadOnlyList<string> Unlocked => _unlocked;

        public void Unlock(string achievementId)
        {
            if (_unlocked.Contains(achievementId)) return;
            _unlocked.Add(achievementId);
            Debug.Log($"[achievements] unlocked {achievementId} ({Core.Achievements.PlatformIds(achievementId).steam})");
        }
    }

    /// <summary>Logs shares to the console; images are written to the temporary cache so they can be inspected.</summary>
    public sealed class MockShare : IShare
    {
        public bool Available => true;
        public bool Images => true;

        public Task Text(string t)
        {
            Debug.Log($"[share] {t}");
            return Task.CompletedTask;
        }

        public Task Image(byte[] png, string t)
        {
            var path = Path.Combine(Application.temporaryCachePath, $"share_{DateTime.UtcNow:yyyyMMdd_HHmmss}.png");
            File.WriteAllBytes(path, png);
            Debug.Log($"[share] image {path} — {t}");
            return Task.CompletedTask;
        }
    }

    public sealed class MockNotify : INotify
    {
        private readonly Dictionary<string, (DateTime when, string text)> _scheduled = new Dictionary<string, (DateTime, string)>();

        public IReadOnlyDictionary<string, (DateTime when, string text)> Scheduled => _scheduled;

        public Task Schedule(string id, DateTime local, string text)
        {
            _scheduled[id] = (local, text);
            Debug.Log($"[notify] schedule {id} at {local:yyyy-MM-dd HH:mm}: {text}");
            return Task.CompletedTask;
        }

        public Task Cancel(string id)
        {
            _scheduled.Remove(id);
            return Task.CompletedTask;
        }
    }

    public sealed class MockPlayer : IPlayer
    {
        public MockPlayer(string id, string name, string lang)
        {
            Id = id;
            Name = name;
            Lang = lang;
        }

        public string Id { get; }
        public string Name { get; }
        public string Lang { get; }

        /// <summary>The OS language mapped onto a shipped language (en, vi).</summary>
        public static string SystemLang() => Application.systemLanguage == SystemLanguage.Vietnamese ? "vi" : "en";
    }
}
