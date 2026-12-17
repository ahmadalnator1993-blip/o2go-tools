using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    public class RoomTests
    {
        [Test] public void Upgrades_Cost_Coins_Once_And_Persist()
        {
            var w = new EndlessProgress { BankedCoins = 300 };
            var r = new Room();
            Assert.IsFalse(r.Buy("starlamp", w), "too dear"); Assert.AreEqual(300, w.BankedCoins);
            Assert.IsTrue(r.Buy("blanket", w)); Assert.AreEqual(180, w.BankedCoins);
            Assert.IsFalse(r.Buy("blanket", w), "never twice"); Assert.AreEqual(180, w.BankedCoins);
            Assert.IsFalse(r.Buy("throne", w), "unknown item");
            var back = Room.Parse(r.Serialize());
            Assert.IsTrue(back.Owned.Contains("blanket")); Assert.AreEqual(1, back.Owned.Count);
            Assert.AreEqual(0, Room.Parse("r9;blanket,jetpack").Owned.Count - 1, "unknown ids from a newer save are dropped");
            Assert.AreEqual(180, EndlessProgress.Parse(w.Serialize()).BankedCoins, "spent coins stay spent");
            foreach (var it in Room.Shop) Assert.AreNotEqual("room_" + it.Id, UiText.Get("room_" + it.Id, Lang.En));
        }

        [Test] public void Trophies_And_Cat_Follow_Progress()
        {
            var p = new EndlessProgress();
            Assert.AreEqual(0, Room.Trophies(p)); Assert.IsFalse(Room.HasCat(p));
            p.Record(1600, 0); Assert.AreEqual(2, Room.Trophies(p));
            for (int i = 0; i < 9; i++) p.Record(10, 0);
            Assert.IsTrue(Room.HasCat(p));
        }
    }
}
