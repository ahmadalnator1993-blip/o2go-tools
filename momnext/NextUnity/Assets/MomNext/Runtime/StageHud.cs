using System;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The stage's own HUD over the run (HaraGame.Campaign.cs): the road to the finish line with the kid on it, the metres
    /// left, the coin goal (green with a tick once it's met) and the garage ride button, once per run. In an endless run
    /// only the ride button shows.
    public sealed class StageHud : MonoBehaviour
    {
        public Action OnRide;
        public bool Shown => _root && _root.gameObject.activeSelf;

        RectTransform _root, _road, _kid, _rideBox;
        Image _fill, _rideRing, _coinBg; Text _left, _coins; Button _ride; Image _rideIcon, _check, _adBadge;
        int _goal; bool _goalMet, _stage; Lang _lang; RideKind _rideKind;
        Text _rideTag; CanvasGroup _rideTagFade; float _rideTagFrom;

        public static StageHud Create(RectTransform safe)
        {
            var h = new GameObject("StageHud", typeof(RectTransform)).AddComponent<StageHud>();
            h._root = (RectTransform)h.transform; h._root.SetParent(safe, false);
            h._root.anchorMin = Vector2.zero; h._root.anchorMax = Vector2.one; h._root.offsetMin = h._root.offsetMax = Vector2.zero;
            h.Build();
            h._root.gameObject.SetActive(false);
            return h;
        }

        void Build()
        {
            // the road: a meter with a flag at its end and the kid's head riding the fill
            _road = UiKit.Rect("Road", _root, new Vector2(.1f, .765f), new Vector2(.86f, .795f));
            _fill = UiKit.Meter(_road, "Bar", Vector2.zero, Vector2.one, UiKit.Leaf);
            var flag = UiKit.Icon(_road, "Flag", "flag", new Vector2(.97f, -.7f), new Vector2(1.13f, 1.7f));
            flag.gameObject.AddComponent<UiPulse>().Amount = .06f;
            _kid = UiKit.Rect("Kid", _road, new Vector2(0, -.9f), new Vector2(0, 1.9f));
            _kid.sizeDelta = new Vector2(72, 0);
            var kb = _kid.gameObject.AddComponent<Image>(); kb.sprite = UiKit.Spr("ui_circle_btn"); kb.color = UiKit.Sun; kb.preserveAspect = true; kb.raycastTarget = false;
            UiKit.Icon(_kid, "Face", "hero", new Vector2(.16f, .16f), new Vector2(.84f, .84f));
            _left = UiKit.Txt(_root, "Left", new Vector2(.1f, .725f), new Vector2(.5f, .762f), 30, TextAnchor.MiddleLeft, Color.white);
            _left.font = UiKit.Heavy;

            // the coin goal
            var cg = UiKit.Rect("CoinGoal", _root, new Vector2(.6f, .722f), new Vector2(.9f, .764f));
            _coinBg = cg.gameObject.AddComponent<Image>(); _coinBg.sprite = UiKit.Spr("ui_pill"); _coinBg.type = Image.Type.Sliced; _coinBg.pixelsPerUnitMultiplier = 1.6f;
            _coinBg.color = new Color(.2f, .14f, .32f, .88f); _coinBg.raycastTarget = false;
            UiKit.Icon(cg, "Coin", "coin", new Vector2(-.06f, -.1f), new Vector2(.26f, 1.1f));
            _coins = UiKit.Txt(cg, "N", new Vector2(.24f, .05f), new Vector2(.8f, .95f), 32, TextAnchor.MiddleCenter, Color.white); _coins.font = UiKit.Heavy;
            _check = UiKit.Icon(cg, "Check", "check", new Vector2(.76f, .08f), new Vector2(1f, .92f));

            // the ride button: in the hero dock's second slot on the right edge (round v4: small, one style with the others),
            // the vehicle on it, a ring that empties while riding and its name beside it for a moment
            _rideBox = UiKit.Rect("RideBox", _root, HeroRunHud.DockMin(HeroRunHud.SlotRide), HeroRunHud.DockMax(HeroRunHud.SlotRide));
            _ride = UiKit.IconBtn(_rideBox, "Ride", "scooter", Vector2.zero, Vector2.one, HeroRunHud.Face);
            _ride.onClick.AddListener(() => OnRide?.Invoke());
            _rideIcon = _ride.transform.Find("Icon").GetComponent<Image>(); _rideIcon.color = UiKit.Sun;
            var tagRoot = UiKit.Rect("TagRoot", _rideBox, new Vector2(-2.3f, .2f), new Vector2(-.04f, .8f));
            _rideTagFade = tagRoot.gameObject.AddComponent<CanvasGroup>(); _rideTagFade.blocksRaycasts = false; _rideTagFade.interactable = false;
            _rideTag = UiKit.Txt(tagRoot, "Tag", Vector2.zero, Vector2.one, 28, TextAnchor.MiddleRight, Color.white); _rideTag.font = UiKit.Heavy; UiKit.Outlined(_rideTag, 2.5f);
            var ring = UiKit.Rect("Ring", _ride.transform, new Vector2(-.06f, -.06f), new Vector2(1.06f, 1.06f)).gameObject.AddComponent<Image>();
            ring.sprite = UiKit.Spr("ui_circle"); ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = 2;
            ring.color = new Color(UiKit.Sun.r, UiKit.Sun.g, UiKit.Sun.b, .85f); ring.raycastTarget = false; ring.preserveAspect = true; ring.fillAmount = 0;
            ring.transform.SetAsFirstSibling();
            _rideRing = ring;
            // round v4: the skateboard after its free first ride needs a rewarded ad; a little TV on the button says so
            _adBadge = UiKit.Icon(_ride.transform, "AdBadge", "tv", new Vector2(.58f, .58f), new Vector2(1.04f, 1.04f));
            _adBadge.raycastTarget = false; _adBadge.enabled = false;
            _rideBox.gameObject.AddComponent<UiPulse>().Amount = .03f;
        }

        public void Begin(EndlessDirector e, StageDef def, bool hard, Lang lang, RideKind ride)
        {
            _lang = lang; _stage = def != null; _goal = def != null ? def.CoinGoal : 0; _goalMet = false; _rideKind = ride;
            _root.gameObject.SetActive(true);
            _road.gameObject.SetActive(_stage); _left.gameObject.SetActive(_stage); _coinBg.gameObject.SetActive(_stage);
            if (_stage)
            {
                _fill.color = hard ? new Color(1f, .42f, .3f) : UiKit.Leaf;
                bool rtl = UiText.RightToLeft(lang);
                _road.localScale = new Vector3(rtl ? -1 : 1, 1, 1);   // Arabic: the road runs from right to left
                _left.alignment = rtl ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                UiKit.At(_left, new Vector2(.1f, .725f), new Vector2(.5f, .762f), rtl);
                UiKit.At(_coinBg, new Vector2(.6f, .722f), new Vector2(.9f, .764f), rtl);
                _check.enabled = false;
            }
            bool rideOk = ride != RideKind.None && e != null && e.RidesOn;
            _rideBox.gameObject.SetActive(rideOk);
            if (rideOk)
            {
                _rideIcon.sprite = UiKit.IconSprite(ride == RideKind.Cart ? "cart" : ride == RideKind.Roller ? "shoe" : "scooter");
                var cap = UiKit.Caption(_ride); if (cap) ArabicLabel.Set(cap, UiText.Get("ride_" + ride, lang));
                if (_rideTag) ArabicLabel.Set(_rideTag, UiText.Get("ride_" + ride, lang));
                _rideTagFrom = Time.unscaledTime; _rideBox.localScale = Vector3.one;
                _ride.interactable = true; _rideRing.fillAmount = 0;
                _adBadge.enabled = HaraGame.SkateNeedsAd(ride);
            }
            Tick(e, 0, true);
        }

        public void Tick(EndlessDirector e, float dt, bool live)
        {
            if (e == null) return;
            if (_stage)
            {
                float k = e.FinishFraction;
                UiKit.SetMeter(_fill, k);
                _kid.anchorMin = new Vector2(Mathf.Clamp01(k), -.9f); _kid.anchorMax = new Vector2(Mathf.Clamp01(k), 1.9f);
                _kid.localScale = new Vector3(_road.localScale.x, 1, 1);   // the face stays the right way round
                ArabicLabel.Set(_left, UiText.Format("c_to_finish", _lang, Mathf.CeilToInt(e.FinishLeft)));
                _coins.text = Mathf.Min(e.Coins, 999) + "/" + _goal;
                bool met = e.Coins >= _goal;
                if (met && !_goalMet)
                {
                    _goalMet = true; _check.enabled = true; _coinBg.color = new Color(.2f, .62f, .3f, .95f);
                    UiTween.Pop(_coinBg.transform, 0, .7f);
                }
            }
            if (_rideBox.gameObject.activeSelf)
            {
                if (_rideTagFade) { float t = Time.unscaledTime - _rideTagFrom; _rideTagFade.alpha = t < HeroRunHud.TagSeconds ? 1f : Mathf.Clamp01(1f - (t - HeroRunHud.TagSeconds) / .6f); }
                bool riding = e.GarageRide && e.Ride != RideKind.None;
                _rideRing.fillAmount = riding ? e.RideFraction : 0;
                if (e.GarageRideUsed && !riding)
                {   // spent: shrink away
                    _ride.interactable = false;
                    if (_rideBox.localScale.x > .02f) _rideBox.localScale = Vector3.one * Mathf.MoveTowards(_rideBox.localScale.x, 0, dt * 4);
                    else _rideBox.gameObject.SetActive(false);
                }
                else _ride.interactable = live && !e.GarageRideUsed && e.Ride == RideKind.None;
            }
        }

        public void Finished()
        {
            if (_rideBox) _rideBox.gameObject.SetActive(false);
            if (_stage) { UiKit.SetMeter(_fill, 1); UiTween.Pop(_road, 0, .85f); }
        }

        public void Hide() { if (_root) _root.gameObject.SetActive(false); }
    }
}
