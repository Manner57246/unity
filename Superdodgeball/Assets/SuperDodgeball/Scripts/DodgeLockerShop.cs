using UnityEngine;
using UnityEngine.InputSystem;

namespace SuperDodgeball
{
    public sealed partial class DodgeClubhouse
    {
        void BuildLockerShop(Transform room,int team)
        {
            var kiosk=new GameObject("球队装备部").transform;
            kiosk.SetParent(room,false);
            kiosk.localPosition=new Vector3(7.55f,0,0);
            kiosk.localRotation=Quaternion.Euler(0,90,0);
            var cabinet=new CourtSketchMesh();
            int enamel=team==0?Blue:Rust;
            cabinet.Box(Deep,new Vector3(0,1.68f,.10f),new Vector3(5.28f,3.36f,.18f));
            cabinet.Box(enamel,new Vector3(0,3.12f,-.09f),new Vector3(5.3f,.48f,.26f));
            cabinet.Box(Wood,new Vector3(0,.57f,-.78f),new Vector3(5.16f,1.1f,.70f));
            cabinet.Box(Linen,new Vector3(0,1.15f,-.78f),new Vector3(5.34f,.13f,.86f));
            for(int i=0;i<2;i++)
            {
                float y=1.32f+i*.79f;
                cabinet.Box(Honey,new Vector3(0,y,-.18f),new Vector3(5.14f,.09f,.51f));
                cabinet.Box(Sun,new Vector3(0,y-.04f,-.39f),new Vector3(5.02f,.036f,.02f));
            }
            for(int i=0;i<6;i++)cabinet.Box(DeepWood,new Vector3(-2.5f+i,.6f,-1.137f),new Vector3(.023f,.9f,.02f));
            roomMeshes.Add(cabinet.BakeSurfaces("Enamel shop counter and display shelves",kiosk,RoomFinish));
            Block(kiosk,"Shop counter",new Vector3(0,.57f,-.78f),new Vector3(5.16f,1.1f,.70f));
            DodgeCameraObstacle.Box(kiosk, "Stocked shelving", new Vector3(0, 1.68f, -.15f), new Vector3(5.34f, 3.36f, .78f));
            DodgeCameraObstacle.Box(kiosk, "Counter top", new Vector3(0, 1.15f, -.78f), new Vector3(5.34f, .13f, .86f));
            WorldLabel("Shop fascia",kiosk,new Vector3(0,3.11f,-.24f),"校 队 装 备 部",.077f,Color.white);
            WorldLabel("Counter service",kiosk,new Vector3(0,.79f,-1.15f),"E 逛商店    ·    购买  /  回售  /  试用",.041f,Color.white);
            for(int i=0;i<8;i++)
            {
                var model=i<4?DodgePartyEffects.WorldWeapon(kiosk,(DodgeWeapon)(i+1)):
                    DodgePartyVisuals.Item(kiosk,new[]{DodgeItem.ThunderPill,DodgeItem.Tea,DodgeItem.AirHorn,DodgeItem.SprintShot}[i-4]);
                model.localPosition=new Vector3(-1.86f+(i%4)*1.23f,i<4?1.70f:2.47f,-.22f);
                model.localRotation=Quaternion.Euler(0,25,i<4?42:0);
                model.localScale*=i<4?.55f:.49f;
            }
            kiosk.gameObject.AddComponent<DodgeLockerShop>().Initialize(team);
        }
    }

