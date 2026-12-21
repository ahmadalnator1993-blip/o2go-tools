using System;
using System.Collections;
using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The hidden object (kept across scenes) that receives the Java plugin's UnitySendMessage answers for Monetize, runs
    /// callbacks on the next frame, and in the Editor / Linux capture player shows the fake test ad.
    public sealed class MonetizeHost : MonoBehaviour
    {
        public const string ObjectName = "MomMonetize";
        public const string JavaClass = "com.techevo.momnext.MomMonetize";
        const float FakeAdSeconds = 5f;

        readonly List<Action> _later = new List<Action>();
        bool _paused;
        float _pausedAt = -1;
        GameObject _fakeSlots; RectTransform _fakeBanner, _fakeNative;
        GameObject _fake; Coroutine _fakeRun; string _fakePlacement;

        /// Runs a on the next frame (callers' done callbacks are never called inside their own call).
        public void Later(Action a) { if (a != null) _later.Add(a); }

        void Update()
        {
            if (_later.Count > 0)
            {
                var run = _later.ToArray(); _later.Clear();
                foreach (var a in run) { try { a(); } catch (Exception e) { Debug.LogException(e); } }
            }
            Monetize.CheckStuck(_paused);
        }

        void OnApplicationPause(bool paused)
        {
            _paused = paused;
            if (paused) _pausedAt = Time.realtimeSinceStartup;
            else if (_pausedAt >= 0)
            {
                // a full-screen ad pauses the game too: TryAppOpen refuses while one is open or just closed (Java side)
                double away = Time.realtimeSinceStartup - _pausedAt; _pausedAt = -1;
                Later(() => Monetize.TryAppOpen(false, away));
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!paused) Monetize.Java("resume");   // finishes purchases that cleared while the game was away (pending payments)
#elif UNITY_IOS && !UNITY_EDITOR
            if (!paused) MonetizeIos.Resume();
#endif
        }

        // ---- UnitySendMessage targets (names are part of the contract with MomMonetize.java) ----
        void OnAdState(string s) => Monetize.AdState(s);
        void OnPrivacy(string s) => Monetize.PrivacyState(s);
        void OnStoreState(string s) => Monetize.StoreState(s);
        void OnPrices(string s) => Monetize.Prices(s);
        void OnPurchase(string s) => Monetize.PurchaseAnswer(s);
        void OnRestoreDone(string s) => Monetize.RestoreAnswer(s);
        void OnInterstitial(string s) => Monetize.InterstitialAnswer(s);
        void OnBanner(string s) => Monetize.BannerState(s);
        void OnAppOpen(string s) => Monetize.AppOpenAnswer(s);
        void OnRiState(string s) => Monetize.RiState(s);
        void OnRewardInter(string s) => Monetize.RewardInterAnswer(s);
        void OnNativeState(string s) => Monetize.NativeState(s);
        void OnReward(string s)
        {
            if (MonetizeWire.TryParseReward(s, out var placement, out var earned, out var reason)) Monetize.RewardAnswer(placement, earned, reason);
        }

        // ---- fake test ad (Editor and desktop players only; Android shows Google's ads) ----
        public void ShowFakeAd(string placement)
        {
            if (_fakeRun != null) return;
            _fakePlacement = placement;
            if (_fake == null) BuildFake();
            var lang = CurrentLang();
            ArabicLabel.Set(_fake.transform.Find("Panel/Banner").GetComponent<Text>(), UiText.Get("test_ad", lang));
            UiKit.Label(_fake.transform.Find("Panel/Close").GetComponent<Button>(), UiText.Get("test_ad_close", lang));
            _fake.SetActive(true);
            _fakeRun = StartCoroutine(FakeAd());
        }

        IEnumerator FakeAd()
        {
            var text = _fake.transform.Find("Panel/Text").GetComponent<Text>();
            for (int s = Mathf.RoundToInt(FakeAdSeconds); s > 0; s--) { text.text = s.ToString(); yield return new WaitForSecondsRealtime(1f); }
            EndFakeAd(true);
        }

        void EndFakeAd(bool completed)
        {
            if (_fakeRun != null) { StopCoroutine(_fakeRun); _fakeRun = null; }
            if (_fake) _fake.SetActive(false);
            var p = _fakePlacement; _fakePlacement = null;
            if (p != null) Monetize.RewardAnswer(p, completed, completed ? "" : "closed");
        }

        void BuildFake()
        {
            _fake = new GameObject("FakeAdCanvas");
            _fake.transform.SetParent(transform, false);
            var canvas = _fake.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32000;
            var scaler = _fake.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1080, 1920); scaler.matchWidthOrHeight = .5f;
            _fake.AddComponent<GraphicRaycaster>();
            var panel = UiKit.Img(_fake.transform, "Panel", Vector2.zero, Vector2.one, new Color(.05f, .05f, .08f, .96f), true);
            panel.sprite = null; panel.type = Image.Type.Simple;   // full-screen, square corners
            UiKit.Txt(panel.transform, "Banner", new Vector2(.05f, .8f), new Vector2(.95f, .9f), 40, TextAnchor.MiddleCenter, new Color(1, .85f, .3f));
            UiKit.Txt(panel.transform, "Text", new Vector2(.05f, .4f), new Vector2(.95f, .75f), 60, TextAnchor.MiddleCenter);
            var close = UiKit.Btn(panel.transform, "Close", new Vector2(.2f, .15f), new Vector2(.8f, .22f), new Color(.95f, .95f, .95f), 36);
            close.onClick.AddListener(() => EndFakeAd(false));
            _fake.SetActive(false);
        }

        // ---- fake banner and native card (Editor and desktop players), so captures show where the real ones go ----
        RectTransform FakeSlot(string name, ref RectTransform slot, string text)
        {
            if (_fakeSlots == null)
            {
                _fakeSlots = new GameObject("FakeAdSlots");
                _fakeSlots.transform.SetParent(transform, false);
                var c = _fakeSlots.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 31000;
            }
            if (slot == null)
            {
                var img = UiKit.Img(_fakeSlots.transform, name, Vector2.zero, Vector2.zero, new Color(1, 1, 1, .94f), false);
                img.sprite = null; img.type = Image.Type.Simple;
                slot = img.rectTransform; slot.pivot = Vector2.zero;
                var t = UiKit.Txt(slot, "Text", new Vector2(.03f, .05f), new Vector2(.97f, .95f), 26, TextAnchor.MiddleCenter, new Color(.3f, .25f, .4f));
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 10; t.resizeTextMaxSize = 30;
            }
            slot.GetComponentInChildren<Text>().text = text;
            return slot;
        }

        /// A grey box the size of the banner at the bottom of the safe area (0: none).
        public void FakeBanner(int heightPx)
        {
            if (heightPx <= 0) { if (_fakeBanner) _fakeBanner.gameObject.SetActive(false); return; }
            var r = FakeSlot("FakeBanner", ref _fakeBanner, "Test banner (Google ad on Android)");
            r.gameObject.SetActive(true);
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.anchoredPosition = new Vector2(0, Screen.safeArea.yMin); r.sizeDelta = new Vector2(Screen.width, heightPx);
        }

        /// A white card where the native ad goes (rect from the top-left in pixels; label null: none).
        public void FakeNative(RectInt topLeft, string label)
        {
            if (label == null || topLeft.width <= 0) { if (_fakeNative) _fakeNative.gameObject.SetActive(false); return; }
            var r = FakeSlot("FakeNative", ref _fakeNative, label + "  ·  Test native ad (Google ad on Android)");
            r.gameObject.SetActive(true);
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.anchoredPosition = new Vector2(topLeft.x, Screen.height - topLeft.y - topLeft.height); r.sizeDelta = new Vector2(topLeft.width, topLeft.height);
        }

        static Lang CurrentLang()
        {
            int li = PlayerPrefs.GetInt("momnext_lang", 0);   // HaraGame's language key
            return li >= 0 && li < UiText.AllLangs.Length ? (Lang)li : Lang.Ar;
        }
    }
}
