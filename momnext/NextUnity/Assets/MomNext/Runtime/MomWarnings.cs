using UnityEngine;
using UnityEngine.UI;
using MomNext.Core;
using SkySignal=MomNext.Core.EndlessDirector.SkySignal;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        Image motherWords,warningIcon;
        Text motherLine;
        float speakUntil,throwPull;
        int dangerLane=-1;
        float untilShoe;
        bool inGreen;
        Text counterHint;
        Image routeCue;
        Text routeText;
        RectTransform routeArrow;
        SkySignal lastSignal;
        void DrawRouteCue(bool live){
            var signal=live&&_e!=null?_e.SkyGuide():SkySignal.None;
            if(signal==lastSignal)return;
            lastSignal=signal;
            routeCue.gameObject.SetActive(signal!=SkySignal.None);
            if(signal==SkySignal.None)return;
            bool ready=signal==SkySignal.Balloon||signal==SkySignal.Rope;
            bool turn=signal==SkySignal.Left||signal==SkySignal.Right;
            routeArrow.gameObject.SetActive(!ready);
            routeCue.color=ready?new Color(.04f,.075f,.19f,.95f):turn?new Color(1,.8f,.16f):new Color(.13f,.96f,.72f);
            routeText.color=ready?Color.white:new Color(.025f,.05f,.16f);
            Box(routeText,ready?.035f:.215f,.06f,ready?.93f:.75f,.88f);
            routeArrow.localRotation=Quaternion.Euler(0,0,turn?(signal==SkySignal.Left?90:-90):signal==SkySignal.Dive?180:0);
            string label=signal==SkySignal.Balloon?T("بالونات قدّامك|Balloons ahead|Ballons en vue|Balonlar yakında|Globos cerca"):
                signal==SkySignal.Rope?T("حبل الغسيل|Clothesline ahead|Fil à linge|Çamaşır ipi|Tendedero"):
                signal==SkySignal.Dive?T("اسحب لتحت|Swipe down|Glisse en bas|Aşağı kaydır|Desliza abajo"):
                signal==SkySignal.Hop?T("انط عن الحبل|Hop now|Saute !|Şimdi zıpla|¡Salta ya!"):
                signal==SkySignal.Jump?T("انط هسّا|Jump now|Saute !|Şimdi zıpla|¡Salta ya!"):
                signal==SkySignal.Left?T("شمال|Left|Gauche|Sol|Izquierda"):T("يمين|Right|Droite|Sağ|Derecha");
            ArabicLabel.Set(routeText,label);
            if(!ready)Debug.Log("[SkyGuide] "+signal+" at "+_e.Clock);
        }
        void SetupWords(){
            Image Plate(string id,Color color){
                var g=new GameObject(id,typeof(RectTransform),typeof(Image));
                g.transform.SetParent(Hud.StartPanel.transform.parent,false);
                var img=g.GetComponent<Image>();img.sprite=Hud.Start.image.sprite;
                img.type=Image.Type.Sliced;img.color=color;img.raycastTarget=false;
                g.SetActive(false);return img;
            }
            routeCue=Plate("SkyGuide",Color.white);
            Box(routeCue,.275f,.628f,.45f,.052f);
            routeText=NewLabel(routeCue.transform,40,Color.white);
            routeArrow=new GameObject("Direction",typeof(RectTransform)).GetComponent<RectTransform>();
            routeArrow.SetParent(routeCue.transform,false);Box(routeArrow,.06f,.26f,.12f,.48f);
            for(int side=-1;side<=1;side+=2){
                var stroke=new GameObject("Chevron",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                stroke.transform.SetParent(routeArrow,false);stroke.raycastTarget=false;
                stroke.color=new Color(.025f,.05f,.16f);
                Box(stroke,.39f+side*.205f,.12f,.22f,.76f);
                stroke.transform.localRotation=Quaternion.Euler(0,0,side*39);
            }
            motherWords=Plate("MomSays",new Color(1,.95f,.73f,.98f));
            motherLine=NewLabel(motherWords.transform,36,new Color(.09f,.04f,.21f));Box(motherLine,.04f,.07f,.92f,.88f);
            var tail=new GameObject("Pointer",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            tail.transform.SetParent(motherWords.transform,false);tail.raycastTarget=false;tail.color=motherWords.color;
            Box(tail,.41f,-.054f,.078f,.21f);tail.transform.localRotation=Quaternion.Euler(0,0,45);
            warningIcon=Plate("TargetLane",new Color(1,.26f,.14f,.97f));
            Stamp(warningIcon.transform,3,.03f,.09f,.94f,.82f);
            counterHint=NewLabel(warningIcon.transform,36,Color.white);counterHint.raycastTarget=false;
            Box(counterHint,-.43f,1.04f,1.86f,.77f);
            var edge=counterHint.gameObject.AddComponent<Outline>();edge.effectColor=new Color(.03f,.04f,.16f,.97f);
            edge.effectDistance=new Vector2(3,-3);
        }
        void UpdateWords(bool show){
            if(!motherWords)return;
            bool live=show&&_chase==null;
            DrawRouteCue(live);
            bool talking=live&&Time.time<speakUntil;
            motherWords.gameObject.SetActive(talking);
            if(talking){
                var pos=CamRig.GetComponent<Camera>().WorldToViewportPoint(Mom.position+Vector3.up*2.25f);
                float x=Mathf.Clamp(pos.x,.236f,.764f);
                Box(motherWords,x-.225f,Mathf.Clamp(pos.y+.028f,.34f,.55f),.45f,.06f);
            }
            bool hazard=live&&dangerLane>=0&&_e!=null;
            warningIcon.gameObject.SetActive(hazard);
            if(!hazard)inGreen=false;
            if(hazard){
                bool lined=_e.LinedForCounter(dangerLane);
                bool go=_e.CounterCue(dangerLane,untilShoe);
                if(go&&!inGreen&&stage!=null)Debug.Log("[Trick] Green "+untilShoe);
                inGreen=go;
                warningIcon.color=go?new Color(.07f,.85f,.51f):new Color(1,.26f,.14f,.97f);
                counterHint.enabled=lined;
                if(lined)ArabicLabel.Set(counterHint,go?T("↓ الآن|↓ NOW|↓ VITE|↓ ŞİMDİ|↓ AHORA"):T("↓ عالأخضر|↓ On green|↓ Au vert|↓ Yeşilde|↓ En verde"));
                Box(warningIcon,.43f+(dangerLane-1)*.297f,.175f,.14f,.055f);
            }
        }
        float AimDistance(float dt){
            dangerLane=-1;
            float nearest=100;
            if(_chase==null)foreach(var h in _e.Hazards){
                if(h.Resolved||h.Type!=HazType.Throw)continue;
                float left=(float)(h.T-_e.Clock);
                if(left<0||left>h.Warn+.38f||left>=nearest)continue;
                nearest=left;
                if(left<=h.Warn){dangerLane=h.Lane;untilShoe=left;}
            }
            float target=nearest<99||_e.AlibiLeft>0||_e.DadLeft>0?1:0;
            throwPull=Mathf.MoveTowards(throwPull,target,dt*(target>0?1.7f:.68f));
            CamRig.PullBack=throwPull;
            return Mathf.Lerp(VisibleGap(_e.Gap),CamRig.ReducedMotion?3.75f:4.95f,throwPull);
        }
    }
}
