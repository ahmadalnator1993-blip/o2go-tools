using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
namespace MomNext
{
    public sealed partial class HaraPalette
    {
        readonly Dictionary<int,Stack<GameObject>> objects=new Dictionary<int,Stack<GameObject>>();
        readonly Dictionary<GameObject,Stack<GameObject>> variants=new Dictionary<GameObject,Stack<GameObject>>();
        GameObject MarketObstacle(HazType type,int skin){
            int key=1024*(int)type+skin;
            if(!objects.TryGetValue(key,out var pool))objects[key]=pool=new Stack<GameObject>();
            if(pool.Count>0){var pooled=pool.Pop();pooled.SetActive(true);return pooled;}
            var g=new GameObject(type.ToString());variants[g]=pool;
            var r=g.transform;r.SetParent(_root,false);
            var t=new GameObject("Motion").transform;t.SetParent(r,false);
            if(skin>=500){Hook(t,skin==501);return g;}
            if(skin>=100){StreetProp(t,skin);Ground(r,1.52f);AddGlow(type,r);return g;}
            void Part(Material color,float x,float y,float z,float w,float h,float depth,float roll=0){
                Prim(PrimitiveType.Cube,t,new Vector3(x,y,z),new Vector3(w,h,depth),color,new Vector3(0,0,roll));
            }
            void Tire(float x,float y,float z,float size){
                Prim(PrimitiveType.Cylinder,t,new Vector3(x,y,z),new Vector3(size,.067f,size),Asphalt,new Vector3(0,0,90));
            }
            if(skin==1){
                // Retractable market bollards with reflective bands.
                for(int n=-1;n<=1;n++){
                    float x=n*.51f;
                    Prim(PrimitiveType.Cylinder,t,new Vector3(x,.28f,0),new Vector3(.36f,.28f,.36f),AmberBox);
                    Prim(PrimitiveType.Cylinder,t,new Vector3(x,.39f,0),new Vector3(.38f,.055f,.38f),Limestone);
                    Prim(PrimitiveType.Cylinder,t,new Vector3(x,.56f,0),new Vector3(.28f,.02f,.28f),Warning);
                }
                Part(Asphalt,0,.042f,0,1.61f,.084f,.5f);
            }else if(skin==2){
                // Low stack of citrus crates.
                Part(AmberBox,0,.215f,0,1.49f,.42f,.74f);
                foreach(int d in new[]{-1,1})Part(Wall,0,.22f+d*.13f,-.38f,1.54f,.068f,.045f);
                for(int i=0;i<5;i++)for(int j=0;j<2;j++)Prim(PrimitiveType.Sphere,t,new Vector3(i*.27f-.54f,.45f,j*.3f-.15f),Vector3.one*.27f,(i+j)%2==0?Melon:AmberBox);
            }else if(skin==3){
                // A striped sunshade above a clear slide channel.
                t.localPosition=Vector3.up*1.95f;
                for(int i=-3;i<=3;i++){
                    var c=i%2==0?Limestone:PlumRug;
                    Part(c,i*.236f,-.39f,0,.237f,.78f,.13f);
                    Prim(PrimitiveType.Sphere,t,new Vector3(i*.236f,-.77f,0),new Vector3(.24f,.24f,.14f),c);
                }
                Part(Asphalt,0,.02f,0,1.75f,.09f,.22f);
                Part(AmberBox,-.16f,-.42f,-.11f,.42f,.09f,.05f,-35);
                Part(AmberBox,.16f,-.42f,-.11f,.42f,.09f,.05f,35);
            }else if(skin==4){
                // Hand cart with a canopy and a tall stack of parcels.
                Part(Awning,0,.48f,0,1.42f,.35f,1.47f);
                for(int i=-1;i<=1;i+=2){
                    Tire(i*.71f,.31f,0,.62f);Part(Asphalt,i*.63f,1.13f,.3f,.07f,1.42f,.07f);
                    Part(Wall,i*.33f,.96f,-.21f,.63f,.61f,.81f);
                    Part(AmberBox,i*.33f,.96f,-.63f,.13f,.61f,.04f);
                }
                Part(Festive,0,1.83f,0,1.58f,.21f,1.6f);
            }else{
                t.localPosition=Vector3.up*.68f;
                Prim(PrimitiveType.Cylinder,t,Vector3.zero,new Vector3(1.36f,.58f,1.36f),Awning,new Vector3(0,0,90));
                foreach(int d in new[]{-1,1})Prim(PrimitiveType.Cylinder,t,Vector3.right*d*.48f,new Vector3(1.39f,.054f,1.39f),AmberBox,new Vector3(0,0,90));
                Part(Limestone,0,0,-.68f,.78f,.14f,.03f);
            }
            Ground(r,1.5f);AddGlow(type,r);return g;
        }
    }
}

