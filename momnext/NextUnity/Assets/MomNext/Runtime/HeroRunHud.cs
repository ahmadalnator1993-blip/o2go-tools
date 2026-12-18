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
        Button _chat; Text _chatText; Image _chatFill; bool _chatWasFull;
        public System.Action OnExcuse, OnChat;

        public static HeroRunHud Create(Transform safe)
        {
            var root = UiKit.Rect("HeroRunHud", safe, Vector2.zero, Vector2.one);
            var h = root.gameObject.AddComponent<HeroRunHud>();
            h._excuse = UiKit.Btn(root, "Excuse", new Vector2(.03f, .165f), new Vector2(.33f, .235f), UiKit.Orange, 34);
            UiKit.Icon(h._excuse.transform, "Icon", "chat", new Vector2(.03f, .16f), new Vector2(.25f, .94f));
            h._excuse.GetComponentInChildren<Text>().rectTransform.anchorMin = new Vector2(.24f, .14f);
            h._excuseText = h._excuse.GetComponentInChildren<Text>();
            h._excuse.onClick.AddListener(() => h.OnExcuse?.Invoke());
            // the coin meter: forty coins fill it, a tap calls Um Mohammad, who stops Mom for a chat
            h._chat = UiKit.Btn(root, "Chat", new Vector2(.67f, .245f), new Vector2(.97f, .315f), UiKit.Sky, 28);
            h._chatText = h._chat.GetComponentInChildren<Text>();
            UiKit.Icon(h._chat.transform, "Icon", "chat", new Vector2(.03f, .2f), new Vector2(.22f, .94f));
            h._chatText.rectTransform.anchorMin = new Vector2(.22f, .28f);
            h._chatFill = UiKit.Meter(h._chat.transform, "Fill", new Vector2(.06f, .07f), new Vector2(.94f, .24f), new Color(1f, .83f, .25f));
            h._chat.onClick.AddListener(() => h.OnChat?.Invoke());
            h._djRoot = UiKit.Rect("DoubleJump", root, new Vector2(.7f, .17f), new Vector2(.97f, .21f)).gameObject;
            h._dj = UiKit.Meter(h._djRoot.transform, "Bar", new Vector2(0, 0), new Vector2(1, .35f), new Color(.95f, .5f, .62f));
            h._djText = UiKit.Txt(h._djRoot.transform, "Text", new Vector2(0, .4f), new Vector2(1, 1.2f), 26, TextAnchor.MiddleCenter);
            h._rideRoot = UiKit.Rect("Ride", root, new Vector2(.25f, .752f), new Vector2(.75f, .792f)).gameObject;   // under the gap and anger meters
            h._ride = UiKit.Meter(h._rideRoot.transform, "Bar", new Vector2(0, 0), new Vector2(1, .4f), new Color(.13f, .83f, .93f));
            h._rideText = UiKit.Txt(h._rideRoot.transform, "Text", new Vector2(0, .45f), new Vector2(1, 1.25f), 28, TextAnchor.MiddleCenter);
            h._shield = UiKit.Txt(root, "Shield", new Vector2(.03f, .24f), new Vector2(.33f, .275f), 32, TextAnchor.MiddleCenter, new Color(.6f, .9f, 1f));
            h.Hide();
            return h;
        }

        public void Hide()
        {
            _excuse.gameObject.SetActive(false); _chat.gameObject.SetActive(false); _chatWasFull = false; _djRoot.SetActive(false); _rideRoot.SetActive(false); _shield.gameObject.SetActive(false);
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
            bool chat = excuses && !e.Finished;
            _chat.gameObject.SetActive(chat);
            if (chat)
            {
                bool full = e.CanChat;
                _chat.interactable = full;
                UiKit.SetMeter(_chatFill, Mathf.Clamp01(e.Meter / (float)EndlessDirector.MeterFull));
                ArabicLabel.Set(_chatText, full ? UiText.Get("meter_chat", lang) : e.Meter + "/" + EndlessDirector.MeterFull);
                if (full && !_chatWasFull) UiTween.Pop(_chat.transform, 0, .5f);
                _chatWasFull = full;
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
