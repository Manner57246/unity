#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SuperDodgeball
{
    public sealed partial class DodgeApp
    {
        [Serializable] sealed class LessonReport
        {
            public bool passed;
            public string failure;
            public List<string> checks=new();
        }

        // Run with an isolated platform preferences directory; preserve any existing user flag.
        IEnumerator CheckLesson(string[] args)
        {
            var report=new LessonReport();
            int previous=PlayerPrefs.GetInt(LessonPreference,-1);
            string arg=Array.Find(args,s=>s.StartsWith("--dodge-report=",StringComparison.Ordinal));
            string folder=arg==null?"work":arg.Substring("--dodge-report=".Length);
            Directory.CreateDirectory(folder);
            var run=DriveLesson(report,folder);
            while(true)
            {
                try { if(!run.MoveNext()){report.passed=true;break;} }
                catch(Exception e){report.failure=e.ToString();break;}
                yield return run.Current;
            }
            if(previous<0)PlayerPrefs.DeleteKey(LessonPreference);else PlayerPrefs.SetInt(LessonPreference,previous);
            PlayerPrefs.Save();
            File.WriteAllText(Path.Combine(folder,"tutorial.json"),JsonUtility.ToJson(report,true));
            Application.Quit(report.passed?0:2);
        }

        IEnumerator DriveLesson(LessonReport report,string folder)
        {
            void Require(bool condition,string name)
            {
                if(!condition) throw new InvalidOperationException(name);
                report.checks.Add(name);
            }
            bool graphics=!Application.isBatchMode && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null;
            PlayerPrefs.DeleteKey(LessonPreference);
            Require(Page==DodgePage.Home && !LessonActive,"New players see the home menu before the lesson");
            RequestGameStart();
            Require(lessonPrompt==LessonPrompt.Invite && Page==DodgePage.Home,"Start Game opens the invitation");
            if(graphics) { yield return new WaitForEndOfFrame(); SaveGameViewFrame(folder,"invitation.png"); }
            ChooseSkipLesson();
            Require(lessonPrompt==LessonPrompt.Recommend && !PlayerPrefs.HasKey(LessonPreference),"First skip asks for confirmation");
            ChooseSkipLesson();
            Require(lessonPrompt==LessonPrompt.LastChance && !PlayerPrefs.HasKey(LessonPreference),"Second skip still allows returning to class");
            ChooseSkipLesson();
            Require(Page==DodgePage.Lobby && !LessonActive && PlayerPrefs.GetInt(LessonPreference)==1,"Third skip enters normal team selection");
            ReturnHome("");
            RequestGameStart();
            Require(Page==DodgePage.Lobby,"Returning player can start a normal game");
            ReturnHome("");
            BeginLesson();
            SetPaused(true);
            ChooseSkipLesson();
            ChooseLesson();
            Require(LessonActive && !Paused && lessonPrompt==LessonPrompt.None,"Changing one's mind in the pause menu resumes class");
            SetPaused(true);
            ChooseSkipLesson(); ChooseSkipLesson(); ChooseSkipLesson();
            Require(Page==DodgePage.Lobby && !LessonActive,"Skip from the lesson cleans up the court and opens team selection");
            ReturnHome("");
            PlayerPrefs.DeleteKey(LessonPreference);
            RequestGameStart(); ChooseLesson();
            Require(Page==DodgePage.Tutorial && LessonInputLocked,"Accepting the invitation starts the coach's conversation");
            var actor=Actors[0];
            var drive=Controllers[0];
            drive.RemoteControlled=true;
            Vector3 start=actor.transform.position;
            int shots=drive.ShotsFired;
            float introEnd=Time.realtimeSinceStartup+.85f;
            while(Time.realtimeSinceStartup<introEnd)
            {
                SetPaused(false);
                drive.RemoteInput=new DodgeInput{move=Vector2.right,pressed=DodgeButtons.Fire};
                yield return null;
            }
            Require(Vector3.ProjectOnPlane(actor.transform.position-start,Vector3.up).magnitude<.13f &&
                drive.ShotsFired==shots,"Dialogue prevents movement and throwing");
            if(graphics) { yield return new WaitForEndOfFrame(); SaveGameViewFrame(folder,"coach.png"); }
            var visited=new HashSet<LessonStep>();
            bool inspectedLocker=false, capturedLocker=false, capturedPaper=false;
            bool weakShotCorrected=false, crossedEarly=false, caughtCrossing=false;
            var deadline=Time.realtimeSinceStartup+90f;
            while(Time.realtimeSinceStartup<deadline && Page!=DodgePage.Playing)
            {
                if(Paused) SetPaused(false);
                drive.RemoteControlled=true;
                var input=new DodgeInput{yaw=0};
                Vector3 p=actor.transform.position, goal=p;
                if(LessonActive && visited.Add(lessonStep))report.checks.Add("Reached "+lessonStep);
                if(LessonInputLocked)
                {
                    if(graphics && lessonStep==LessonStep.Locker && !capturedLocker)
                    {
                        float settle=Time.realtimeSinceStartup+.9f;
                        while(Time.realtimeSinceStartup<settle) yield return null;
                        yield return new WaitForEndOfFrame();
                        SaveGameViewFrame(folder,"coach-locker.png");
                        capturedLocker=true;
                    }
                    AdvanceLessonSpeech();
                }
                else if(Page==DodgePage.Tutorial)
                {
                    input.aim=lessonCourt.Pad.bounds.center;
                    switch(lessonStep)
                    {
                        case LessonStep.Throw: input.pressed=DodgeButtons.Fire; break;
                        case LessonStep.Move: goal=LessonOrigin+SideMark; break;
                        case LessonStep.Charge:
                            if(!weakShotCorrected && nextQuip<=0) {input.pressed=DodgeButtons.Fire;break;}
                            weakShotCorrected=true;
                            input.held=DodgeButtons.Aim;
                            if(drive.Charge>=.84f)input.pressed=DodgeButtons.Fire;
                            break;
                        case LessonStep.Dive: input.pressed=DodgeButtons.Dive; break;
                        case LessonStep.FetchBat:
                            if(graphics && !capturedPaper)
                            {
                                yield return new WaitForEndOfFrame();
                                SaveGameViewFrame(folder,"coach-paper.png");
                                capturedPaper=true;
                            }
                            goal=lessonBatPosition;input.pressed=DodgeButtons.Collect;break;
                        case LessonStep.Cross:
                            var rival=Actors[1];
                            input.aim=rival.Puppet.BodyCenter;
                            if(!crossedEarly)
                            {
                                PlaceActor(0,LessonOrigin+new Vector3(0,.07f,2.2f),0);
                                crossedEarly=true;
                                break;
                            }
                            if(returnBehindLine) caughtCrossing=true;
                            if(ProfessorTurned && !returnBehindLine)
                            {
                                goal=rival.transform.position-Vector3.forward*.95f;
                                if(Vector3.ProjectOnPlane(p-goal,Vector3.up).magnitude<1f)input.pressed=DodgeButtons.Fire;
                            }
                            else goal=LessonOrigin+Vector3.back*1.6f;
                            break;
                        case LessonStep.Item:
                            input.pressed=DodgeButtons.Standard | DodgeButtons.UseItem | DodgeButtons.Fire;
                            input.aim=Actors[1].Puppet.BodyCenter;
                            break;
                    }
                }
                else if(Page==DodgePage.Staging)
                {
                    if(!inspectedLocker)
                    {
                        Require(visited.Contains(LessonStep.Locker),"The coach accompanied the student to the real team locker room");
                        var shopping=DodgeLockerShop.CheckCounterVisit(this,Require,folder);
                        while(shopping.MoveNext()) yield return shopping.Current;
                        inspectedLocker=true;
                    }
                    // Walk through the central doorway rather than cutting through the shop counter.
                    goal=Mathf.Abs(p.x)>.7f && DodgeCourt.InRest(p)?new Vector3(0,p.y,p.z):new Vector3(0,.05f,-10);
                }
                input.move=Vector2.ClampMagnitude(new Vector2(goal.x-p.x,goal.z-p.z),1);
                drive.RemoteInput=input;
                yield return null;
            }
            string state=$"page={Page}, step={lessonStep}, position={actor.transform.position}, inventory={actor.Arsenal.Weapon}/{actor.Kit.Item}";
            Require(weakShotCorrected,"Coach reacts to an undercharged hit before accepting a charged shot");
            Require(caughtCrossing,"Crossing while the coach watches requires retreat and another attempt");
            Require(visited.Contains(LessonStep.Cross) && visited.Contains(LessonStep.Item) && inspectedLocker,"All teaching drills completed: "+state);
            Require(Page==DodgePage.Playing && !LessonActive && PlayerPrefs.GetInt(LessonPreference)==1,
                "Graduation leads directly into a running match: "+state);
            Require(Array.Exists(Room.seats,seat=>seat.kind==DodgeSeatKind.Bot && seat.team!=Room.seats[0].team),"Rival university fields a team of bots");
        }

        static void SaveGameViewFrame(string folder,string name)
        {
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(folder,name),image.EncodeToPNG()); }
            finally { Destroy(image); }
        }
    }
}
#endif
