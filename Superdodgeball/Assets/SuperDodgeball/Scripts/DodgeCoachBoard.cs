using UnityEngine;

namespace SuperDodgeball
{
    public sealed partial class DodgeClubhouse
    {
        readonly GameObject[,,] tacticSketches=new GameObject[2,3,DodgeTactics.Names.Length];

        readonly Transform[,,] foilGlints = new Transform[2,3,DodgeTactics.Names.Length];
        static readonly int[] foilColors = { 0x64785e, 0x347b9c, 0x87519d, 0xb77723 };

        static void Diamond(CourtSketchMesh mesh,int color,float x,float y,float w,float h,float z)
        {
            mesh.Face(color,new Vector3(x-w,y,z),new Vector3(x,y+h,z),
                new Vector3(x+w,y,z),new Vector3(x,y-h,z));
        }

        static void DrawGrade(CourtSketchMesh mesh,int grade)
        {
            int ink = foilColors[grade];
            Quad(mesh,ink,0,-.78f,2.83f,.045f,-.076f);
            for(int j=0;j<=grade;j++)
                Diamond(mesh,ink,1.30f-j*.16f,.77f,.066f,.094f,-.076f);
            if(grade>=2) Quad(mesh,ink,0,-.87f,2.56f,.022f,-.076f);
            if(grade==3)
                foreach(float side in new[]{-1f,1f})
                    Quad(mesh,ink,side*1.42f,-.62f,.038f,.36f,-.076f);
        }

        void AnimateDraftFoil()
        {
            if(!app.Drafting)return;
            var seat=app.Room.seats[app.LocalSlot];
            if(seat.team<0 || seat.team>1 || seat.offer==null || seat.offer.Length!=3)return;
            for(int i=0;i<3;i++)
            {
                var glint=foilGlints[seat.team,i,seat.offer[i]];
                if(!glint)continue;
                float phase=Mathf.Repeat(Time.time*.42f+i*.31f,1f);
                float sweep=Mathf.Clamp01(phase/.72f);
                glint.localPosition=new Vector3(Mathf.Lerp(-1.34f,1.34f,sweep),-.78f,-.095f);
                glint.localScale=Vector3.one*Mathf.Sin(sweep*Mathf.PI);
            }
        }

