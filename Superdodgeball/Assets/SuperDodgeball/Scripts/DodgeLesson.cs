using UnityEngine;

namespace SuperDodgeball
{
    public sealed partial class DodgeApp
    {
        const string LessonPreference = "SuperDodgeball.RefereeLesson.2";
        enum LessonStep { Throw, Move, Charge, Dive, Walk, FetchBat, Cross, Item, Locker, Explore }

        LessonStep lessonStep;
        DodgeLessonCourt lessonCourt;
        float lessonClock, nextQuip, doubleShotAt;
        int releasedAtFrame = -1, previousAttempts;
        bool returnBehindLine, startedWalk;
        Vector3 lessonBatPosition;
        static readonly Vector3 LessonOrigin = new Vector3(115,0,0);
        static readonly Vector3 StartMark = new Vector3(0,.06f,-6);
        static readonly Vector3 SideMark = new Vector3(-3.5f,.05f,-5);
        static readonly Vector3 AwayMark = new Vector3(.5f,.05f,4.7f);

        public bool LessonActive => lessonCourt;
        public bool LessonInputLocked => lessonCourt && (lessonCourt.Speaking || lessonStep==LessonStep.Walk || releasedAtFrame==Time.frameCount);
        bool ProfessorTurned => Mathf.Repeat(lessonClock,11.5f)>=3f;
        internal bool LessonBatDrill => Page==DodgePage.Tutorial && (lessonStep==LessonStep.FetchBat || lessonStep==LessonStep.Cross) && !LessonInputLocked;
        internal bool LessonItemDrill => Page==DodgePage.Tutorial && lessonStep==LessonStep.Item && !LessonInputLocked;

        void BeginLesson()
        {
            if (Page!=DodgePage.Home || !initialized || Online || LessonActive) return;
            Room=new DodgeRoom {crowd=false, drops=false};
            Room.seats[0]=new DodgeSeatInfo {name=PlayerName, team=0, kind=DodgeSeatKind.Human, outfit=PlayerPrefs.GetInt("MVP.Outfit",0)};
            LocalSlot=0;
            Page=DodgePage.Tutorial;
            Message=""; Paused=settingsOpen=helpOpen=false;
            ResetWorld();
            ConfigureActors();
            lessonCourt=DodgeLessonCourt.Create(LessonOrigin);
            PlaceActor(0,LessonOrigin+StartMark,0);
            game.view.LookAtPoint(lessonCourt.Pad.bounds.center);
            startedWalk=returnBehindLine=false;
            doubleShotAt=-1;
            releasedAtFrame=-1;
            LessonDialogue(LessonStep.Throw,
                "门关上了？好。教练跟你交个底：我私底下押了咱们海岬大学赢。整整一个月的食堂饭票。",
                "所以今天你得赢。看见那块橙色靶子了吗？准星放上去，点一下左键。先让我保住早饭。");
            game.CaptureInput();
        }

        void CloseLessonCourt()
        {
            if (!lessonCourt) return;
            lessonCourt.gameObject.SetActive(false);
            Destroy(lessonCourt.gameObject);
            lessonCourt=null;
        }

        void EndLesson(bool skipped)
        {
            if (!LessonActive) return;
            CloseLessonCourt();
            PlayerPrefs.SetInt(LessonPreference,1);
            PlayerPrefs.Save();
            if (skipped) BeginParty();
        }

        void LessonDialogue(LessonStep step, params string[] lines)
        {
            lessonStep=step;
            lessonClock=0;
            nextQuip=0;
            previousAttempts=Controllers[0].ShotsFired;
            lessonCourt.Speak(lines);
        }

        void AdvanceLessonSpeech()
        {
            if (!lessonCourt || !lessonCourt.Speaking) return;
            lessonCourt.AdvanceSpeech();
            if (!lessonCourt.Speaking) releasedAtFrame=Time.frameCount;
        }

        void Quip(string line)
        {
            if (LessonInputLocked || lessonClock<nextQuip) return;
            nextQuip=lessonClock+4.5f;
            lessonCourt.Quip(line);
        }

        void MarkLessonSpot(Vector3 world)
        {
            lessonCourt.Marker.position=new Vector3(world.x,LessonOrigin.y+.035f,world.z);
            lessonCourt.Marker.gameObject.SetActive(true);
        }

        internal bool HitLessonPad(DodgeBall ball, Collider surface, Vector3 point)
        {
            if (Page!=DodgePage.Tutorial || !lessonCourt || LessonInputLocked || ball.owner!=Actors[0]) return false;
            if (lessonStep!=LessonStep.Throw && lessonStep!=LessonStep.Charge) return false;
            if (surface!=lessonCourt.Pad)
            {
                if (ball.BounceCount==0) Quip("墙练得不错。墙不用参加比赛。瞄橙色的圆靶！");
                return false;
            }
            game.EmitFoam(point,Vector3.up,12,1.35f);
            if (lessonStep==LessonStep.Throw)
            {
                lessonCourt.Pad.transform.parent.gameObject.SetActive(false);
                MarkLessonSpot(LessonOrigin+SideMark);
                LessonDialogue(LessonStep.Move,"好，早饭有了。可对面也会扔球。用 WASD 跑到你左手边的黄圈，让我看看这双鞋值不值。");
            }
            else if (ball.Power>=.5f)
            {
                lessonCourt.Pad.transform.parent.gameObject.SetActive(false);
                LessonDialogue(LessonStep.Dive,"这球才有脾气！现在按住一个方向，敲空格飞扑。别等球亲到脸上才想起这招。");
            }
            else Quip("你没吃饭吗！要用力！右键多按一会儿，按着别松，再点左键。");
            return true;
        }

