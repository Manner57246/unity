using UnityEngine;

namespace SuperDodgeball
{
    public sealed partial class DodgeVenueDirector
    {
        const float RocketX = 15.75f, RocketZ = 2.0f, HoistHeight = 10.15f;
        const int Hull = 0xe6dfc7, Vermilion = 0xcb553b, Coal = 0x293e47, Glass = 0x77b3b3;
        Transform bridge, trolley, ropes, hook, hangingReel, nozzleFlame;
        readonly Transform[] gateLights = new Transform[12];

        void BuildDispatchHall(CourtSketchMesh hall, Transform root)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 18.55f;
                hall.Box(Shadow, new(x,11.06f,0), new(.68f,.48f,36));
                hall.Box(Iron, new(x,11.36f,0), new(.26f,.15f,36));
                for (int bay = -2; bay <= 2; bay++)
                {
                    float z = bay * 7.75f;
                    hall.Stick(Shadow, new(side*20.48f,8.2f,z), new(x,10.85f,z), .30f);
                    hall.Box(Steel, new(side*19.53f,10.78f,z), new(2.53f,.25f,.48f));
                }
                hall.Push(new(0,0,side*20.57f), side<0?180:0);
                for (int wing = -1; wing <= 1; wing += 2)
                {
                    hall.Push(new(wing*5.91f,0,0));
                    hall.Box(Shadow, new(0,2.38f,0), new(5.15f,4.8f,.33f));
                    for (int slat=0;slat<7;slat++)
                        hall.Box(slat<2?Steel:Iron,new(0,.40f+slat*.62f,-.24f),new(4.72f,.57f,.17f),.035f);
                    hall.Box(Ocher,new(0,4.84f,-.20f),new(5.26f,.48f,.45f));
                    for(int post=-1;post<=1;post+=2)
                        hall.Box(Safety,new(post*2.22f,.56f,-.55f),new(.23f,1.14f,.25f));
                    hall.Pop();
                }
                hall.Pop();
            }

            bridge = Group(root, "Travelling bridge crane", Vector3.zero);
            var beams = new CourtSketchMesh();
            for (int side=-1; side<=1; side+=2)
            {
                float z = side*.74f;
                beams.Box(Ocher,new(0,11.07f,z),new(38.2f,.45f,.35f));
                beams.Box(Safety,new(0,12.03f,z),new(38.2f,.23f,.33f));
                for (int span=0;span<16;span++)
                {
                    float x=-18.8f+span*2.35f;
                    beams.Stick(Ocher,new(x,span%2==0?11.24f:11.96f,z),new(x+2.35f,span%2==0?11.96f:11.24f,z),.16f);
                }
                beams.Box(Shadow,new(side*18.55f,11.62f,0),new(1.13f,.43f,3.75f));
                beams.Box(Rust,new(side*18.55f,11.98f,0),new(.79f,.59f,1.38f));
                for (int end=-1;end<=1;end+=2)
                    beams.Box(Coal,new(side*18.55f,11.48f,end*1.32f),new(.6f,.27f,.75f));
            }
            for (int i=-3;i<=3;i++) beams.Box(Ocher,new(i*5.8f,11.04f,0),new(.30f,.28f,1.80f));
            // The cab is at the yard end; the centre of the bridge stays open above the match.
            beams.Box(Shadow,new(16.5f,9.97f,0),new(1.92f,1.72f,1.76f));
            beams.Box(Safety,new(16.5f,9.39f,0),new(2.05f,.55f,1.88f));
            for (int face=-1;face<=1;face+=2)
                beams.Box(Glass,new(16.5f,10.14f,face*.88f),new(1.55f,.7f,.08f));
            app.Clubhouse.BakeVenue(beams,bridge,"Ochre lattice girder and glazed operator cab");

