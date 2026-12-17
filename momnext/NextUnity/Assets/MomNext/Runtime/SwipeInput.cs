using MomNext.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MomNext
{
    /// Tap left/right, swipe in four directions, keyboard in the editor. Gestures that start on UI are ignored,
    /// and an interrupted touch is dropped (Design/01-Port.md, pointer events).
    public sealed class SwipeInput
    {
        readonly Gesture gesture = new Gesture();
        public float MinSwipe = 0.045f;   // fraction of screen height

        public Act Poll()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) return Act.Left;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) return Act.Right;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) return Act.Jump;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) return Act.Slide;

            if(Input.touchCount>0){
                for(int i=0;i<Input.touchCount;i++){
                    var t=Input.GetTouch(i);
                    if(t.phase==TouchPhase.Began && !gesture.Tracking){ Begin(t.position,t.fingerId); return Act.None; }
                    if(!gesture.Owns(t.fingerId))continue;
                    if(t.phase==TouchPhase.Canceled){ Reset();return Act.None; }
                    return Sample(t.position,t.fingerId,t.phase==TouchPhase.Ended);
                }
                Reset();return Act.None;
            }
            if(gesture.Tracking && !gesture.Owns(-1))Reset();
            if(Input.GetMouseButtonDown(0))Begin(Input.mousePosition,-1);
            if(gesture.Owns(-1))return Sample(Input.mousePosition,-1,Input.GetMouseButtonUp(0));
            return Act.None;
        }
        public void Reset()=>gesture.Reset();
        void Begin(Vector2 p,int id){
            var es=EventSystem.current;
            if(es!=null && es.IsPointerOverGameObject(id))return;
            gesture.Begin(id,p.x,p.y,Time.unscaledTime,MinSwipe*Mathf.Min(Screen.height,Screen.width*1.85f));
        }
        Act Sample(Vector2 p,int id,bool end)=>gesture.Sample(id,p.x,p.y,Time.unscaledTime,Screen.width,end);
    }
}
