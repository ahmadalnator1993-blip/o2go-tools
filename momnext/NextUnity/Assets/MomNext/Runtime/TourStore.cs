using System;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;
namespace MomNext
{
    // Store integrations return verified nonconsumable entitlements, never client-reported checkout status.
    public interface IHeroStore
    {
        bool IsEntitled(string product);
        string Price(string product);
        void Checkout(string product,Action finished);
    }
    public sealed partial class HaraGame
    {
        public static IHeroStore Store;
        Button buyHero;
        bool checkingOut;
        static string Product(int id)=>"momnext.runner."+id.ToString("00",System.Globalization.CultureInfo.InvariantCulture);
        void SetupStore(){
            buyHero=KeyAt(Picker,"Store",.16f,.783f,.68f,.063f,yellow,Checkout);
            buyHero.gameObject.SetActive(false);
            RestoreOwned();
        }
        void RestoreOwned(){
            if(Store==null)return;
            int old=_cast.owned;
            for(int i=0;i<16;i++)if(!_cast.Has(i)&&Store.IsEntitled(Product(i)))_cast.owned|=1<<i;
            if(old!=_cast.owned)SaveCast();
        }
        void StoreButton(){
            if(!buyHero)return;
            string price=Store!=null&&!_cast.Has(_choice)?Store.Price(Product(_choice)):null;
            buyHero.gameObject.SetActive(!string.IsNullOrEmpty(price));
            if(buyHero.gameObject.activeSelf){
                buyHero.interactable=!checkingOut&&!offers.Busy;
                BtnLabel(buyHero,T("شراء مباشر|Buy now|Acheter|Satın al|Comprar")+"  "+price);
            }
        }
        void Checkout(){
            if(checkingOut||Store==null||offers.Busy||_cast.Has(_choice))return;
            checkingOut=true;StoreButton();
            Store.Checkout(Product(_choice),()=>{
                if(!this)return;
                checkingOut=false;RestoreOwned();if(Picker.activeSelf)RefreshCast();
            });
        }
    }
}
