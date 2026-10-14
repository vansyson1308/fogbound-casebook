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
        protected GameContext Context { get; private set; }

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

        /// <summary>Back / Escape. Return true if handled; false lets the router pop this screen.</summary>
        public virtual bool OnBack() => false;
    }
}
