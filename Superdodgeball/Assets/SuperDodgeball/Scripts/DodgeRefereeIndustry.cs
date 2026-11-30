using System.Collections.Generic;
using UnityEngine;

namespace SuperDodgeball
{
    public sealed partial class DodgeReferee
    {
        public DodgeVenue OfficialVenue { get; private set; } = DodgeVenue.Gym;
        internal Vector3 VenueSpeakerPosition => head ? head.position : transform.position;
        public string VenueSpeaker => OfficialVenue switch
        {
            DodgeVenue.Flume => "试验介绍员",
            DodgeVenue.Warehouse => "巡检班长",
            _ => "裁判"
        };
        bool IndustrialDuty => OfficialVenue == DodgeVenue.Flume || OfficialVenue == DodgeVenue.Warehouse;

        // Clock + Remaining identifies this host-selected phase even on a client joining mid-round.
        // The warning always wins over the tour patter, and the player keeps control throughout.
        public string VenueLine
        {
            get
            {
                if (!IndustrialDuty || app.Page != DodgePage.Playing) return null;
                bool flume = OfficialVenue == DodgeVenue.Flume;
                if (Phase == DodgeRefereePhase.Warning)
                    return flume ? "接下来，请看我们的成果。" : "台账先放这儿，我看一眼作业区。";
                if (announcementLeft > 0 && LastOffender >= 0)
                    return flume ? "这位同学，刚才的动作我看见了！" : "停！作业区里照章办事！";
                float sinceHalf=app.Room.duration*.5f-app.TimeLeft;
                if (sinceHalf>=1.6f && sinceHalf<4.9f)
                    return flume ? "各位看到的这个高度，也在我们的预期范围内。" : "先别签收！那卷货还在走！";
                if (Phase == DodgeRefereePhase.Watching)
                    return Remaining > 3.25f ? (flume ? "各位领导，请看标线里的现场演示。" : "我在巡线。黄线两边，各站各的！") : null;

                int end = Mathf.RoundToInt(Clock + Remaining);
                if (Remaining > 4.7f)
                {
                    if (end == 8) return flume ? "各位领导，这边请。导流试验全程可控。" : "交班了。吊运登记簿拿来，我核一下。";
                    if ((end / 13) % 2 == 0)
                        return flume ? "试验员发样件，各位留意地上的落点圈。" : "调度员在发料，落点圈里注意接货。";
                    return flume ? "请往图上看。每条曲线都在方案里。" : "两班的签收单，怎么又是一个笔迹？";
                }
                if (Remaining < 1.8f) return null;
                if (end == 8) return flume ? "试验员发样件，各位留意地上的落点圈。" : "调度员在发料，落点圈里注意接货。";
                return flume ? "这一页，是我们最平稳的一次记录。" : "嗯……这张单子还缺个章。";
            }
        }

        GameObject factoryStation, flumeStation, factoryUniform, flumeUniform;
        GameObject factoryBoard, guideFolder, guideMicrophone, guideFinger, foremanRadio, dutyFace;
        readonly List<GameObject> sportsOnly = new();
        readonly List<GameObject> assistantGear = new();
        readonly List<GameObject> assistantTies = new();
        readonly List<Renderer> assistantShells = new();
        Material amber, jade, ivory, inkBlue, zinc;
        AudioClip radioSyllable;
        string spokenLine;
        int spokenIndex;
        float nextSyllable;

        void SetOfficialVenue(DodgeVenue next)
        {
            if (OfficialVenue == next) return;
            OfficialVenue = next;
            if (!factoryUniform) BuildDutySet();
            bool factory = next == DodgeVenue.Warehouse, flume = next == DodgeVenue.Flume;
            factoryStation.SetActive(factory); factoryUniform.SetActive(factory); factoryBoard.SetActive(factory); foremanRadio.SetActive(factory);
            flumeStation.SetActive(flume); flumeUniform.SetActive(flume); guideFolder.SetActive(flume); guideMicrophone.SetActive(flume);
            guideFinger.SetActive(false);
            dutyFace.SetActive(IndustrialDuty);
            foreach (var part in sportsOnly) part.SetActive(!IndustrialDuty);
            // Coach portraits in the graduation series supply their own headgear.
            official.Find("Cap").gameObject.SetActive(!IndustrialDuty && !coachFace);
            foreach (var part in assistantTies) part.SetActive(!IndustrialDuty);
            foreach (var part in assistantGear) part.SetActive(IndustrialDuty);
            foreach (var shell in assistantShells) shell.sharedMaterial = factory ? amber : ivory;
            spokenLine = null; coughBeat = 0; coughSource.Stop();
        }

