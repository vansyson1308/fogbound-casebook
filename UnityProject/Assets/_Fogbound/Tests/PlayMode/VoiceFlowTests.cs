using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;
using Fogbound.Runtime;
using Fogbound.Services;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Fogbound.Tests.PlayMode
{
    /// <summary>
    /// M2 push-to-talk: holding the mic streams partials into the input, releasing sends the final transcript as a
    /// voice question; a refused microphone hides the mic for the session and shows the keyboard-dictation tip.
    /// </summary>
    public class VoiceFlowTests
    {
        private const string CaseId = "c01_clockmaker";
        private const float Timeout = 20f;

        private sealed class FakeSpeech : ISpeech
        {
            public Action<string> Partial;
            public Action<string> Final;
            public Action<string> Error;
            public string Lang;
            public int Stops;
            public bool Available => true;

            public void Start(string lang, Action<string> partial, Action<string> final, Action<string> error)
            {
                Lang = lang;
                Partial = partial;
                Final = final;
                Error = error;
            }

            public void Stop() => Stops++;
        }

        private sealed class FakeActor : IAiActor
        {
            public readonly List<string> Lines = new List<string>();
            public bool Enabled => true;

            public Task<SuspectReply> Ask(SuspectAsk req, CancellationToken ct)
            {
                Lines.Add(req.Line);
                return Task.FromResult(new SuspectReply { Reply = "At my bench, Detective, as ever.", Mood = Moods.Neutral });
            }
        }

        private string _dir;
        private FakeSpeech _speech;
        private FakeActor _actor;
        private MockAnalytics _analytics;
        private Bootstrapper _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _dir = Path.Combine(Application.temporaryCachePath, "voice_" + Guid.NewGuid().ToString("N"));
            var storage = new MockStorage(_dir);
            _speech = new FakeSpeech();
            _actor = new FakeActor();
            _analytics = new MockAnalytics(false);
            ServiceLocator.Install(new ServiceSet(storage, _actor, _speech, new MockPurchases(), new MockLeaderboard("T"),
                new MockShare(), _analytics, new MockNotify(), new MockRemoteConfig(new DevConfig.Entry[0]),
                new MockPlayer("voice-player", "T", "en")));
            var fresh = SaveData.New();
            var seed = fresh with
            {
                Settings = fresh.Settings with { AiConsent = true },
                Cases = new Dictionary<string, CaseProgress> { [CaseId] = new CaseProgress { Variant = "A" } },
            };
            storage.Set(SaveData.StorageKey, SaveCodec.ToJson(seed)).GetAwaiter().GetResult();
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            _boot = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
            yield return Until(() => _boot.IsBooted);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _boot?.Context?.CloseCase();
            ServiceLocator.Uninstall();
            yield return null;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [UnityTest]
        public IEnumerator Should_SendFinalTranscriptAsVoiceQuestion_When_MicReleased()
        {
            var suspect = default(SuspectScreen);
            yield return OpenSuspect("crane", s => suspect = s);
            var mic = Find<Button>(suspect, "Mic");
            Assert.IsTrue(mic.gameObject.activeInHierarchy, "mic shown when a recogniser exists");
            var input = suspect.GetComponentsInChildren<TMPro.TMP_InputField>(true).First();

            mic.GetComponent<PressHold>().OnPointerDown(null);
            Assert.IsTrue(suspect.Listening);
            Assert.AreEqual("en", _speech.Lang);
            _speech.Partial("Do you enjoy");
            yield return null;
            Assert.AreEqual("Do you enjoy", input.text);
            yield return UiCapture.Capture(Canvas, 390, 844, 2, new Vector4(0, 0, 47, 34), Path.Combine(UiCapture.ReportsDir("M2"), "Voice_listening_portrait_390x844.jpg"));

            mic.GetComponent<PressHold>().OnPointerUp(null);
            Assert.AreEqual(1, _speech.Stops);
            _speech.Final("Do you enjoy the opera, sir?");
            yield return Until(() => !suspect.Busy && _actor.Lines.Count == 1);
            Assert.AreEqual("Do you enjoy the opera, sir?", _actor.Lines[0]);
            Assert.IsTrue(_analytics.Recent.Any(r => r.Name == "voice_used"), "voice_used logged");
            Assert.IsTrue(_analytics.Recent.Any(r => r.Name == "question_asked" && Equals(r.Props["mode"], "voice")), "question_asked{mode=voice}");
        }

        [UnityTest]
        public IEnumerator Should_HideMicForSession_When_PermissionRefused()
        {
            var suspect = default(SuspectScreen);
            yield return OpenSuspect("crane", s => suspect = s);
            var mic = Find<Button>(suspect, "Mic");
            mic.GetComponent<PressHold>().OnPointerDown(null);
            _speech.Error(SpeechErrors.Permission);
            yield return null;
            Assert.IsFalse(mic.gameObject.activeSelf, "mic hidden");
            Assert.IsTrue(_boot.Context.VoiceRefused);
            Assert.IsFalse(suspect.Listening);
            Assert.IsTrue(_analytics.Recent.Any(r => r.Name == "voice_unavailable" && Equals(r.Props["reason"], SpeechErrors.Permission)));
            Assert.AreEqual(0, _actor.Lines.Count, "nothing asked");
        }

        // ---------- helpers ----------

        private Canvas Canvas => _boot.Router.GetComponentInParent<Canvas>();

        private IEnumerator OpenSuspect(string suspectId, Action<SuspectScreen> found)
        {
            var router = _boot.Router;
            Click(router.Top.GetComponentsInChildren<MenuAction>(false).First(m => m.action == TitleScreen.Cases).GetComponent<Button>());
            yield return Until(() => router.Top is CaseSelectScreen);
            Click(Find<Button>(router.Top, CaseId));
            yield return Until(() => router.Top is BriefingScreen);
            var briefing = router.Top;
            for (var i = 0; i < 6 && !Find<Button>(briefing, "Take").gameObject.activeInHierarchy; i++)
            {
                Click(Find<Button>(briefing, "Advance"));
                yield return null;
            }
            Click(Find<Button>(briefing, "Take"));
            yield return Until(() => router.Top is CaseScreen);
            Click(Find<Button>(router.Top, "Tab_suspects"));
            yield return null;
            Click(Find<Button>(router.Top, "suspect_" + suspectId));
            yield return Until(() => router.Top is SuspectScreen);
            found((SuspectScreen)router.Top);
        }

        private static T Find<T>(Component root, string name) where T : Component
        {
            var found = root.GetComponentsInChildren<T>(true).FirstOrDefault(c => c.name == name && c.gameObject.activeInHierarchy)
                        ?? root.GetComponentsInChildren<T>(true).FirstOrDefault(c => c.name == name);
            Assert.IsNotNull(found, $"{typeof(T).Name} '{name}'");
            return found;
        }

        private static void Click(Button b)
        {
            Assert.IsTrue(b.gameObject.activeInHierarchy && b.interactable, $"'{b.name}' clickable");
            b.onClick.Invoke();
        }

        private static IEnumerator Until(Func<bool> condition)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > Timeout) Assert.Fail("timed out");
                yield return null;
            }
        }
    }
}
