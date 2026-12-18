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
                if(delta<12&&delta> -4&&item.activeSelf&&!item.name.StartsWith("Walk_prop_")&&!item.name.StartsWith("Walk_ride_")){
                    var p=item.transform.position;
                    var face=Quaternion.LookRotation(new Vector3(-p.x,0,-delta));
                    item.transform.rotation=Quaternion.RotateTowards(item.transform.rotation,face,Time.deltaTime*210);
                }
                bool show=delta>-15 && delta<55;
                if(show!=item.activeSelf)item.SetActive(show);
            }
        }
    }
}
