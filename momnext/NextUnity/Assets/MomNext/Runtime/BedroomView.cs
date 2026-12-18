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
        public GameObject ConsolePrize,ToyPrize,PetBed;
        public GameObject[] Trophies;
        public GameObject Panel;
        public Button[] Buy;           // same order as Room.Shop
        public Button Back;
        public Text Coins, Info;
        public Text Missions;              // the three goals of the mission book
        public Button OutfitNext, OutfitAct; // cycle the outfits; buy or wear the one shown
        public Transform Kid;              // the kid standing in the room wears what is picked
        public const string MissionKey = "momnext_missions_v1", WardrobeKey = "momnext_wardrobe_v1";
        public MissionBook Book { get; private set; }
        public Wardrobe Clothes { get; private set; }
        public System.Action<Outfit> OnOutfit;
        int _shown;

        public Room State { get; private set; }
        EndlessProgress _wallet; System.Action<EndlessProgress> _save; Lang _lang;
        public bool Open { get; private set; }

        public void Init(EndlessProgress wallet, System.Action<EndlessProgress> save)
        {
            _wallet = wallet; _save = save;
            State = Room.Parse(PlayerPrefs.GetString(Key, ""));
            for (int i = 0; i < Buy.Length && i < Room.Shop.Length; i++) { var id = Room.Shop[i].Id; Buy[i].onClick.AddListener(() => Purchase(id)); }
            Book = MissionBook.Parse(PlayerPrefs.GetString(MissionKey, ""));
            Clothes = Wardrobe.Parse(PlayerPrefs.GetString(WardrobeKey, ""));
            _shown = System.Array.FindIndex(Wardrobe.All, o => o.Id == Clothes.Worn); if (_shown < 0) _shown = 0;
            if (OutfitNext) OutfitNext.onClick.AddListener(() => { _shown = (_shown + 1) % Wardrobe.All.Length; Refresh(); });
            if (OutfitAct) OutfitAct.onClick.AddListener(OutfitAction);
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

        void OutfitAction()
        {
            var o = Wardrobe.All[_shown];
            if (!Clothes.Owned.Contains(o.Id))
            {
                if (!Clothes.Buy(o.Id, _wallet)) { ArabicLabel.Set(Info, UiText.Get("room_need", _lang)); return; }
                _save(_wallet);
            }
            Clothes.Wear(o.Id); PlayerPrefs.SetString(WardrobeKey, Clothes.Serialize()); PlayerPrefs.Save();
            OnOutfit?.Invoke(o);
            Refresh();
        }

        /// After a run: pays the goals that were met and returns them for the result screen.
        public System.Collections.Generic.List<Mission> ApplyRun(RunStats r)
        {
            if (Book == null) return new System.Collections.Generic.List<Mission>();
            var met = Book.Apply(r, _wallet);
            if (met.Count > 0) { PlayerPrefs.SetString(MissionKey, Book.Serialize()); _save(_wallet); }
            return met;
        }

        void Refresh()
        {
            if (State == null) return;
            BlanketPlain.SetActive(!State.Owned.Contains("blanket")); Blanket.SetActive(State.Owned.Contains("blanket"));
            Poster.SetActive(State.Owned.Contains("poster")); StarLamp.SetActive(State.Owned.Contains("starlamp"));
            int t = Room.Trophies(_wallet); for (int i = 0; i < Trophies.Length; i++) Trophies[i].SetActive(i < t);
            if(ConsolePrize)ConsolePrize.SetActive(_wallet.BestDistance>=750);
            if(ToyPrize)ToyPrize.SetActive(_wallet.Runs>=3);
            if(PetBed)PetBed.SetActive(Room.HasCat(_wallet));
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
            if (Missions && Book != null)
            {
                var sb = new System.Text.StringBuilder(UiText.Get("missions_title", _lang));
                for (int s = 0; s < MissionBook.Slots; s++) { var m = Book.Slot(s); sb.Append('\n').Append(string.Format(UiText.Get("mission_line", _lang), UiText.Format(m.Key, _lang, m.Target), m.Reward)); }
                ArabicLabel.Set(Missions, sb.ToString());
            }
            if (OutfitNext && Clothes != null)
            {
                var o = Wardrobe.All[_shown];
                SetLabel(OutfitNext, new string('★',Mathf.Clamp(_shown,1,4))+" "+UiText.Format("outfit_next", _lang, UiText.Get("outfit_" + o.Id, _lang)));
                SetLabel(OutfitAct, Clothes.Worn == o.Id ? UiText.Get("outfit_worn", _lang) : Clothes.Owned.Contains(o.Id) ? UiText.Get("outfit_wear", _lang) : UiText.Format("outfit_buy", _lang, o.Price));
                OutfitAct.interactable = Clothes.Worn != o.Id;
                if (Kid) OutfitPaint.Apply(Kid, o);   // try it on in the room before buying
            }
            var bt = Back.GetComponentInChildren<Text>(true); var bst = bt.GetComponent<ArabicStatic>(); var back = UiText.Get("room_back", _lang); if (bst) bst.Logical = back; ArabicLabel.Set(bt, back);
        }
    
        static void SetLabel(Button b, string label)
        {
            if (b == null) return;
            var t = b.GetComponentInChildren<Text>(true); var st = t.GetComponent<ArabicStatic>(); if (st) st.Logical = label; ArabicLabel.Set(t, label);
        }
    }
}
