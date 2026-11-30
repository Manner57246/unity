using System.Collections.Generic;
using UnityEngine;

namespace SuperDodgeball
{
    // An isolated warm-up annex for the live player, shoulder camera and ball physics.
    internal sealed class DodgeLessonCourt : MonoBehaviour
    {
        public Collider Pad {get;private set;}
        public Transform Marker {get;private set;}
        Material courtPaint;
        readonly List<Mesh> courtMeshes = new();
        public DodgeLessonCoach Coach { get; private set; }
        public bool Speaking => Coach.Speaking;
        public bool AtChair => Coach.AtChair;
        public void Speak(params string[] lines) => Coach.Speak(lines);
        public void AdvanceSpeech() => Coach.AdvanceSpeech();
        public void DrawSpeech() => Coach.DrawSpeech();
        public void Quip(string text) => Coach.Quip(text);
        public void BeginWalkToChair() => Coach.BeginWalkToChair();
        public void SetReading(bool value) => Coach.SetReading(value);
        public void ToLocker(Vector3 feet, float yaw) => Coach.ToLocker(feet, yaw);
        float gesture;
        const int Green=0x366d63, Chalk=0xf4e4be, Orange=0xec9856, Dark=0x274d4b;
        public static DodgeLessonCourt Create(Vector3 origin)
        {
            var court=new GameObject("Referee's teaching gym").AddComponent<DodgeLessonCourt>();
            court.transform.position=origin;
            court.Build();
            return court;
        }
        Transform Bake(CourtSketchMesh mesh, string label)
        {
            var obj = mesh.Bake(label, transform, courtPaint);
            courtMeshes.Add(obj.GetComponent<MeshFilter>().sharedMesh);
            return obj.transform;
        }
        BoxCollider Solid(Transform parent,Vector3 center,Vector3 size)
        {
            var block=new GameObject("Training surface",typeof(DodgeSurface),typeof(BoxCollider));
            block.transform.SetParent(parent,false);block.transform.localPosition=center;
            var box=block.GetComponent<BoxCollider>();box.size=size;return box;
        }
        public void SetPad(Vector3 position)=>Pad.transform.parent.localPosition=position;
        void Build()
        {
            courtPaint=new Material(Resources.Load<Shader>("Court/Neighbourhood"));
            var room=new CourtSketchMesh();
            void Box(int color,float x,float y,float z,float w,float h,float d)=>room.Box(color,new Vector3(x,y,z),new Vector3(w,h,d),.01f);
            void Wall(float x,float z,float w,float d)
            {
                Box(Green,x,1.6f,z,w,3.2f,d);Box(Dark,x,.53f,z,w+.12f,1.04f,d+.12f);
                Box(Chalk,x,2.74f,z,w+.045f,.09f,d+.045f);
                Solid(transform,new Vector3(x,1.6f,z),new Vector3(w,3.2f,d));
            }
            Box(0xcc9a63,0,-.14f,0,17,.28f,22);
            Solid(transform,new Vector3(0,-.14f,0),new Vector3(17,.28f,22));
            for(int i=-8;i<=8;i++)Box(0xb7895a,i,.003f,0,.012f,.005f,21.4f);
            Wall(0,11,17,.45f); Wall(0,-11,17,.45f);Wall(-8.5f,0,.45f,22);Wall(8.5f,0,.45f,22);
            Box(Chalk,0,.014f,1,15,.024f,.17f);
            for(int i=-1;i<=1;i+=2)
            {
                Box(Chalk,i*7.5f,.015f,0,.095f,.022f,19);
                Box(Chalk,0,.015f,i*9.5f,15,.022f,.095f);
            }
            // A tiered officials' platform and fabric pennants behind the target.
            Box(0x9c714a,-3.8f,.27f,4.8f,3.3f,.54f,2);
            Box(0xa66a42,-3.8f,1.03f,4.91f,.81f,.13f,.70f);
            Box(0xa66a42,-3.8f,1.45f,5.21f,.81f,.37f,.10f);
            for(int side=-1;side<=1;side+=2)
            {
                Box(Dark,-3.8f+side*.31f,.80f,4.64f,.07f,.55f,.07f);
                Box(Dark,-3.8f+side*.31f,1.04f,5.19f,.07f,1.03f,.07f);
            }
            for(int i=0;i<5;i++)
            {
                float x=(i-2)*2.75f;
                Box(i%2==0?Chalk:Orange,x,2.25f,10.70f,1.05f,1.6f,.06f);
                Box(Green,x,2.3f,10.645f,.16f,.76f,.04f);
            }
            Bake(room,"Warm-up court, pennants and referee's dais");
            Coach = DodgeLessonCoach.Create(transform, DodgeApp.Instance.Actors[0]);
            var ring=new CourtSketchMesh();ring.Ring(0xffbd49,Vector3.zero,1.35f,1.35f,.16f);
            Marker=Bake(ring,"Lesson destination");Marker.gameObject.SetActive(false);
            var face=new CourtSketchMesh();
            face.Box(Dark,Vector3.zero,new Vector3(3.3f,2.65f,.28f),.16f);
            face.Push(new Vector3(0,0,-.16f),Quaternion.Euler(-90,0,0));
            face.Drum(Chalk,Vector3.zero,new Vector3(2.42f,.06f,2.42f),32);
            face.Drum(Orange,new Vector3(0,.06f,0),new Vector3(1.63f,.06f,1.63f),32);
            face.Drum(Chalk,new Vector3(0,.12f,0),new Vector3(.66f,.06f,.66f),24);face.Pop();
            var target=Bake(face,"Training pad");
            Pad=Solid(target,new Vector3(0,0,-.12f),new Vector3(3.30f,2.65f,.42f));
            SetPad(new Vector3(1.9f,1.72f,2.0f));
        }
        public void TickPresentation(float dt)
        {
            Coach.Tick(dt);
            gesture+=dt;
            if(Marker.gameObject.activeSelf)Marker.localScale=Vector3.one*(1f+.053f*Mathf.Sin(gesture*5));
        }
        void OnDestroy()
        {
            foreach (var mesh in courtMeshes) if (mesh) Destroy(mesh);
            if(courtPaint)Destroy(courtPaint);
        }
    }
}
