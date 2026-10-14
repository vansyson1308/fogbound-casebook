using System;
using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>One Casebook card (evidence, testimony, deduction, report): frame by type, icon, scripted card text.</summary>
    public sealed class CardView : MonoBehaviour
    {
        public Image frame;
        public Image icon;
        public TMP_Text text;
        public Button button;
        public Button starButton;
        public Image starIcon;
        public GameObject newBadge;
        public GameObject selected;
        [Tooltip("Row cards: a coloured strip by type instead of the ornate frame.")]
        public Image band;

        [Header("Frames by type")]
        public Sprite evidenceFrame;
        public Sprite testimonyFrame;
        public Sprite deductionFrame;
        public Sprite reportFrame;

        public string CardId { get; private set; }

        public void Bind(CardInfo info, GameContext ctx, string caseId, bool starred, bool isNew, Action<string> onTap, Action<string> onStar)
        {
            CardId = info.Id;
            name = info.Id;
            if (band != null) band.color = TypeColor(ctx.Theme, info.Type);
            else
                frame.sprite = info.Type switch
                {
                    CardTypes.Testimony => testimonyFrame,
                    CardTypes.Deduction => deductionFrame,
                    CardTypes.Report => reportFrame,
                    _ => evidenceFrame,
                };
            text.text = CardText(ctx, caseId, info);
            var sprite = info.Icon != null ? ctx.Art.Icon(info.Icon) : PortraitFor(ctx, info);
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            icon.preserveAspect = true;
            if (newBadge != null) newBadge.SetActive(isNew);
            SetSelected(false);

            button.onClick.RemoveAllListeners();
            if (onTap != null) button.onClick.AddListener(() => onTap(info.Id));
            if (starButton != null)
            {
                starButton.gameObject.SetActive(onStar != null);
                starButton.onClick.RemoveAllListeners();
                if (onStar != null) starButton.onClick.AddListener(() => onStar(info.Id));
                if (starIcon != null) starIcon.color = starred ? ctx.Theme.gaslight : new Color(ctx.Theme.ink.r, ctx.Theme.ink.g, ctx.Theme.ink.b, 0.25f);
            }
        }

        public void SetSelected(bool on)
        {
            if (selected != null) selected.SetActive(on);
        }

        /// <summary>Type colour (never the only cue: the Casebook also groups cards under type headings).</summary>
        public static Color TypeColor(FogboundTheme theme, string type) => type switch
        {
            CardTypes.Testimony => theme.moss,
            CardTypes.Deduction => theme.gaslight,
            CardTypes.Report => theme.fog,
            _ => theme.brass,
        };

        /// <summary>Localized card text: case table for facts/deductions, UI template for synthetic cards.</summary>
        public static string CardText(GameContext ctx, string caseId, CardInfo info)
        {
            if (info.TextKey == CardCatalog.BrokenCardKey)
            {
                var name = ctx.Loc.Get(caseId, StringKeys.SuspectName(info.Suspect), info.Suspect);
                return ctx.Loc.UiFormat(CardCatalog.BrokenCardKey, name);
            }
            return ctx.Loc.Get(caseId, info.TextKey, info.Text);
        }

        private static Sprite PortraitFor(GameContext ctx, CardInfo info)
        {
            if (info.Suspect == null) return null;
            var c = ctx.ActiveCase?.Data;
            var suspect = c?.Suspect(info.Suspect);
            return suspect != null ? ctx.Art.Portrait(suspect.Portrait, Moods.Neutral) : null;
        }
    }
}
