using System;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>Title: Continue / Cases / Morning Edition / Office / Settings. Only Settings is live in M0.</summary>
    public sealed class TitleScreen : ScreenBase
    {
        public const string Continue = "continue";
        public const string Cases = "cases";
        public const string Morning = "morning";
        public const string Office = "office";
        public const string Settings = "settings";

        [SerializeField] private ScreenBase settingsScreen;
        [Tooltip("'Coming soon' note shown when a stub button is pressed.")]
        [SerializeField] private GameObject comingSoon;
        [SerializeField] private float noticeSeconds = 2f;

        protected override void OnBound()
        {
            foreach (var item in GetComponentsInChildren<MenuAction>(true))
            {
                var action = item.action;
                item.GetComponent<UnityEngine.UI.Button>().onClick.AddListener(() => Handle(action));
            }
            if (comingSoon != null) comingSoon.SetActive(false);
        }

        public void Handle(string action)
        {
            switch (action)
            {
                case Settings:
                    Router.Push(settingsScreen);
                    break;
                case Continue:
                case Cases:
                case Morning:
                case Office:
                    // DECISION: stubs until M1 (Cases/Continue) and M3 (Morning Edition, Office).
                    _ = ShowComingSoon();
                    break;
                default:
                    Debug.LogWarning($"[title] unknown action '{action}'");
                    break;
            }
        }

        private async Awaitable ShowComingSoon()
        {
            if (comingSoon == null) return;
            comingSoon.SetActive(true);
            try
            {
                await Awaitable.WaitForSecondsAsync(noticeSeconds, destroyCancellationToken);
                comingSoon.SetActive(false);
            }
            catch (OperationCanceledException)
            {
                // Screen closed before the note expired.
            }
        }

        // The title is the root screen: Back does nothing (the OS handles quitting).
        public override bool OnBack() => true;
    }
}
