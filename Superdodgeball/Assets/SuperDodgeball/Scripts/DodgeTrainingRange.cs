using UnityEngine;
using UnityEngine.InputSystem;

namespace SuperDodgeball
{
    // Practice takes place on a miniature court. Its two puppets, projectiles and timers
    // belong to the local station; none are match actors or networked pickups.
    public sealed partial class DodgeTrainingRange : MonoBehaviour
    {
        enum Shelf { Weapon, Item, Skill, Tactic }
        static readonly DodgeTrainingRange[] rooms=new DodgeTrainingRange[2];
        static DodgeTrainingRange active;
        public static bool IsOpen => active;
        static readonly string[] aisles={"武器","道具","技能","球队战术"};
        static readonly Color teal=new Color32(55,116,108,255), gold=new Color32(253,190,88,255), coral=new Color32(217,98,69,255);
        const float HalfWidth=1.9f, HalfLength=2.45f;
        Shelf shelf;
        int team,index;
        Transform session,puppet,opponent,hand,aimMark;
        TextMesh counter;
        GUIStyle title,caption;
        bool near;
        int enterFrame;
        DodgeLockerShop returnCounter;
        Vector3 aim,opponentRest;
        DodgeApp App=>DodgeApp.Instance;
        string SampleName=>shelf switch {
            Shelf.Weapon=>DodgeArsenal.Names[index],Shelf.Item=>DodgePartyKit.ItemNames[index+1],
            Shelf.Skill=>index==6?"宙斯化身":DodgePartyKit.SkillNames[index],_=>DodgeTactics.Names[index]};
        int Count=>shelf switch {Shelf.Weapon=>(int)DodgeWeapon.Thunderbolt,Shelf.Item=>DodgePartyKit.ItemNames.Length-1,
            Shelf.Skill=>DodgePartyKit.SkillNames.Length+1,_=>DodgeTactics.Names.Length};

        public static void Build(Transform room,int team)
        {
            var range=new GameObject("球队试训场").AddComponent<DodgeTrainingRange>();
            range.transform.SetParent(room,false);range.transform.localPosition=new Vector3(-7.25f,0,0);
            range.team=team;rooms[team]=range;
            range.BuildCourt();
        }