            trolley=Group(bridge,"Reel trolley",Vector3.zero);
            var cart=new CourtSketchMesh();
            cart.Box(Shadow,new(0,10.75f,0),new(2.3f,.55f,2.05f));
            cart.Box(Rust,new(0,10.37f,0),new(1.66f,.62f,1.40f));
            for(int side=-1;side<=1;side+=2)
            {
                cart.Push(new(side*.8f,10.34f,0),Quaternion.Euler(0,0,90));
                cart.Drum(Safety,Vector3.zero,new(.85f,.27f,.85f),16);
                cart.Pop();
            }
            app.Clubhouse.BakeVenue(cart,trolley,"Winch housing");
            var wire=new CourtSketchMesh();
            for(int s=-1;s<=1;s+=2)wire.Box(Shadow,new(s*.31f,-.5f,0),new(.065f,1,.065f));
            ropes=Painted(wire,trolley,"Hoist cables");
            ropes.localPosition=Vector3.up*HoistHeight;
            var block=new CourtSketchMesh();
            block.Box(Safety,Vector3.zero,new(1.10f,.51f,.62f));
            for(int s=-1;s<=1;s+=2)
                block.Stick(Coal,new(s*.24f-.12f,-.20f,-.32f),new(s*.24f+.12f,.20f,-.32f),.11f);
            block.Stick(Coal,new(0,-.2f,0),new(-.16f,-.65f,0),.17f);
            block.Stick(Coal,new(-.16f,-.65f,0),new(.20f,-.76f,0),.17f);
            block.Stick(Coal,new(.20f,-.76f,0),new(.37f,-.47f,0),.15f);
            hook=Painted(block,trolley,"Striped lifting hook");

