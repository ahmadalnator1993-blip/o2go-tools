using UnityEngine;

namespace MomNext
{
    /// What Mom holds: the turquoise slipper in her right hand (cast prop "slipper"), swapped for a spoon, a pot or a broom
    /// just before she throws one of those, then empty for a moment, then a fresh slipper after every throw.
    public sealed class MomWeapons : MonoBehaviour
    {
        public HaraPalette Art;
        public float SlipperScale = 1.8f;
        Transform _mom, _hand; GameObject _held; string _heldWhat = "";
        float _releaseAt = -1, _refillAt = -1;

        static readonly string[] HandNames = { "hand.R", "hand_R", "Hand.R", "Hand_R", "RightHand", "mixamorig:RightHand", "hand.r" };

        public void Bind(Transform mom)
        {
            Clear(); _releaseAt = _refillAt = -1;
            _mom = mom; _hand = null;
            if (mom == null) return;
            foreach (var t in mom.GetComponentsInChildren<Transform>(true))
            {
                if (!t.gameObject.activeInHierarchy) continue;
                foreach (var n in HandNames) if (t.name == n || t.name.EndsWith(":" + n)) { _hand = t; break; }
                if (_hand != null) break;
            }
            if (_hand == null)
            {   // no skeleton (placeholder Mom): hold it at her right side
                var h = new GameObject("MomHandR").transform; h.SetParent(mom, false); h.localPosition = new Vector3(.35f, 1.05f, .15f);
                _hand = h;
            }
            Show("slipper");
        }

        /// Where a throw leaves from.
        public Vector3 Hand => _hand != null ? _hand.position : _mom != null ? _mom.position + Vector3.up * 1.4f : Vector3.zero;

        public void Throw(string weapon)
        {
            if (_hand == null) return;
            Show(weapon);
            _releaseAt = Time.time + MomRunPose.ReleaseAt; _refillAt = -1;   // gone from her hand the moment her arm lets go
        }

        public void SetVisible(bool on) { if (_held != null && _held.activeSelf != on) _held.SetActive(on); }

        public void Tick()
        {
            if (_hand == null && _mom != null) Bind(_mom);
            if (_releaseAt > 0 && Time.time >= _releaseAt) { _releaseAt = -1; Clear(); _refillAt = Time.time + .6f; }
            if (_refillAt > 0 && Time.time >= _refillAt) { _refillAt = -1; Show("slipper"); }
        }

        void Clear()
        {
            if (_held != null) Destroy(_held);
            _held = null; _heldWhat = "";
        }

        void Show(string what)
        {
            if (what == _heldWhat && _held != null) return;
            Clear();
            if (Art == null || _hand == null) return;
            _held = Art.HandProp(what, _hand); _heldWhat = _held != null ? what : "";
            if (_held != null && what == "slipper") _held.transform.localScale *= SlipperScale;   // big enough to read from behind the kid
        }
    }
}
