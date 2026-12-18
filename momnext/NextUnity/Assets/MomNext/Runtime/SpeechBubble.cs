using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// A comic speech bubble over whoever is talking (Ahmad, 18 Dec: no "Mom:" / "Boy:" label, each line comes out of the
    /// one who said it). A white rounded panel with a dark edge and a tail that points down at the speaker's head; every
    /// frame it follows the head on screen and stays inside the safe area, the tail sliding along the bottom so it still
    /// points at the speaker when the panel is pushed in from an edge.
    public sealed class SpeechBubble : MonoBehaviour
    {
        RectTransform _rt, _area, _tail; Text _text; Canvas _canvas;
        Transform _speaker, _head; float _left; float _above = .28f;
        const float W = 600, Pad = 26;

        public static SpeechBubble Build(Transform safeArea, Canvas canvas)
        {
            var area = (RectTransform)safeArea;
            var rt = UiKit.Rect("SpeechBubble", area, new Vector2(.5f, .5f), new Vector2(.5f, .5f));
            rt.pivot = new Vector2(.5f, 0); rt.sizeDelta = new Vector2(W, 120);
            var b = rt.gameObject.AddComponent<SpeechBubble>(); b._rt = rt; b._area = area; b._canvas = canvas;
            // the tail first, so the panel covers its top half and only the point shows under the bubble
            var tailEdge = UiKit.Img(rt, "TailEdge", new Vector2(.5f, 0), new Vector2(.5f, 0), UiKit.Ink);
            tailEdge.sprite = null; tailEdge.rectTransform.sizeDelta = new Vector2(50, 50); tailEdge.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            var tail = UiKit.Img(tailEdge.rectTransform, "Tail", Vector2.zero, Vector2.one, Color.white);
            tail.sprite = null; tail.rectTransform.offsetMin = new Vector2(4, 4); tail.rectTransform.offsetMax = new Vector2(-4, -4);
            b._tail = tailEdge.rectTransform;
            var edge = UiKit.Img(rt, "Edge", Vector2.zero, Vector2.one, UiKit.Ink);
            var face = UiKit.Img(edge.rectTransform, "Face", Vector2.zero, Vector2.one, Color.white);
            face.rectTransform.offsetMin = new Vector2(5, 5); face.rectTransform.offsetMax = new Vector2(-5, -5);
            // a white patch over the tail's join, so the bubble and its tail read as one shape
            var join = UiKit.Img(rt, "Join", new Vector2(.5f, 0), new Vector2(.5f, 0), Color.white);
            join.sprite = null; join.rectTransform.sizeDelta = new Vector2(52, 12); join.rectTransform.anchoredPosition = new Vector2(0, 10);
            b._join = join.rectTransform;
            var t = UiKit.Txt(rt, "Line", Vector2.zero, Vector2.one, 42, TextAnchor.MiddleCenter, UiKit.TextDark);
            t.resizeTextForBestFit = false; t.rectTransform.offsetMin = new Vector2(Pad, Pad - 6); t.rectTransform.offsetMax = new Vector2(-Pad, -Pad + 6);
            b._text = t;
            rt.gameObject.SetActive(false);
            return b;
        }
        RectTransform _join;

        /// Shows the line over the speaker for a few seconds. False (and nothing shown) when the speaker isn't on screen now,
        /// so the caller can fall back to the plain caption with the speaker's name.
        public bool Show(string line, Transform speaker, float seconds = 2.8f)
        {
            if (speaker == null || !speaker.gameObject.activeInHierarchy) return false;
            _speaker = speaker; _head = null;
            foreach (var x in speaker.GetComponentsInChildren<Transform>(false))
                if (x.name.EndsWith("Head", System.StringComparison.OrdinalIgnoreCase) && !x.name.EndsWith("HeadTop_End")) { _head = x; break; }
            if (!OnScreen(out _)) return false;
            ArabicLabel.Set(_text, line);
            float h = Mathf.Clamp(_text.preferredHeight + Pad * 2, 104, 330);
            _rt.sizeDelta = new Vector2(W, h);
            _left = seconds;
            gameObject.SetActive(true);
            Place();
            return true;
        }

        public void Hide() { _left = 0; gameObject.SetActive(false); }

        Vector3 HeadPoint() => _head ? _head.position + Vector3.up * _above : _speaker.position + Vector3.up * 1.9f;

        bool OnScreen(out Vector3 sp)
        {
            sp = Vector3.zero;
            var cam = Camera.main; if (!cam || !_speaker) return false;
            sp = cam.WorldToScreenPoint(HeadPoint());
            return sp.z > .2f && sp.x > -.05f * Screen.width && sp.x < 1.05f * Screen.width && sp.y > -.02f * Screen.height && sp.y < 1.02f * Screen.height;
        }

        void LateUpdate()
        {
            _left -= Time.timeScale > 0 ? Time.deltaTime : Time.unscaledDeltaTime;
            if (_left <= 0 || !_speaker || !_speaker.gameObject.activeInHierarchy) { Hide(); return; }
            Place();
        }

        void Place()
        {
            if (!OnScreen(out var sp)) return;   // stays where it was for the moment the speaker is out of view
            var cam = _canvas && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, sp, cam, out var p)) return;
            var r = _area.rect; var size = _rt.sizeDelta;
            const float gap = 34;   // the tail's length under the panel
            float x = Mathf.Clamp(p.x, r.xMin + size.x * .5f + 12, r.xMax - size.x * .5f - 12);
            float y = Mathf.Clamp(p.y + gap, r.yMin + 12, r.yMax - size.y - 12);
            _rt.anchoredPosition = new Vector2(x + (_area.pivot.x - .5f) * r.width, y + (_area.pivot.y - .5f) * r.height);
            float tx = Mathf.Clamp(p.x - x, -size.x * .5f + 40, size.x * .5f - 40);
            _tail.anchoredPosition = new Vector2(tx, 0); _join.anchoredPosition = new Vector2(tx, 10);
        }
    }
}