            hangingReel=Group(trolley,"Reel on the dispatch hook",Vector3.zero);
            hangingReel.gameObject.AddComponent<MeshFilter>().sharedMesh=loads[0].GetComponent<MeshFilter>().sharedMesh;
            hangingReel.gameObject.AddComponent<MeshRenderer>().sharedMaterial=ink;
            for(int lane=0;lane<Lanes.Length;lane++)
            {
                var lamp=new CourtSketchMesh();
                lamp.Box(Hot,new(0,.15f,0),new(.22f,.30f,.26f));
                gateLights[lane]=Painted(lamp,root,"Reel gate signal");
                var p=new Vector3(-Direction(lane)*RailX,.78f,Lanes[lane]+1.09f);
                gateLights[lane].localPosition=p;
                bool firstAtGate=true;
                for(int earlier=0;earlier<lane;earlier++)
                    if(Lanes[earlier]==Lanes[lane] && Direction(earlier)==Direction(lane)) { firstAtGate=false; break; }
                if(firstAtGate)hall.Box(Shadow,p,new(.35f,.24f,.36f));
            }
        }

        void DrawCrane(float now)
        {
            float arrive=Mathf.SmoothStep(0,1,(now+8)/4), lower=Mathf.SmoothStep(0,1,(now+4)/4);
            float recover=Mathf.SmoothStep(0,1,now/3), depart=Mathf.SmoothStep(0,1,(now-3)/7);
            bridge.localPosition=Vector3.forward*Mathf.Lerp(Mathf.Lerp(-4,Lanes[0],arrive),2.5f,depart);
            trolley.localPosition=Vector3.right*Mathf.Lerp(Mathf.Lerp(-16.25f,-RailX,arrive),-16.25f,depart);
            // At release the suspended reel and the authoritative rolling reel occupy the same point.
            float reelY=Mathf.Lerp(5.7f,Radius(0)+1f,lower);
            float blockY=Mathf.Lerp(reelY+1.55f,8.77f,recover);
            hook.localPosition=Vector3.up*blockY;
            ropes.localScale=new(1,HoistHeight-blockY,1);
            hangingReel.localPosition=Vector3.up*reelY;
            hangingReel.gameObject.SetActive(now<0);
            for(int i=0;i<gateLights.Length;i++)
            {
                float until=Release(i)-now;
                gateLights[i].gameObject.SetActive(until<=Warning && until>=-.40f && (until<=0 || Mathf.Sin(until*14)>-.3f));
            }
        }

        static void ShellBand(CourtSketchMesh m,int paint,float baseY,float bottomRadius,float topY,float topRadius,bool checker=false)
        {
            const int sides=24;
            for(int i=0;i<sides;i++)
            {
                float a=i*Mathf.PI*2/sides, b=(i+1)*Mathf.PI*2/sides;
                Vector3 p=new(Mathf.Cos(a),0,Mathf.Sin(a)), q=new(Mathf.Cos(b),0,Mathf.Sin(b));
                m.Face(checker && i/3%2==0?Vermilion:paint,
                    Vector3.up*baseY+p*bottomRadius,Vector3.up*topY+p*topRadius,
                    Vector3.up*topY+q*topRadius,Vector3.up*baseY+q*bottomRadius);
            }
        }

        void BuildTestArticle(CourtSketchMesh deck,Transform root)
        {
            var rocket=Group(root,"Heron test rocket above the exhaust trough",new(RocketX,0,RocketZ));
            var hull=new CourtSketchMesh();
            ShellBand(hull,Coal,3.75f,.85f,4.56f,.60f);
            ShellBand(hull,Iron,3.74f,.88f,3.92f,.85f);
            hull.Drum(Shadow,new(0,4.59f,0),new(2.18f,.30f,2.18f),24);
            ShellBand(hull,Vermilion,4.54f,1.00f,5.68f,1.72f);
            ShellBand(hull,Hull,5.68f,1.72f,6.35f,1.81f,true);
            ShellBand(hull,Hull,6.35f,1.81f,10.08f,1.81f);
            ShellBand(hull,Cerulean,10.08f,1.81f,10.88f,1.74f);
            ShellBand(hull,Hull,10.88f,1.74f,11.87f,1.49f);
            ShellBand(hull,Vermilion,11.87f,1.49f,13.11f,.90f);
            ShellBand(hull,Vermilion,13.11f,.90f,14.25f,.21f);
            hull.Plum(Rust,new(0,14.22f,0),new(.46f,.51f,.46f),12);
            for(int i=0;i<4;i++)
            {
                hull.Push(Vector3.zero,i*90+45);
                Vector3 a=new(1.56f,6.75f,-.09f), b=new(2.6f,4.54f,-.09f),
                    c=new(2.64f,3.78f,-.09f), d=new(1.05f,4.60f,-.09f), offset=Vector3.forward*.18f;
                hull.Face(Vermilion,a,b,c,d);
                hull.Face(Vermilion,d+offset,c+offset,b+offset,a+offset);
                hull.Face(Rust,a+offset,b+offset,b,a);
                hull.Face(Rust,b+offset,c+offset,c,b);
                hull.Pop();
            }
            // An enamel flight badge faces the court; the tail chequers still read in profile from either team end.
            hull.Push(new(-1.78f,8.53f,0),Quaternion.Euler(0,0,90));
            hull.Drum(Cerulean,Vector3.zero,new(1.55f,.12f,1.55f),24);
            hull.Push(new(0,.10f,0),Quaternion.Euler(0,31,0));
            hull.Ground(Hull,0,new(-.54f,-.36f),new(-.14f,.15f),new(.52f,.37f),new(.18f,-.07f));
            hull.Ground(Safety,.02f,new(-.10f,.07f),new(.25f,-.09f),new(.44f,-.48f));
            hull.Pop();hull.Pop();
            app.Clubhouse.BakeVenue(hull,rocket,"Heron enamel airframe and swept fins");

            deck.Push(rocket.localPosition);
            deck.Box(Shadow,new(.64f,.10f,0),new(4.85f,.22f,5.5f));
            deck.Box(Cerulean,new(2.72f,1.05f,0),new(.28f,2.12f,5.48f));
            deck.Box(Ice,new(2.72f,2.12f,0),new(.35f,.13f,5.52f));
            for(int z=-1;z<=1;z+=2)
            {
                var crest=new Vector3(-1.27f,1.46f,0);
                var foot=new Vector3(-1.27f,.28f,z*2.56f);
                var across=Vector3.right*2.58f;
                if(z>0)deck.Face(Iron,crest,foot,foot+across,crest+across);
                else deck.Face(Steel,crest,crest+across,foot+across,foot);
                deck.Stick(Shadow,crest,foot,.10f);
                deck.Stick(Steel,new(1.82f,.15f,z*2.05f),new(1.48f,4.62f,z*1.85f),.31f);
                deck.Stick(Steel,new(1.48f,4.62f,z*1.85f),new(.48f,5.36f,z*1.18f),.28f);
                deck.Box(Sea,new(3.12f,5.08f,z*1.2f),new(.33f,10.1f,.34f));
                deck.Stick(Cerulean,new(3.12f,.30f,z*1.20f),new(3.12f,3.36f,-z*1.20f),.17f);
                deck.Stick(Cerulean,new(3.12f,3.36f,z*1.20f),new(3.12f,6.40f,-z*1.20f),.17f);
                deck.Stick(Cerulean,new(3.12f,6.40f,z*1.20f),new(3.12f,9.49f,-z*1.20f),.17f);
            }
            deck.Box(Shadow,new(2.62f,9.52f,0),new(1.68f,.20f,3.10f));
            deck.Box(Ice,new(3.35f,10.16f,0),new(.08f,.10f,3.13f));
            for(int z=-1;z<=1;z++)
                deck.Box(Ice,new(3.35f,9.89f,z*1.46f),new(.08f,.7f,.08f));
            deck.Pop();
            // Repeat the control-room glazing behind both base lines, on either side of the actual exit.
            for(int end=-1;end<=1;end+=2)
            {
                deck.Push(new(0,0,end*20.60f),end<0?180:0);
                for(int wing=-1;wing<=1;wing+=2)
                {
                    float x=wing*6;
                    deck.Box(Sea,new(x,2.46f,0),new(5.9f,4.85f,.31f));
                    deck.Box(Shadow,new(x,2.96f,-.18f),new(5.25f,2.27f,.20f));
                    for(int pane=-1;pane<=1;pane++)
                        deck.Box(Glass,new(x+pane*1.68f,2.97f,-.30f),new(1.52f,1.90f,.10f));
                    deck.Box(Ice,new(x,1.80f,-.35f),new(5.48f,.11f,.38f));
                }
                deck.Pop();
            }
            var flame=new CourtSketchMesh();
            ShellBand(flame,Hot,-3.06f,.23f,-1.52f,.85f);
            ShellBand(flame,0xffe9b3,-1.52f,.85f,.0f,.64f);
            nozzleFlame=Painted(flame,rocket,"Firing plume into the deflector");
            nozzleFlame.localPosition=Vector3.up*3.76f;
            nozzleFlame.gameObject.SetActive(false);
        }

        void DrawNozzle(float now,bool pre,float strength)
        {
            float heat=pre?Mathf.SmoothStep(0,.22f,(now+2.5f)/2.5f):strength;
            nozzleFlame.gameObject.SetActive(heat>.015f);
            if(heat>.015f)
                nozzleFlame.localScale=new(.44f+.58f*heat,(.90f+.10f*Mathf.Sin(now*24))*heat,.44f+.58f*heat);
        }

        void EmitDeflectedVapour(float now,float strength)
        {
            float swirl=now*19+vapourCount;
            var fog=new ParticleSystem.EmitParams
            {
                position=new(RocketX,.98f,RocketZ+Mathf.Sin(swirl)*.39f),
                velocity=new(-1.45f,1.27f,3.55f),
                startLifetime=.98f,startSize=.60f+strength*.68f,startColor=new Color(.85f,.93f,.91f,.84f)
            };
            vapour.Emit(fog,1);
            fog.velocity=new(-1.45f,1.27f,-3.55f);
            vapour.Emit(fog,1);
        }
    }
}