        Transform Block(Vector3 at,Vector3 scale,Color color)=>DodgePartyVisuals.Part(transform,PrimitiveType.Cube,at,scale,color);
        void BuildCourt()
        {
            Block(new Vector3(0,.045f,0),new Vector3(4.35f,.08f,5.46f),teal);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Block(new Vector3(sign*2.03f,.092f,0),new Vector3(.038f,.008f,5.14f),DodgePartyVisuals.Cream);
                Block(new Vector3(0,.092f,sign*2.57f),new Vector3(4.09f,.008f,.038f),DodgePartyVisuals.Cream);
                Block(new Vector3(sign*1.89f,.61f,2.69f),new Vector3(.07f,1.2f,.07f),DodgePartyVisuals.Dark);
            }
            Block(new Vector3(0,.095f,0),new Vector3(4.1f,.01f,.045f),gold);
            Block(new Vector3(0,.88f,2.69f),new Vector3(3.9f,.59f,.10f),DodgePartyVisuals.Dark);
            DodgeCameraObstacle.Box(transform, "Scoreboard", new Vector3(0, .88f, 2.69f), new Vector3(3.9f, .59f, .10f));
            counter=App.Clubhouse.WorldLabel("Practice scoreboard",transform,new Vector3(0,.90f,2.61f),"训练靶场",.055f,DodgePartyVisuals.Cream);
            var display=DodgeWeaponArt.Model(transform,DodgeWeaponArt.Prop.TrainingDummy);
            display.localPosition=new Vector3(-1.04f,.10f,2.3f);
            var signPost=Block(new Vector3(2.22f,.7f,-.08f),new Vector3(.08f,1.4f,.08f),DodgePartyVisuals.Dark);
            Block(signPost.localPosition+Vector3.up*.6f,new Vector3(.11f,.69f,1.66f),teal);
            DodgeCameraObstacle.Box(transform, "Trial station sign", signPost.localPosition + Vector3.up * .6f, new Vector3(.11f, .69f, 1.66f));
            App.Clubhouse.WorldLabel("Practice station sign",transform,new Vector3(2.30f,1.31f,-.08f),"试训场\nT  免费试用",.044f,Color.white,-90f);
        }
        bool Available()
        {
            if(!App || !App.Initialized || App.Page!=DodgePage.Staging || App.Paused || App.LessonInputLocked || App.LocalSlot<0)return false;
            var actor=App.Actors[App.LocalSlot];
            return actor && App.Room.seats[App.LocalSlot].team==team && DodgeCourt.InRest(actor.transform.position);
        }
        static DodgeTrainingRange Local()
        {
            var app=DodgeApp.Instance;
            if(!app || !app.Initialized || app.LocalSlot<0)return null;
            int team=app.Room.seats[app.LocalSlot].team;
            return team>=0 && team<rooms.Length && rooms[team] && rooms[team].Available()?rooms[team]:null;
        }
        public static bool TryItem(DodgeItem item,DodgeLockerShop origin=null)
        {
            var room=Local();if(!room || item<=DodgeItem.None || (int)item>=DodgePartyKit.ItemNames.Length)return false;
            room.Open(Shelf.Item,(int)item-1,origin);return true;
        }
        public static bool TryWeapon(DodgeWeapon weapon,DodgeLockerShop origin=null)
        {
            var room=Local();if(!room || (int)weapon<0 || (int)weapon>(int)DodgeWeapon.Thunderbolt)return false;
            room.Open(weapon==DodgeWeapon.Thunderbolt?Shelf.Skill:Shelf.Weapon,weapon==DodgeWeapon.Thunderbolt?6:(int)weapon,origin);return true;
        }
        void Open(Shelf tab,int slot,DodgeLockerShop origin=null)
        {
            if(active && active!=this)Close();
            active=this;returnCounter=origin;near=false;enterFrame=Time.frameCount;
            ChangeSample(tab,slot);
        }
        void ChangeSample(Shelf tab,int slot)
        {
            ClearSession();shelf=tab;index=slot;
            session=new GameObject("Local practice only").transform;session.SetParent(transform,false);
            puppet=DodgeWeaponArt.Model(session,DodgeWeaponArt.Prop.TrainingDummy);
            puppet.localPosition=new Vector3(0,.12f,-1.7f);puppet.localRotation=Quaternion.Euler(0,180,0);
            opponent=DodgeWeaponArt.Model(session,DodgeWeaponArt.Prop.TrainingDummy);
            opponentRest=new Vector3(0,.12f,1.53f);opponent.localPosition=opponentRest;
            aim=opponentRest;
            aimMark=new GameObject("Aim cross").transform;aimMark.SetParent(session,false);
            DodgePartyVisuals.Part(aimMark,PrimitiveType.Cube,Vector3.zero,new Vector3(.40f,.015f,.038f),gold);
            DodgePartyVisuals.Part(aimMark,PrimitiveType.Cube,Vector3.zero,new Vector3(.038f,.015f,.40f),gold);
            aimMark.localPosition=aim;
            hand=new GameObject("Practice sample").transform;hand.SetParent(puppet,false);
            hand.localPosition=new Vector3(-.32f,.44f,-.13f);
            if(tab==Shelf.Weapon && index>0)DodgePartyEffects.WorldWeapon(hand,(DodgeWeapon)index).localScale*=.53f;
            else if(tab==Shelf.Item)DodgePartyVisuals.Item(hand,(DodgeItem)(index+1)).localScale*=.63f;
            else if(IsZeus)
            {
                var crown=DodgeWeaponArt.Model(puppet,DodgeWeaponArt.Prop.Laurel);crown.localPosition=Vector3.up*.87f;
                DodgeWeaponArt.Model(hand,DodgeWeaponArt.Prop.Thunderbolt).localScale=Vector3.one*.55f;
            }
            else DodgePartyVisuals.Part(hand,PrimitiveType.Sphere,Vector3.zero,Vector3.one*(Tactic(DodgeTactic.BigBall)?.30f:.22f),gold);
            ResetDrill();
        }
        void ClearSession()
        {
            shots.Clear();
            if(session){session.gameObject.SetActive(false);Destroy(session.gameObject);}
            session=null;
        }
        public static void Close(bool userExit=false)
        {
            if(!active)return;
            var origin=active.returnCounter;
            active.returnCounter=null;
            active.ClearSession();active.counter.text="训练靶场";active.near=false;active=null;
            if(userExit && origin)origin.ResumeAfterPractice();
        }
        void OnDisable(){if(active==this)Close();}
        void OnDestroy(){if(rooms[team]==this)rooms[team]=null;}
        void Update()
        {
            near=false;
            if(!Available()){if(active==this)Close();return;}
            var k=Keyboard.current;var m=Mouse.current;
            if(!active)
            {
                if(DodgeLockerShop.IsOpen)return;
                var local=transform.InverseTransformPoint(App.Actors[App.LocalSlot].transform.position);
                near=Mathf.Abs(local.x)<3.35f && Mathf.Abs(local.z)<2.85f;
                if(near && k!=null && k.tKey.wasPressedThisFrame)Open(Shelf.Weapon,0);
                return;
            }
            if(active!=this || !DodgeGame.InputCaptured || k==null || m==null || enterFrame==Time.frameCount)return;
            if(k.tKey.wasPressedThisFrame){Close(true);return;}
            if(k.tabKey.wasPressedThisFrame){ChangeSample((Shelf)(((int)shelf+1)%4),0);return;}
            int step=(k.eKey.wasPressedThisFrame?1:0)-(k.qKey.wasPressedThisFrame?1:0);
            if(step!=0){ChangeSample(shelf,(index+Count+step)%Count);return;}
            if(k.backspaceKey.wasPressedThisFrame){ChangeSample(shelf,index);return;}
            Vector2 mouse=m.delta.ReadValue()*.012f;
            aim.x=Mathf.Clamp(aim.x+mouse.x,-HalfWidth,HalfWidth);aim.z=Mathf.Clamp(aim.z+mouse.y,-HalfLength,HalfLength);
            aimMark.localPosition=aim;
            var movement=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            DrillStep(Time.deltaTime,Vector2.ClampMagnitude(movement,1f),m.rightButton.isPressed,k.spaceKey.wasPressedThisFrame,k.fKey.wasPressedThisFrame || k.rKey.wasPressedThisFrame,m.leftButton.wasPressedThisFrame);
        }

