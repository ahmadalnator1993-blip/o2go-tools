using UnityEngine;
using MomNext.Core;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        static readonly string[] locales={"ar","en","fr","tr","es"};
        readonly string[] shouts={
            "والله لأجيبك!|I'm going to catch you!|Je vais t’attraper !|Seni yakalayacağım!|¡Te voy a atrapar!",
            "ارجع هون!|Come back here!|Reviens ici !|Buraya dön!|¡Vuelve aquí!",
            "وين رايح؟|Where are you going?|Tu vas où ?|Nereye gidiyorsun?|¿Adónde vas?",
            "تعال يا حبيبي تعال!|Come here, sweetheart!|Viens, mon cœur !|Gel canım!|¡Ven, cariño!",
            "مين رح يلمّ هالفوضى؟|Who’s cleaning this up?|Qui va ranger ça ?|Bunu kim toplayacak?|¿Quién limpia esto?",
            "وين دفتر الواجب؟|Where’s your homework?|Tes devoirs ?|Ödevin nerede?|¿Y los deberes?",
            "يا ويلي من شقاوتك!|You little rascal!|Petite canaille !|Seni yaramaz!|¡Qué travieso!",
            "استنى بس أمسكك!|Just wait till I catch you!|Attends que je t’attrape !|Hele bir yakalayayım!|¡Ya te alcanzaré!"};
        int lineNo;
        float speechAt;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject speaker;
