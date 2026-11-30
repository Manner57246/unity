#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using UnityEngine;

namespace SuperDodgeball
{
    public sealed partial class DodgeMvpSmoke
    {
        int remoteShopStage,remoteOpeningFunds;
        bool remoteSaleReceipt,remotePurchaseReceipt,remoteRejection;
        int remoteReceiptCount;
        const int RemoteOrder=14000;

        bool CheckRemoteShop()
        {
            int team=1-App.Room.seats[0].team;
            int slot=Array.FindIndex(App.Room.seats,s=>s.kind==DodgeSeatKind.Human && s.team==team);
            if(slot<0)return false;
            string proof=Path.Combine(folder,"remote-shop-complete");
            if(role=="host")
            {
                if(step<2)return false;
                if(remoteShopStage==0)
                {
                    remoteOpeningFunds=App.Room.funds[team];
                    Check(remoteOpeningFunds>=2 && App.Actors[slot].Kit.Item==DodgeItem.None,"Remote buyer has an empty item slot");
                    App.PlaceActor(slot,DodgeLockerShop.CounterSpot(team),team==0?270:90);
                    remoteShopStage=1;
                }
                if(!File.Exists(proof))return false;
                if(remoteShopStage==1)
                {
                    Check(App.Room.funds[team]==remoteOpeningFunds-1 && App.Actors[slot].Kit.Item==DodgeItem.None,
                        "A duplicate order cannot purchase again after a real network sale");
                    remoteShopStage=2;
                }
                return true;
            }
            if(App.LocalSlot!=slot)return true;
            if(remoteShopStage==0)
            {
                if(App.Room.seats[slot].pick<0 || !DodgeLockerShop.InReach(App.Actors[slot],team))return false;
                remoteOpeningFunds=App.Room.funds[team];
                DodgeLockerShop.ReceiptObserver=ObserveTrade;
                App.Net.SendShopOrder(App.Room.round,RemoteOrder,DodgeWeapon.Standard,DodgeItem.Banana,false);
                remoteShopStage=1;
            }
            if(remoteShopStage==1 && remotePurchaseReceipt)
            {
                App.Net.SendShopOrder(App.Room.round,RemoteOrder+1,DodgeWeapon.Standard,DodgeItem.Banana,true);
                remoteShopStage=2;
            }
            if(remoteShopStage==2 && remoteSaleReceipt)
            {
                App.Net.SendShopOrder(App.Room.round,RemoteOrder,DodgeWeapon.Standard,DodgeItem.Banana,false);
                App.Net.SendShopOrder(App.Room.round,RemoteOrder+2,DodgeWeapon.Standard,DodgeItem.Banana,true);
                remoteShopStage=3;
            }
            if(remoteShopStage==3 && remoteRejection)
            {
                DodgeLockerShop.ReceiptObserver=null;
                Check(remoteReceiptCount==3 && App.Room.funds[team]==remoteOpeningFunds-1,
                    "Remote buyer received exactly one buy, sale and rejection receipt with the settled balance");
                File.WriteAllText(proof,"ok");
                remoteShopStage=4;
            }
            return remoteShopStage==4;
        }

        void ObserveTrade(int round,int request,bool ok,string message)
        {
            if(round!=App.Room.round || request<RemoteOrder || request>RemoteOrder+2)return;
            remoteReceiptCount++;
            if(request==RemoteOrder)remotePurchaseReceipt=ok && message.Contains("购入");
            else if(request==RemoteOrder+1)remoteSaleReceipt=ok && message.Contains("回售");
            else remoteRejection=!ok && message.Contains("未持有");
        }
    }
}
#endif
