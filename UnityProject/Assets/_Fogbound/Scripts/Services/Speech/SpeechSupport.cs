#nullable enable
using System;
using System.Threading;

namespace Fogbound.Services
{
    /// <summary>Error codes passed to <see cref="ISpeech"/>'s error callback.</summary>
    public static class SpeechErrors
    {
        /// <summary>Mic or speech permission refused: hide the mic for the session.</summary>
        public const string Permission = "permission";
        public const string NoMatch = "no_match";
        public const string Unavailable = "unavailable";
        public const string Network = "network";
        public const string Busy = "busy";

        public static bool HidesMic(string code) => code == Permission || code == Unavailable;
    }

    /// <summary>Game language → recogniser locale. Vietnamese players speak vi-VN; English is the British cast's en-GB.</summary>
    public static class SpeechLocale
    {
        public static string For(string lang) => lang == "vi" ? "vi-VN" : "en-GB";
    }

    /// <summary>Sends recorded audio to the proxy's /v1/stt (cloud fallback, Remote Config <c>stt_cloud</c>).</summary>
    public interface ITranscriber
    {
        System.Threading.Tasks.Task<string> Transcribe(byte[] wav, string locale, CancellationToken ct);
    }

    /// <summary>
    /// Marshals native callbacks (Java binder thread, iOS main queue via UnitySendMessage) onto Unity's main thread.
    /// Captured at construction, which happens during Boot on the main thread.
    /// </summary>
    internal sealed class MainThread
    {
        private readonly SynchronizationContext? _context = SynchronizationContext.Current;

        public void Post(Action action)
        {
            if (_context == null) action();
            else _context.Post(_ => action(), null);
        }
    }

    /// <summary>
    /// Picks the speech service: native recogniser on Android/iOS, cloud /v1/stt when the native one is missing and
    /// Remote Config enables it, otherwise none. Voice is compiled in only with the define FOGBOUND_VOICE (off in the first
    /// release: no microphone code, permission or usage text in the build). Without it there is no mic (desktop in M2 — whisper.cpp later; the mic stays hidden).
    /// </summary>
    public static class SpeechFactory
    {
        public const string CloudFlag = "stt_cloud";

        public static ISpeech Create(IRemoteConfig config, ITranscriber? transcriber)
        {
            ISpeech native = new MockSpeech();
#if UNITY_ANDROID && FOGBOUND_VOICE && !UNITY_EDITOR
            native = new AndroidSpeech();
#elif UNITY_IOS && FOGBOUND_VOICE && !UNITY_EDITOR
            native = new IosSpeech();
#endif
            if (native.Available) return native;
#if (UNITY_ANDROID || UNITY_IOS) && FOGBOUND_VOICE && !UNITY_EDITOR
            if (transcriber != null && config.Get(CloudFlag, false)) return new CloudSpeech(transcriber);
#endif
            return native;
        }
    }
}
