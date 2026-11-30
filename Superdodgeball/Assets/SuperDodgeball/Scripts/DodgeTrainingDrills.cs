using System;
using System.Collections.Generic;
using UnityEngine;

namespace SuperDodgeball
{
    public sealed partial class DodgeTrainingRange
    {
        sealed class Shot
        {
            public Transform model;
            public DodgeWeapon kind;
            public Vector3 speed;
            public float age;
            public bool incoming,bounced;
        }
        readonly List<Shot> shots=new();
        static readonly string[] weaponTips={
            "瞄准木人投球，按住右键再出手可提高球速。","左键发出五连射，移动准星可以扫射。",
            "保龄球命中后会把木人高高掀起。","走近木人挥棒；也可把它投来的球打回去。",
            "走近木人挥锤，观察压扁后的回弹。","瞄准木人或它身边的地面，测试爆炸半径。",
            "把炸弹投向木人脚边，三秒后爆炸。","靠近木人按 R 引爆背心，人偶会被震回起点。",
            "把钢卷扔向木人，观察六秒压扁效果。"};
        static readonly string[] itemTips={
            "人偶脸上沾了蛋液，按 F 用肥皂洗掉。","瞄准移动木人的路线，按 F 放香蕉皮。",
            "按 F 放替身，看看对面下一球打向谁。","按 F 递奶茶，看靶场裁判的摸鱼计时。",
            "按 F 穿鞋，空格飞扑试试更远的落点。","按 F 啃药丸，人偶变宽，用 WASD 感受转向，再投一球。",
            "按 F 加速十秒，跑完后会喘气两秒。","按 F 吃樱桃，下一次普通投掷会多出一颗球。",
            "等来球接近，按 F 用气喇叭把它吹开。"};
        bool IsZeus=>shelf==Shelf.Skill && index==6;
        bool Skill(DodgeSkill value)=>shelf==Shelf.Skill && index==(int)value;
        bool Tactic(DodgeTactic value)=>shelf==Shelf.Tactic && index==(int)value;
        DodgeItem SelectedItem=>shelf==Shelf.Item?(DodgeItem)(index+1):DodgeItem.None;
        DodgeWeapon SelectedWeapon=>shelf==Shelf.Weapon?(DodgeWeapon)index:IsZeus && time<zeusEnd?DodgeWeapon.Thunderbolt:DodgeWeapon.Standard;
        string Hint()=>shelf switch {Shelf.Weapon=>weaponTips[index],Shelf.Item=>itemTips[index],Shelf.Tactic=>DodgeTactics.Details[index].Replace("\n","，"),
            _=>IsZeus?"右键蓄力腾空，左键掷雷；化身持续25秒。":DodgePartyKit.SkillDetails[index]+(Skill(DodgeSkill.RubberWaist)?" · 按住 A / D 侧弯":"")};

