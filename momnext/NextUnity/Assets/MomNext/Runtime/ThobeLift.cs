using UnityEngine;
namespace MomNext
{
    // The cloth channel is baked once in the editor. Guide the hand with a two-link IK solve.
    [DefaultExecutionOrder(150)]
    public sealed class ThobeLift:MonoBehaviour
    {
        public Transform Arm,Elbow,Hand,Hip;
        public SkinnedMeshRenderer Cloth;
        public float Side;public bool Mother;
        Animator anim;
        float amount;
        void Awake(){anim=GetComponent<Animator>();}
        void OnDisable(){amount=0;if(Cloth)Cloth.SetBlendShapeWeight(0,0);}
        void LateUpdate(){
            if(!anim||!anim.isInitialized||!Arm||!Elbow||!Hand||!Hip||!Cloth)return;
            var state=anim.GetCurrentAnimatorStateInfo(0);
            bool running=Mother||state.IsName("Run")&&!anim.IsInTransition(0);
            amount=Mathf.MoveTowards(amount,running?1:0,Time.deltaTime*8);
            float bounce=.5f+.5f*Mathf.Sin(state.normalizedTime*Mathf.PI*4);
            Cloth.SetBlendShapeWeight(0,amount*(84+16*bounce));
            if(amount<=0)return;
            Vector3 outward=transform.parent.right*Side;
            var wish=Hip.position+outward*(Mother?.307f:.225f)+transform.parent.forward*.06f+Vector3.up*(.008f+.027f*bounce);
            var a=Arm.position;float upper=Vector3.Distance(a,Elbow.position),lower=Vector3.Distance(Hand.position,Elbow.position);
            if(upper<.01f||lower<.01f)return;
            var axis=(wish-a).normalized;
            float length=Mathf.Clamp(Vector3.Distance(a,wish),Mathf.Abs(upper-lower)+.002f,upper+lower-.002f);
            float along=(upper*upper-lower*lower+length*length)/(2*length);
            var bend=Vector3.ProjectOnPlane(outward-transform.parent.forward*.9f,axis).normalized;
            var joint=a+axis*along+bend*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            Arm.rotation=Quaternion.Slerp(Arm.rotation,Quaternion.FromToRotation(Elbow.position-a,joint-a)*Arm.rotation,amount);
            Elbow.rotation=Quaternion.Slerp(Elbow.rotation,Quaternion.FromToRotation(Hand.position-Elbow.position,a+axis*length-Elbow.position)*Elbow.rotation,amount);
        }
    }
}
