using UnityEngine;
namespace MomNext
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class MenuArrival:MonoBehaviour
    {
        public HaraGame Owner;
        CanvasGroup group;
        float start;
        void OnEnable(){
            group=GetComponent<CanvasGroup>();start=Time.unscaledTime;
            if(Owner&&!Owner.CamRig.ReducedMotion)StartCoroutine(Enter());
        }
        System.Collections.IEnumerator Enter(){
            while(!Owner.CamRig.ReducedMotion){
                float t=Mathf.Clamp01((Time.unscaledTime-start)/.225f);
                if(t>=1)break;
                group.alpha=1-.8f*(1-t)*(1-t);
                transform.localScale=Vector3.one*(1-.055f*Mathf.Pow(1-t,3));
                yield return null;
            }
            ResetPose();
        }
        void ResetPose(){if(group)group.alpha=1;transform.localScale=Vector3.one;}
        void OnDisable(){ResetPose();}
    }
}
