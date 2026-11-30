#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SuperDodgeball
{
    public sealed partial class DodgeApp
    {
        [Serializable] sealed class VenueTourReport
        {
            public bool passed;
            public string failure;
            public List<string> checks=new();
            public void Check(bool ok,string description)
            {
                if(!ok)throw new InvalidOperationException(description);
                checks.Add(description);
            }
        }

        IEnumerator CheckIndustrialVenues(string[] args)
        {
            var result=new VenueTourReport();
            var output=Array.Find(args,a=>a.StartsWith("--dodge-report=",StringComparison.Ordinal));
            string folder=output?.Substring("--dodge-report=".Length) ?? Application.temporaryCachePath;
            Directory.CreateDirectory(folder);
            yield return null;
            var tour=PlayIndustrialTour(result,folder);
            while(true)
            {
                try { if(!tour.MoveNext()){result.passed=true;break;} }
                catch(Exception e){result.failure=e.ToString();break;}
                yield return tour.Current;
            }
            File.WriteAllText(Path.Combine(folder,"venues.json"),JsonUtility.ToJson(result,true));
            Application.Quit(result.passed?0:2);
        }

        IEnumerator PlayIndustrialTour(VenueTourReport test,string folder)
        {
            BeginParty();ChooseSide(0,0);
            Room.drops=true;
            var crowd=FindFirstObjectByType<DodgeCrowd>();
            crowd.Automatic=false;
            bool visual=!Application.isBatchMode && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null;
            test.Check(StartMatch(),"Started normal three-venue tour from the lobby");
            foreach(var map in new[]{DodgeVenue.Warehouse,DodgeVenue.Flume,DodgeVenue.Gym})
            {
                yield return null;
                test.Check(Venue.Displayed==map && Referee.OfficialVenue==map,"Map and official switched together to "+map);
                bool gym=map==DodgeVenue.Gym;
                var gymDesk=Stadium.transform.Find("End line equipment -1");
                test.Check(gymDesk && gymDesk.gameObject.activeInHierarchy==gym,"Physical match desks follow the map");
                var spectators=crowd.Spectators.Count(s=>s.gameObject.activeInHierarchy);
                test.Check(spectators==(gym?96:map==DodgeVenue.Warehouse?14:12),map+" active sideline people: "+spectators);
                PickTactic(Actors[0],0);
                for(int i=0;i<Actors.Length;i++)PlaceActor(i,Clubhouse.CourtSpawn(Room.seats[i].team,i),0);
                float deadline=Time.realtimeSinceStartup+18;
                while(!MatchRunning && Time.realtimeSinceStartup<deadline){if(Paused)SetPaused(false);yield return null;}
                test.Check(MatchRunning,"Counted down to play in "+map);
                foreach(var bot in Actors.Select(a=>a.GetComponent<DodgeBot>()))if(bot)bot.enabled=false;
                Controllers[0].RemoteControlled=true;
                if(gym)
                {
                    test.Check(crowd.ScheduleThrow(Actors[0],DodgeCrowdThrow.RottenEgg),"Student spectator antics restored in gym");
                    test.Check(!GameObject.Find(DodgeVenueDirector.Title(DodgeVenue.Flume)) &&
                        !GameObject.Find(DodgeVenueDirector.Title(DodgeVenue.Warehouse)),"Both industrial sets unloaded from view in gym");
                    break;
                }
                var source=map==DodgeVenue.Warehouse?DodgeCrowdThrow.Ammo:DodgeCrowdThrow.Coaching;
                var lines=new HashSet<string>();
                if(Referee.VenueLine!=null)lines.Add(Referee.VenueLine);
                test.Check(!crowd.ScheduleThrow(Actors[0],DodgeCrowdThrow.RottenEgg) &&
                    !crowd.ScheduleThrow(Actors[0],DodgeCrowdThrow.Gag,18),map+" excludes fan antics and non-dispatch staff");
                var staff=crowd.Spectators[0];
                var p=staff.transform.position;
                PlaceActor(0,new Vector3(p.x+6,.06f,p.z-1.3f),-82);
                game.view.SetView(-82,0);game.view.UpdateView(1);
                if(map==DodgeVenue.Warehouse)
                {
                    Actors[0].Arsenal.Equip(DodgeWeapon.Burst,1);
                    Actors[0].Arsenal.ConsumeAttack();
                }
                test.Check(crowd.ScheduleThrow(Actors[0],source,0),map+" scheduled "+source);
                float windup=Time.time+.55f;
                while(Time.time<windup){if(Paused)SetPaused(false);yield return null;}
                var lamps=crowd.GetComponentsInChildren<LineRenderer>().Where(r=>r.name=="Dispatch signal lamp").ToArray();
                test.Check(lamps.Length==4 && lamps.Count(r=>r.enabled)==1,map+" lights only the working delivery station");
                if(visual && map==DodgeVenue.Warehouse)
                {
                    yield return new WaitForEndOfFrame();
                    SaveGameViewFrame(folder,"dispatch.png");
                }
                var landing=crowd.LockedTargetPoint;
                deadline=Time.realtimeSinceStartup+10;
                while(!crowd.LastGift && Time.realtimeSinceStartup<deadline){if(Paused)SetPaused(false);yield return null;}
                var item=crowd.LastGift;
                test.Check(item && item.FromCrowd && !item.Landed && Mathf.Abs(item.transform.position.x)>DodgeCourt.PlayWidth-.7f,
                    map+" released the actual prop from the sideline");
                test.Check(Vector3.Distance(landing,item.LandingPoint)<.1f,map+" landing matches the advance marker");
                if(visual && map==DodgeVenue.Warehouse)
                {
                    PlaceActor(0,new Vector3(-5,.06f,-15),-56);
                    game.view.SetView(-56,-7);game.view.UpdateView(1);
                    float flight=Time.time+.44f;
                    while(Time.time<flight){if(Paused)SetPaused(false);yield return null;}
                    yield return new WaitForEndOfFrame();
                    SaveGameViewFrame(folder,"dispatch-flight.png");
                }
                var skill=item.Skill;
                PlaceActor(0,new Vector3(landing.x,.06f,landing.z),0);
                deadline=Time.realtimeSinceStartup+6;
                while(item && item.isActiveAndEnabled && Time.realtimeSinceStartup<deadline)
                {if(Paused)SetPaused(false);yield return null;}
                test.Check(map==DodgeVenue.Warehouse?Actors[0].Arsenal.Charges==1:Actors[0].Kit.Has(skill),
                    map+" delivered a usable pickup");
                var screenName=map==DodgeVenue.Warehouse?"warehouse":"flume";
                PlaceActor(0,new Vector3(map==DodgeVenue.Warehouse?-2:-4,.06f,-12),map==DodgeVenue.Warehouse?10:49);
                game.view.SetView(map==DodgeVenue.Warehouse?10:49,-13);
                game.view.UpdateView(1);
                if(visual){yield return new WaitForEndOfFrame();SaveGameViewFrame(folder,screenName+".png");}

                if(map==DodgeVenue.Flume)
                {
                    PlaceActor(0,new Vector3(-5,.06f,-5),-58);
                    game.view.SetView(-58,-5);game.view.UpdateView(1);
                    deadline=Time.realtimeSinceStartup+24;
                    while(Referee.Phase!=DodgeRefereePhase.Warning && Time.realtimeSinceStartup<deadline)
                    {
                        if(Paused)SetPaused(false);
                        if(!string.IsNullOrEmpty(Referee.VenueLine))lines.Add(Referee.VenueLine);
                        yield return null;
                    }
                    test.Check(lines.Count>=2,"Guide delivers successive lines while addressing visitors");
                    test.Check(Referee.Phase==DodgeRefereePhase.Warning && Referee.VenueLine.Contains("成果") && !Referee.SeesItem(Actors[0]),
                        "Guide announces the demonstration before checking the court");
                    if(visual){yield return new WaitForEndOfFrame();SaveGameViewFrame(folder,"guide.png");}
                    while(Referee.Phase==DodgeRefereePhase.Warning && Time.realtimeSinceStartup<deadline)
                    {if(Paused)SetPaused(false);yield return null;}
                    test.Check(Referee.Phase==DodgeRefereePhase.Watching,"Inspection turns to active enforcement after the spoken warning");
                    test.Check(Referee.SeesItem(Actors[0]) && Referee.JudgeItem(Actors[0],DodgeItem.ThunderPill),
                        "Visible infractions can be cited only after the guide turns");
                    PlaceActor(0,new Vector3(-4,.06f,-12),48);
                    game.view.SetView(48,-13);game.view.UpdateView(1);
                }
                ApplyClock(Room.duration*.5f-1,0);
                deadline=Time.realtimeSinceStartup+6;
                while((map==DodgeVenue.Warehouse?Venue.VisibleLoads==0:Actors[0].transform.position.y<2.3f)
                    && Time.realtimeSinceStartup<deadline){if(Paused)SetPaused(false);yield return null;}
                test.Check(map==DodgeVenue.Warehouse?Venue.VisibleLoads>0:DodgeVenueDirector.InUpdraft && Actors[0].transform.position.y>=2.3f,
                    map+" halftime machinery and hazard active during play");
                if(visual)
                {
                    if(map==DodgeVenue.Flume)
                        while(Room.duration*.5f-TimeLeft<2.75f){if(Paused)SetPaused(false);yield return null;}
                    yield return new WaitForEndOfFrame();
                    SaveGameViewFrame(folder,screenName+"-live.png");
                }
                deadline=Time.realtimeSinceStartup+7;
                while(!game.ActiveDrop && Time.realtimeSinceStartup<deadline){if(Paused)SetPaused(false);yield return null;}
                test.Check(game.ActiveDrop && game.ActiveDrop.Kind==DodgeGiftKind.Zeus && game.ActiveDrop.FromCrowd &&
                    game.ActiveDrop.GetComponentsInChildren<MeshFilter>().Any(f=>f.name=="CloudSample"),
                    map+" delivered the halfway thundercloud from a staffed station in a sample carrier");
                FinishMatch();
                test.Check(ContinueSeries(),"Advanced via results and locker room after "+map);
            }
            BackToLobby();yield return null;
            test.Check(Venue.Displayed==DodgeVenue.Gym && !crowd.Pending,"Lobby clears in-flight cues and restores campus");
        }
    }
}
#endif
