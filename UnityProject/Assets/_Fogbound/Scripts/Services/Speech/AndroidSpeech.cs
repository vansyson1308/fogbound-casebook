#nullable enable
#if FOGBOUND_VOICE || UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.Scripting;

namespace Fogbound.Services
{
    /// <summary>
    /// Android on-device recognition through <c>Plugins/Android/FogboundSpeech.java</c> (android.speech.SpeechRecognizer).
    /// Asks for RECORD_AUDIO on first use; a refusal ends the attempt with <see cref="SpeechErrors.Permission"/>.
    /// </summary>
    public sealed class AndroidSpeech : ISpeech
    {
        private const string BridgeClass = "com.vansyson.fogbound.FogboundSpeech";

        private readonly MainThread _main = new MainThread();
        private AndroidJavaObject? _bridge;
        private bool? _available;

        public bool Available => _available ??= Probe();

        public void Start(string lang, Action<string> partial, Action<string> final, Action<string> error)
        {
            if (!Available) throw new InvalidOperationException("Speech is unavailable; check ISpeech.Available before showing the mic.");
            if (Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                Listen(lang, partial, final, error);
                return;
            }
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => _main.Post(() => Listen(lang, partial, final, error));
            callbacks.PermissionDenied += _ => _main.Post(() => error(SpeechErrors.Permission));
            Permission.RequestUserPermission(Permission.Microphone, callbacks);
        }

        public void Stop()
        {
            using var activity = Activity();
            _bridge?.Call("stop", activity);
        }

        private void Listen(string lang, Action<string> partial, Action<string> final, Action<string> error)
        {
            _bridge ??= new AndroidJavaObject(BridgeClass);
            using var activity = Activity();
            _bridge.Call("start", activity, SpeechLocale.For(lang), new Listener(_main, partial, final, error));
        }

        private static bool Probe()
        {
            try
            {
                using var activity = Activity();
                using var bridge = new AndroidJavaClass(BridgeClass);
                return bridge.CallStatic<bool>("isAvailable", activity);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[speech] recogniser probe failed: {e.Message}");
                return false;
            }
        }

        private static AndroidJavaObject Activity()
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            return player.GetStatic<AndroidJavaObject>("currentActivity");
        }

        /// <summary>Implements FogboundSpeech.Listener; Java calls arrive on the UI thread and are posted to Unity's.</summary>
        private sealed class Listener : AndroidJavaProxy
        {
            private readonly MainThread _main;
            private readonly Action<string> _partial;
            private readonly Action<string> _final;
            private readonly Action<string> _error;

            public Listener(MainThread main, Action<string> partial, Action<string> final, Action<string> error)
                : base(BridgeClass + "$Listener")
            {
                _main = main;
                _partial = partial;
                _final = final;
                _error = error;
            }

            // Names match the Java interface; AndroidJavaProxy dispatches by name via reflection, so IL2CPP
            // stripping must keep them.
            [Preserve] public void onPartial(string text) => _main.Post(() => _partial(text));
            [Preserve] public void onFinal(string text) => _main.Post(() => _final(text));
            [Preserve] public void onError(string code) => _main.Post(() => _error(code));
        }
    }
}
#endif
