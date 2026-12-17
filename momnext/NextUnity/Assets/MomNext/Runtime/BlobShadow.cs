using UnityEngine;

namespace MomNext
{
    /// Soft round shadow that stays on the ground under its owner and shrinks while the owner is in the air,
    /// so jump height reads at a glance (Design/03-Art-Audio.md: contact shadows).
    public sealed class BlobShadow : MonoBehaviour
    {
        public static float Ground;      // the street's picture height under the runner (rooftops lift it), set by HaraGame
        Transform _owner; Vector3 _size;

        void Awake()
        {
            _owner = transform.parent; _size = transform.localScale;
            transform.SetParent(null, true);
        }

        void LateUpdate()
        {
            if (_owner == null) { Destroy(gameObject); return; }
            gameObject.SetActive(_owner.gameObject.activeInHierarchy);
            var p = _owner.position;
            float h = Mathf.Max(0, p.y - Ground);
            float k = Mathf.Lerp(1f, .5f, Mathf.Clamp01(h / 2.2f));
            transform.position = new Vector3(p.x, Ground + .035f, p.z);
            transform.rotation = Quaternion.Euler(90, 0, 0);
            transform.localScale = new Vector3(_size.x * k, _size.y * k, 1);
        }
    }
}
