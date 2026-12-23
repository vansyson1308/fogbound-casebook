#nullable enable
#if FOGBOUND_VOICE || UNITY_EDITOR
using System;
using System.IO;
using System.Threading;
using UnityEngine;

namespace Fogbound.Services
{
    /// <summary>
    /// Cloud fallback (Remote Config <c>stt_cloud</c>): records 16 kHz mono with <see cref="Microphone"/> while the mic is
    /// held, then sends one WAV to the proxy's /v1/stt. No partial results; at most <see cref="MaxSeconds"/> of audio.
    /// </summary>
    public sealed class CloudSpeech : ISpeech, ICloudSpeech
    {
        public const int SampleRate = 16000;
        public const int MaxSeconds = 15;

        private readonly ITranscriber _transcriber;
        private AudioClip? _clip;
        private string _lang = "en";
        private Action<string>? _final;
        private Action<string>? _error;
        private CancellationTokenSource? _cts;

        public CloudSpeech(ITranscriber transcriber) => _transcriber = transcriber;

        public bool Available => Microphone.devices.Length > 0;

        public void Start(string lang, Action<string> partial, Action<string> final, Action<string> error)
        {
            if (_clip != null) Microphone.End(null);
            _lang = lang;
            _final = final;
            _error = error;
            _clip = Microphone.Start(null, false, MaxSeconds, SampleRate);
            if (_clip == null) Fail(SpeechErrors.Permission);
        }

        public void Stop()
        {
            if (_clip == null) return;
            var samples = Microphone.GetPosition(null);
            Microphone.End(null);
            var clip = _clip;
            _clip = null;
            if (samples <= SampleRate / 4)
            {
                Fail(SpeechErrors.NoMatch);
                return;
            }
            var data = new float[samples * clip.channels];
            clip.GetData(data, 0);
            UnityEngine.Object.Destroy(clip);
            _ = Send(Wav.Encode(data, clip.channels, SampleRate));
        }

        private async System.Threading.Tasks.Task Send(byte[] wav)
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var final = _final;
            var error = _error;
            try
            {
                var text = await _transcriber.Transcribe(wav, SpeechLocale.For(_lang), _cts.Token);
                if (string.IsNullOrWhiteSpace(text)) error?.Invoke(SpeechErrors.NoMatch);
                else final?.Invoke(text);
            }
            catch (Exception e) when (e is OperationCanceledException || e is ActorUnavailableException)
            {
                error?.Invoke(SpeechErrors.Network);
            }
        }

        private void Fail(string code)
        {
            var error = _error;
            _final = null;
            _error = null;
            error?.Invoke(code);
        }
    }

    /// <summary>Little-endian 16-bit PCM WAV (RIFF) encoder for STT uploads.</summary>
    public static class Wav
    {
        public const int HeaderBytes = 44;

        public static byte[] Encode(float[] samples, int channels, int sampleRate)
        {
            using var ms = new MemoryStream(HeaderBytes + samples.Length * 2);
            using var w = new BinaryWriter(ms);
            var dataBytes = samples.Length * 2;
            w.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
            w.Write(36 + dataBytes);
            w.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E', (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
            w.Write(16);
            w.Write((short)1);
            w.Write((short)channels);
            w.Write(sampleRate);
            w.Write(sampleRate * channels * 2);
            w.Write((short)(channels * 2));
            w.Write((short)16);
            w.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
            w.Write(dataBytes);
            foreach (var s in samples) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * short.MaxValue));
            w.Flush();
            return ms.ToArray();
        }
    }
}
#endif
