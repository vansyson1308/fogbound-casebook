using System;
using System.Threading;
using Fogbound.Core;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>
    /// A full screen pushed by the <see cref="ScreenRouter"/>. Prefabs live in Prefabs/Screens and contain a
    /// full-bleed background, a SafeRoot (SafeArea) and both "Portrait" and "Landscape" layouts.
    /// Presenters bind Core/services to widgets; no game rules here.
    /// </summary>
    public abstract class ScreenBase : MonoBehaviour
    {
        protected ScreenRouter Router { get; private set; }
        public GameContext Context { get; private set; }

        internal void Bind(ScreenRouter router, GameContext context)
        {
            Router = router;
            Context = context;
            OnBound();
        }

        /// <summary>Called once after the router has injected its context; wire buttons here.</summary>
        protected virtual void OnBound() { }

        public virtual void Show() => gameObject.SetActive(true);

        public virtual void Hide() => gameObject.SetActive(false);

        /// <summary>The question over this screen, if one is open.</summary>
        public Dialog Question { get; private set; }

        protected Dialog Ask(DialogText text, Action<bool> answer)
        {
            if (Question != null) Question.Answer(false);
            return Question = Dialog.Open(Context, this, text, yes =>
            {
                Question = null;
                answer?.Invoke(yes);
            });
        }

        /// <summary>Opens a story case: the briefing when it is new, the case itself when it is under way.</summary>
        protected async Awaitable OpenStory(string caseId, bool replace = false)
        {
            try
            {
                var c = await Context.OpenCase(caseId, destroyCancellationToken);
                var fresh = c.State.Questions == 0 && c.State.Cards.Count <= c.Data.Reports.Count && c.State.Status == CaseStatus.InProgress;
                var screen = fresh ? (ScreenBase)Context.Screens.briefing : Context.Screens.caseScreen;
                if (replace) Router.PopTo<CaseSelectScreen>();
                Router.Push(screen);
            }
            catch (OperationCanceledException)
            {
                // Screen closed while loading.
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>Back / Escape. Return true if handled; false lets the router pop this screen.</summary>
        public virtual bool OnBack() => false;
    }
}
