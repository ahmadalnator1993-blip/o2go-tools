using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace MomNext
{
    public sealed class MenuPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public HaraGame Game;
        public bool Held {get;private set;}
        void Release(){
            if(Held)transform.localScale=Vector3.one;
            Held=false;
        }
        public void OnPointerDown(PointerEventData e){
            if(!Game || !GetComponent<Button>().IsInteractable()) return;
            Game.PlayTap();
            if(Game.CamRig.ReducedMotion)return;
            Held=true;
            transform.localScale=Vector3.one*.947f;
        }
        public void OnPointerExit(PointerEventData e)=>Release();
        public void OnPointerUp(PointerEventData e)=>Release();
        void OnDisable()=>Release();
    }
}
