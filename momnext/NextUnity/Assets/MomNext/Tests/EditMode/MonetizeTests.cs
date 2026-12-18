// Ads and Play purchases: the engine-free rules behind Runtime/Monetize.cs (products, placements, one answer per ad,
// the text messages from the Java plugin, and the saved queue that keeps a bought coin pack from being lost).
using System.Collections.Generic;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    public class MonetizeTests
    {
        [Test] public void Catalog_Matches_The_Play_Products_Of_The_Shipped_App()
        {
            CollectionAssert.AreEqual(new[] { "no_ads", "coins_1000", "coins_3000", "coins_8000", "season_pass" }, StoreCatalog.Products);
            Assert.IsFalse(StoreCatalog.IsConsumable("no_ads"), "no_ads is kept for good");
            Assert.IsTrue(StoreCatalog.IsPermanent("no_ads"));
            Assert.IsFalse(StoreCatalog.IsConsumable("season_pass"), "the season pass is kept: it doubles season tokens");
            Assert.IsTrue(StoreCatalog.IsPermanent("season_pass"));
            foreach (var c in new[] { "coins_1000", "coins_3000", "coins_8000" })
            {
                Assert.IsTrue(StoreCatalog.IsConsumable(c), c);
                Assert.IsFalse(StoreCatalog.IsPermanent(c), c);
            }
            Assert.AreEqual(1000, StoreCatalog.CoinsFor("coins_1000"));
            Assert.AreEqual(3000, StoreCatalog.CoinsFor("coins_3000"));
            Assert.AreEqual(8000, StoreCatalog.CoinsFor("coins_8000"));
            Assert.AreEqual(0, StoreCatalog.CoinsFor("season_pass"));
            Assert.AreEqual(0, StoreCatalog.CoinsFor("no_ads"));
            Assert.AreEqual(0, StoreCatalog.CoinsFor(null));
            Assert.IsTrue(StoreCatalog.IsPermanent("mom.hero.zaid"), "hero products are kept");
            Assert.IsFalse(StoreCatalog.IsConsumable("mom.hero.zaid"));
        }

        [Test] public void Every_Hero_Product_Id_Is_A_Kept_Product()
        {
            HeroCatalog.ResetToBuiltin();
            foreach (var h in HeroCatalog.All)
                if (h.HasPurchase) Assert.IsTrue(StoreCatalog.IsPermanent(h.ProductId), h.ProductId);
        }

        [Test] public void Rewarded_Placements_Are_Fixed_And_Unknown_Ones_Are_Refused()
        {
            foreach (var p in new[] { "hero_unlock", "revive", "double_coins", "daily_gift", "wheel", "chest" }) Assert.IsTrue(RewardPlacements.IsKnown(p), p);
            var desk = new RewardDesk();
            Assert.IsFalse(desk.Begin("free_money", out var err));
            Assert.AreEqual("unknown_placement", err);
            Assert.IsNull(desk.Busy);
        }

        [Test] public void One_Ad_At_A_Time_And_Each_Answer_Counts_Once()
        {
            var desk = new RewardDesk();
            Assert.IsTrue(desk.Begin("revive", out _));
            Assert.IsFalse(desk.Begin("chest", out var err), "a second ad waits for the first");
            Assert.AreEqual("busy", err);
            Assert.IsFalse(desk.Finish("chest", true), "an answer for another placement never pays this one");
            Assert.IsTrue(desk.Finish("revive", true));
            Assert.IsFalse(desk.Finish("revive", true), "a repeated SDK callback is ignored");
            Assert.AreEqual(1, desk.Earned("revive"));
            Assert.IsTrue(desk.Begin("revive", out _));
            Assert.IsTrue(desk.Finish("revive", false), "closed early");
            Assert.AreEqual(1, desk.Earned("revive"), "closing early earns nothing");
            Assert.AreEqual(2, desk.Started);
        }

        [Test] public void A_Stuck_Ad_Can_Be_Cancelled_And_A_Late_Answer_Then_Pays_Nothing()
        {
            var desk = new RewardDesk();
            desk.Begin("wheel", out _);
            Assert.IsTrue(desk.Cancel());
            Assert.IsFalse(desk.Finish("wheel", true));
            Assert.AreEqual(0, desk.Earned("wheel"));
            Assert.IsFalse(desk.Cancel());
        }

        [Test] public void Reward_Messages_From_Java_Parse()
        {
            Assert.IsTrue(MonetizeWire.TryParseReward("hero_unlock|1|", out var p, out var e, out var r));
            Assert.AreEqual("hero_unlock", p); Assert.IsTrue(e); Assert.AreEqual("", r);
            Assert.IsTrue(MonetizeWire.TryParseReward("revive|0|closed", out p, out e, out r));
            Assert.AreEqual("revive", p); Assert.IsFalse(e); Assert.AreEqual("closed", r);
            Assert.IsFalse(MonetizeWire.TryParseReward("", out _, out _, out _));
            Assert.IsFalse(MonetizeWire.TryParseReward("|1|", out _, out _, out _));
            Assert.IsFalse(MonetizeWire.TryParseReward("revive", out _, out _, out _));
        }

        [Test] public void Purchase_Messages_From_Java_Parse()
        {
            Assert.IsTrue(MonetizeWire.TryParsePurchase("coins_1000|1|new|tok.en-1", out var sku, out var ok, out var kind, out var token));
            Assert.AreEqual("coins_1000", sku); Assert.IsTrue(ok); Assert.AreEqual("new", kind); Assert.AreEqual("tok.en-1", token);
            Assert.IsTrue(MonetizeWire.TryParsePurchase("no_ads|1|restored|abc", out sku, out ok, out kind, out _));
            Assert.AreEqual("restored", kind);
            Assert.IsTrue(MonetizeWire.TryParsePurchase("coins_3000|0|cancel", out sku, out ok, out kind, out token));
            Assert.IsFalse(ok); Assert.AreEqual("cancel", kind); Assert.AreEqual("", token);
            Assert.IsFalse(MonetizeWire.TryParsePurchase("|0|error", out _, out _, out _, out _), "no product id: the caller answers every open purchase");
        }

        [Test] public void Prices_Keep_Currency_Text_As_Play_Gives_It()
        {
            var d = MonetizeWire.ParsePrices("no_ads=US$1.99\ncoins_1000=1,99 €\ncoins_3000=JOD 0.700\nbad line\n=x\nseason_pass=\n");
            Assert.AreEqual("US$1.99", d["no_ads"]);
            Assert.AreEqual("1,99 €", d["coins_1000"]);
            Assert.AreEqual("JOD 0.700", d["coins_3000"]);
            Assert.IsFalse(d.ContainsKey("season_pass"), "an empty price means unknown");
            Assert.AreEqual(3, d.Count);
            Assert.AreEqual(0, MonetizeWire.ParsePrices(null).Count);
        }

        [Test] public void Csv_Skips_Empty_Ids()
        {
            Assert.AreEqual("no_ads,mom.hero.zaid", MonetizeWire.Csv(new[] { "no_ads", "", null, "mom.hero.zaid" }));
            Assert.AreEqual("", MonetizeWire.Csv(new string[0]));
        }

        [Test] public void Grants_Survive_A_Restart_And_Are_Delivered_Once_In_Order()
        {
            var q = new GrantQueue();
            q.Add("coins_1000"); q.Add("season_pass"); q.Add(""); q.Add("a,b");
            Assert.AreEqual(2, q.Count, "empty and comma ids are refused");
            var saved = q.Serialize();
            Assert.AreEqual("coins_1000,season_pass", saved);

            var after = GrantQueue.Parse(saved);
            var got = new List<string>();
            Assert.AreEqual(0, after.Drain(null), "nothing is delivered until the game wires its handler");
            Assert.AreEqual(2, after.Count);
            Assert.AreEqual(2, after.Drain(got.Add));
            CollectionAssert.AreEqual(new[] { "coins_1000", "season_pass" }, got);
            Assert.AreEqual(0, after.Count);
            Assert.AreEqual(0, after.Drain(got.Add), "each grant once");
            Assert.AreEqual("", after.Serialize());
            Assert.AreEqual(0, GrantQueue.Parse(null).Count);
        }

        [Test] public void A_Failing_Handler_Keeps_The_Grant_Queued()
        {
            var q = GrantQueue.Parse("coins_8000,coins_1000");
            int calls = 0;
            Assert.Throws<System.InvalidOperationException>(() => q.Drain(id => { calls++; throw new System.InvalidOperationException(id); }));
            Assert.AreEqual(1, calls);
            Assert.AreEqual(2, q.Count, "the coins are not lost when crediting fails");
            int coins = 0;
            q.Drain(id => coins += StoreCatalog.CoinsFor(id));
            Assert.AreEqual(9000, coins);
        }
    }
}
