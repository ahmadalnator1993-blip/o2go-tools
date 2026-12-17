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
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!paused) Monetize.Java("resume");   // finishes purchases that cleared while the game was away (pending payments)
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

        static Lang CurrentLang()
        {
            int li = PlayerPrefs.GetInt("momnext_lang", 0);   // HaraGame's language key
            return li >= 0 && li < UiText.AllLangs.Length ? (Lang)li : Lang.Ar;
        }
    }
}