        void TickLesson(float dt)
        {
            if (!lessonCourt) return;
            bool wasSpeaking=lessonCourt.Speaking;
            lessonCourt.TickPresentation(dt);
            if (wasSpeaking && !lessonCourt.Speaking) releasedAtFrame=Time.frameCount;
            if (lessonCourt.Speaking || releasedAtFrame==Time.frameCount) return;
            lessonClock+=dt;

            var local=Actors[0];
            Vector3 p=local.transform.position-LessonOrigin;
            if (Page==DodgePage.Tutorial && (p.y < -2f || Mathf.Abs(p.x)>10f || Mathf.Abs(p.z)>12f))
            {
                PlaceActor(0,LessonOrigin+StartMark,0);
                return;
            }
            switch (lessonStep)
            {
                case LessonStep.Move:
                    if (Vector2.Distance(new Vector2(p.x,p.z),new Vector2(SideMark.x,SideMark.z))<1.15f)
                    {
                        lessonCourt.Marker.gameObject.SetActive(false);
                        lessonCourt.SetPad(new Vector3(2,2.1f,5.6f));
                        lessonCourt.Pad.transform.parent.gameObject.SetActive(true);
                        LessonDialogue(LessonStep.Charge,"那边的远靶。按住鼠标右键蓄力，听到蓄满的声音，再点左键把球扔出去。");
                    }
                    else if (lessonClock>6 && p.x>1.5f) Quip("那头是器材库，你打算换双鞋？黄圈在左边。");
                    break;
                case LessonStep.Dive:
                    if (Controllers[0].IsDiving)
                        LessonDialogue(LessonStep.Walk,"你是我带过最差的一届。上届也只有一个人。",
                            "好消息是，接下来的比赛我当裁判。跟我看裁判席，这部分直接关系到我的晚饭。");
                    break;
                case LessonStep.Walk:
                    if (!startedWalk) { startedWalk=true; lessonCourt.BeginWalkToChair(); }
                    else if (lessonCourt.AtChair) SetUpBatDrill();
                    break;
                case LessonStep.FetchBat:
                    if (local.Arsenal.Weapon==DodgeWeapon.Bat)
                    {
                        returnBehindLine=p.z>1;
                        MarkLessonSpot(LessonOrigin+AwayMark);
                        LessonDialogue(LessonStep.Cross,"球棍拿稳。等我的报纸一展开，你就越过白线，到对面练习队员跟前点左键挥棒。",
                            "报纸一放下就得回到自己半场。要是被我看见，我得装作咱俩不熟。");
                    }
                    else PointToBat();
                    break;
                case LessonStep.Cross:
                    TickRefereeDrill(p);
                    break;
                case LessonStep.Item:
                    if (doubleShotAt>=0 && lessonClock>=doubleShotAt+.8f) VisitLessonLocker();
                    break;
                case LessonStep.Locker:
                    lessonStep=LessonStep.Explore;
                    break;
                case LessonStep.Explore:
                    if (Clubhouse.InCourt(local.transform.position,Room.seats[0].team)) EndLesson(false);
                    break;
            }
        }

        void SetUpBatDrill()
        {
            var player=Actors[0];
            // Give the bat a clear spot behind the player, on the legal side of the line.
            Vector3 behind=player.transform.position-LessonOrigin-player.transform.forward*2.6f;
            behind.x=Mathf.Clamp(behind.x,-6f,6f);
            behind.z=Mathf.Clamp(behind.z,-8.5f,-1.4f);
            lessonBatPosition=LessonOrigin+new Vector3(behind.x,.6f,behind.z);
            DodgePartyEffects.Instance.PlaceLessonBat(lessonBatPosition);
            Room.seats[1]=new DodgeSeatInfo {kind=DodgeSeatKind.Bot,team=1,name="赤岭陪练"};
            ConfigureActors();
            Actors[1].GetComponent<DodgeBot>().enabled=false;
            PlaceActor(1,LessonOrigin+AwayMark,180);
            PointToBat();
            lessonCourt.SetReading(true);
            LessonDialogue(LessonStep.FetchBat,"《校报》体育版，我可得仔细研究。看报的时候，我哪看得见谁越线？",
                "你后面的黄圈有根棒球棍。走近它按 G，像捡比赛里掉下来的武器一样。");
        }

        void PointToBat()
        {
            if (DodgePartyEffects.Instance.FindLessonBat(out var location)) lessonBatPosition=location;
            MarkLessonSpot(lessonBatPosition);
        }

