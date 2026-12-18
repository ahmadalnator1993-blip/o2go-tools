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
            speechAt=Time.unscaledTime+10;
            int index=urgent?0:1+(lineNo++%4);
            var line=T(shouts[index]);Hud.Say(L("who_mom"),line);ReadLine("chase"+index,line);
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
            float f=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.85f));
            float side=id%2==0?-1:1;
            float x=side*Mathf.Lerp(3.1f,1.21f,f);
            if(id==0||id==8)x=Mathf.Lerp(-2.2f,2.2f,t/2.4f);
            if(id==2||id==4)x=Mathf.Lerp(-2,.13f,f);
            float bounce=id==0||id==6||id==7||id==8?Mathf.Abs(Mathf.Sin(t*8))*.11f:0;
            guest.transform.position=p+new Vector3(x,bounce,id==2||id==4?.61f:-.16f);
            guest.transform.rotation=Quaternion.Euler(0,id==0||id==8?90:side*-49,0);
        }
    }
}