        Transform BoardFrame(Transform parent,int team,string label)
        {
            var t=new GameObject(label).transform;t.SetParent(parent,false);
            t.localPosition=new Vector3(0,0,team==0?-26.54f:26.54f);
            t.localRotation=Quaternion.Euler(0, team==0?180:0,0);
            return t;
        }
        static void Quad(CourtSketchMesh mesh,int c,float x,float y,float w,float h,float z)
        {
            mesh.Face(c,new Vector3(x-w/2,y-h/2,z),new Vector3(x-w/2,y+h/2,z),
                new Vector3(x+w/2,y+h/2,z),new Vector3(x+w/2,y-h/2,z));
        }
        void BuildEquipmentBoard(Transform root,Transform training,int team)
        {
            var frame=BoardFrame(root,team,"Coach board and kit pigeonholes");
            for(int i=0;i<2;i++)
            {
                var slot=DodgePartyEffects.FreeSlot(team,i);
                var center=root.InverseTransformPoint(slot); center.y=.032f;
                Part("Equipment mat",root,center,new Vector3(1.84f,.032f,1.26f),RoomFinish(team==0?0x68988b:0xc18b72));
                Part("Mat edge",root,center+new Vector3(0,.019f,team==0?.46f:-.46f),new Vector3(1.68f,.012f,.045f),RoomFinish(Linen));
            }
            var m=new CourtSketchMesh();
            m.Box(DeepWood,new Vector3(0,2.72f,.02f),new Vector3(11.18f,2.96f,.17f));
            Quad(m,0xb58860,0,2.72f,10.99f,2.78f,-.074f);
            Quad(m,Linen,0,3.997f,7.23f,.32f,-.15f);
            for(int i=0;i<2;i++)
                m.Box(Wood,new Vector3(0,1.31f+i*2.83f,-.077f),new Vector3(11.13f,.095f,.12f));
            roomMeshes.Add(m.BakeSurfaces("Oak coaching board",frame,RoomFinish));
            WorldLabel("Free equipment",frame,new Vector3(0,1.10f,-.17f),"每队两把免费装备  ·  G 拾取    V 放下",.042f,draftInk);
            BuildLockerShop(roomFrames[team],team);
        }
        static DodgeRestTarget RestHit(Transform parent,string label,Vector3 p,Vector3 size,int team)
        {
            var g=new GameObject(label,typeof(BoxCollider),typeof(DodgeSurface),typeof(DodgeRestTarget));
            g.transform.SetParent(parent,false);g.transform.localPosition=p;g.GetComponent<BoxCollider>().size=size;
            var hit=g.GetComponent<DodgeRestTarget>();hit.Team=team;return hit;
        }
        Transform ClipPage(Transform frame,int team,string label,float x,float y,float w,float h,int i)
        {
            var page=RestHit(frame,label,new Vector3(x,y,-.18f),new Vector3(w,h,.11f),team).transform;
            page.localRotation=Quaternion.Euler(0,0,i%3==0?-1.6f:i%3==1?.7f:-.55f);
            var m=new CourtSketchMesh();float l=-w/2,r=w/2,t=h/2,b=-h/2;
            Quad(m,0x947b59,.032f,-.025f,w,h,-.015f);
            m.Face(0xf8f0d9,new Vector3(l,b,-.04f),new Vector3(l,t,-.04f),new Vector3(r,t,-.04f),
                new Vector3(r,b+.17f,-.04f),new Vector3(r-.15f,b,-.04f));
            m.Face(0xdeceac,new Vector3(r-.15f,b,-.041f),new Vector3(r,b+.17f,-.041f),new Vector3(r-.15f,b+.165f,-.057f));
            Quad(m,0xd7c8aa,0,.04f,w*.82f,.014f,-.062f);
            m.Box(Chrome,new Vector3(0,t-.038f,-.074f),new Vector3(.39f,.082f,.047f));
            m.Box(Rail,new Vector3(0,t+.012f,-.080f),new Vector3(.19f,.081f,.043f));
            roomMeshes.Add(m.BakeSurfaces("Clipped coaching sheet",page,RoomFinish));return page;
        }
        void BuildDraftWall(Transform room,int team,float sign,float yaw)
        {
            var wall=BoardFrame(room,team,"Half-time tactics");draftWalls[team]=wall.gameObject;
            draftHeaders[team]=Text("Draft instruction",wall,new Vector3(0,3.997f,-.21f),"",.039f,draftInk);
            for(int i=0;i<3;i++)
            {
                var page=ClipPage(wall,team,"Tactic target "+team+" "+i,(i-1)*3.53f,2.61f,3.22f,2.05f,i);
                page.GetComponent<DodgeRestTarget>().DraftSlot=i;
                draftNames[team,i]=Text("Tactic name",page,new Vector3(.35f,.47f,-.084f),"",.059f,draftInk);
                rarityLabels[team,i]=Text("Tactic rarity",page,new Vector3(-1.08f,.20f,-.085f),"",.037f,draftInk);
                draftDetails[team,i]=Text("Tactic effect",page,new Vector3(0,-.39f,-.084f),"",.046f,draftInk);
                for(int k=0;k<DodgeTactics.Names.Length;k++)
                {
                    var art=new CourtSketchMesh();
                    art.Push(new Vector3(-1.08f,.58f,-.09f));
                    DrawPlay(art,(DodgeTactic)k);art.Pop();
                    int grade=(int)DodgeTactics.Grades[k];
                    DrawGrade(art,grade);
                    var icon=art.BakeSurfaces("Coach sketch "+DodgeTactics.Names[k],page,RoomFinish);
                    roomMeshes.Add(icon);
                    var go=page.Find(icon.name).gameObject;
                    if(grade>0)
                    {
                        var shine=new CourtSketchMesh();
                        Diamond(shine,0xffedb5,0,0,.07f,.04f+grade*.025f,0);
                        if(grade>=2) Diamond(shine,0xffedb5,-.15f,0,.036f,.05f,0);
                        if(grade==3) Diamond(shine,0xffedb5,.15f,0,.036f,.05f,0);
                        var mesh=shine.BakeSurfaces("Foil glint",go.transform,RoomFinish);
                        roomMeshes.Add(mesh);
                        var glint=go.transform.Find(mesh.name);
                        glint.localScale=Vector3.zero;
                        foilGlints[team,i,k]=glint;
                    }
                    tacticSketches[team,i,k]=go;go.SetActive(false);
                }
            }
            var reroll = ClipPage(wall,team,"Refresh cards "+team,4.80f,3.91f,1.05f,.50f,0);
            reroll.GetComponent<DodgeRestTarget>().Refresh = true;
            WorldLabel("Refresh price",reroll,new Vector3(0,0,-.083f),"刷新 · 1币",.034f,draftInk);
            wall.gameObject.SetActive(false);
        }
        static void DrawPlay(CourtSketchMesh m,DodgeTactic tactic)
        {
            const int pen=0x366c66,red=0xa84d38;
            void Line(float x,float y,float u,float v,int c=pen)
                =>m.Stick(c,new Vector3(x,y,0),new Vector3(u,v,0),.038f,.016f);
            void Dot(float x,float y,float radius,int c)
            {
                m.Push(new Vector3(x,y,-.012f),Quaternion.Euler(-90,0,0));
                m.Drum(c,Vector3.zero,new Vector3(radius*2,.018f,radius*2),12);m.Pop();
            }
            if(tactic==DodgeTactic.BigBall)
            {Dot(0,0,.23f,pen);Dot(-.24f,-.1f,.08f,red);}
            else if(tactic==DodgeTactic.BounceBall || tactic==DodgeTactic.SpringKnees)
            {Line(-.32f,.12f,-.05f,-.17f);Line(-.05f,-.17f,.24f,.23f,red);Line(-.31f,-.21f,.29f,-.21f);Dot(.24f,.23f,.07f,red);}
            else if(tactic==DodgeTactic.FinalBall)
            {Line(-.33f,-.16f,-.12f,-.16f);Line(-.12f,-.16f,.07f,-.07f);Line(.07f,-.07f,.21f,.13f);Dot(.25f,.18f,.10f,red);}
            else if(tactic==DodgeTactic.SmallTeam)
            {Dot(-.17f,.13f,.14f,pen);Dot(.19f,-.10f,.10f,red);Line(-.06f,.13f,.20f,.03f);Line(.20f,.03f,.15f,.13f);}
            else
            {Dot(.15f,.12f,.13f,pen);Line(-.32f,.11f,-.07f,.11f);Line(-.22f,-.04f,.05f,-.04f,red);Line(-.25f,-.18f,.19f,-.18f);}
        }
    }
}