        internal static bool FrameCamera(Camera lens)
        {
            if(!active || !lens)return false;
            var root=active.transform;
            Vector3 eye=root.TransformPoint(new Vector3(0,3.85f,-4.08f)), look=root.TransformPoint(new Vector3(0,.16f,.16f));
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye,Vector3.up));lens.fieldOfView=68f;
            return true;
        }
        void OnGUI()
        {
            if(active!=this && !near)return;
            if(title==null)
            {
                var font=DodgeApp.CreateUiFont(23);
                title=new GUIStyle(GUI.skin.label){font=font,fontSize=21,fontStyle=FontStyle.Bold};
                caption=new GUIStyle(GUI.skin.label){font=font,fontSize=15,wordWrap=true};
                title.normal.textColor=DodgePartyVisuals.Cream;caption.normal.textColor=Color.white;
            }
            var matrix=GUI.matrix;int depth=GUI.depth;GUI.depth=-30;
            float scale=Mathf.Min(Screen.width/1000f,Screen.height/650f);
            GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,Vector3.one*scale);
            if(active==this)
            {
                GUI.Box(new Rect(18,16,410,170),"");
                GUI.Label(new Rect(32,23,390,32),aisles[(int)shelf]+"  /  "+SampleName,title);
                GUI.Label(new Rect(32,60,380,42),Hint(),caption);
                GUI.Label(new Rect(32,104,380,28),"Tab 换类别   Q / E 换样品   T / Esc "+(returnCounter?"返回商品":"返回休息室"),caption);
                GUI.Label(new Rect(32,132,380,45),"WASD 移动人偶   鼠标瞄准   左键投掷\n右键蓄力   空格闪躲   F 使用   退格重置",caption);
            }
            else
            {
                float x=(Screen.width/scale-200)*.5f,y=Screen.height/scale-76;
                GUI.Box(new Rect(x,y,200,43),""); GUI.Label(new Rect(x+14,y+5,180,32),"T   进入免费试训场",title);
            }
            GUI.depth=depth;GUI.matrix=matrix;
        }
    }
}
