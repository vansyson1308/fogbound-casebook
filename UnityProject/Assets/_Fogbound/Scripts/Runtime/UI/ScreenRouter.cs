using System.Collections.Generic;
using Fogbound.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fogbound.Runtime
{
    /// <summary>Stack of screen prefab instances under one host. Escape / Android back pops unless the screen handles it.</summary>
    public sealed class ScreenRouter : MonoBehaviour
    {
        [SerializeField] private RectTransform host;

        private readonly List<ScreenBase> _stack = new List<ScreenBase>();
        private GameContext _context;

        public ScreenBase Top => _stack.Count > 0 ? _stack[_stack.Count - 1] : null;
        public int Depth => _stack.Count;

        public void Init(GameContext context)
        {
            if (_context != null) _context.SettingsChanged -= OnSettingsChanged;
            _context = context;
            _context.SettingsChanged += OnSettingsChanged;
        }

        private void OnDestroy()
        {
            if (_context != null) _context.SettingsChanged -= OnSettingsChanged;
        }

        public T Push<T>(T prefab) where T : ScreenBase
        {
            if (_context == null) throw new System.InvalidOperationException("ScreenRouter.Init must be called before Push.");
            if (Top != null) Top.Hide();
            var screen = Instantiate(prefab, host != null ? host : (RectTransform)transform);
            screen.name = prefab.name;
            ThemeApplier.Apply(screen.gameObject, _context.Theme, _context.Settings);
            screen.Bind(this, _context);
            _stack.Add(screen);
            screen.Show();
            if (_stack.Count > 1) _context.Sfx.Play(SfxId.Paper);
            return screen;
        }

        /// <summary>Closes the top screen; the root screen is never popped.</summary>
        public void Pop()
        {
            if (_stack.Count <= 1) return;
            var top = Top;
            _stack.RemoveAt(_stack.Count - 1);
            top.Hide();
            Destroy(top.gameObject);
            Top.Show();
        }

        /// <summary>Closes the top screen and opens <paramref name="prefab"/> in its place.</summary>
        public T Replace<T>(T prefab) where T : ScreenBase
        {
            if (_stack.Count > 0)
            {
                var top = Top;
                _stack.RemoveAt(_stack.Count - 1);
                top.Hide();
                Destroy(top.gameObject);
            }
            return Push(prefab);
        }

        /// <summary>Pops until a screen of type <typeparamref name="T"/> is on top (or only the root is left).</summary>
        public void PopTo<T>() where T : ScreenBase
        {
            while (_stack.Count > 1 && !(Top is T)) Pop();
        }

        public T Find<T>() where T : ScreenBase
        {
            for (var i = _stack.Count - 1; i >= 0; i--)
                if (_stack[i] is T t) return t;
            return null;
        }

        public GameContext Context => _context;

        public void Back()
        {
            if (Top == null) return;
            // Leaving an open question is a no.
            if (Top.Question != null) Top.Question.Answer(false);
            else if (!Top.OnBack()) Pop();
        }

        private void Update()
        {
            // The Input System maps Android's back button to Escape.
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Back();
        }

        private void OnSettingsChanged(SettingsData settings)
        {
            foreach (var s in _stack) ThemeApplier.Apply(s.gameObject, _context.Theme, settings);
        }
    }
}
