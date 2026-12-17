using UnityEngine;
namespace MomNext
{
    public sealed class WalkVisibility:MonoBehaviour
    {
        public GameObject[] Items;
        StreetLoop loop;
        void Awake(){loop=GetComponent<StreetLoop>();}
        void LateUpdate(){
            if(!loop.Runner)return;
            float z=loop.Runner.position.z;
            foreach(var item in Items){
                if(!item)continue;
                float delta=item.transform.position.z-z;
                bool show=delta>-15 && delta<55;
                if(show!=item.activeSelf)item.SetActive(show);
            }
        }
    }
}
