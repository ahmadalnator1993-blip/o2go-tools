using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// Game feel on top of the run: every fifth clean dodge in a row raises the score multiplier
    /// (EndlessDirector.Multiplier), so it gets a big comic "Combo xN!" pop, a ring and a small buzz.
    public sealed partial class HaraGame
    {
        Text _comboPop; CanvasGroup _comboGroup; int _comboSeen;

        void ComboTick()
        {
            if (_e == null || _chase != null || _replaying) { _comboSeen = 0; return; }
            int c = _e.Combo;
            if (c < _comboSeen) { _comboSeen = c; return; }
            if (c == _comboSeen) return;
            _comboSeen = c;
            if (!ComboTiers.NewTier(c)) return;   // Good, Great, Amazing, Incredible, Unstoppable, Legendary
            int mul = Mathf.RoundToInt(_e.Multiplier);
            if (_comboPop == null)
            {
                var safe = (RectTransform)Hud.StartPanel.transform.parent;
                _comboPop = UiKit.Title(safe, "ComboPop", new Vector2(.1f, .47f), new Vector2(.9f, .55f), 78, UiKit.Sun);
                _comboPop.raycastTarget = false;
                _comboGroup = _comboPop.gameObject.AddComponent<CanvasGroup>(); _comboGroup.blocksRaycasts = false;
            }
            _comboPop.transform.SetAsLastSibling();
            ArabicLabel.Set(_comboPop, UiText.Get(ComboTiers.Key(c), _lang) + "  " + UiText.Format("combo_x", _lang, mul));
            _comboPop.gameObject.SetActive(true); _comboGroup.alpha = 1;
            _comboPop.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(-6f, 6f));
            UiTween.Pop(_comboPop.transform, 0, .3f);
            UiTween.Fade(_comboGroup, 1, 0, .5f, .9f, () => { if (_comboPop) _comboPop.gameObject.SetActive(false); });
            Sfx("ring", .8f); Haptics.Buzz();
            if (CamRig) CamRig.Shake(.08f);
        }

        /// A frozen beat on a knock or a perfect dodge (the deep study's "hit-stop"): the world all but stops for a few
        /// hundredths of a second, so the moment lands. Never under reduced motion, never over a slow-mo already running.
        void HitStop(float seconds)
        {
            if (!_running || _cine || _replaying || (CamRig && CamRig.ReducedMotion)) return;
            StartCoroutine(SlowMo(seconds, .04f));
        }

        // ---------- the best-distance and rival markers on the road ----------
        Transform _bestMark; int _bestMarkAt = -1; bool _bestTold, _bestNear, _rivalNear;

        /// Called at the start of each endless run: a glowing line across the street at the run's best distance, and the
        /// week's next neighbour to beat, both announced as he closes in and when he passes them.
        void MarkersBegin()
        {
            _bestTold = _bestNear = _rivalNear = false;
            _bestMarkAt = _chase == null && !InStage && _progress.BestDistance >= 80 ? _progress.BestDistance : -1;
            Powers2Begin();   // rush5 (HaraGame.Powers2.cs): the weekly board's next neighbour to pass, the sandals, the balloons, the festive street
            if (_bestMark == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = "BestMark";
                Destroy(go.GetComponent<Collider>());
                var mr = go.GetComponent<MeshRenderer>();
                var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                if (sh) mr.sharedMaterial = new Material(sh) { color = new Color(1f, .82f, .2f) };
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.transform.localScale = new Vector3(7.6f, .03f, .35f);
                _bestMark = go.transform;
            }
            _bestMark.gameObject.SetActive(false);
        }

        void MarkersTick()
        {
            Powers2Tick();   // rush5: the sandals' coils, the Eid balloons, the power ring, the pass line, the festive street
            if (_bestMark == null || _e == null || _replaying) return;
            int m = _e.DistanceMetres;
            int rivalAt = PassTargetMetres;   // the next one on the weekly board still ahead (HaraGame.Powers2.cs moves it on)
            int target = _bestMarkAt > m ? _bestMarkAt : -1;
            if (rivalAt > m && (target < 0 || rivalAt < target)) target = rivalAt;   // one line at a time: the nearer one
            bool show = target > 0 && target - m < 120;
            _bestMark.gameObject.SetActive(show);
            if (show)
            {
                double at = target;
                _bestMark.position = new Vector3(0, _e.Plan.VisualHeightAt(at) + .02f, _zBase + (float)at);
                var mr = _bestMark.GetComponent<MeshRenderer>();
                if (mr && mr.sharedMaterial) mr.sharedMaterial.color = target == _bestMarkAt ? new Color(1f, .82f, .2f) : new Color(.35f, .85f, 1f);
            }
            if (_bestMarkAt > 0)
            {
                if (!_bestNear && _bestMarkAt - m <= 100 && _bestMarkAt > m) { _bestNear = true; Hud.SetCue(UiText.Format("best_ahead", _lang, _bestMarkAt - m), 1.6f); }
                if (!_bestTold && m >= _bestMarkAt) { _bestTold = true; Hud.CueKey("best_passed", 2f); Sfx("yay", 1f); Haptics.Buzz(); if (Fx) { Fx.Coin(Kid.position); Fx.Coin(Kid.position + Vector3.up * .5f); } if (CamRig) CamRig.Shake(.12f); }
            }
            // passing them is «سبقت فلان!» from PassTick, which then moves the line on to the next one
            if (rivalAt > m && !_rivalNear && rivalAt - m <= 100 && (_bestMarkAt < 0 || _bestTold || _bestMarkAt > rivalAt)) { _rivalNear = true; Hud.SetCue(UiText.Format("rival_ahead", _lang, PassTargetName, rivalAt - m), 1.6f); }
        }

        // ---------- pause: back in with a three-two-one ----------
        bool _resuming;
        System.Collections.IEnumerator ResumeCount()
        {
            _resuming = true;
            VoiceLines.Play("countdown");   // rush5: the count's own recording, if there is one
            for (int n = 3; n > 0; n--)
            {
                Hud.SetCue(n.ToString(), .7f); Sfx("pick", .45f);
                float t = 0;
                while (t < .5f) { if (Paused) { _resuming = false; yield break; } t += Time.unscaledDeltaTime; yield return null; }
            }
            float k = 0;
            while (k < 1f) { if (Paused) { _resuming = false; yield break; } k += Time.unscaledDeltaTime / .3f; Time.timeScale = Mathf.Lerp(.35f, 1f, k); yield return null; }
            Time.timeScale = 1f; _resuming = false;
        }
    }
}
