using System.Linq;
using UnityEngine;

namespace MomNext
{
    /// Round v5 (rush2): Mom munching the ka'ek the kid tossed her (HaraGame.Bribe.cs). While Munching is set her head nods with
    /// each bite, applied after the animator and after MomRunPose (which eases out while she stands), so any Mom model with a
    /// bone named "...Head" gets it; a model without one simply doesn't nod.
    [DefaultExecutionOrder(170)]
    public sealed class KaakMunch : MonoBehaviour
    {
        /// Set by the game for the length of the munch.
        public bool Munching;
        Transform _head; bool _looked; float _amount, _t; PoseGuard _guard;

        public static KaakMunch Attach(GameObject model)
        {
            if (model == null) return null;
            var m = model.GetComponent<KaakMunch>();
            return m != null ? m : model.AddComponent<KaakMunch>();
        }

        void LateUpdate()
        {
            if (!_looked)
            {
                _looked = true;
                _head = GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x != transform && x.name.EndsWith("Head", System.StringComparison.OrdinalIgnoreCase));
                if (_head != null) _guard = new PoseGuard(_head);
            }
            if (_head == null) return;
            _guard.Begin();   // a frame the animator left the head alone: our last nod is undone first, so nods never pile up
            _amount = Mathf.MoveTowards(_amount, Munching ? 1 : 0, Time.deltaTime * 6f);
            if (_amount <= 0) { _t = 0; _guard.End(); return; }
            _t += Time.deltaTime;
            // a quick chewing nod (about four bites a second) and a little sideways tilt of pleasure
            float nod = Mathf.Abs(Mathf.Sin(_t * Mathf.PI * 4f)) * 14f, tilt = Mathf.Sin(_t * 2.3f) * 6f;
            var fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up); if (fwd.sqrMagnitude < .01f) fwd = Vector3.forward;
            var right = Vector3.Cross(Vector3.up, fwd.normalized);
            _head.rotation = Quaternion.AngleAxis(nod * _amount, right) * Quaternion.AngleAxis(tilt * _amount, fwd.normalized) * _head.rotation;
            _guard.End();
        }
    }
}