#endif
        void ReadLine(string id,string text){
            if(AudioListener.volume<.01f||AudioListener.pause)return;
            var lang=locales[(int)_lang];
            var clip=Resources.Load<AudioClip>("Voices/"+lang+"/"+id);
            if(!clip&&Arabic)clip=Resources.Load<AudioClip>("Voices/"+id);
            if(clip){_voice.PlayOneShot(clip);return;}
#if UNITY_ANDROID && !UNITY_EDITOR
            try{speaker?.Call("speak",lang,text);}catch(AndroidJavaException){StopLines(true);}
#endif
        }
        void SetupLines(){
#if UNITY_ANDROID && !UNITY_EDITOR
            try{
                using var app=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity=app.GetStatic<AndroidJavaObject>("currentActivity");
                speaker=new AndroidJavaObject("game.momnext.NeighbourVoice",activity);
            }catch(AndroidJavaException){speaker=null;}
#endif
        }
        void StopLines(bool dispose){
#if UNITY_ANDROID && !UNITY_EDITOR
            if(speaker==null)return;
            try{speaker.Call(dispose?"release":"stop");}catch(AndroidJavaException){}
            if(dispose){speaker.Dispose();speaker=null;}
#endif
        }
        void CallOut(bool urgent=false){
            if(_replaying||_chase!=null||Time.unscaledTime<speechAt&&!urgent)return;
            speechAt=Time.unscaledTime+3.2f;
            int index=urgent?0:1+(lineNo++%(shouts.Length-1));
            var line=T(shouts[index]);
            if(Girl&&Arabic)line=index switch{1=>"ارجعي هون!",2=>"وين رايحة؟",3=>"تعالي يا حبيبتي!",7=>"استني بس أمسكك!",_=>line};
            if(motherLine){
                ArabicLabel.Set(motherLine,line);speakUntil=Time.time+1.65f;
                if(acting)acting.Fright(Mom.position.x-Kid.position.x);
            }
            ReadLine("chase"+index+(Girl&&Arabic?"_f":""),line);
        }
        static readonly string[] cameos={"pet_cat","prop_veg_cart","prop_crates","neighbor","prop_bread_cart","aunt","dad","football_kid2","pet_dog","grandpa"};
        static readonly string[] punchlines={
            "القطة شافت كل شي!|The cat saw it all!|Le chat a tout vu !|Kedi her şeyi gördü!|¡El gato lo vio todo!",
            "خبّي البطيخ!|Save the melons!|Sauvez les melons !|Karpuzları kurtarın!|¡Salven las sandías!",
            "أنا صندوق!|I'm a box!|Je suis une caisse !|Ben bir kutuyum!|¡Soy una caja!",
            "الجار فضحني!|The neighbour told!|Le voisin a tout dit !|Komşu söyledi!|¡El vecino me delató!",
            "كنت بجيب خبز!|Just getting bread!|Je cherchais du pain !|Ekmek alıyordum!|¡Iba por pan!",
            "يا خالتي ساعديني!|Auntie, help!|Tata, au secours !|Teyze, yardım et!|¡Tía, ayuda!",
            "بابا اضحك كمان!|Very funny, Dad!|Très drôle, papa !|Çok komik baba!|¡Muy gracioso, papá!",
            "الدور عليك!|Your turn!|À toi !|Sıra sende!|¡Te toca!",
            "حتى الكلب سبقني!|Even the dog won!|Même le chien a gagné !|Köpek bile kazandı!|¡Hasta el perro ganó!",
            "جدي بدنا واسطة!|Grandpa, back me up!|Papi, aide-moi !|Dede, yardım et!|¡Abuelo, ayúdame!"};
        GameObject Guest(int i,Vector3 pos){
            var cast=FindFirstObjectByType<WalkVisibility>();
            if(!cast)return null;
            foreach(var o in cast.Items)if(o&&o.name=="Walk_"+cameos[i]){
                var visitor=Instantiate(o,pos,Quaternion.Euler(0,145,0));visitor.SetActive(true);return visitor;
            }
            return null;
        }
        void Entrance(int id,GameObject guest,Vector3 p,float t){
            if(!guest)return;
            float Ease(float start,float duration)=>Mathf.SmoothStep(0,1,Mathf.Clamp01((t-start)/duration));
            float side=id%2==0?-1:1;
            float x=side*Mathf.Lerp(3.1f,1.21f,Ease(0,.85f)),z=-.16f,y=0;
            float yaw=side*-49,roll=0,pitch=0;
            float action=CamRig.ReducedMotion?0:1;
            float beat=action*Mathf.Sin(Mathf.Max(0,t-.8f)*8);
            switch(id){
                case 0: // Cat rushes across, leaps and turns back to stare.
                    x=Mathf.Lerp(-2.3f,1.45f,Ease(.2f,1.25f));z=.68f;
                    y=.54f*action*Mathf.Sin(Mathf.PI*Ease(.7f,.65f));yaw=90+85*Ease(1.45f,.4f);break;
                case 1: // Vegetable cart brakes near the runner.
                    x=Mathf.Lerp(3.6f,1.1f,Ease(.03f,1.04f));z=.44f;
                    yaw=-90;roll=beat*7*(1-Ease(1.1f,.56f));break;
                case 2:
                    x=Mathf.Lerp(-2.1f,0,Ease(.16f,.66f));z=.77f;y=.44f*action*(1-Ease(.58f,.32f));
                    yaw=12;roll=beat*6*(1-Ease(1,1));break;
                case 3: // Neighbour leans in and retreats.
                    x+=.7f*Ease(1.53f,.63f);roll=12*action*(Ease(.5f,.52f)-Ease(1.4f,.4f));break;
                case 4:
                    x=Mathf.Lerp(-3.2f,2.4f,Ease(.07f,2.27f));z=.94f;yaw=90;break;
                case 5:
                    yaw+=54*action*(Ease(.78f,.3f)-Ease(1.5f,.31f));pitch=beat*6;break;
                case 6:
                    pitch=13*Mathf.Abs(beat);roll=beat*4;break;
                case 7:
                    y=.34f*action*Mathf.Sin(Mathf.PI*Ease(.72f,.78f));yaw-=action*92*Ease(.82f,.5f);break;
                case 8:
                    x=Mathf.Lerp(2.4f,-2.3f,Ease(.14f,1.85f));z=.71f;
                    yaw=-90;y=.125f*Mathf.Abs(beat);break;
                case 9:
                    x=Mathf.Lerp(2.2f,1.06f,Ease(.07f,1.19f));pitch=action*11*Mathf.Sin(Mathf.PI*Ease(1.2f,.86f));break;
            }
            guest.transform.SetPositionAndRotation(p+new Vector3(x,y,z),Quaternion.Euler(pitch,yaw,roll));
        }
    }
}