        static GameObject DutyGroup(string name, Transform parent)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent,false);
            return group;
        }

        void BuildDutySet()
        {
            amber = Mat(new Color(.94f,.59f,.16f)); jade = Mat(new Color(.17f,.42f,.45f));
            ivory = Mat(new Color(.93f,.88f,.71f)); inkBlue = Mat(new Color(.13f,.22f,.27f)); zinc = Mat(new Color(.46f,.56f,.56f));
            sportsOnly.Add(root.transform.Find("Referee podium").gameObject);
            sportsOnly.Add(root.transform.Find("Podium rim").gameObject);
            // Keep the chair's parent alive as it also carries the positional audio sources.
            var chair = root.transform.Find("Referee swivel chair");
            foreach (Transform child in chair) sportsOnly.Add(child.gameObject);
            foreach (Transform child in official)
                if (child.name=="Referee shirt stripe" || child.name=="Whistle") sportsOnly.Add(child.gameObject);

            factoryStation = DutyStation(false); flumeStation = DutyStation(true);
            factoryUniform = DutyGroup("Foreman – amber vest and work helmet",official);
            flumeUniform = DutyGroup("Test guide – inspection jacket and visitor badge",official);
            DutyClothing(factoryUniform.transform,false); DutyClothing(flumeUniform.transform,true);
            dutyFace=DutyGroup("On-duty face",head);
            for (int sign=-1;sign<=1;sign+=2)
            {
                var eye = new Vector3(sign*.19f,.05f,-.43f);
                Part("Eye",dutyFace.transform,eye,new Vector3(.105f,.135f,.055f),inkBlue,PrimitiveType.Sphere);
                Part("Brow",dutyFace.transform,eye+new Vector3(0,.115f,.013f),new Vector3(.16f,.042f,.05f),inkBlue)
                    .localRotation=Quaternion.Euler(0,0,sign*7f);
            }
            Part("Nose",dutyFace.transform,new Vector3(0,-.075f,-.48f),new Vector3(.19f,.16f,.15f),head.GetComponent<Renderer>().sharedMaterial,PrimitiveType.Sphere);
            factoryBoard = DutyFolder("Shift log clipboard",amber);
            guideFolder = DutyFolder("Presentation folio",jade);
            guideFinger=Part("Guide's pointing finger",leftArm,new Vector3(-.05f,-.73f,-.035f),
                new Vector3(.092f,.125f,.094f),head.GetComponent<Renderer>().sharedMaterial,PrimitiveType.Capsule).gameObject;
            guideMicrophone = DutyGroup("Tour PA microphone",rightArm);
            var mic = guideMicrophone.transform; mic.localPosition = new Vector3(0,-.56f,-.14f);
            Part("Mic handle",mic,Vector3.zero,new Vector3(.065f,.15f,.065f),inkBlue,PrimitiveType.Cylinder);
            Part("Mic windscreen",mic,Vector3.down*.18f,new Vector3(.16f,.18f,.16f),zinc,PrimitiveType.Sphere);
            foremanRadio=DutyGroup("Foreman's handheld radio",rightArm);
            var radio=foremanRadio.transform;radio.localPosition=new Vector3(0,-.53f,-.13f);
            Part("Transceiver",radio,Vector3.zero,new Vector3(.16f,.32f,.10f),inkBlue);
            Part("Radio aerial",radio,new Vector3(.045f,-.23f,0),new Vector3(.026f,.18f,.026f),inkBlue);
            Part("Radio screen",radio,new Vector3(0,.02f,-.055f),new Vector3(.105f,.065f,.015f),jade);

            foreach (var guard in guards)
            {
                var p=guard.transform;
                assistantTies.Add(p.Find("Tie").gameObject); assistantTies.Add(p.Find("Cap").gameObject);
                var kit=DutyGroup("Site safety escort – reflective harness and bump cap",p);
                assistantGear.Add(kit);
                var shell=HardHat(kit.transform,ivory);assistantShells.Add(shell.GetComponent<Renderer>());
                for(int side=-1;side<=1;side+=2)
                    Part("Harness",kit.transform,new Vector3(.19f*side,1.15f,-.325f),new Vector3(.087f,.49f,.04f),ivory)
                        .localRotation=Quaternion.Euler(0,0,side*-12f);
                Part("Reflective belt",kit.transform,new Vector3(0,.89f,-.011f),new Vector3(.86f,.085f,.67f),jade,PrimitiveType.Cylinder);
            }
            BuildRadioSyllable();
        }

        GameObject DutyStation(bool flume)
        {
            var station=DutyGroup(flume?"Hot-fire demonstration dais":"Receiving bay shift desk",root.transform);
            var p=station.transform;p.localPosition=new Vector3(seated.x,0,0);
            var edge=flume?jade:amber;
            Part("Deck plinth",p,new Vector3(0,.09f,0),new Vector3(1.8f,.18f,2.65f),inkBlue);
            for(int side=-1;side<=1;side+=2)
                Part("Deck trestle",p,new Vector3(0,.67f,side*.96f),new Vector3(1.45f,1.14f,.18f),zinc);
            Part("Standing deck",p,new Vector3(0,1.20f,0),new Vector3(1.8f,.2f,2.65f),inkBlue);
            Part("Edge paint",p,new Vector3(0,1.27f,0),new Vector3(1.81f,.055f,2.66f),edge);
            Part("Station nameplate",p,new Vector3(.79f,.77f,0),new Vector3(.09f,.65f,2.18f),edge);
            app.Clubhouse.WorldLabel("Station identity",p,new Vector3(.842f,.77f,0),flume?"视察讲解席":"库区巡检岗",.055f,flume?Color.white:new Color(.11f,.14f,.15f),-90);
            return station;
        }

        Transform HardHat(Transform p,Material paint)
        {
            Part("Safety visor rim",p,new Vector3(0,2.025f,-.065f),new Vector3(.84f,.045f,.86f),inkBlue,PrimitiveType.Cylinder);
            return Part("Moulded hard hat",p,new Vector3(0,2.072f,0),new Vector3(.78f,.29f,.74f),paint,PrimitiveType.Sphere);
        }

        void DutyClothing(Transform p,bool flume)
        {
            var fabric=flume?jade:amber;
            HardHat(p,flume?ivory:amber);
            Part("Jacket",p,new Vector3(0,1.09f,0),new Vector3(.877f,.52f,.705f),fabric,PrimitiveType.Capsule);
            Part("Storm flap",p,new Vector3(0,1.14f,-.352f),new Vector3(.046f,.49f,.035f),inkBlue);
            for(int side=-1;side<=1;side+=2)
            {
                Part(flume?"Collar":"Reflective shoulder",p,new Vector3(side*(flume?.095f:.23f),flume?1.41f:1.17f,-.31f),
                    flume?new Vector3(.12f,.17f,.05f):new Vector3(.09f,.50f,.056f),ivory)
                    .localRotation=Quaternion.Euler(0,0,side*(flume?-28f:7f));
            }
            Part("Clipped badge",p,new Vector3(-.196f,1.23f,-.337f),new Vector3(.145f,.17f,.038f),ivory);
            Part("Badge stripe",p,new Vector3(-.196f,1.272f,-.358f),new Vector3(.123f,.035f,.009f),inkBlue);
        }

        GameObject DutyFolder(string name,Material cover)
        {
            var folder=DutyGroup(name,leftArm);
            var p=folder.transform;p.localPosition=new Vector3(0,-.52f,-.16f);
            Part("Backing",p,Vector3.zero,new Vector3(.47f,.59f,.06f),cover);
            Part("Inspection sheet",p,new Vector3(0,0,-.035f),new Vector3(.385f,.50f,.016f),ivory);
            Part("Spring clip",p,new Vector3(0,.23f,-.053f),new Vector3(.185f,.071f,.025f),zinc);
            return folder;
        }

        float DutyFacingYaw
        {
            get
            {
                // The visiting group sits along the west gallery, just north of this station.
                float gallery=OfficialVenue==DodgeVenue.Flume?131f:92f;
                if(Phase==DodgeRefereePhase.Slacking)return gallery+Mathf.Sin(Clock*.65f)*7f;
                if(Phase==DodgeRefereePhase.Watching)return -90f+Mathf.Sin(Clock*.7f)*22f;
                float elapsed=WarningSeconds-Remaining;
                float start=gallery+Mathf.Sin((Clock-elapsed)*.65f)*7f;
                float end=-90f+Mathf.Sin((Clock+Remaining)*.7f)*22f;
                return Mathf.LerpAngle(start,end,Mathf.SmoothStep(0,1,(elapsed-1.10f)/(WarningSeconds-1.10f)));
            }
        }

        void PoseDuty(bool call)
        {
            bool flume=OfficialVenue==DodgeVenue.Flume, away=Phase==DodgeRefereePhase.Slacking;
            float turn=Phase==DodgeRefereePhase.Warning?Mathf.SmoothStep(0,1,(WarningSeconds-Remaining)/WarningSeconds):away?0:1;
            float beat=Mathf.Sin(Clock*(flume?3.8f:2.2f));
            if(flume)
            {
                // Tuck the visitor notes away, then point into the court as the body turns.
                guideFolder.SetActive(turn<.48f);
                guideFinger.SetActive(turn>=.48f);
            }
            leftArm.localRotation=Quaternion.Euler(Mathf.Lerp(flume?74:66,flume?92:18,turn)+beat*(away?5:2),0,flume?14:8);
            rightArm.localRotation=Quaternion.Euler(call?136:flume?130+beat*4:away?18+beat*3:113,0,call?-20:flume?-29:-10);
            if (!call)
            {
                leftBoot.localPosition=new Vector3(-.25f,.28f,-.015f); rightBoot.localPosition=new Vector3(.25f,.28f,.045f);
                leftBoot.localRotation=Quaternion.identity;rightBoot.localRotation=Quaternion.identity;
            }
            head.localRotation=Quaternion.Euler(away?(flume?4:17):-3f,Mathf.Sin(Clock)*8f,away?beat*2:0);
        }

        void BuildRadioSyllable()
        {
            const int rate=22050,count=2000;
            var samples=new float[count];
            float angle=0;
            for(int i=0;i<count;i++)
            {
                float t=(float)i/count;
                angle+=2*Mathf.PI*Mathf.Lerp(172,147,t)/rate;
                float env=Mathf.Clamp01(t*15)*Mathf.Clamp01((1-t)*8);
                samples[i]=env*(.36f*Mathf.Sin(angle)+.28f*Mathf.Sin(3*angle)+.19f*Mathf.Sin(7*angle));
            }
            radioSyllable=AudioClip.Create("Site PA – voiced syllable",count,1,rate,false);
            radioSyllable.SetData(samples,0);
        }

        void SpeakOnRadio()
        {
            string line=VenueLine;
            if(line!=spokenLine)
            {
                spokenLine=line;spokenIndex=0;nextSyllable=Clock;
            }
            if(line==null || spokenIndex>=line.Length || Clock<nextSyllable)return;
            char letter=line[spokenIndex++];
            nextSyllable=Clock+(char.IsPunctuation(letter)?.14f:.105f);
            if(char.IsPunctuation(letter))return;
            coughSource.pitch=(OfficialVenue==DodgeVenue.Flume?1.04f:.79f)+(letter%7)*.045f;
            coughSource.PlayOneShot(radioSyllable,.18f);
        }

        internal bool TryDutyDirection(Camera camera,out Vector2 direction)
        {
            direction=Vector2.zero;
            if (!camera || !head || Phase!=DodgeRefereePhase.Warning) return false;
            var view=camera.WorldToViewportPoint(head.position);
            if(view.z>=camera.nearClipPlane && view.x>=0 && view.x<=1 && view.y>=0 && view.y<=1)return false;
            var local=camera.transform.InverseTransformPoint(head.position);
            direction=new Vector2(local.x,-local.y+Mathf.Max(0,-local.z));
            if (direction.sqrMagnitude<.0001f)direction=Vector2.down;
            return true;
        }
    }
}
