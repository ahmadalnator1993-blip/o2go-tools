using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MomNext
{
    public enum UiEase { Linear, OutCubic, InCubic, OutBack, OutElastic, InOutSine }

    /// A tiny tween helper for the menus (no packages): scale, move, fade, rotate, or any float. Runs on unscaled time, so
    /// it keeps working while the game is paused (Time.timeScale = 0). A tween whose target is destroyed simply stops.
    public static class UiTween
    {
        sealed class Tw { public UnityEngine.Object Target; public Action<float> Apply; public float Dur, Delay, T; public UiEase Ease; public Action Done; }
        sealed class Runner : MonoBehaviour
        {
            public readonly List<Tw> List = new List<Tw>();
            void Update()
            {
                float dt = Time.unscaledDeltaTime;
                for (int i = List.Count - 1; i >= 0; i--)
                {
                    if (i >= List.Count) continue;
                    var w = List[i];
                    if (w.Target == null) { List.RemoveAt(i); continue; }
                    if (w.Delay > 0) { w.Delay -= dt; continue; }
                    w.T += dt;
                    float k = w.Dur <= 0 ? 1 : Mathf.Clamp01(w.T / w.Dur);
                    try { w.Apply(Eval(w.Ease, k)); } catch (Exception e) { Debug.LogWarning("[MomNext] tween: " + e.Message); k = 1; }
                    if (k >= 1)
                    {
                        List.Remove(w);
                        try { w.Done?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
                    }
                }
            }
        }
        static Runner _runner;
        static Runner R
        {
            get
            {
                if (_runner == null)
                {
                    var go = new GameObject("UiTween"); go.hideFlags = HideFlags.HideInHierarchy;
                    UnityEngine.Object.DontDestroyOnLoad(go); _runner = go.AddComponent<Runner>();
                }
                return _runner;
            }
        }

        public static float Eval(UiEase e, float k)
        {
            switch (e)
            {
                case UiEase.OutCubic: return 1 - Mathf.Pow(1 - k, 3);
                case UiEase.InCubic: return k * k * k;
                case UiEase.OutBack: { const float c1 = 1.70158f, c3 = c1 + 1; float x = k - 1; return 1 + c3 * x * x * x + c1 * x * x; }
                case UiEase.OutElastic: return k <= 0 ? 0 : k >= 1 ? 1 : Mathf.Pow(2, -10 * k) * Mathf.Sin((k * 10 - .75f) * (2 * Mathf.PI / 3)) + 1;
                case UiEase.InOutSine: return -(Mathf.Cos(Mathf.PI * k) - 1) / 2;
            }
            return k;
        }

        /// Any value from a to b; apply gets the eased value.
        public static void Float(UnityEngine.Object target, float a, float b, float dur, Action<float> apply, UiEase ease = UiEase.OutCubic, float delay = 0, Action done = null)
        {
            if (target == null) return;
            Kill(target);
            R.List.Add(new Tw { Target = target, Apply = k => apply(Mathf.LerpUnclamped(a, b, k)), Dur = dur, Delay = delay, Ease = ease, Done = done });
            apply(a);
        }

        public static void Scale(Transform t, Vector3 from, Vector3 to, float dur, UiEase ease = UiEase.OutBack, float delay = 0, Action done = null)
        {
            if (t == null) return;
            Kill(t);
            t.localScale = from;
            R.List.Add(new Tw { Target = t, Apply = k => { if (t) t.localScale = Vector3.LerpUnclamped(from, to, k); }, Dur = dur, Delay = delay, Ease = ease, Done = done });
        }

        public static void Move(RectTransform t, Vector2 from, Vector2 to, float dur, UiEase ease = UiEase.OutCubic, float delay = 0, Action done = null)
        {
            if (t == null) return;
            Kill(t);
            t.anchoredPosition = from;
            R.List.Add(new Tw { Target = t, Apply = k => { if (t) t.anchoredPosition = Vector2.LerpUnclamped(from, to, k); }, Dur = dur, Delay = delay, Ease = ease, Done = done });
        }

        public static void Fade(CanvasGroup g, float from, float to, float dur, float delay = 0, Action done = null)
        {
            if (g == null) return;
            Kill(g);
            g.alpha = from;
            R.List.Add(new Tw { Target = g, Apply = k => { if (g) g.alpha = Mathf.LerpUnclamped(from, to, k); }, Dur = dur, Delay = delay, Ease = UiEase.Linear, Done = done });
        }

        public static void Rotate(Transform t, float fromZ, float toZ, float dur, UiEase ease = UiEase.OutCubic, float delay = 0, Action done = null)
        {
            if (t == null) return;
            Kill(t);
            R.List.Add(new Tw { Target = t, Apply = k => { if (t) t.localEulerAngles = new Vector3(0, 0, Mathf.LerpUnclamped(fromZ, toZ, k)); }, Dur = dur, Delay = delay, Ease = ease, Done = done });
        }

        /// Pops in with an overshoot (popups, rewards, badges).
        public static void Pop(Transform t, float delay = 0, float from = .55f) => Scale(t, new Vector3(from, from, 1), Vector3.one, .38f, UiEase.OutBack, delay);

        /// Slides a panel in from below (sheets) or from a side.
        public static void SlideIn(RectTransform t, Vector2 offset, float dur = .32f, float delay = 0) => Move(t, t.anchoredPosition + offset, t.anchoredPosition, dur, UiEase.OutBack, delay);

        /// Stops every tween on this target (its value stays where it is).
        public static void Kill(UnityEngine.Object target)
        {
            if (_runner == null || target == null) return;
            _runner.List.RemoveAll(w => w.Target == target);
        }

        /// Calls a function after unscaled seconds (bound to a target, cancelled when it is destroyed).
        public static void After(UnityEngine.Object target, float seconds, Action a)
        {
            if (target == null) return;
            R.List.Add(new Tw { Target = target, Apply = k => { }, Dur = 0, Delay = seconds, Ease = UiEase.Linear, Done = a });
        }
    }

    /// Breathing scale (TAP TO PLAY, badges, a ready button). Unscaled time.
    public sealed class UiPulse : MonoBehaviour
    {
        public float Amount = .07f, Speed = 3.2f;
        Vector3 _base = Vector3.one; bool _got;
        void OnEnable() { if (!_got) { _base = transform.localScale; _got = true; } }
        void Update() { float s = 1 + Mathf.Sin(Time.unscaledTime * Speed) * Amount; transform.localScale = _base * s; }
        void OnDisable() { transform.localScale = _base; }
    }

    /// Gentle up-and-down float (logo, icon buttons on the menu). Unscaled time.
    public sealed class UiBob : MonoBehaviour
    {
        public float Pixels = 10f, Speed = 1.6f, Phase;
        RectTransform _r; Vector2 _base; bool _got;
        void OnEnable() { _r = (RectTransform)transform; if (!_got) { _base = _r.anchoredPosition; _got = true; } }
        void Update() { _r.anchoredPosition = _base + new Vector2(0, Mathf.Sin(Time.unscaledTime * Speed + Phase) * Pixels); }
    }

    /// Endless slow turn (rays behind a prize or the hero).
    public sealed class UiSpin : MonoBehaviour
    {
        public float DegreesPerSecond = 18f;
        void Update() { transform.Rotate(0, 0, DegreesPerSecond * Time.unscaledDeltaTime); }
    }

    /// Press feedback for buttons: squash on press, springy bounce back on release.
    public sealed class UiPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float Pressed = .9f;
        bool _down; Selectable _sel;
        void Awake() { _sel = GetComponent<Selectable>(); }
        public void OnPointerDown(PointerEventData e)
        {
            if (_sel != null && !_sel.IsInteractable()) return;
            _down = true; UiTween.Scale(transform, transform.localScale, new Vector3(Pressed, Pressed, 1), .07f, UiEase.OutCubic);
        }
        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) => Release();
        void Release()
        {
            if (!_down) return;
            _down = false; UiTween.Scale(transform, transform.localScale, Vector3.one, .32f, UiEase.OutElastic);
        }
        void OnDisable() { _down = false; UiTween.Kill(transform); transform.localScale = Vector3.one; }
    }

    /// Full-screen fade through a colour, to hide a cut (menu → run, run → home).
    public static class ScreenFader
    {
        static CanvasGroup _g;
        /// Set before a scene reload: the new scene's menu starts black and fades in (FadeInIfPending).
        public static bool Pending;

        public static void FadeInIfPending(Transform canvas)
        {
            if (!Pending || canvas == null) return;
            Pending = false;
            Through(canvas, null, 0f, .35f);
        }

        public static void Through(Transform canvas, Action middle, float outTime = .16f, float inTime = .24f)
        {
            if (canvas == null) { middle?.Invoke(); return; }
            if (_g == null)
            {
                var r = UiKit.Rect("ScreenFader", canvas, new Vector2(-.1f, -.1f), new Vector2(1.1f, 1.1f));
                var i = r.gameObject.AddComponent<Image>(); i.color = new Color(.08f, .05f, .12f, 1); i.raycastTarget = true;
                _g = r.gameObject.AddComponent<CanvasGroup>();
            }
            _g.transform.SetParent(canvas, false); _g.transform.SetAsLastSibling();
            _g.gameObject.SetActive(true); _g.blocksRaycasts = true;
            var g = _g;
            if (outTime <= 0)
            {
                g.alpha = 1;
                try { middle?.Invoke(); }
                finally { UiTween.Fade(g, 1, 0, inTime, .05f, () => { if (g) { g.blocksRaycasts = false; g.gameObject.SetActive(false); } }); }
                return;
            }
            UiTween.Fade(g, 0, 1, outTime, 0, () =>
            {
                try { middle?.Invoke(); }
                finally
                {
                    if (g) UiTween.Fade(g, 1, 0, inTime, .04f, () => { if (g) { g.blocksRaycasts = false; g.gameObject.SetActive(false); } });
                }
            });
        }
    }
}
