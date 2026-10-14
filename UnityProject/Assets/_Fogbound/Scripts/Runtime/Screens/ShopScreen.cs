using System;
using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// The shop (Design Bible §6): case packs, the hint bundle and cosmetics with store-formatted prices shown before
    /// purchase, Restore purchases, and pack download progress. No energy, no timers, nothing that buys answers in the
    /// Morning Edition.
    /// </summary>
    public sealed class ShopScreen : ScreenBase
    {
        [SerializeField] private Button back;
        [SerializeField] private RectTransform list;
        [SerializeField] private RectTransform rowTemplate;
        [SerializeField] private Button restore;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text hintsOwned;
        [SerializeField] private Toast toast;

        private IReadOnlyList<Services.Product> _catalog = Array.Empty<Services.Product>();
        private bool _busy;

        public bool Loaded { get; private set; }

        protected override void OnBound()
        {
            back.onClick.AddListener(Router.Pop);
            restore.onClick.AddListener(() => _ = Restore());
            Context.Shop.Changed += OnChanged;
            Context.Shop.Packs.Progress += OnProgress;
            status.text = Context.Loc.Ui("ui.shop.loading");
            _ = Load();
        }

        private void OnDestroy()
        {
            if (Context?.Shop == null) return;
            Context.Shop.Changed -= OnChanged;
            Context.Shop.Packs.Progress -= OnProgress;
        }

        private async Awaitable Load()
        {
            try
            {
                _catalog = await Context.Shop.Catalog();
                if (this == null) return;
                status.text = _catalog.Count == 0 ? Context.Loc.Ui("ui.shop.unavailable") : "";
                Loaded = true;
                Rebuild();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[shop] catalog unavailable: {e.Message}");
                if (this != null) status.text = Context.Loc.Ui("ui.shop.unavailable");
            }
        }

        private void Rebuild()
        {
            var save = Context.Save.Current;
            hintsOwned.text = Context.Loc.UiFormat("ui.shop.hintsOwned", save.HintsOwned);
            UiList.Clear(list, rowTemplate.gameObject);
            var sale = Context.Services.Config.Get(Services.RemoteKeys.SeasonalSale, Services.RemoteKeys.SeasonalSaleDefault);
            foreach (var p in _catalog)
            {
                var def = StoreCatalog.Find(p.Id);
                if (def != null && !StoreCatalog.Listed(def, sale, Entitlements.Owns(save, p.Id), def.Kind == ProductKind.Pack && Context.ArtPending(def.Grant))) continue;
                var row = UiList.Add(rowTemplate, list, p.Id);
                row.Find("Name").GetComponent<TMP_Text>().text = Context.Loc.Ui(p.TitleKey);
                row.Find("Desc").GetComponent<TMP_Text>().text = Context.Loc.Ui(p.TitleKey + ".desc");
                var buy = row.Find("Buy").GetComponent<Button>();
                var label = buy.GetComponentInChildren<TMP_Text>();
                var owned = Entitlements.Owns(save, p.Id);
                label.text = owned ? Context.Loc.Ui("ui.shop.owned") : Context.Loc.UiFormat("ui.shop.buy", p.PriceText);
                buy.interactable = !owned && !_busy;
                var id = p.Id;
                buy.onClick.AddListener(() => _ = Buy(id));
            }
        }

        public async Awaitable Buy(string productId)
        {
            if (_busy) return;
            _busy = true;
            Rebuild();
            try
            {
                var r = await Context.Shop.Buy(productId);
                if (this == null) return;
                if (!r.Success) toast.Show(Context.Loc.Ui(r.Error == "verification_pending" ? "ui.shop.pending" : "ui.shop.failed"), 4f);
            }
            finally
            {
                _busy = false;
                if (this != null) Rebuild();
            }
        }

        private async Awaitable Restore()
        {
            if (_busy) return;
            _busy = true;
            status.text = Context.Loc.Ui("ui.shop.restoring");
            try
            {
                var n = await Context.Shop.Restore();
                if (this == null) return;
                status.text = "";
                toast.Show(Context.Loc.UiFormat("ui.shop.restored", n));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[shop] restore failed: {e.Message}");
                if (this != null) status.text = Context.Loc.Ui("ui.shop.failed");
            }
            finally
            {
                _busy = false;
                if (this != null) Rebuild();
            }
        }

        private void OnChanged(string productId)
        {
            if (this == null || !Loaded) return;
            var p = StoreCatalog.Find(productId);
            var installed = p?.Kind == ProductKind.Pack && Context.Shop.Packs.IsInstalled(p.Grant);
            toast.Show(Context.Loc.Ui(installed ? "ui.shop.packReady" : "ui.shop.thanks"));
            Rebuild();
        }

        private void OnProgress(string packId, float progress)
        {
            if (this != null) status.text = Context.Loc.UiFormat("ui.shop.downloading", Mathf.RoundToInt(progress * 100));
        }
    }
}
