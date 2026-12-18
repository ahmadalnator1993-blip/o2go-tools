using UnityEngine;
using UnityEngine.UI;
using MomNext.Core;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        GameObject albumPanel;
        RawImage[] pictures=new RawImage[30];
        Text albumText;
        Button cards,exitAlbum;
        void SetupCards(){
            cards=KeyAt(lobby,"Cards",.786f,.91f,.184f,.068f,yellow,ReadAlbum);
            Box(travel,.034f,.905f,.733f,.081f);
            albumPanel=Overlay("Album");
            albumText=Note(albumPanel,"",.04f,.875f,.92f,.1f,41,yellow);
            for(int i=0;i<30;i++){
                int id=i;
                var row=KeyAt(albumPanel,"Card"+i,.04f+(i%5)*.187f,.749f-(i/5)*.125f,.168f,.114f,snow,()=>InspectCard(id));
                BtnLabel(row,(i+1).ToString());Box(row.GetComponentInChildren<Text>(true),.05f,.01f,.9f,.28f);
                pictures[i]=ArtAt(row.gameObject,.05f,.28f,.9f,.68f);
            }
            exitAlbum=KeyAt(albumPanel,"Exit",.218f,.03f,.564f,.065f,yellow,()=>albumPanel.SetActive(false));
        }
        void InspectCard(int i){
            var m=Campaign.Stages[i];
            bool got=(passport.album&(1<<i))!=0;
            ArabicLabel.Set(albumText,m.Name(_lang)+"\n"+(got?"★":T("اجمع القطعة الكبيرة وأنهِ المرحلة|Get the giant coin and finish|Prends la pièce géante et termine|Büyük altını al ve bitir|Recoge la moneda grande y termina")));
        }
        void ReadAlbum(){
            if(offers.Busy)return;
            albumPanel.SetActive(true);albumPanel.transform.SetAsLastSibling();
            BtnLabel(exitAlbum,L("room_back"));
            ArabicLabel.Set(albumText,T("تذكارات الحارة|Neighbourhood keepsakes|Souvenirs|Hatıralar|Recuerdos")+"  "+passport.Cards+" / 30\n"+T("كل ٦ بطاقات|Every 6 cards|Toutes les 6 cartes|Her 6 kart|Cada 6 cartas")+"   +200");
            for(int i=0;i<30;i++){
                bool owned=(passport.album&(1<<i))!=0;
                var art=pictures[i];art.texture=IconOf(Campaign.Stages[i].Landmark);
                art.color=owned?Color.white:new Color(.048f,.09f,.2f,.85f);
                art.transform.parent.GetComponent<Image>().color=owned?yellow:new Color(.62f,.73f,.85f);
            }
        }
    }
}
