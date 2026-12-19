using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// What a hero adds to the run screen, in one tidy dock (round v4, Ahmad: smaller buttons, placed elegantly): small round
    /// buttons of one style stacked on the right edge, above the thumb's swipe area. From the bottom: the hero's button power
    /// (once per run, a ring while it runs), the garage ride (StageHud puts its button in slot 1), the coin meter that calls
    /// Um Mohammad (its ring fills with coins) and the excuse ("I was coming, Mom!", the count on a badge). Each button's name
    /// shows beside it for a moment at the start of the run, then fades. Tala's double-jump meter and Omar's shields sit in
    /// small chips at the foot of the dock. Only shown in runs where the hero's ability is on.
    public sealed class HeroRunHud : MonoBehaviour
    {
        public const int SlotPower = 0, SlotRide = 1, SlotChat = 2, SlotExcuse = 3;
        /// The dock's slots in the safe area: a column on the right edge from 33% to 60% of the height (round v5: smaller, Ahmad
        /// wants the help buttons small and out of the way; each is see-through until it can be used, DockAlpha).
        public static Vector2 DockMin(int slot) => new Vector2(.875f, .33f + slot * .068f);
        public static Vector2 DockMax(int slot) => new Vector2(.985f, .33f + slot * .068f + .056f);
        /// How see-through a dock button is: solid when it can be pressed (or is running), faint otherwise.
        public static float DockAlpha(bool live) => live ? 1f : .4f;
        public static readonly Color Face = new Color(.2f, .15f, .32f, 1f);
        public const float TagSeconds = 3.2f;

        sealed class Dock
        {
            public Button B; public RectTransform Root; public Image Icon, Ring; public GameObject BadgeRoot; public Text Badge, Tag; public CanvasGroup TagFade, Fade;
        }

        Dock _power, _chat, _excuse;
        Image _dj, _ride; Text _djText, _shield, _rideText; GameObject _djRoot, _rideRoot;
        bool _chatWasFull, _powerWasReady; float _tagT; HeroPower _shownPower = (HeroPower)(-1);
        public System.Action OnExcuse, OnChat, OnPower;

        /// One dock button: the round face with its icon, a ring around it (time left or meter), a count badge and a name tag.
        static Dock MakeDock(Transform root, string name, int slot, string icon, Color iconTint)
        {
            var b = UiKit.IconBtn(root, name, icon, DockMin(slot), DockMax(slot), Face);
            var d = new Dock { B = b, Root = (RectTransform)b.transform.parent };
            d.Icon = b.transform.Find("Icon").GetComponent<Image>(); d.Icon.color = iconTint;
            var ring = UiKit.Rect("Ring", b.transform, new Vector2(-.09f, -.09f), new Vector2(1.09f, 1.09f)).gameObject.AddComponent<Image>();
            ring.sprite = UiKit.Spr("ui_circle"); ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = 2;
            ring.color = new Color(iconTint.r, iconTint.g, iconTint.b, .85f); ring.raycastTarget = false; ring.preserveAspect = true; ring.fillAmount = 0;
            ring.transform.SetAsFirstSibling();
            d.Ring = ring;
            var br = UiKit.Rect("Badge", b.transform, new Vector2(.6f, .6f), new Vector2(1.08f, 1.08f));
            var bi = br.gameObject.AddComponent<Image>(); bi.sprite = UiKit.Spr("ui_circle_btn"); bi.color = UiKit.Red; bi.raycastTarget = false; bi.preserveAspect = true;
            d.Badge = UiKit.Txt(br, "N", new Vector2(0, .1f), new Vector2(1, .95f), 30, TextAnchor.MiddleCenter, Color.white); d.Badge.font = UiKit.Heavy;
            d.BadgeRoot = br.gameObject; d.BadgeRoot.SetActive(false);
            var tagRoot = UiKit.Rect("TagRoot", d.Root, new Vector2(-2.3f, .2f), new Vector2(-.04f, .8f));
            d.TagFade = tagRoot.gameObject.AddComponent<CanvasGroup>(); d.TagFade.blocksRaycasts = false; d.TagFade.interactable = false;
            d.Tag = UiKit.Txt(tagRoot, "Tag", Vector2.zero, Vector2.one, 26, TextAnchor.MiddleRight, Color.white); d.Tag.font = UiKit.Heavy; UiKit.Outlined(d.Tag, 2.5f);
            d.Fade = b.gameObject.AddComponent<CanvasGroup>();   // the button only (round v5): its name beside it keeps its own fade
            return d;
        }

        public static HeroRunHud Create(Transform safe)
        {
            var root = UiKit.Rect("HeroRunHud", safe, Vector2.zero, Vector2.one);
            var h = root.gameObject.AddComponent<HeroRunHud>();
            h._power = MakeDock(root, "Power", SlotPower, "star", UiKit.Sun);
            h._power.B.onClick.AddListener(() => h.OnPower?.Invoke());
            h._chat = MakeDock(root, "Chat", SlotChat, "chat", new Color(1f, .83f, .25f));
            h._chat.B.onClick.AddListener(() => h.OnChat?.Invoke());
            h._excuse = MakeDock(root, "Excuse", SlotExcuse, "hand", UiKit.Orange);
            h._excuse.B.onClick.AddListener(() => h.OnExcuse?.Invoke());
            // small chips at the foot of the dock: Tala's double jump and Omar's shields
            h._djRoot = UiKit.Rect("DoubleJump", root, new Vector2(.72f, .27f), new Vector2(.985f, .305f)).gameObject;
            h._dj = UiKit.Meter(h._djRoot.transform, "Bar", new Vector2(0, 0), new Vector2(1, .38f), new Color(.95f, .5f, .62f));
            h._djText = UiKit.Txt(h._djRoot.transform, "Text", new Vector2(0, .4f), new Vector2(1, 1.2f), 24, TextAnchor.MiddleCenter);
            h._shield = UiKit.Txt(root, "Shield", new Vector2(.72f, .235f), new Vector2(.985f, .268f), 28, TextAnchor.MiddleCenter, new Color(.6f, .9f, 1f));
            h._rideRoot = UiKit.Rect("Ride", root, new Vector2(.25f, .752f), new Vector2(.75f, .792f)).gameObject;   // under the gap and anger meters
            h._ride = UiKit.Meter(h._rideRoot.transform, "Bar", new Vector2(0, 0), new Vector2(1, .4f), new Color(.13f, .83f, .93f));
            h._rideText = UiKit.Txt(h._rideRoot.transform, "Text", new Vector2(0, .45f), new Vector2(1, 1.25f), 28, TextAnchor.MiddleCenter);
            h.Hide();
            return h;
        }

        public void Hide()
        {
            _power.Root.gameObject.SetActive(false); _excuse.Root.gameObject.SetActive(false); _chat.Root.gameObject.SetActive(false);
            _chatWasFull = false; _powerWasReady = false; _shownPower = (HeroPower)(-1);
            _djRoot.SetActive(false); _rideRoot.SetActive(false); _shield.gameObject.SetActive(false);
        }

        /// The names beside the buttons show again for a moment (a run started).
        public void ShowTags() => _tagT = 0;

        public void Tick(EndlessDirector e, Lang lang, bool excuses, bool heroRun)
        {
            if (e == null) { Hide(); return; }
            _tagT += Time.unscaledDeltaTime;
            float tag = _tagT < TagSeconds ? 1f : Mathf.Clamp01(1f - (_tagT - TagSeconds) / .6f);
            // the hero's button power
            bool pw = heroRun && e.HeroPowerKind != HeroPower.None && !e.Finished && (!e.HeroPowerUsed || e.HeroPowerLeft > 0);
            _power.Root.gameObject.SetActive(pw);
            if (pw)
            {
                if (_shownPower != e.HeroPowerKind)
                {
                    _shownPower = e.HeroPowerKind;
                    var sp = UiKit.IconSprite(HeroKit.PowerIcon(e.HeroPowerKind));
                    _power.Icon.sprite = sp != null ? sp : UiKit.IconSprite("star");
                    ArabicLabel.Set(_power.Tag, UiText.Get("hr_power_" + e.HeroPowerKind, lang));
                }
                bool ready = e.CanHeroPower;
                _power.B.interactable = ready;
                _power.Ring.fillAmount = e.HeroPowerLeft > 0 ? e.HeroPowerFraction : ready ? 1f : 0f;
                _power.Fade.alpha = DockAlpha(ready || e.HeroPowerLeft > 0);
                if (ready && !_powerWasReady) UiTween.Pop(_power.B.transform, 0, .6f);
                _powerWasReady = ready;
                _power.TagFade.alpha = tag;
            }
            // the excuse, its count on the badge
            bool canEx = excuses && !e.Finished && (e.Excuses > 0 || e.ExcuseLeft > 0);
            _excuse.Root.gameObject.SetActive(canEx);
            if (canEx)
            {
                _excuse.B.interactable = e.CanExcuse;
                _excuse.Fade.alpha = DockAlpha(e.CanExcuse || e.ExcuseLeft > 0);
                _excuse.BadgeRoot.SetActive(e.Excuses > 0); _excuse.Badge.text = e.Excuses.ToString();
                _excuse.Ring.fillAmount = e.ExcuseLeft > 0 ? Mathf.Clamp01(e.ExcuseLeft / EndlessDirector.ExcuseTime) : 0f;
                ArabicLabel.Set(_excuse.Tag, UiText.Get("excuse", lang));
                _excuse.TagFade.alpha = tag;
            }
            // the coin meter: forty coins fill the ring, a tap calls Um Mohammad, who stops Mom for a chat
            bool chat = excuses && !e.Finished;
            _chat.Root.gameObject.SetActive(chat);
            if (chat)
            {
                bool full = e.CanChat;
                _chat.B.interactable = full;
                _chat.Fade.alpha = DockAlpha(full);
                _chat.Ring.fillAmount = Mathf.Clamp01(e.Meter / (float)EndlessDirector.MeterFull);
                ArabicLabel.Set(_chat.Tag, full ? UiText.Get("meter_chat", lang) : e.Meter + "/" + EndlessDirector.MeterFull);
                if (full && !_chatWasFull) UiTween.Pop(_chat.B.transform, 0, .5f);
                _chatWasFull = full;
                _chat.TagFade.alpha = full ? 1f : tag;   // when it is full its name stays, so he sees he can call her
            }
            bool dj = heroRun && e.Mods.DoubleJumpCooldown > 0 && !e.Finished;
            _djRoot.SetActive(dj);
            if (dj)
            {
                float k = e.Runner.DoubleJumpFraction; UiKit.SetMeter(_dj, k);
                ArabicLabel.Set(_djText, k >= 1 ? UiText.Get("double_ready", lang) : UiText.Get("double_jump", lang));
            }
            bool ride = e.Ride != RideKind.None && !e.Finished;
            _rideRoot.SetActive(ride);
            if (ride) { UiKit.SetMeter(_ride, e.RideFraction); ArabicLabel.Set(_rideText, UiText.Format("ride_on", lang, UiText.Get("ride_" + e.Ride, lang))); }
            bool sh = heroRun && e.Mods.Shields > 0 && !e.Finished;
            _shield.gameObject.SetActive(sh);
            if (sh) _shield.text = "O ×" + e.Shields;
        }
    }
}
