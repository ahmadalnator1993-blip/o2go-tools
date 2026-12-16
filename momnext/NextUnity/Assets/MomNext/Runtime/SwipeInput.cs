using MomNext.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MomNext
{
    /// Tap left/right, swipe in four directions, keyboard in the editor. Gestures that start on UI are ignored,
    /// and an interrupted touch is dropped (Design/01-Port.md, pointer events).
    public sealed class SwipeInput
    {
        Vector2 _start; bool _down, _fired; int _finger = -1;
        public float MinSwipe = 0.045f;   // fraction of screen height

        public Act Poll()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) return Act.Left;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) return Act.Right;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) return Act.Jump;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) return Act.Slide;

            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                switch (t.phase)
                {
                    case TouchPhase.Began: return Begin(t.position, t.fingerId);
                    case TouchPhase.Moved: return Move(t.position);
                    case TouchPhase.Ended: return End(t.position);
                    case TouchPhase.Canceled: _down = false; return Act.None;
                }
                return Act.None;
            }
            if (Input.GetMouseButtonDown(0)) return Begin(Input.mousePosition, -1);
            if (Input.GetMouseButton(0) && _down) return Move(Input.mousePosition);
            if (Input.GetMouseButtonUp(0) && _down) return End(Input.mousePosition);
            return Act.None;
        }

        public void Reset() { _down = false; _fired = false; }

        Act Begin(Vector2 p, int finger)
        {
            var es = EventSystem.current;
            if (es != null && (finger >= 0 ? es.IsPointerOverGameObject(finger) : es.IsPointerOverGameObject())) { _down = false; return Act.None; }
            _start = p; _down = true; _fired = false; _finger = finger; return Act.None;
        }

        Act Move(Vector2 p)
        {
            if (!_down || _fired) return Act.None;
            var d = p - _start;
            if (d.magnitude < MinSwipe * Screen.height) return Act.None;
            _fired = true;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) return d.x > 0 ? Act.Right : Act.Left;
            return d.y > 0 ? Act.Jump : Act.Slide;
        }

        Act End(Vector2 p)
        {
            if (!_down) return Act.None;
            _down = false;
            if (_fired) return Act.None;
            var m = Move(p);
            if (m != Act.None) return m;
            return p.x < Screen.width * 0.5f ? Act.Left : Act.Right;   // a tap moves one lane
        }
    }
}
