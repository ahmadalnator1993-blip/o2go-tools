using System.Collections;
using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The rush study on screen (Core/EndlessDirector.Rush.cs): the slipper's landing target that closes in as it flies, the
    /// bounced slipper flying on to the crate it knocks out of the lane, and one big popup at a time near the top of the
    /// picture for the close call, the smash, the slipper dodge chain and the trick chain.
    public sealed partial class HaraGame
    {
        // ---------------------------------------------------------------- the landing target

        readonly Dictionary<Transform, Renderer[]> _ringParts = new Dictionary<Transform, Renderer[]>();

        /// A throw's target on the lane: the outer ring shrinks from 2.2x onto the centre disc as the slipper flies (the same
        /// k as ThrowView), pulses, and flashes brighter just before it lands; once landed it fades as the kid runs past.
        void RingView(Hazard h, GameObject g, float speed)
        {
            var root = g.transform.Find("shadow");
            if (!root) return;
            bool landed = h.Resolved;
            bool show = !landed || h.Dist > -1.5f;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;
            float lead = Mathf.Max(1f, (h.Warn + (_e != null ? _e.Mods.WarnLead : 0f)) * speed);
            float k = landed ? 1f : Mathf.Clamp01(1 - h.Dist / lead);
            var ring = root.Find("ring");
            if (ring)
            {
                float s = Mathf.Lerp(2.2f, 1f, k);
                ring.localScale = new Vector3(s, 1f, s);
                ring.localRotation = Quaternion.Euler(0, Time.time * 45f, 0);
            }
            bool flash = !landed && k > .8f;
            float pulse = .5f + .5f * Mathf.Sin(Time.time * (flash ? 32f : 9f) + h.Id);
            Color c = flash
                ? Color.Lerp(new Color(1f, .22f, .14f, .85f), new Color(1f, .86f, .5f, 1f), pulse)
                : new Color(.9f, .1f, .1f, Mathf.Lerp(.3f, .72f, k) * (.72f + .28f * pulse));
            if (landed) c.a *= Mathf.Clamp01(1f + h.Dist / 1.5f);
            if (!_ringParts.TryGetValue(root, out var parts) || parts == null) { parts = root.GetComponentsInChildren<Renderer>(true); _ringParts[root] = parts; }
            _mpb ??= new MaterialPropertyBlock();
            _mpb.SetColor("_BaseColor", c);
            foreach (var p in parts) if (p) p.SetPropertyBlock(_mpb);
        }

        // ---------------------------------------------------------------- the bounce-back smash

        /// Per smashed thing: when the slipper bounced (x) and how long it flies to it (y).
        readonly Dictionary<int, Vector2> _smashClock = new Dictionary<int, Vector2>();
        readonly HashSet<int> _smashLanded = new HashSet<int>();

        Vector2 SmashClock(int targetId, float speed)
        {
            if (_smashClock.TryGetValue(targetId, out var sc)) return sc;
            if (_smashClock.Count > 32)
            {   // forget the old ones (their views are long gone)
                var old = new List<int>();
                foreach (var kv in _smashClock) if (Time.time - kv.Value.x > 10f) old.Add(kv.Key);
                foreach (var id in old) { _smashClock.Remove(id); _smashLanded.Remove(id); }
            }
            float ahead = _views.TryGetValue(targetId, out var tg) && tg ? tg.transform.position.z - _z : 8f;
            sc = new Vector2(Time.time, Mathf.Clamp(ahead / (speed + 22f), .12f, .4f));
            _smashClock[targetId] = sc;
            return sc;
        }

        /// The thing a throw view shows flying: the slipper, or the weapon under its holder.
        Transform ThrownThing(Hazard h, GameObject g)
        {
            string weapon = Cast.Projectile(h.Tag);
            if (weapon == "slipper") return g.transform.Find("slipper");
            var holder = Art ? Art.WeaponHolder(g) : null;
            return holder ? holder.Find(weapon) : null;
        }

        /// After the other views (ThrowView, KnockView): a bounced slipper hops on along the kid's lane to what it hits, and
        /// that thing flies out of the lane and down the street with the knock's tumble, a crunch and a small shake.
        void RushView(Hazard h, GameObject g, float speed)
        {
            if (_e == null || _chase != null) return;
            if (h.Type == HazType.Throw && _e.SmashTarget.TryGetValue(h.Id, out int tid))
            {
                var proj = ThrownThing(h, g);
                if (!proj) return;
                var sc = SmashClock(tid, speed);
                float u = (Time.time - sc.x) / sc.y;
                if (u >= 1f) { if (proj.gameObject.activeSelf) proj.gameObject.SetActive(false); return; }   // it went off with the crate
                if (!proj.gameObject.activeSelf) proj.gameObject.SetActive(true);
                var spot = g.transform.position + Vector3.up * .15f;
                Vector3 to = _views.TryGetValue(tid, out var tg) && tg ? tg.transform.position + Vector3.up * .6f : spot + Vector3.forward * 8f;
                proj.position = Vector3.Lerp(spot, to, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 1.6f;
                proj.Rotate(900f * Time.deltaTime, 0, 0, Space.World);
                return;
            }
            if (!_e.IsSmashed(h.Id)) return;
            var c = SmashClock(h.Id, speed);
            float since = Time.time - (c.x + c.y);
            if (since < 0) return;   // the slipper is still on its way
            var t = g.transform;
            if (_smashLanded.Add(h.Id))
            {
                Sfx("crunch", .9f); Sfx("thump", .5f);
                if (CamRig) CamRig.Shake(.22f);
                if (Fx) Fx.Hit(t.position + Vector3.up * .6f, CurrentSpeed);
                if (_life) _life.Burst(h.Type, t.position, CurrentSpeed);   // fruit, planks, cardboard fly as in a knock
            }
            int side = h.Lane == 0 ? -1 : h.Lane == 2 ? 1 : (h.Id % 2 == 0 ? -1 : 1);
            float out_ = Mathf.Min(4.6f, since * 9f), hop = Mathf.Max(0, Mathf.Sin(Mathf.Min(since * 3f, Mathf.PI)) * 1.6f);
            t.position += new Vector3(side * out_, hop, Mathf.Min(7f, since * 12f));
            t.rotation = Quaternion.Euler(Mathf.Min(60, since * 160), 0, -side * Mathf.Min(95, since * 320));
        }

        // ---------------------------------------------------------------- the popups

        struct RushPopItem { public string Kind, Words; public Color Colour; }
        readonly List<RushPopItem> _rushQueue = new List<RushPopItem>();
        Text _rushPop; CanvasGroup _rushPopGroup;
        float _rushPopFree, _rushLoopBeat; bool _rushLoop;
        const float RushPopHold = .62f;

        /// One popup at a time: a new one waits for the one showing (at most two wait; a newer one of the same kind, like a
        /// higher chain, takes the waiting one's place).
        void RushPop(string kind, string text, Color c)
        {
            if (!Hud || !Hud.StartPanel) return;
            var item = new RushPopItem { Kind = kind, Words = text, Colour = c };
            int same = _rushQueue.FindIndex(q => q.Kind == kind);
            if (same >= 0) _rushQueue[same] = item;
            else { if (_rushQueue.Count >= 2) _rushQueue.RemoveAt(0); _rushQueue.Add(item); }
            if (_rushLoop && Time.unscaledTime - _rushLoopBeat > 1f) _rushLoop = false;   // its coroutine was stopped with the object
            if (!_rushLoop) StartCoroutine(RushPopLoop());
        }

        IEnumerator RushPopLoop()
        {
            _rushLoop = true; _rushLoopBeat = Time.unscaledTime;
            while (_rushQueue.Count > 0)
            {
                while (Time.unscaledTime < _rushPopFree) { _rushLoopBeat = Time.unscaledTime; yield return null; }
                var it = _rushQueue[0]; _rushQueue.RemoveAt(0);
                ShowRushPop(it.Words, it.Colour);
                _rushPopFree = Time.unscaledTime + RushPopHold;
                _rushLoopBeat = Time.unscaledTime;
            }
            _rushLoop = false;
        }

        void ShowRushPop(string text, Color c)
        {
            if (!Hud || !Hud.StartPanel) return;
            if (_rushPop == null)
            {   // under the cue line, over the street, clear of the meters at the top
                var safe = (RectTransform)Hud.StartPanel.transform.parent;
                _rushPop = UiKit.Title(safe, "RushPop", new Vector2(.06f, .585f), new Vector2(.94f, .665f), 84, UiKit.Sun);
                _rushPop.raycastTarget = false;
                _rushPopGroup = _rushPop.gameObject.AddComponent<CanvasGroup>(); _rushPopGroup.blocksRaycasts = false; _rushPopGroup.interactable = false;
            }
            _rushPop.transform.SetAsLastSibling();
            _rushPop.color = c;
            ArabicLabel.Set(_rushPop, text);
            _rushPop.gameObject.SetActive(true); _rushPopGroup.alpha = 1;
            UiTween.Pop(_rushPop.transform, 0, .35f);
            UiTween.Fade(_rushPopGroup, 1, 0, .2f, .4f, () => { if (_rushPop) _rushPop.gameObject.SetActive(false); });
        }

        /// The rush study's events and the two chains' popups. True when handled here (OnEndlessEvent stops).
        bool RushOnEvent(string k, string arg)
        {
            if (_e == null || _chase != null) return false;
            switch (k)
            {
                case "close_call":
                    RushPop("close", UiText.Get("rush_close", _lang), UiKit.Sky);
                    Sfx("swipe", .6f); Sfx("near", .45f);
                    return true;
                case "near_miss":
                    // a cart passed late is a close call too: its popup says it, so the cue line stays free
                    if (!_e.Events.Exists(x => x.StartsWith("close_call", System.StringComparison.Ordinal))) return false;
                    Sfx("near", .6f); return true;
                case "slipper_smash":
                    RushPop("smash", UiText.Get("rush_smash", _lang), UiKit.Orange);
                    Sfx("swipe", .8f); Haptics.Buzz();   // the crunch comes when it lands on the thing (RushView)
                    return true;
                case "dodge_chain":
                    {
                        if (int.TryParse(arg, out int n) && n >= 2)
                        {
                            RushPop("dodge", UiText.Format("rush_dodge_chain", _lang, n), UiKit.Sun);
                            Sfx("near", Mathf.Min(1f, .45f + .1f * n));
                        }
                        return true;
                    }
                case "chain_up":
                    RushPop("chain", UiText.Format("rush_trick_chain", _lang, arg), UiKit.Pink);
                    Sfx("ring", .6f);
                    return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- capture

        /// For the capture: "ring" (a slipper in flight beside the kid), "smash" (a slipper bouncing into a crate in his lane),
        /// "close" (a close call); false when no endless run is going.
        public bool RushForCapture(string what)
        {
            if (_e == null || !_running || _chase != null) return false;
            return _e.RushDemo(what);
        }
    }
}
