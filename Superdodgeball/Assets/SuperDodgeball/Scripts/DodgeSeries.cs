using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SuperDodgeball
{
    public enum DodgeTactic { BigBall, BounceBall, FinalBall, SpringKnees, ChargeRun, SmallTeam }

    public static class DodgeTactics
    {
        public static readonly string[] Names = { "全员大球", "跳跳球", "最终球", "弹簧膝盖", "带球狂奔", "迷你全队" };
        public enum Grade { Common, Rare, Epic, Legendary }
        public static readonly Grade[] Grades = { Grade.Rare, Grade.Common, Grade.Legendary, Grade.Rare, Grade.Common, Grade.Epic };
        public static readonly string[] GradeNames = { "普通", "稀有", "史诗", "传奇" };
        public static readonly Color[] Ink = { new Color(.12f,.38f,.53f), new Color(.27f,.35f,.27f),
            new Color(.60f,.31f,.06f), new Color(.12f,.38f,.53f),new Color(.27f,.35f,.27f),new Color(.45f,.22f,.54f) };
        public static readonly string[] Details = {
            "普通球直径增大 35%\n从更宽的角度命中",
            "普通球首次落地\n高高弹起，仍能命中",
            "普通球出手后转弯\n追向前方对手",
            "飞扑落地再按空格\n可以再弹起一次",
            "蓄力时仍能跑动\n满蓄保留七成速度",
            "全队身形缩小 20%\n被球击中的范围也缩小"
        };
        public static bool Active(DodgeActor actor,DodgeTactic tactic) => actor && DodgeApp.Active && DodgeApp.Instance.MatchRunning && DodgeApp.Instance.HasTactic(actor,tactic);
        public static bool Owns(int mask, DodgeTactic tactic) => (mask & (1 << (int)tactic)) != 0;
        public static string ListNames(int mask) => string.Join("、", Names.Where((_, i) => (mask & (1 << i)) != 0));

        public static int[] Deal(int owned)
        {
            var pool = new List<int>();
            for (int i = 0; i < Names.Length; i++) if ((owned & (1 << i)) == 0) pool.Add(i);
            if (pool.Count < 3) return Deal(0);
            // Draw without replacement. Common cards appear more often per slot.
            int[] weights = { 3, 5, 1, 3, 5, 2 };
            for (int i = 0; i < 3; i++)
            {
                int total = 0;
                for (int j = i; j < pool.Count; j++) total += weights[pool[j]];
                int roll = Random.Range(0, total);
                int chosen = i;
                while (roll >= weights[pool[chosen]])
                {
                    roll -= weights[pool[chosen]];
                    chosen++;
                }
                (pool[i], pool[chosen]) = (pool[chosen], pool[i]);
            }
            return pool.GetRange(0, 3).ToArray();
        }
    }

    public sealed partial class DodgeApp
    {
        public const int SeriesLength = 3;
        public bool Drafting => Page == DodgePage.Staging && Room.leg >= 1;
        public bool HasTactic(DodgeActor actor, DodgeTactic tactic)
        {
            int slot = SeatOf(actor);
            return slot >= 0 && DodgeTactics.Owns(Room.seats[slot].tactics, tactic);
        }
        public bool ContinueSeries()
        {
            if (!IsHost || Page != DodgePage.Results || Room.leg < 1 || Room.leg >= SeriesLength) return false;
            if (!Room.seats.Any(s => s.kind != DodgeSeatKind.Empty && s.team == 0) ||
                !Room.seats.Any(s => s.kind != DodgeSeatKind.Empty && s.team == 1)) return false;
            BeginLeg(true);
            return true;
        }

        public bool PickTactic(DodgeActor actor, int card)
        {
            if (!IsHost || !Drafting || card < 0 || card >= 3 || !actor) return false;
            int slot = SeatOf(actor);
            if (slot < 0) return false;
            var seat = Room.seats[slot];
            Vector3 position = actor.transform.position;
            if (seat.kind == DodgeSeatKind.Empty || seat.pick >= 0 || seat.offer == null || seat.offer.Length != 3 ||
                !DodgeCourt.InRest(position) || (position.z > 0f ? 1 : 0) != seat.team) return false;
            LockTeam(seat.team, card);
            Clubhouse.SetPhase(Page);
            Net.BroadcastLobby();
            return true;
        }
        static bool OwnRest(DodgeActor actor, int team) => DodgeCourt.InRest(actor.transform.position) && (actor.transform.position.z > 0 ? 1 : 0) == team;
        void LockTeam(int team, int card)
        {
            foreach (var seat in Room.seats.Where(s => s.team == team && s.kind != DodgeSeatKind.Empty))
            {
                seat.pick = card;
                seat.tactics = 1 << seat.offer[card];
            }
        }
        void OfferTeam(int team, int[] offer)
        {
            foreach (var seat in Room.seats.Where(s => s.team == team && s.kind != DodgeSeatKind.Empty))
            {
                seat.offer = offer;
                seat.pick = -1;
                seat.tactics = 0;
            }
        }
        public bool Reroll(DodgeActor actor)
        {
            int slot = SeatOf(actor);
            if (!IsHost || !Drafting || slot < 0) return false;
            var seat = Room.seats[slot];
            int team = seat.team;
            if (team < 0 || !OwnRest(actor,team) ||
                seat.pick >= 0 || Room.rerolled[team] || Room.funds[team] < 1) return false;
            int[] offer;
            do { offer = DodgeTactics.Deal(0); } while (offer.All(x => seat.offer.Contains(x)));
            OfferTeam(team, offer);
            Room.funds[team]--; Room.rerolled[team] = true;
            Clubhouse.SetPhase(Page); Net.BroadcastLobby(); return true;
        }
        public static int Price(DodgeWeapon weapon) => weapon == DodgeWeapon.Rocket || weapon == DodgeWeapon.Coil ? 4 : 3;
        public static int ShopPrice(DodgeWeapon weapon, DodgeItem item) =>
            weapon == DodgeWeapon.Standard ? 2 : Price(weapon);
        public static int SellPrice(DodgeWeapon weapon, DodgeItem item) => ShopPrice(weapon,item)/2;
        public bool Sell(DodgeActor actor,DodgeWeapon weapon,DodgeItem item) => Trade(actor,weapon,item,true,out _);
        public bool Shop(DodgeActor actor,DodgeWeapon weapon,DodgeItem item) => Trade(actor,weapon,item,false,out _);

        internal bool Trade(DodgeActor actor,DodgeWeapon weapon,DodgeItem item,bool sell,out string receipt)
        {
            receipt="请在本队回合准备期间交易";
            int slot=SeatOf(actor);
            if(!actor || !IsHost || !Drafting || slot<0)return false;
            int team=Room.seats[slot].team;
            if(team<0 || team>1 || !OwnRest(actor,team))return false;
            bool gear=weapon!=DodgeWeapon.Standard;
            bool valid=gear ? weapon>=DodgeWeapon.Burst && weapon<=DodgeWeapon.Coil && item==DodgeItem.None
                            : item>=DodgeItem.Soap && item<=DodgeItem.AirHorn;
            if(!valid){receipt="货号无效";return false;}
            string name=gear?DodgeArsenal.Names[(int)weapon]:DodgePartyKit.ItemNames[(int)item];
            int price=sell?SellPrice(weapon,item):ShopPrice(weapon,item);
            if(sell)
            {
                if(gear?actor.Arsenal.Weapon!=weapon:actor.Kit.Item!=item){receipt="未持有「"+name+"」";return false;}
                if(!DodgePartyEffects.CanHandle(actor)){receipt="请等当前动作结束";return false;}
                if(gear)actor.Arsenal.ResetEquipment();else actor.Kit.Grant(DodgeItem.None);
                Room.funds[team]+=price;
            }
            else
            {
                if(Room.funds[team]<price){receipt="队费不足，还差 "+(price-Room.funds[team])+" 币";return false;}
                if(gear)
                {
                    if(actor.Arsenal.Weapon==weapon){receipt="已持有这件武器";return false;}
                    if(!DodgePartyEffects.Instance.IssueWeapon(actor,weapon)){receipt="请等当前动作结束";return false;}
                }
                else
                {
                    if(actor.Kit.Item!=DodgeItem.None){receipt="道具位已满，可先回售手中道具";return false;}
                    actor.Kit.Grant(item);
                }
                Room.funds[team]-=price;
            }
            receipt=(sell?"已回售 ":"已购入 ")+name+(sell?"  +":"  −")+price+" 币  ·  队费 "+Room.funds[team];
            Clubhouse.SetPhase(Page);
            Net.BroadcastLobby();
            return true;
        }
        void BeginLeg(bool carryTraining)
        {
            System.Array.Clear(leavingRoom,0,leavingRoom.Length);
            Room.round++;
            Room.leg++;
            foreach (var seat in Room.seats) { seat.score = seat.hits = 0; seat.inCourt = false; }
            for (int team = 0; team < 2; team++)
            {
                Room.funds[team] = 6 + (carryTraining ? Mathf.Min(1, Room.funds[team]) : 0);
                Room.rerolled[team] = false;
                OfferTeam(team, DodgeTactics.Deal(0));
                if (!Room.seats.Any(s => s.team == team && s.kind == DodgeSeatKind.Human)) LockTeam(team,0);
            }
            TimeLeft = Room.duration;
            Countdown = 3f;
            Page = DodgePage.Staging;
            Paused = settingsOpen = helpOpen = false;
            Message = "";
            ResetWorld(carryTraining);
            ConfigureActors();
            DodgePartyEffects.Instance.StockRooms();
            game.CaptureInput();
            Net.BroadcastLobby();
        }
        void ClearSeries()
        {
            Room.leg = Room.mintWins = Room.peachWins = 0;
            foreach (var seat in Room.seats)
            {
                seat.tactics = 0;
                seat.offer = null;
                seat.pick = -1;
            }
        }
        public string SeriesStanding => DodgeColleges.Cape+"  " + Room.mintWins + "  —  " + Room.peachWins + "  "+DodgeColleges.Ridge;
        string SeriesWinner => Room.mintWins == Room.peachWins ? "系列赛战平" :
            DodgeColleges.Name(Room.mintWins>Room.peachWins?0:1) + "夺冠";
    }
}
