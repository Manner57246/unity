using UnityEngine;

namespace SuperDodgeball
{
    internal sealed partial class DodgeLessonCoach : MonoBehaviour
    {
        static DodgeLessonCoach active;
        readonly Vector3 chair = new Vector3(-3.8f, .54f, 4.87f);
        Vector3 walkFrom;
        float walk, clock, readAmount, shotTime;
        bool walking, wantsPaper, framing;
        float portraitYaw;
        Vector3 previousEye;
        Quaternion previousLook;
        float previousFov;
        public bool AtChair { get; private set; }
        public Vector3 HeadWorld => head.position;
        public Vector3 FeetWorld => transform.position;

        internal static DodgeLessonCoach Create(Transform court, DodgeActor player)
        {
            var coach = new GameObject("大学教练").AddComponent<DodgeLessonCoach>();
            coach.transform.SetParent(court, false);
            coach.transform.localPosition = new Vector3(-2.65f, 0, -1.6f);
            coach.transform.localRotation = Quaternion.Euler(0, 157, 0);
            coach.BuildModel(player);
            coach.InitializeVoice();
            active = coach;
            return coach;
        }

        public void ToLocker(Vector3 feet, float yaw)
        {
            walking = AtChair = wantsPaper = framing = false;
            walk = readAmount = 0;
            transform.SetPositionAndRotation(feet, Quaternion.Euler(0, yaw, 0));
            Pose();
            ChooseLockerShot();
        }

        void ChooseLockerShot()
        {
            // The locker is occupied by four teammates/opponents. Test the foreground
            // of each three-quarter shot once when entering, before yielding the camera.
            float best=float.NegativeInfinity;
            var walls = new RaycastHit[24];
            foreach (float angle in new[]{-42f,42f,-63f,63f,0f})
            {
                var front=Quaternion.Euler(0,angle,0)*transform.forward;
                PortraitPlacement(front,false,out var target,out var eye);
                Vector3 ray=eye-HeadWorld;
                int n=Physics.SphereCastNonAlloc(HeadWorld,.16f,ray.normalized,walls,ray.magnitude,~0,QueryTriggerInteraction.Ignore);
                float clearance=5;
                for(int i=0;i<n;i++)
                    if(walls[i].collider.GetComponent<DodgeSurface>()) clearance-=12;
                var view=(target-eye).normalized;
                foreach(var actor in DodgeApp.Instance.Actors)
                {
                    if(!actor || !actor.gameObject.activeInHierarchy)continue;
                    var chest=actor.transform.position+Vector3.up*1.5f;
                    var delta=chest-eye;
                    float depth=Vector3.Dot(delta,view);
                    if(depth < -.6f || depth > ray.magnitude+.2f)continue;
                    float lateral=(delta-view*depth).magnitude;
                    clearance-=Mathf.Max(0,1.35f+Mathf.Max(0,depth)*.48f-lateral)*3.3f;
                }
                // Prefer the gentler three-quarter angle when both axes are clear.
                clearance-=Mathf.Abs(Mathf.Abs(angle)-42)*.003f;
                if(clearance>best){best=clearance;portraitYaw=angle;}
            }
        }

        void PortraitPlacement(Vector3 front,bool walkingShot,out Vector3 target,out Vector3 eye)
        {
            Vector3 right=Vector3.Cross(Vector3.up,-front).normalized;
            target=HeadWorld-Vector3.up*(walkingShot?.62f:.23f)+right*(walkingShot?.20f:.65f);
            eye=target+front*(walkingShot?5.2f:3.0f)+Vector3.up*(walkingShot?1.12f:.25f);
        }

        public void BeginWalkToChair()
        {
            if (walking || AtChair) return;
            walkFrom = transform.localPosition;
            framing = false;
            walking = true;
            walk = 0;
        }

        public void SetReading(bool value) => wantsPaper = value;

        public void Tick(float dt)
        {
            clock += dt;
            if (walking)
            {
                walk = Mathf.MoveTowards(walk, 1, dt / 3.65f);
                float t = Mathf.SmoothStep(0, 1, walk);
                var p = Vector3.Lerp(walkFrom, chair, t);
                p.y = Mathf.Lerp(walkFrom.y, chair.y, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.77f,.94f,t)));
                transform.localPosition = p;
                var forward = Vector3.ProjectOnPlane(chair-walkFrom, Vector3.up).normalized;
                var target = Quaternion.Slerp(Quaternion.LookRotation(forward), Quaternion.Euler(0,180,0),
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(.75f,1,t)));
                transform.localRotation = Quaternion.RotateTowards(transform.localRotation, target, 255f*dt);
                if (walk >= 1) { walking = false; AtChair = true; framing = false; }
            }
            readAmount = Mathf.MoveTowards(readAmount, wantsPaper && AtChair ? 1f : 0f, 3.3f*dt);
            TickSpeech(dt);
            Pose();
        }

        public static bool FrameCamera(Camera lens)
        {
            var c = active;
            if (!c || !c.isActiveAndEnabled || !lens) return false;
            if (!c.walking && !c.Speaking) { c.framing = false; return false; }
            if (!c.framing)
            {
                c.previousEye = lens.transform.position;
                c.previousLook = lens.transform.rotation;
                c.previousFov = lens.fieldOfView;
                c.framing = true;
                c.shotTime = 0;
            }
            float dt = DodgeApp.Instance.Paused ? 0 : Time.unscaledDeltaTime;
            c.shotTime += dt;
            Vector3 front = c.walking ? c.transform.parent.TransformDirection(new Vector3(1f,0,-.4f).normalized)
                : Quaternion.Euler(0,c.portraitYaw,0)*c.transform.forward;
            c.PortraitPlacement(front,c.walking,out var target,out var eye);
            // A transfer to the clubhouse must never fly through the intervening buildings.
            if ((c.previousEye-eye).sqrMagnitude>144) c.shotTime=1;
            float ease = Mathf.SmoothStep(0,1,Mathf.Clamp01(c.shotTime/.38f));
            var look = Quaternion.LookRotation(target-eye,Vector3.up);
            lens.transform.SetPositionAndRotation(Vector3.Lerp(c.previousEye,eye,ease), Quaternion.Slerp(c.previousLook,look,ease));
            lens.fieldOfView = Mathf.Lerp(c.previousFov, c.walking?43f:38f, ease);
            return true;
        }

        void OnDisable() { if (active==this) active=null; }
        void OnDestroy()
        {
            if (active==this) active=null;
            if (syllable) Destroy(syllable);
        }
    }
}
