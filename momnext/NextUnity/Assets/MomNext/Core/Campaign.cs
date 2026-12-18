using System;
namespace MomNext.Core
{
    public sealed class MapStage
    {
        public readonly int Id,Metres,Bonus,Light;
        public readonly string Pattern,Accent,Landmark;
        public readonly EventKind Event;
        public readonly SectionKind Section;
        readonly string[] names;
        public string Name(Lang lang)=>names[(int)lang];
        public uint Seed=>0xC1700000u+(uint)Id*3571u;
        public MapStage(int number,string line){
            Id=number;var a=line.Split(';');names=a[0].Split('|');
            if(names.Length!=5)throw new FormatException(line);
            Pattern=a[1];Accent=a[2];Light=int.Parse(a[3]);Event=(EventKind)Enum.Parse(typeof(EventKind),a[4]);
            Section=(SectionKind)Enum.Parse(typeof(SectionKind),a[5]);Landmark=a[6];
            Metres=Balance.Length(Id);
            Bonus=Balance.First(Id);
        }
        public void Layout(EndlessPlanner plan,bool hard=false){
            var k=plan.Kin;double duration=0;
            while(k.Dist(duration)<Metres)duration+=.05;
            int n=0;
            for(int i=0;i<3;i++){
                double start=duration*i/3,end=duration*(i+1)/3;
                var s=new Section{Index=i,T0=start,T1=end,M0=k.Dist(start),M1=k.Dist(end),Side=Id%2==0?2:0,
                    Intensity=i==1?Intensity.Intense:Intensity.Breathing,Kind=i==1?Section:SectionKind.Straight};
                s.RampUp=s.M0+16;s.RampDown=s.M1-16;
                if(s.Kind==SectionKind.Bend)s.Side=Id%2==0?1:-1;
                plan.Sections.Add(s);
            }
            if(Event!=EventKind.None)plan.Events.Add(new PlannedEvent{Kind=Event,T0=duration*.34,T1=duration*.64,Section=1,Variant=0});
            double interval=Math.Max(.99,(1.83-.023*Id)*(hard?.85:1));
            int lane=1;
            for(double t=3.6;k.Dist(t)<Metres-24;t+=interval){
                char key=Pattern[hard?Pattern.Length-1-n%Pattern.Length:n%Pattern.Length];
                if(hard&&n%6==3)key=n%12==3?'t':'S';
                if(Id%6==0&&k.Dist(t)>Metres*.56){
                    string finish=Id switch{6=>"ttJbt",12=>"vmtmt",18=>"JSJrJ",24=>"ggSgJ",_=>"tvJmgSt"};
                    key=finish[n%finish.Length];
                }
                bool full=key=='J'||key=='S';
                HazType type=key switch{
                    'J'=>HazType.Box,'S'=>HazType.Laundry,'r'=>HazType.Rug,'c'=>HazType.Cat,
                    'w'=>HazType.Wall,'m'=>HazType.Melon,'t'=>HazType.Throw,'g'=>HazType.Crowd,
                    'v'=>HazType.Stall,_=>HazType.Box};
                var row=new Row();
                if(full){for(int j=0;j<3;j++)row.Lanes[j]=type;}
                else{
                    int block=lane;lane=lane==1?((Id+n/2+(hard?1:0))%2)*2:1;
                    row.Lanes[block]=type;
                    if(hard||(Id>=7&&(n+Id)%3!=0)||n%3==1){
                        var alt=(Id+n)%4;
                        row.Lanes[3-block-lane]=alt==0?HazType.Rug:alt==1?HazType.Melon:alt==2?HazType.Stall:HazType.Box;
                    }
                }
                int sec=Math.Min(2,(int)(t*3/duration));
                string tag=key=='S'?"laundry":"street";
                if(key=='J'&&sec==1&&Section==SectionKind.Rooftop&&k.Dist(t)>plan.Sections[1].RampUp+3&&k.Dist(t)<plan.Sections[1].RampDown-3){
                    tag="roof";for(int j=0;j<3;j++)row.Lanes[j]=HazType.RoofGap;
                }
                plan.Rows.Add(new PlannedRow{Row=row,T=t,M=k.Dist(t),Warn=1.05f,Section=sec,AllLanes=full,Tag=tag});
                for(int j=0;j<3;j++){
                    double time=t-.68+j*.21;
                    plan.Pickups.Add(new PlannedPickup{T=time,M=k.Dist(time),Lane=lane,Section=sec});
                }
                n++;
            }
        }
    }
    public static class Campaign
    {
        public static readonly MapStage[] Stages=Array.ConvertAll(Lines(),s=>new MapStage(int.Parse(s.Substring(0,2)),s.Substring(3)));
        static string[] Lines()=>new[]{
"01 الباب الأزرق|Blue Gate|Porte bleue|Mavi Kapı|Puerta azul;bwbJ;38C8FF;0;None;Straight;ride_bike",
"02 مخبز الصبح|Morning Bakery|Boulangerie|Sabah Fırını|Panadería;vbbJr;FFB648;1;Dad;Courtyard;prop_bread_cart",
"03 زقاق القطط|Cat Alley|Ruelle des chats|Kedi Sokağı|Callejón gatuno;cbcJw;FF8564;2;Cat;Bend;pet_cat",
"04 حبال الغسيل|Laundry Lane|Le linge|Çamaşır Yolu|Tendederos;rSbwJ;66E4D1;0;Aunt;Clothesline;prop_pots",
"05 جرس المدرسة|School Bell|La sonnerie|Okul Zili|El timbre;ggJwb;FAE356;1;School;Courtyard;football_kid2",
"06 كمين الخالة|Auntie's Trap|Le piège de tata|Teyze Tuzağı|Trampa de la tía;tJrcSw;FF799F;2;Aunt;Bend;aunt",
"07 سوق الخضرة|Green Market|Marché vert|Sebze Pazarı|Mercado verde;vmJmw;77DB56;0;Fruit;Courtyard;prop_veg_cart",
"08 دكان البهارات|Spice Shop|Les épices|Baharatçı|Especias;vbrSg;ED8D39;1;Uncle;Restaurant;prop_sacks",
"09 طلعة البطيخ|Melon Hill|Les pastèques|Karpuz Tepesi|Cuesta de sandías;mJmwmS;FF5674;0;Fruit;Bend;prop_crates",
"10 زحمة التكاسي|Taxi Rush|Taxis pressés|Taksi Trafiği|Hora del taxi;wwJtg;FFC400;2;Dad;Straight;taxi_driver",
"11 كعك وسمسم|Sesame Bakery|Marché au sésame|Simit Pazarı|Mercado de sésamo;vJvSrb;F6C284;1;Uncle;Restaurant;kaak_seller",
"12 إغلاق السوق|Closing Time|Fermeture|Kapanış|Hora de cierre;vStmwJ;B78BFF;3;Aunt;Courtyard;shopkeeper",
"13 سطح الجيران|Next Roof|Toit voisin|Komşu Çatı|Techo vecino;JwrcS;6DABFF;0;Cat;Rooftop;neighbor",
"14 هوى الغروب|Sunset Wind|Vent du soir|Akşam Rüzgârı|Viento del ocaso;SrJgt;FF8254;2;Aunt;Clothesline;prop_sign",
"15 مطر الشتا|Winter Rain|Pluie d’hiver|Kış Yağmuru|Lluvia de invierno;cwJSrm;58BDD8;1;Rain;Bend;pet_dog",
"16 برج الساعة|Clock Tower|Tour de l’horloge|Saat Kulesi|Torre del reloj;JtJwSg;C0ABFF;3;Dad;Rooftop;grandpa",
"17 سكة العجلات|Wheel Alley|Rue des roues|Tekerlek Yolu|Calle de ruedas;wwcmJS;90D5C1;0;School;Straight;ride_roller",
"18 قفزة القمر|Moon Leap|Saut lunaire|Ay Atlayışı|Salto lunar;JSJmwt;7790FF;3;Blackout;Rooftop;ride_skate",
"19 ساحة العرس|Wedding Square|Place des noces|Düğün Meydanı|Plaza de bodas;gvJgSr;FF90CC;2;Wedding;Courtyard;guest_woman1",
"20 ممر الفوانيس|Lantern Lane|Les lanternes|Fener Yolu|Los faroles;SvtgJr;FFB84A;3;Blackout;Clothesline;prop_lanterns",
"21 موكب العريس|Groom's Parade|Le cortège|Damat Alayı|El cortejo;ggtwJS;71DFDB;1;Wedding;Bend;guest_man1",
"22 ليلة الحنّة|Henna Night|Nuit du henné|Kına Gecesi|Noche de henna;rcJvSt;EE6594;3;Aunt;Restaurant;guest_woman2",
"23 دبكة الحارة|Dabke Dance|La dabké|Dabke Dansı|Danza dabke;JgSgJt;F0AB45;2;Wedding;Straight;guest_man2",
"24 آخر المدعوين|Last Guest|Dernier invité|Son Misafir|Último invitado;gtwSvJc;A583E8;3;Uncle;Courtyard;uncle",
"25 سباق السكوتر|Scooter Sprint|Course en trottinette|Skuter Yarışı|Carrera en patinete;wmJStc;6AE8AF;0;School;Bend;ride_scooter",
"26 طريق البراميل|Barrel Run|Les tonneaux|Varil Yolu|Los barriles;bJwJtmS;499FFF;1;Rain;Straight;prop_barrels",
"27 شارع الكهرباء|Electric Avenue|Rue électrique|Elektrik Sokağı|Avenida eléctrica;tSrgwJm;42DBFF;3;Blackout;Clothesline;ride_escooter",
"28 عربة هاربة|Runaway Cart|Chariot fou|Kaçak Araba|Carrito fugado;vwmJvSt;FFA252;2;Fruit;Restaurant;ride_cart",
"29 مطاردة الأب|Dad's Pursuit|Papa arrive|Baba Peşinde|Papá persigue;twJgScm;EF725C;1;Dad;Rooftop;dad",
"30 آخر هروب|The Great Escape|La grande évasion|Büyük Kaçış|La gran fuga;JtScmvJgwS;FFD139;3;Wedding;Courtyard;prop_tyres"
        };
    }
    [Serializable] public sealed class MapSave
    {
        public int[] stars=new int[30];
        public int chests;
        public bool Complete=>stars[29]>0;
        public int Count(int i){
            int v=stars[i];return (v&1)+((v>>1)&1)+((v>>2)&1);
        }
        public int District(int d){int n=0;for(int i=6*d;i<6*d+6;i++)n+=Count(i);return n;}
        public int Chest(int d){
            if(District(d)<12||(chests&(1<<d))!=0)return 0;
            chests|=1<<d;return Balance.Chest;
        }
        public int OpenCount{get{int i=1;while(i<30&&stars[i-1]>0)i++;return i;}}
        public int Win(int id,int hits,int coins){
            if(id<1||id>OpenCount)return 0;
            int i=id-1;var stage=Campaign.Stages[i];bool first=stars[i]==0;
            stars[i]|=1|(hits==0?4:0)|(coins>=id+4?2:0);
            return first?stage.Bonus:0;
        }
    }
}
