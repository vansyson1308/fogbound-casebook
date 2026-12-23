using System;
using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// The shop (Design Bible §6): what this release sells, with the store's own prices shown before purchase, Restore
    /// purchases, and pack install progress. No energy, no timers, nothing that buys answers in the Morning Edition.
    /// Every way a purchase can end has its own words: nobody is told "nothing was charged" unless that is known.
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

        private CatalogResult _catalog;
        private bool _busy;

        public bool Loaded { get; private set; }

        /// <summary>Where the player came from (analytics).</summary>
        public string Source { get; set; } = "study";

        protected override void OnBound()
        {
            back.onClick.AddListener(Router.Pop);
            restore.onClick.AddListener(() => _ = Restore());
            restore.gameObject.SetActive(Context.Services.Purchases.Configured);
            hintsOwned.gameObject.SetActive(StoreCatalog.HintsOnSale || Context.Save.Current.HintsOwned > 0);
            Context.Shop.Changed += OnChanged;
            Context.Shop.Packs.Progress += OnProgress;
            status.text = Context.Loc.Ui("ui.shop.loading");
            Rebuild();
            _ = Load();
        }

        // One frame after Push, when the opener has set Source.
        private void Start() =>
            Context.Services.Analytics.Event("shop_open", new System.Collections.Generic.Dictionary<string, object> { ["source"] = Source });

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
                _catalog = await Context.Shop.Catalog(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[shop] catalog unavailable: {e.Message}");
            }
            if (this == null) return;
            Loaded = true;
            status.text = "";
            Rebuild();
            if (list.childCount <= 1) status.text = Context.Loc.Ui("ui.shop.unavailable");
        }

        private void Rebuild()
        {
            hintsOwned.text = Context.Loc.UiFormat("ui.shop.hintsOwned", Context.Save.Current.HintsOwned);
            UiList.Clear(list, rowTemplate.gameObject);
            foreach (var item in Context.Shop.Items(_catalog))
            {
                var id = item.Product.Id;
                var row = UiList.Add(rowTemplate, list, id);
                row.Find("Name").GetComponent<TMP_Text>().text = Context.Loc.Ui("ui.shop." + id);
                row.Find("Desc").GetComponent<TMP_Text>().text = Context.Loc.Ui("ui.shop." + id + ".desc");
                var button = row.Find("Buy").GetComponent<Button>();
                var label = button.GetComponentInChildren<TMP_Text>();
                if (!item.Owned)
                {
                    label.text = Context.Loc.UiFormat("ui.shop.buy", item.Price);
                    button.interactable = !_busy;
                    button.onClick.AddListener(() => _ = Buy(id));
                    continue;
                }
                label.text = Context.Loc.Ui(item.Ready ? "ui.shop.owned" : "ui.shop.downloadAgain");
                button.interactable = !item.Ready && !_busy;
                var pack = item.Product.Grant;
                button.onClick.AddListener(() => _ = Download(pack));
            }
        }

        public async Awaitable Buy(string productId)
        {
            if (_busy) return;
            _busy = true;
            Rebuild();
            status.text = Context.Loc.Ui("ui.shop.buying");
            var message = "ui.shop.failed";
            try
            {
                // Leaving the shop does not stop a purchase; the coordinator finishes it and the save gets the right.
                message = Message((await Context.Shop.Buy(productId, Application.exitCancellationToken)).Status);
            }
            catch (Exception e)
            {
                // The payment may have gone through: say so, never "not charged".
                message = "ui.shop.processing";
                Debug.LogWarning($"[shop] buy: {e.Message}");
            }
            finally
            {
                _busy = false;
            }
            if (this == null) return;
            status.text = "";
            if (message != null) toast.Show(Context.Loc.Ui(message), 6f);
            Rebuild();
        }

        /// <summary>Null when <see cref="OnChanged"/> already thanked the player, or when they changed their mind.</summary>
        private static string Message(BuyStatus status) => status switch
        {
            BuyStatus.Owned => null,
            BuyStatus.Cancelled => null,
            BuyStatus.AlreadyOwned => "ui.shop.alreadyOwned",
            BuyStatus.Deferred => "ui.shop.deferred",
            BuyStatus.Processing => "ui.shop.processing",
            BuyStatus.Unavailable => "ui.shop.unavailable",
            BuyStatus.Rejected => "ui.shop.rejected",
            BuyStatus.Revoked => "ui.shop.revoked",
            _ => "ui.shop.failed",
        };

        private async Awaitable Restore()
        {
            if (_busy) return;
            _busy = true;
            status.text = Context.Loc.Ui("ui.shop.restoring");
            var message = "";
            try
            {
                var r = await Context.Shop.Restore(Application.exitCancellationToken);
                message = r.Status switch
                {
                    RestoreStatus.Restored => Context.Loc.UiFormat("ui.shop.restored", r.Restored.Count),
                    RestoreStatus.AlreadyHere => Context.Loc.Ui("ui.shop.alreadyHere"),
                    RestoreStatus.NothingFound => Context.Loc.Ui("ui.shop.nothingFound"),
                    RestoreStatus.Processing => Context.Loc.Ui("ui.shop.processing"),
                    _ => Context.Loc.Ui("ui.shop.restoreFailed"),
                };
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[shop] restore failed: {e.Message}");
                message = Context.Loc.Ui("ui.shop.restoreFailed");
            }
            finally
            {
                _busy = false;
            }
            if (this == null) return;
            status.text = "";
            toast.Show(message, 6f);
            Rebuild();
        }

        private async Awaitable Download(string pack)
        {
            if (_busy) return;
            _busy = true;
            Rebuild();
            var ok = await Context.Shop.InstallPack(pack);
            _busy = false;
            if (this == null) return;
            status.text = "";
            if (!ok) toast.Show(Context.Loc.Ui("ui.cases.packOffline"), 5f);
            Rebuild();
        }

        private void OnChanged(string productId)
        {
            if (this == null) return;
            if (Entitlements.Owns(Context.Save.Current, productId))
            {
                var p = StoreCatalog.Find(productId);
                var ready = p?.Kind == ProductKind.Pack && Context.Shop.Packs.IsInstalled(p.Grant);
                toast.Show(Context.Loc.Ui(ready ? "ui.shop.packReady" : "ui.shop.thanks"), 4f);
            }
            Rebuild();
        }

        private void OnProgress(string packId, float progress)
        {
            if (this != null) status.text = progress >= 1f ? "" : Context.Loc.UiFormat("ui.shop.downloading", Mathf.RoundToInt(progress * 100));
        }
    }
}
