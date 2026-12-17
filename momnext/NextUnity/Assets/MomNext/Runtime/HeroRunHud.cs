using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// What a hero adds to the run screen: the Excuse button ("I was coming, Mom!"; one per run, two for Mira), Tala's
    /// double-jump meter, the ride's time left, and Omar's shield count. Only shown in runs where the hero's ability is on.
    public sealed class HeroRunHud : MonoBehaviour
    {
        Button _excuse; Text _excuseText; Image _dj, _ride; Text _djText, _rideText, _shield;
        GameObject _djRoot, _rideRoot;
        public System.Action OnExcuse;

        public static HeroRunHud Create(Transform safe)
        {
            var root = UiKit.Rect("HeroRunHud", safe, Vector2.zero, Vector2.one);
            var h = root.gameObject.AddComponent<HeroRunHud>();
            h._excuse = UiKit.Btn(root, "Excuse", new Vector2(.03f, .17f), new Vector2(.3f, .225f), new Color(1f, .85f, .4f, .92f), 34);
            h._excuseText = h._excuse.GetComponentInChildren<Text>();
            h._excuse.onClick.AddListener(() => h.OnExcuse?.Invoke());
            h._djRoot = UiKit.Rect("DoubleJump", root, new Vector2(.7f, .17f), new Vector2(.97f, .21f)).gameObject;
            h._dj = UiKit.Meter(h._djRoot.transform, "Bar", new Vector2(0, 0), new Vector2(1, .35f), new Color(.95f, .5f, .62f));
            h._djText = UiKit.Txt(h._djRoot.transform, "Text", new Vector2(0, .4f), new Vector2(1, 1.2f), 26, TextAnchor.MiddleCenter);
            h._rideRoot = UiKit.Rect("Ride", root, new Vector2(.25f, .82f), new Vector2(.75f, .86f)).gameObject;
            h._ride = UiKit.Meter(h._rideRoot.transform, "Bar", new Vector2(0, 0), new Vector2(1, .4f), new Color(.13f, .83f, .93f));
            h._rideText = UiKit.Txt(h._rideRoot.transform, "Text", new Vector2(0, .45f), new Vector2(1, 1.25f), 28, TextAnchor.MiddleCenter);
            h._shield = UiKit.Txt(root, "Shield", new Vector2(.03f, .23f), new Vector2(.3f, .26f), 28, TextAnchor.MiddleCenter, new Color(.6f, .9f, 1f));
            h.Hide();
            return h;
        }

        public void Hide()
        {
            _excuse.gameObject.SetActive(false); _djRoot.SetActive(false); _rideRoot.SetActive(false); _shield.gameObject.SetActive(false);
        }

        public void Tick(EndlessDirector e, Lang lang, bool excuses, bool heroRun)
        {
            if (e == null) { Hide(); return; }
            bool canEx = excuses && !e.Finished && (e.Excuses > 0 || e.ExcuseLeft > 0);
            _excuse.gameObject.SetActive(canEx);
            if (canEx)
            {
                _excuse.interactable = e.CanExcuse;
                ArabicLabel.Set(_excuseText, UiText.Get("excuse", lang) + " ×" + e.Excuses);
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
