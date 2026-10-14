#nullable enable
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Fogbound.Services
{
    /// <summary>
    /// iOS recognition through <c>Plugins/iOS/FogboundSpeech.mm</c> (SFSpeechRecognizer, on-device when the locale
    /// supports it). Results come back via UnitySendMessage to a hidden receiver object.
    /// </summary>
    public sealed class IosSpeech : ISpeech
    {
        [DllImport("__Internal")] private static extern bool FBSpeech_IsAvailable(string languageTag);
        [DllImport("__Internal")] private static extern void FBSpeech_Start(string languageTag, string receiver);
        [DllImport("__Internal")] private static extern void FBSpeech_Stop();

        private IosSpeechReceiver? _receiver;
        private bool? _available;

        // Availability is checked for English; a missing Vietnamese model surfaces as "unavailable" on Start.
        public bool Available => _available ??= FBSpeech_IsAvailable(SpeechLocale.For("en"));

        public void Start(string lang, Action<string> partial, Action<string> final, Action<string> error)
        {
            if (!Available) throw new InvalidOperationException("Speech is unavailable; check ISpeech.Available before showing the mic.");
            if (_receiver == null)
            {
                var go = new GameObject(IosSpeechReceiver.ObjectName) { hideFlags = HideFlags.HideAndDontSave };
                UnityEngine.Object.DontDestroyOnLoad(go);
                _receiver = go.AddComponent<IosSpeechReceiver>();
            }
            _receiver.Bind(partial, final, error);
            FBSpeech_Start(SpeechLocale.For(lang), IosSpeechReceiver.ObjectName);
        }

        public void Stop() => FBSpeech_Stop();
    }

    /// <summary>UnitySendMessage target. Ends a recognition after the first final or error.</summary>
    public sealed class IosSpeechReceiver : MonoBehaviour
    {
        public const string ObjectName = "FogboundSpeechReceiver";

        private Action<string>? _partial;
        private Action<string>? _final;
        private Action<string>? _error;

        public void Bind(Action<string> partial, Action<string> final, Action<string> error)
        {
            _partial = partial;
            _final = final;
            _error = error;
        }

        public void OnSpeechPartial(string text) => _partial?.Invoke(text);

        public void OnSpeechFinal(string text)
        {
            var done = _final;
            Unbind();
            done?.Invoke(text);
        }

        public void OnSpeechError(string code)
        {
            var done = _error;
            Unbind();
            done?.Invoke(code);
        }

        private void Unbind()
        {
            _partial = null;
            _final = null;
            _error = null;
        }
    }
}
