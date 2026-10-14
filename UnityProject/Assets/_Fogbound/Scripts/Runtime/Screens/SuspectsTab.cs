using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>The suspects: portrait, name, role, Patience and Pressure at a glance; tap to interrogate.</summary>
    public sealed class SuspectsTab : MonoBehaviour
    {
        [SerializeField] private RectTransform list;
        [SerializeField] private Button template;

        private CaseScreen _screen;
        private GameContext _ctx;

        public void Bind(CaseScreen screen, GameContext ctx)
        {
            _screen = screen;
            _ctx = ctx;
            Refresh();
        }

        public void Refresh()
        {
            if (_screen == null) return;
            var c = _screen.Case;
            UiList.Clear(list, template.gameObject);
            foreach (var s in c.Data.Suspects)
            {
                var item = UiList.Add(template, list, "suspect_" + s.Id);
                item.gameObject.AddComponent<TutorialTarget>().id = "suspect:" + s.Id;
                item.transform.Find("Portrait").GetComponent<Image>().sprite = _ctx.Art.Portrait(s.Portrait, c.State.MoodOf(s.Id));
                Set(item, "Name", _ctx.Loc.Get(c.Data.Id, StringKeys.SuspectName(s.Id), s.Name));
                Set(item, "Role", _ctx.Loc.Get(c.Data.Id, StringKeys.SuspectRole(s.Id), s.Role));
                Set(item, "Stats", $"{_ctx.Loc.Ui("ui.suspect.patience")} {c.State.PatienceOf(s.Id)}/{CaseState.MaxPatience} · {_ctx.Loc.Ui("ui.suspect.pressure")} {c.State.PressureOf(s.Id)}/{CaseState.MaxPressure}");
                var tag = c.State.IsBroken(s.Id) ? "ui.suspect.brokenTag" : c.State.IsLocked(s.Id) ? "ui.suspect.lockedTag" : null;
                Set(item, "Tag", tag != null ? _ctx.Loc.Ui(tag) : "");
                var id = s.Id;
                item.onClick.AddListener(() => _screen.OpenSuspect(id));
            }
        }

        private static void Set(Component root, string child, string text) => root.transform.Find(child).GetComponent<TMP_Text>().text = text;
    }
}