        void TickRefereeDrill(Vector3 p)
        {
            lessonCourt.SetReading(ProfessorTurned);
            if (p.z<=.85f) returnBehindLine=false;
            if (!ProfessorTurned && p.z>1.15f && !returnBehindLine)
            {
                returnBehindLine=true;
                game.PlayTone(1180,.16f,.16f);
                Quip("喂！报纸都放下了，你还逛到对面？退回白线这边再试。");
            }
            if (Actors[1].HitCount>0)
            {
                lessonCourt.Marker.gameObject.SetActive(false);
                Actors[0].Kit.Grant(DodgeItem.Cherries);
                LessonDialogue(LessonStep.Item,"我忙着看天气预报，什么都没看见。刚才捡的球棍用 2 选，按 1 可以切回普通球。",
                    "道具和技能卡会从场边扔过来。瞧见落点圈再过去抢。给你一把双响樱桃，按 F 吃掉，按 1 切普通球，再扔一次。看看飞出去几颗。");
            }
            else if (Actors[0].Arsenal.Weapon!=DodgeWeapon.Bat) PointToBat();
            else
            {
                MarkLessonSpot(LessonOrigin+AwayMark);
                int attempts=Controllers[0].ShotsFired;
                if (ProfessorTurned && !returnBehindLine && attempts!=previousAttempts)
                    Quip(Actors[0].Arsenal.Selected==DodgeWeapon.Bat?"这棍打得空气很疼。靠近他，面朝他再挥。":"你打算用球棍的眼神打人？按 2 拿稳球棍。");
                previousAttempts=attempts;
            }
        }

        internal bool CanBatLessonOpponent(DodgeActor source, DodgeActor target)
        {
            return Page==DodgePage.Tutorial && lessonStep==LessonStep.Cross && !LessonInputLocked &&
                source==Actors[0] && target==Actors[1] && !returnBehindLine && ProfessorTurned &&
                source.transform.position.z>LessonOrigin.z+1f;
        }

        internal void RecordLessonDouble(DodgeActor source)
        {
            if (LessonItemDrill && source==Actors[0]) doubleShotAt=lessonClock;
        }

        void VisitLessonLocker()
        {
            // Enter through the normal offline match flow so gear, purchases and tactics
            // made in this room are the very ones used against the other university.
            BeginParty();
            ChooseSide(0,0);
            Room.venue=DodgeVenue.Gym;
            Room.difficulty=0;
            Room.duration=90f;
            StartMatch();
            Referee.DressAsCoach(lessonCourt.Coach);
            var visitor=Actors[0].transform.position;
            Vector3 coachFeet=visitor+new Vector3(2.2f,0,-1.25f);
            Vector3 facing=visitor-coachFeet;
            lessonCourt.ToLocker(coachFeet,Mathf.Atan2(facing.x,facing.z)*Mathf.Rad2Deg);
            LessonDialogue(LessonStep.Locker,"到了，海岬大学更衣室。面对战术板，右边柜台按 E 逛店。买东西花的是全队的钱，拿不准就点试用。",
                "左边的小场地按 T 免费试训，武器、道具、技能都能练。中间地垫的武器按 G 捡；用球砸墙上的战术牌，整队一起生效。",
                "剩下的自己探索。准备好就从身后通道走进本方半场，赤岭大学在对面等你。我的饭票……咳，为校争光！");
        }

        string LessonObjective()
        {
            switch (lessonStep)
            {
                case LessonStep.Throw: return "瞄准橙色靶心 · 左键投球";
                case LessonStep.Move: return "WASD 移动 · 跑进左侧黄圈";
                case LessonStep.Charge: return "按住右键蓄力 · 左键投中远靶";
                case LessonStep.Dive: return "按住移动方向（WASD）+ 空格飞扑";
                case LessonStep.FetchBat: return "走近黄圈里的棒球棍 · G 拾取";
                case LessonStep.Cross:
                    if (Actors[0].Arsenal.Weapon!=DodgeWeapon.Bat) return "球棍落地了 · 走近黄圈按 G 拾回";
                    if (returnBehindLine) return "被看见了 · 先退回自己半场，再等报纸展开";
                    if (!ProfessorTurned) return "教练在巡场 · 留在白线这边";
                    return "教练在看报 · 越线靠近陪练，选球棍按左键挥棒";
                case LessonStep.Item:
                    if (doubleShotAt>=0) return "双响！";
                    return Actors[0].Kit.Item==DodgeItem.Cherries?"F 吃双响樱桃":"按 1 切回普通球，再点左键扔出双响球";
                case LessonStep.Explore: return "自由探索 · 准备好后走进本方半场，对阵赤岭大学";
                default: return "";
            }
        }

        void LessonPage()
        {
            if (!LessonActive || Paused) return;
            lessonCourt.DrawSpeech();
            if (lessonCourt.Speaking || lessonStep==LessonStep.Walk) return;
            string objective=LessonObjective();
            if (objective.Length==0) return;
            Card(28,24,570,60);
            Label(objective,47,32,535,44,labelStyle);
        }
    }
}
