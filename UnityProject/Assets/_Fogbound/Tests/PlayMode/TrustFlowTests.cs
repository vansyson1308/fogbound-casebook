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
    /// M2 trust flows with a remote-style actor: the consent sheet appears before the first call (declining sends
    /// nothing and costs nothing), and "Report" on an AI reply reaches the actor's report endpoint.
    /// </summary>
    public class TrustFlowTests
    {
        private const string CaseId = "c01_clockmaker";
        private const float Timeout = 20f;

        private sealed class FakeRemoteActor : IAiActor, IRemoteActor
        {
            public int Calls;
            public readonly List<ReplyReport> Reports = new List<ReplyReport>();
            public bool Enabled => true;

            public Task<SuspectReply> Ask(SuspectAsk req, CancellationToken ct)
            {
                Calls++;
                return Task.FromResult(new SuspectReply { Reply = "Turnips? I have no head for vegetables, Detective.", Mood = Moods.Nervous });
            }

            public Task Report(ReplyReport report, CancellationToken ct)
            {
                Reports.Add(report);
                return Task.CompletedTask;
            }

            public Task<int> DeleteMyData(CancellationToken ct) => Task.FromResult(0);
        }

        private string _dir;
        private FakeRemoteActor _actor;
        private Bootstrapper _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _dir = Path.Combine(Application.temporaryCachePath, "trust_" + Guid.NewGuid().ToString("N"));
            var storage = new MockStorage(_dir);
            _actor = new FakeRemoteActor();
            ServiceLocator.Install(new ServiceSet(storage, _actor, new MockSpeech(), new MockPurchases(), new MockLeaderboard("T"),
                new MockShare(), new MockAnalytics(false), new MockNotify(), new MockRemoteConfig(new[] { new DevConfig.Entry { key = RemoteKeys.AiEnabled, value = "true" } }),
                new MockPlayer("trust-player", "T", "en")));
            var seed = SaveData.New() with { Cases = new Dictionary<string, CaseProgress> { [CaseId] = new CaseProgress { Variant = "A" } } };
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
        public IEnumerator Should_AskConsentThenAnswerAndReport_When_FirstFreeQuestion()
        {
            var suspect = default(SuspectScreen);
            yield return OpenSuspect("crane", s => suspect = s);
            var input = suspect.GetComponentsInChildren<TMPro.TMP_InputField>(true).First();

            // Decline first: nothing sent, nothing charged, the line comes back.
            input.text = "Do you like turnips?";
            Click(Find<Button>(suspect, "Send"));
            yield return Until(() => suspect.ConsentShowing);
            Click(Find<Button>(suspect, "Decline"));
            yield return Until(() => !suspect.Busy);
            Assert.AreEqual(0, _actor.Calls, "declined consent sends nothing");
            Assert.AreEqual(CaseState.MaxPatience, _boot.Context.ActiveCase.State.PatienceOf("crane"));
            Assert.AreEqual("Do you like turnips?", input.text);

            // Then agree: the actor answers, consent is remembered.
            Click(Find<Button>(suspect, "Send"));
            yield return Until(() => suspect.ConsentShowing);
            yield return UiCapture.Capture(Canvas, 390, 844, 2, new Vector4(0, 0, 47, 34), Path.Combine(UiCapture.ReportsDir("M2"), "Consent_portrait_390x844.jpg"));
            Click(Find<Button>(suspect, "Agree"));
            yield return Until(() => !suspect.Busy && _actor.Calls == 1);
            Assert.IsTrue(_boot.Context.Settings.AiConsent);

            // Report on the AI reply.
            yield return null;
            var report = suspect.GetComponentsInChildren<Button>(false).LastOrDefault(b => b.name == "Report");
            Assert.IsNotNull(report, "Report button on the AI reply");
            Click(report);
            yield return null;
            Assert.AreEqual(1, _actor.Reports.Count);
            Assert.AreEqual("crane", _actor.Reports[0].SuspectId);
            yield return UiCapture.Capture(Canvas, 390, 844, 2, new Vector4(0, 0, 47, 34), Path.Combine(UiCapture.ReportsDir("M2"), "Report_portrait_390x844.jpg"));

            // A second free line goes straight through (no second sheet).
            input.text = "And the weather tonight?";
            Click(Find<Button>(suspect, "Send"));
            yield return Until(() => !suspect.Busy && _actor.Calls == 2);
            Assert.IsFalse(suspect.ConsentShowing);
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