        float time,charge,nextAttack,actionAt,queuedPower,burstAt,sprintEnd,restEnd,bulkEnd,biteAt,teaEnd,vestAt,vestRecover;
        float flatEnd,launchAt,kick,diveAt,diveNext,relayEnd,counterEnd,shoeEnd,enemyNext,zeusEnd;
        int volley,hits;
        bool doubleShot,secondJump,warning,dirtyFace;
        Vector3 puppetVelocity,home,opponentPosition;
        Transform mud,decoy,peel;
        float decoyEnd,peelEnd;
        string feedback;
        void ResetDrill()
        {
            time=charge=nextAttack=queuedPower=burstAt=sprintEnd=restEnd=bulkEnd=teaEnd=vestRecover=flatEnd=kick=relayEnd=counterEnd=shoeEnd=0;
            actionAt=biteAt=vestAt=-1;launchAt=diveAt=-10;diveNext=0;volley=hits=0;secondJump=doubleShot=false;
            warning=Skill(DodgeSkill.GoodBehaviour);dirtyFace=SelectedItem==DodgeItem.Soap;
            enemyNext=1.65f;zeusEnd=IsZeus?DodgeZeus.Duration:0;
            home=puppet.localPosition;opponentPosition=opponentRest;puppetVelocity=Vector3.zero;
            decoy=peel=mud=null;
            if(dirtyFace)mud=DodgePartyVisuals.Part(puppet,PrimitiveType.Sphere,new Vector3(0,.78f,-.17f),new Vector3(.32f,.2f,.10f),gold);
            feedback="";UpdateCounter();
        }
        void UpdateCounter()
        {
            if(SelectedItem==DodgeItem.Tea)
                counter.text=time<teaEnd?"裁判喝茶   "+Mathf.CeilToInt(teaEnd-time):"裁判巡视";
            else if(Skill(DodgeSkill.GoodBehaviour))
                counter.text=warning?"警告消退   "+Mathf.CeilToInt(Mathf.Max(0,15-time)):"警告已消退";
            else if(time<sprintEnd)counter.text="双倍速度   "+Mathf.CeilToInt(sprintEnd-time);
            else if(time<restEnd)counter.text="喘气   "+Mathf.CeilToInt(restEnd-time);
            else if(IsZeus)counter.text=time<zeusEnd?"宙斯   "+Mathf.CeilToInt(zeusEnd-time):"化身结束 · 退格再试";
            else counter.text=hits+" 次命中   "+feedback;
        }
        void DrillStep(float dt,Vector2 move,bool aiming,bool jump,bool use,bool fire)
        {
            time+=dt;
            bool diving=time-diveAt<.66f;
            bool recovering=(time>=sprintEnd && time<restEnd) || time<vestRecover;
            if(jump && !recovering && !diving && (time>=diveNext || Tactic(DodgeTactic.SpringKnees) && !secondJump && time-diveAt<.95f))
            {
                secondJump=time<diveNext;diveAt=time;diving=true;diveNext=time+(time<relayEnd?.8f:1.95f);
                if(time<shoeEnd){shoeEnd=0;diveNext-=.18f;puppetVelocity=Vector3.forward*3.8f;}
                if(Skill(DodgeSkill.CounterThrow))counterEnd=time+.66f+2.2f;
            }
            float speed=time<sprintEnd?2.8f:1.4f;
            if(aiming)speed*=Tactic(DodgeTactic.ChargeRun)?.70f:.40f;
            if(Skill(DodgeSkill.GuiltySprint) && puppet.localPosition.z>0 && move.y<0)speed*=1.4f;
            Vector3 motion=new Vector3(move.x,0,move.y)*speed;
            if(diving)motion+=new Vector3(move.x,0,move.y==0?1:move.y).normalized*1.7f;
            puppetVelocity=recovering?Vector3.zero:Vector3.MoveTowards(puppetVelocity,motion,dt*(time<bulkEnd?4:12));
            Vector3 p=puppet.localPosition+puppetVelocity*dt;
            charge=aiming?Mathf.MoveTowards(charge,1,dt/(IsZeus?DodgeZeus.ChargeSeconds:1.25f)):fire?charge:0;
            float jumpHeight=diving?.52f*Mathf.Sin(Mathf.PI*(time-diveAt)/.66f):0;
            p=new Vector3(Mathf.Clamp(p.x,-HalfWidth,HalfWidth),.12f+jumpHeight+(IsZeus && time<zeusEnd?.92f*charge:0),Mathf.Clamp(p.z,-HalfLength,HalfLength));
            puppet.localPosition=p;
            float lean=Skill(DodgeSkill.RubberWaist)?-move.x*44f:0;
            var direction=aim-p;direction.y=0;
            if(direction.sqrMagnitude>.002f)puppet.localRotation=Quaternion.LookRotation(-direction)*Quaternion.Euler(-28*jumpHeight,0,lean);
            float size=Tactic(DodgeTactic.SmallTeam)?.8f:1;
            puppet.localScale=new Vector3(size*(time<bulkEnd?1.6f:1),size*(time<vestRecover?.38f:1),size);
            if(time>=biteAt && biteAt>=0){biteAt=-1;bulkEnd=time+DodgePartyKit.BulkSeconds;}
            if(use && SelectedItem!=DodgeItem.None)UsePracticeItem();
            if((use || fire) && SelectedWeapon==DodgeWeapon.Vest && time>=nextAttack && time>=vestRecover)
            {vestAt=time+1.2f;nextAttack=vestAt+3.2f;feedback="引信启动";}
            if(vestAt>=0 && time>=vestAt)
            {
                vestAt=-1;Blast(p,DodgeWeapon.Vest);puppet.localPosition=home;puppetVelocity=Vector3.zero;vestRecover=time+3.2f;
            }
            if(fire && SelectedWeapon!=DodgeWeapon.Vest && time>=nextAttack && !recovering)
            {
                float delay=Skill(DodgeSkill.QuickPitch)?.16f:.22f;
                if(time<counterEnd){delay*=.55f;counterEnd=0;}
                actionAt=time+delay;nextAttack=time+(SelectedWeapon==DodgeWeapon.Burst?2.2f:.72f);
                queuedPower=charge;charge=0;
            }
            if(actionAt>=0 && time>=actionAt){actionAt=-1;Act();}
            if(volley>0 && time>=burstAt){Shoot(DodgeWeapon.Burst);volley--;burstAt=time+.10f;}
            if(Skill(DodgeSkill.GoodBehaviour) && warning && time>=15)warning=false;
            if(selectedIncoming && time>=enemyNext){EnemyBall();enemyNext=time+2.3f;}
            if(decoy && time>decoyEnd){Destroy(decoy.gameObject);decoy=null;}
            if(peel && time>peelEnd){Destroy(peel.gameObject);peel=null;}
            if(SelectedItem==DodgeItem.Banana)opponentPosition.x=Mathf.Sin(time*1.2f)*.85f;
            if(peel && (opponentPosition-peel.localPosition).sqrMagnitude<.48f)
            {Destroy(peel.gameObject);peel=null;Hit(DodgeWeapon.Bowling);}
            kick=Mathf.MoveTowards(kick,0,dt*1.2f);
            var offset=new Vector3(0,0,kick*.42f);
            if(time-launchAt<1)offset.y+=1.15f*Mathf.Sin(Mathf.PI*(time-launchAt));
            opponent.localPosition=opponentPosition+offset;
            opponent.localRotation=Quaternion.Euler(-Mathf.Min(80,kick*56),0,0);
            float rebound=Mathf.Clamp01((time-flatEnd+.65f)/.65f);
            opponent.localScale=Vector3.Lerp(new Vector3(1.35f,.14f,1.35f),Vector3.one,rebound);
            TickShots(dt);
            UpdateCounter();
        }
        bool selectedIncoming=> SelectedItem==DodgeItem.AirHorn || SelectedItem==DodgeItem.Decoy || SelectedWeapon==DodgeWeapon.Bat ||
            Skill(DodgeSkill.DiveRelay) || Skill(DodgeSkill.RubberWaist);
        void UsePracticeItem()
        {
            if(time<nextAttack)return;
            nextAttack=time+.45f;
            switch(SelectedItem)
            {
                case DodgeItem.Soap:
                    if(dirtyFace){dirtyFace=false;if(mud)Destroy(mud.gameObject);Foam(puppet.localPosition,9);feedback="已洗净";}break;
                case DodgeItem.ThunderPill:
                    if(time>=bulkEnd && biteAt<0){biteAt=time+.51f;feedback="肌肉膨胀";Foam(puppet.localPosition,5);}break;
                case DodgeItem.SprintShot:
                    if(time>=restEnd){sprintEnd=time+10;restEnd=sprintEnd+2;}break;
                case DodgeItem.Tea:teaEnd=time+6;break;
                case DodgeItem.SpringShoes:shoeEnd=time+20;feedback="弹簧就绪";break;
                case DodgeItem.Cherries:doubleShot=true;feedback="双响就绪";break;
                case DodgeItem.Banana:
                    if(peel)Destroy(peel.gameObject);
                    peel=DodgeWeaponArt.Model(session,DodgeWeaponArt.Prop.Peel);peel.localPosition=aim;peelEnd=time+12;break;
                case DodgeItem.Decoy:
                    if(decoy)Destroy(decoy.gameObject);
                    decoy=DodgeWeaponArt.Model(session,DodgeWeaponArt.Prop.TrainingDummy);
                    decoy.localPosition=puppet.localPosition+Vector3.right*.70f;decoyEnd=time+7;break;
                case DodgeItem.AirHorn:
                    Foam(puppet.localPosition,10);
                    foreach(var shot in shots)if(shot.incoming && Vector3.Distance(shot.model.localPosition,puppet.localPosition)<2)
                    {shot.incoming=false;shot.speed=-shot.speed;feedback="已吹回来球";}break;
            }
        }
        void Act()
        {
            var kind=SelectedWeapon;
            if(DodgeCombat.IsMelee(kind))
            {
                Vector3 gap=opponent.localPosition-puppet.localPosition, facing=aim-puppet.localPosition;facing.y=gap.y=0;
                hand.localRotation=Quaternion.Euler(0,(int)(time*100)%2==0?78:-65,0);
                Foam(puppet.localPosition+facing.normalized*.45f,2);
                if(gap.magnitude<1.35f && Vector3.Dot(gap.normalized,facing.normalized)>.35f)Hit(kind);
                else feedback="再靠近一些";
                if(kind==DodgeWeapon.Bat)
                    foreach(var shot in shots)if(shot.incoming && Vector3.Distance(shot.model.localPosition,puppet.localPosition)<1.4f)
                    {shot.incoming=false;shot.speed=(opponent.localPosition+Vector3.up*.35f-shot.model.localPosition).normalized*7;}
                return;
            }
            if(kind==DodgeWeapon.Burst){volley=5;burstAt=time;return;}
            Shoot(kind);
            if(doubleShot){doubleShot=false;var s=Shoot(kind);s.speed=Quaternion.Euler(0,11,0)*s.speed;feedback="双响";}
        }
        Shot Shoot(DodgeWeapon kind)
        {
            Vector3 from=puppet.localPosition+Vector3.up*.42f;
            var goal=aim+Vector3.up*(Tactic(DodgeTactic.BounceBall)?-.06f:.38f);
            float speed=Mathf.Lerp(6.3f,12.2f,queuedPower)*(time<bulkEnd?1.3f:1);
            var s=new Shot{kind=kind};
            switch(kind)
            {
                case DodgeWeapon.Rocket:s.model=DodgeWeaponArt.Model(session,DodgeWeaponArt.Prop.Rocket);s.model.localScale=Vector3.one*.43f;break;
                case DodgeWeapon.Bomb:s.model=DodgeWeaponArt.Model(session,DodgeWeaponArt.Prop.Timer);s.model.localScale=Vector3.one*.5f;break;
                case DodgeWeapon.Coil:s.model=DodgeWeaponArt.Model(session,DodgeWeaponArt.Prop.Coil);s.model.localScale=Vector3.one*.5f;break;
                case DodgeWeapon.Thunderbolt:s.model=DodgeWeaponArt.Model(session,DodgeWeaponArt.Prop.Thunderbolt);s.model.localScale=Vector3.one*.55f;break;
                default:s.model=DodgePartyVisuals.Part(session,PrimitiveType.Sphere,Vector3.zero,Vector3.one*(Tactic(DodgeTactic.BigBall)?.32f:kind==DodgeWeapon.Bowling?.36f:.24f),kind==DodgeWeapon.Bowling?DodgeArsenal.BowlingColor:gold);break;
            }
            Vector3 delta=goal-from;float flight=Mathf.Max(.1f,delta.magnitude/speed);
            s.speed=delta/flight;
            if(kind==DodgeWeapon.Bomb){flight=Mathf.Max(.52f,flight);s.speed=(aim-from)/flight+Vector3.up*(2.4f*flight);}
            else if(kind!=DodgeWeapon.Rocket && kind!=DodgeWeapon.Thunderbolt)s.speed+=Vector3.up*2.4f*flight;
            s.model.localPosition=from;
            if(s.speed.sqrMagnitude>.001f)s.model.localRotation=Quaternion.LookRotation(s.speed);
            shots.Add(s);return s;
        }
        void EnemyBall()
        {
            Vector3 from=opponent.localPosition+Vector3.up*.4f;
            Vector3 toward=(decoy?decoy.localPosition:puppet.localPosition)+Vector3.up*.36f;
            var s=new Shot{kind=DodgeWeapon.Standard,incoming=true,speed=(toward-from).normalized*2.8f,
                model=DodgePartyVisuals.Part(session,PrimitiveType.Sphere,from,Vector3.one*.22f,coral)};
            shots.Add(s);
        }
        void TickShots(float dt)
        {
            for(int i=shots.Count-1;i>=0;i--)
            {
                var s=shots[i];s.age+=dt;
                var p=s.model.localPosition;var kind=s.kind;
                bool bomb=kind==DodgeWeapon.Bomb, guided=Tactic(DodgeTactic.FinalBall) && !s.incoming;
                Vector3 target=(s.incoming?(decoy?decoy.localPosition:puppet.localPosition):opponent.localPosition)+Vector3.up*.38f;
                if(guided && !s.bounced && Vector3.Dot(target-p,s.speed)>0)
                    s.speed=Vector3.RotateTowards(s.speed,(target-p).normalized*s.speed.magnitude,1.65f*dt,0);
                Vector3 dest=p+s.speed*dt;
                bool live=kind==DodgeWeapon.Rocket || kind==DodgeWeapon.Thunderbolt;
                if(!s.incoming && !live)s.speed+=Vector3.down*4.8f*dt;
                Vector3 segment=dest-p;
                var nearest=p+segment*Mathf.Clamp01(Vector3.Dot(target-p,segment)/Mathf.Max(.00001f,segment.sqrMagnitude));
                bool touches=Vector3.Distance(nearest,target)<(Tactic(DodgeTactic.BigBall)?.46f:.39f);
                if(s.incoming && touches && (time-diveAt<.66f || Skill(DodgeSkill.RubberWaist) && Mathf.Abs(puppetVelocity.x)>.25f))
                {
                    touches=false;feedback="闪过来球";if(Skill(DodgeSkill.DiveRelay)){relayEnd=time+2.2f;diveNext=time+.15f;}
                }
                bool floor=dest.y<.17f, wall=Mathf.Abs(dest.x)>2.05f || Mathf.Abs(dest.z)>2.55f;
                dest.x=Mathf.Clamp(dest.x,-2.05f,2.05f);dest.z=Mathf.Clamp(dest.z,-2.55f,2.55f);
                bool ended=false;
                if(bomb)
                {
                    if(floor || wall){dest.y=Mathf.Max(.17f,dest.y);s.speed=Vector3.zero;}
                    if(s.age>=3){Blast(dest,kind);ended=true;}
                }
                else if(touches || floor || wall)
                {
                    if(live)Blast(dest,kind);
                    else if(touches && !s.incoming)Hit(kind);
                    else if(touches)feedback=decoy?"替身挡球":"人偶中球";
                    ended=true;
                    if(!touches && floor && Tactic(DodgeTactic.BounceBall) && !s.bounced)
                    {ended=false;s.bounced=true;dest.y=.18f;s.speed.y=3.2f;Foam(dest,4);}
                }
                s.model.localPosition=dest;
                if(!ended && s.age<5)continue;
                Destroy(s.model.gameObject);shots.RemoveAt(i);
            }
        }
        void Blast(Vector3 p,DodgeWeapon kind)
        {
            float radius=DodgePartyEffects.BlastRadius(kind,queuedPower)*.38f;
            Foam(p,14);
            if(kind==DodgeWeapon.Thunderbolt)
            {
                var fx=new GameObject("Practice lightning").transform;fx.SetParent(session,false);fx.localPosition=p;
                DodgeStorm.Impact(fx,Vector3.up,.8f);Destroy(fx.gameObject,1f);
            }
            else
            {
                var fx=new GameObject("Practice smoke").transform;fx.SetParent(session,false);fx.localPosition=p;
                DodgeWeaponVfx.Emit(fx,false,true);Destroy(fx.gameObject,1.8f);
            }
            if(Vector3.Distance(p,opponent.localPosition+Vector3.up*.26f)<=radius)Hit(kind);
            else feedback="爆风落空";
        }
        void Foam(Vector3 p,int count)=>DodgeGame.Instance.EmitFoam(transform.TransformPoint(p),Vector3.up,count,.65f);
        void Hit(DodgeWeapon kind)
        {
            hits++;feedback=kind==DodgeWeapon.Coil?"压扁六秒":kind==DodgeWeapon.Bowling?"腾空":"命中";
            kick=DodgeCombat.IsMelee(kind) || kind==DodgeWeapon.Vest?1.8f:1;
            if(kind==DodgeWeapon.Bowling)launchAt=time;
            if(kind==DodgeWeapon.Coil || kind==DodgeWeapon.Hammer)flatEnd=time+(kind==DodgeWeapon.Coil?6:3);
            Foam(opponent.localPosition,4);
        }
        internal static void CheckSession(DodgeApp app,Action<bool,string> check)
        {
            var actor=app.Actors[app.LocalSlot];var seat=app.Room.seats[app.LocalSlot];
            int funds=app.Room.funds[seat.team],ammo=actor.Arsenal.Charges,skills=actor.Kit.Skills;
            var weapon=actor.Arsenal.Weapon;var item=actor.Kit.Item;
            check(TryWeapon(DodgeWeapon.Bowling),"Practice court opens from the changing room");
            var room=active;
            try
            {
                room.Act();
                for(int i=0;i<80 && room.hits==0;i++)room.DrillStep(.02f,Vector2.zero,false,false,false,false);
                check(room.hits>0 && room.launchAt>=0,"A practice bowling shot hits and lifts its dummy");
                check(TryItem(DodgeItem.SprintShot),"Shop sample opens the injected sprint drill");
                room.UsePracticeItem();check(room.sprintEnd==10 && room.restEnd==12,"Trial syringe has sprint and recovery");
                room.DrillStep(.5f,Vector2.zero,false,false,false,true);
                check(room.actionAt>=0,"Players can throw while the trial sprint is active");
                room.time=room.sprintEnd;
                room.DrillStep(.02f,Vector2.right,false,true,false,true);
                check(room.puppetVelocity==Vector3.zero && room.diveAt<0,"Trial sprint recovery holds the player in place");
                room.ChangeSample(Shelf.Skill,6);check(room.IsZeus && room.zeusEnd==DodgeZeus.Duration,"Zeus available in trial");
                room.ChangeSample(Shelf.Tactic,(int)DodgeTactic.SmallTeam);room.DrillStep(.02f,Vector2.zero,false,false,false,false);
                check(Mathf.Approximately(room.puppet.localScale.x,.8f),"Training tactics affect only the practice puppet");
            }
            finally { Close(); }
            check(!IsOpen && app.Room.funds[seat.team]==funds && actor.Arsenal.Weapon==weapon && actor.Arsenal.Charges==ammo &&
                actor.Kit.Item==item && actor.Kit.Skills==skills,"Leaving practice preserves team funds, stock and skills");
        }
    }
}
