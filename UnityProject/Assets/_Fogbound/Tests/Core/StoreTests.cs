#nullable enable
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class StoreTests
    {
        [Test]
        public void Should_HideStoreDecor_When_SetIsNeitherOwnedNorOnSale()
        {
            var save = new SaveData { Shillings = 999 };
            foreach (var slot in Study.Slots)
                Assert.IsFalse(Study.Shown(save, slot).Any(i => i.Premium), slot);
            var owner = save with { DecorOwned = new[] { "desk_brass" } };
            Assert.IsTrue(Study.Shown(owner, "desk").Any(i => i.Id == "desk_brass"), "owners keep theirs");
            Assert.IsFalse(Study.Shown(owner, "wall").Any(i => i.Premium));
        }

        [Test]
        public void Should_UnlockPackOnce_When_PackBoughtOrRestoredTwice()
        {
            var s = Entitlements.Apply(SaveData.New(), "pack1_lamplighter");
            s = Entitlements.Apply(s, "pack1_lamplighter");
            CollectionAssert.AreEqual(new[] { StoreCatalog.Pack1 }, s.OwnedPacks.ToArray());
            Assert.IsTrue(Entitlements.OwnsPack(s, StoreCatalog.Pack1));
            Assert.IsTrue(Entitlements.OwnsPack(SaveData.New(), null), "free content needs no pack");
            Assert.IsTrue(Entitlements.Owns(s, "pack1_lamplighter"));
        }

        [Test]
        public void Should_StackHints_When_ConsumableBought()
        {
            var s = Entitlements.Apply(Entitlements.Apply(SaveData.New(), "hints_10"), "hints_10");
            Assert.AreEqual(20, s.HintsOwned);
            Assert.IsFalse(Entitlements.Owns(s, "hints_10"), "consumables are never 'owned'");
        }

        [Test]
        public void Should_GrantWholeSetOnlyByPurchase_When_DecorSetBought()
        {
            var rich = SaveData.New() with { Shillings = 999 };
            Assert.AreEqual(StudyError.PremiumOnly, Study.Buy(rich, "wall_gaslamp").Error);
            Assert.AreEqual(StudyError.NotOwned, Study.Place(rich, "wall_gaslamp").Error);
            var s = Entitlements.Apply(rich, "decor_gaslight");
            Assert.IsTrue(Study.Catalog.Where(i => i.Set == "gaslight").All(i => Study.Owns(s, i)));
            Assert.IsTrue(Study.Place(s, "wall_gaslamp").Ok);
            Assert.AreEqual(999, s.Shillings, "no Shillings spent");
        }

        [Test]
        public void Should_KeepEveryProductKnown_When_CatalogDefined()
        {
            Assert.AreEqual(StoreCatalog.Products.Count, StoreCatalog.Products.Select(p => p.Id).Distinct().Count());
            Assert.AreEqual("pack1_lamplighter", StoreCatalog.ForPack(StoreCatalog.Pack1)!.Id);
            var s = SaveData.New();
            Assert.AreSame(s, Entitlements.Apply(s, "no_such_product"), "unknown products change nothing");
        }

        [TestCase(false, 0, 0, HintAccess.Free)]
        [TestCase(false, 2, 0, HintAccess.Free)]
        [TestCase(false, 3, 4, HintAccess.UsesOwned)]
        [TestCase(false, 3, 0, HintAccess.NeedsPurchase)]
        [TestCase(true, 9, 0, HintAccess.Free)]
        public void Should_GiveThreeFreeHintsThenSpendOwned_When_StoryCase(bool daily, int used, int owned, HintAccess expected)
        {
            Assert.AreEqual(expected, HintPolicy.Check(daily, used, owned, bundleOnSale: true));
        }

        [Test]
        public void Should_KeepEveryHintFree_When_NoBundleIsOnSale()
        {
            Assert.IsFalse(StoreCatalog.HintsOnSale);
            Assert.AreEqual(HintAccess.Free, HintPolicy.Check(false, 40, 0, StoreCatalog.HintsOnSale));
        }

        [TestCase(0, 50, 1, 0, 0)]
        [TestCase(-5, 50, 3, 0, 0)]
        [TestCase(100000, 50, 1, 0, InterrogationBudget.Ceiling)]
        [TestCase(int.MaxValue, int.MaxValue, 9, 0, InterrogationBudget.Ceiling)]
        [TestCase(200, 50, 0, 0, 200)]
        [TestCase(200, 50, 1, 120, 130)]
        [TestCase(200, 50, 2, 400, 0)]
        public void Should_CapLiveQuestionsPerSession_When_CapConfigured(int cap, int bonus, int packs, int used, int remaining)
        {
            Assert.AreEqual(remaining, InterrogationBudget.Remaining(cap, bonus, packs, used));
        }

        [Test]
        public void Should_SellOnlyTheLamplighter_When_FirstRelease()
        {
            CollectionAssert.AreEqual(new[] { "pack1_lamplighter" }, StoreCatalog.Products.Where(p => p.OnSale).Select(p => p.Id).ToArray());
            foreach (var p in StoreCatalog.Products.Where(p => !p.OnSale))
            {
                Assert.IsFalse(StoreCatalog.Listed(p, p.Grant, owned: false), $"{p.Id}: a remote sale flag cannot put it in the shop");
                Assert.IsTrue(StoreCatalog.Listed(p, "", owned: true), $"{p.Id}: an existing owner keeps it");
            }
            Assert.IsFalse(StoreCatalog.Products.Single(p => p.OnSale).Consumable);
        }

        [Test]
        public void Should_ListSeasonalCaseOnlyDuringSale_When_ItIsReleased()
        {
            var xmas = StoreCatalog.Find("seasonal_xmas")! with { OnSale = true };
            Assert.IsFalse(StoreCatalog.Listed(xmas, "", owned: false));
            Assert.IsTrue(StoreCatalog.Listed(xmas, StoreCatalog.Xmas, owned: false));
            Assert.IsTrue(StoreCatalog.Listed(xmas, "", owned: true), "owners keep it after the sale");
            Assert.IsTrue(StoreCatalog.Listed(StoreCatalog.Find("pack1_lamplighter")!, "", owned: false));
        }

        [Test]
        public void Should_HidePack_When_ArtPendingAndNotOwned()
        {
            var pack1 = StoreCatalog.Find("pack1_lamplighter")!;
            Assert.IsFalse(StoreCatalog.Listed(pack1, "", owned: false, artPending: true), "stand-in art is never sold");
            Assert.IsTrue(StoreCatalog.Listed(pack1, "", owned: true, artPending: true), "owners keep it");
            var xmas = StoreCatalog.Find("seasonal_xmas")!;
            Assert.IsFalse(StoreCatalog.Listed(xmas, StoreCatalog.Xmas, owned: false, artPending: true), "even during its sale");
        }
    }
}