    [DefaultExecutionOrder(-200)]
    public sealed partial class DodgeLockerShop : MonoBehaviour
    {
        static readonly DodgeLockerShop[] counters=new DodgeLockerShop[2];
        static DodgeLockerShop current;
        static int escapeAt=-1;
        public static bool IsOpen=>current;
        public static bool ConsumesEscape=>IsOpen || Time.frameCount==escapeAt;
        static readonly string[] weaponDetails={
            "","一次连发五颗球。","命中后把对手掀上半空。","挥棒击球，可把来球打回去。","近距离挥锤震退对手。",
            "举起发射器瞄准，爆风波及附近对手。","抛出后约三秒爆炸。","趁裁判走神按 R 引爆，自己也会飞回半场。","投掷沉重钢卷，把对手压扁。"};
        static readonly string[] itemDetails={"","洗掉身上的污渍。","放下香蕉皮，踩中会滑倒。","放出假人吸引对手注意。",
            "给裁判送茶，延长他下一次摸鱼。","穿上弹簧鞋，强化下一次飞扑。","啃下药丸增强投掷力量，身体变宽，反应变慢。裁判看见会判罚。",
            "十秒内速度翻倍，结束后原地喘气两秒。裁判看见会判罚。","下一次普通投球会加发一颗斜球。","吹开附近飞来的普通球。"};
        int team,index=1,round,pending=-1;
        bool goods,near,success;
        string receipt="";
        Font font;
        readonly GUIStyle[] styles=new GUIStyle[4];
        static int nextRequest;
        static readonly Color Navy=new Color32(27,62,63,255), Paper=new Color32(247,235,208,255), OrangeInk=new Color32(246,169,91,255);
        DodgeApp App=>DodgeApp.Instance;
        DodgeWeapon Weapon=>goods?DodgeWeapon.Standard:(DodgeWeapon)index;
        DodgeItem Item=>goods?(DodgeItem)index:DodgeItem.None;
        public void Initialize(int side){team=side;counters[side]=this;}
        void OnDestroy(){if(counters[team]==this)counters[team]=null;}
        void OnDisable(){near=false;if(current==this)Close(false);}
        internal static Vector3 CounterSpot(int team) => counters[team].transform.TransformPoint(new Vector3(0,.05f,-2.0f));
        public static bool InReach(DodgeActor actor,int team)
        {
            if(!actor || team<0 || team>1 || !counters[team])return false;
            var p=counters[team].transform.InverseTransformPoint(actor.transform.position);
            return Mathf.Abs(p.x)<3.05f && p.z<-.65f && p.z> -4.25f && Mathf.Abs(p.y)<2.5f;
        }
        void Update()
        {
            var app=App;
            near=app && app.Initialized && app.Drafting && !app.Paused && !app.LessonInputLocked && app.Room.seats[app.LocalSlot].team==team &&
                InReach(app.Actors[app.LocalSlot],team) && !DodgeTrainingRange.IsOpen;
            if(current==this)
            {
                if(escapeAt==Time.frameCount)return;
                if(!near || app.Room.round!=round)Close(app && app.Walkable && !app.Paused);
                else if(Keyboard.current!=null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
                {escapeAt=Time.frameCount;Close(true);}
            }
            else if(!current && near && DodgeGame.InputCaptured && Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame)
                OpenCatalogue();
        }
        void OpenCatalogue()
        {
            if(!near || current)return;
            current=this;round=App.Room.round;receipt="";pending=-1;
            DodgeGame.Instance.UnlockInput();
        }
        void SelectStock(bool consumables,int product){goods=consumables;index=product;}
        void TrySample()
        {
            Close(true);
            bool trying=goods?DodgeTrainingRange.TryItem(Item,this):DodgeTrainingRange.TryWeapon(Weapon,this);
            if(!trying){current=this;DodgeGame.Instance.UnlockInput();success=false;receipt="训练位暂不可用，请稍后再试";}
        }
        internal void ResumeAfterPractice()
        {
            if(!isActiveAndEnabled || !App || !App.Initialized || !App.Drafting || App.Paused || App.LocalSlot<0 ||
                round!=App.Room.round || App.Room.seats[App.LocalSlot].team!=team || !InReach(App.Actors[App.LocalSlot],team))return;
            current=this;near=true;escapeAt=Time.frameCount;
            DodgeGame.Instance.UnlockInput();
        }
        void Close(bool capture)
        {
            current=null;pending=-1;
            if(capture && DodgeGame.Instance)DodgeGame.Instance.CaptureInput();
        }

        void Checkout(bool sell)
        {
            if(pending>=0)return;
            pending=++nextRequest;
            if(App.IsClient){App.Net.SendShopOrder(round,pending,Weapon,Item,sell);return;}
            bool ok=App.Trade(App.Actors[App.LocalSlot],Weapon,Item,sell,out var message);
            Receive(round,pending,ok,message);
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static System.Action<int,int,bool,string> ReceiptObserver;
#endif
        internal static void Receive(int orderRound,int request,bool ok,string message)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ReceiptObserver?.Invoke(orderRound,request,ok,message);
#endif
            if(!current || current.round!=orderRound || current.pending!=request)return;
            current.pending=-1; current.success=ok; current.receipt=message;
            DodgeGame.Instance.PlayTone(ok?810:170,ok?.12f:.08f,.12f);
        }

        void Paint(Rect r,Color c)
        {
            var old=GUI.color;GUI.color=c;
            GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
        }
        GUIStyle Style(int i)
        {
            if(styles[i]!=null)return styles[i];
            if(!font)font=DodgeApp.CreateUiFont(24);
            var style=new GUIStyle(GUI.skin.label){font=font,fontSize=i==0?32:i==1?22:i==2?17:15,
                fontStyle=i<2?FontStyle.Bold:FontStyle.Normal,alignment=TextAnchor.MiddleLeft,wordWrap=true};
            style.padding=new RectOffset(0,0,0,0);
            return styles[i]=style;
        }
        void Label(Rect rect,string text,int size,Color color)
        {
            var style=Style(size);style.normal.textColor=color;GUI.Label(rect,text,style);
        }
        bool Button(Rect rect,string text,bool selected=false)
        {
            bool hover=rect.Contains(Event.current.mousePosition);
            Paint(rect,selected?OrangeInk:hover?new Color32(228,227,202,255):new Color32(234,226,206,255));
            Label(new Rect(rect.x+12,rect.y,rect.width-16,rect.height),text,2,Navy);
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }
        void OnGUI()
        {
            if(!near || !App || App.Paused)return;
            var old=GUI.matrix;int depth=GUI.depth;GUI.depth=-42;
            float scale=Mathf.Min(Screen.width/1024f,Screen.height/640f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1024*scale)/2,(Screen.height-640*scale)/2),Quaternion.identity,Vector3.one*scale);
            if(current==this)DrawCatalogue();
            else if(!current)
            {
                var rect=new Rect(397,516,230,40);Paint(rect,Navy);Label(new Rect(420,516,194,40),"E  ·  打开球队装备部",2,Paper);
            }
            GUI.matrix=old;GUI.depth=depth;
        }
        void DrawCatalogue()
        {
            Paint(new Rect(82,36,860,568),Paper);
            Paint(new Rect(82,36,860,70),Navy);
            Label(new Rect(106,45,460,52),"球队装备部",0,Paper);
            Label(new Rect(612,48,178,46),"队费  "+App.Room.funds[team]+" 币",1,OrangeInk);
            if(Button(new Rect(808,52,108,40),"离开  Esc")){Close(true);return;}
            if(Button(new Rect(106,124,132,40),"武器",!goods) && goods)SelectStock(false,1);
            if(Button(new Rect(246,124,132,40),"道具",goods) && !goods)SelectStock(true,1);
            int count=goods?(int)DodgeItem.AirHorn:(int)DodgeWeapon.Coil;
            for(int i=1;i<=count;i++)
            {
                var w=goods?DodgeWeapon.Standard:(DodgeWeapon)i;
                var item=goods?(DodgeItem)i:DodgeItem.None;
                string title=goods?DodgePartyKit.ItemNames[i]:DodgeArsenal.Names[i];
                if(Button(new Rect(106,176+(i-1)*39,272,35),title+"   "+DodgeApp.ShopPrice(w,item)+" 币",i==index))SelectStock(goods,i);
            }
            string name=goods?DodgePartyKit.ItemNames[index]:DodgeArsenal.Names[index];
            var actor=App.Actors[App.LocalSlot];
            Label(new Rect(412,134,490,54),name,0,Navy);
            Paint(new Rect(412,195,491,2),Navy);
            Label(new Rect(412,209,480,82),goods?itemDetails[index]:weaponDetails[index],1,Navy);
            Label(new Rect(412,302,490,46),"当前武器   "+DodgeArsenal.Names[(int)actor.Arsenal.Weapon]+"     道具   "+DodgePartyKit.ItemNames[(int)actor.Kit.Item],2,Navy);
            Label(new Rect(412,357,478,55),goods?"每人可携带一件道具。":"买入后立即装备，原武器会掉在脚边。",2,Navy);
            bool enabled=GUI.enabled; GUI.enabled=enabled && pending<0;
            if(Button(new Rect(412,437,145,47),"购买  "+DodgeApp.ShopPrice(Weapon,Item)+" 币",true))Checkout(false);
            if(Button(new Rect(566,437,145,47),"回售  "+DodgeApp.SellPrice(Weapon,Item)+" 币"))Checkout(true);
            if(Button(new Rect(720,437,183,47),"去训练场试用"))
                TrySample();
            GUI.enabled=enabled;
            string feedback=pending>=0?"正在结算…":receipt;
            if(feedback.Length>0)
            {
                Paint(new Rect(106,548,797,39),success?Navy:new Color32(120,68,47,255));
                Label(new Rect(118,548,776,39),feedback,2,Color.white);
            }
        }
    }
}
