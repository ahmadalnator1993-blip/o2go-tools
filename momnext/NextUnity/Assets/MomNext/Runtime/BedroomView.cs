using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The kid's bedroom off the menu: three upgrades bought with run coins, distance trophies on the shelf, the cat after
    /// ten runs (Core/Room.cs). The room is built by the scene builder well away from the street; the menu camera flies to it.
    public sealed class BedroomView : MonoBehaviour
    {
        public const string Key = "momnext_room_v1";
        public Transform CamPose;
        public GameObject BlanketPlain, Blanket, Poster, StarLamp, Cat;
        public GameObject[] Trophies;
        public GameObject Panel;
        public Button[] Buy;           // same order as Room.Shop
        public Button Back;
        public Text Coins, Info;

        public Room State { get; private set; }
        EndlessProgress _wallet; System.Action<EndlessProgress> _save; Lang _lang;
        public bool Open { get; private set; }

        public void Init(EndlessProgress wallet, System.Action<EndlessProgress> save)
        {
            _wallet = wallet; _save = save;
            State = Room.Parse(PlayerPrefs.GetString(Key, ""));
            for (int i = 0; i < Buy.Length && i < Room.Shop.Length; i++) { var id = Room.Shop[i].Id; Buy[i].onClick.AddListener(() => Purchase(id)); }
            Panel.SetActive(false);
            Refresh();
        }

        public void Show(bool open, Lang lang) { Open = open; _lang = lang; Panel.SetActive(open); Refresh(); }

        void Purchase(string id)
        {
            if (!State.Buy(id, _wallet)) { if (!State.Owned.Contains(id)) ArabicLabel.Set(Info, UiText.Get("room_need", _lang)); return; }
            PlayerPrefs.SetString(Key, State.Serialize()); _save(_wallet);
            Refresh();
        }

        void Refresh()
        {
            if (State == null) return;
            BlanketPlain.SetActive(!State.Owned.Contains("blanket")); Blanket.SetActive(State.Owned.Contains("blanket"));
            Poster.SetActive(State.Owned.Contains("poster")); StarLamp.SetActive(State.Owned.Contains("starlamp"));
            int t = Room.Trophies(_wallet); for (int i = 0; i < Trophies.Length; i++) Trophies[i].SetActive(i < t);
            bool cat = Room.HasCat(_wallet); if (Cat) Cat.SetActive(cat);
            if (!Open) return;
            ArabicLabel.Set(Coins, UiText.Format("room_coins", _lang, _wallet.BankedCoins));
            ArabicLabel.Set(Info, string.Format(UiText.Get("room_trophies", _lang), t, UiText.Get(cat ? "room_cat_yes" : "room_cat_no", _lang)));
            for (int i = 0; i < Buy.Length && i < Room.Shop.Length; i++)
            {
                var it = Room.Shop[i]; var name = UiText.Get("room_" + it.Id, _lang);
                var label = State.Owned.Contains(it.Id) ? UiText.Format("room_owned", _lang, name) : string.Format(UiText.Get("room_buy", _lang), name, it.Price);
                var txt = Buy[i].GetComponentInChildren<Text>(true); var st = txt.GetComponent<ArabicStatic>(); if (st) st.Logical = label; ArabicLabel.Set(txt, label);
                Buy[i].interactable = !State.Owned.Contains(it.Id);
            }
            var bt = Back.GetComponentInChildren<Text>(true); var bst = bt.GetComponent<ArabicStatic>(); var back = UiText.Get("room_back", _lang); if (bst) bst.Logical = back; ArabicLabel.Set(bt, back);
        }
    }
}
