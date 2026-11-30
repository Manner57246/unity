using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SuperDodgeball
{
    [DefaultExecutionOrder(100)]
    public sealed class DodgeCamera : MonoBehaviour
    {
        public DodgePlayer player;
        public float sensitivity = 0.1f;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; } = 11f;
        public Vector3 AimPoint { get; private set; }
        public bool AimedAtTarget { get; private set; }
        Camera lens;
        float zoom;
        float kick;
        Vector3 followAnchor;
        Vector3 followVelocity;
        bool anchorInitialized;
        float motionFov;
        float focusCharge, focusDistance = 15f;
        Volume focusVolume;
        VolumeProfile focusProfile;
        DepthOfField depthOfField;
        DodgeActor actor;
        public float FocusAmount => focusCharge;
        readonly RaycastHit[] aimHits = new RaycastHit[48];
        RaycastHit[] obstructionHits = new RaycastHit[48];
        Collider[] anchorOverlaps = new Collider[32];
        static readonly Vector3[] exitDirections = {Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back};

        void Awake()
        {
            lens = GetComponent<Camera>();
            var data = GetComponent<UniversalAdditionalCameraData>();
            if (data) data.requiresDepthTexture = true;
            var focus = new GameObject("Charge background focus", typeof(Volume));
            focus.transform.SetParent(transform, false);
            focusVolume = focus.GetComponent<Volume>();
            focusVolume.isGlobal = true;
            focusVolume.priority = 20f;
            focusVolume.weight = 0f;
            focusProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            depthOfField = focusProfile.Add<DepthOfField>(true);
            depthOfField.mode.Override(DepthOfFieldMode.Gaussian);
            depthOfField.gaussianMaxRadius.Override(0.85f);
            depthOfField.highQualitySampling.Override(false);
            focusVolume.sharedProfile = focusProfile;
        }
        public void Kick(float value) => kick = Mathf.Max(kick, value);

        void LateUpdate()
        {
            if (DodgeLessonCoach.FrameCamera(lens))
            {
                if (focusVolume) focusVolume.enabled = false;
                return;
            }
            if (DodgeTrainingRange.FrameCamera(lens)) return;
            if (!player) return;
            if (DodgeGame.InputCaptured && Mouse.current != null && !DodgeGame.Instance.CapturedThisFrame)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                Yaw += delta.x * sensitivity;
                Pitch = Mathf.Clamp(Pitch - delta.y * sensitivity, -32f, 65f);
            }
            UpdateView(Time.deltaTime);
        }

        public void UpdateView(float dt)
        {
            if (!lens) lens = GetComponent<Camera>();
            if (!actor || actor.gameObject != player.gameObject) actor = player.GetComponent<DodgeActor>();
            zoom = Mathf.Lerp(zoom, player.IsAiming ? 1f : 0f, 1f - Mathf.Exp(-12f * dt));
            focusCharge = Mathf.Lerp(focusCharge, player.IsAiming ? player.Charge : 0f, 1f - Mathf.Exp(-7f * dt));
            Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 anchor = player.transform.position + Vector3.up * 1.45f;
            if (actor.IsStunned && actor.Puppet && actor.Puppet.Ready) anchor = actor.Puppet.BodyCenter + Vector3.up * 0.4f;
            if (!anchorInitialized || dt >= 0.5f) { followAnchor = anchor; followVelocity = Vector3.zero; anchorInitialized = true; }
            else followAnchor = Vector3.SmoothDamp(followAnchor, anchor, ref followVelocity, 0.055f, float.PositiveInfinity, dt);
            anchor = followAnchor;
            Vector3 offset = new Vector3(Mathf.Lerp(0.8f, 1.02f, zoom), Mathf.Lerp(1.20f, 0.48f, zoom),
                -Mathf.Lerp(5.55f, 4.35f - focusCharge * 0.55f, zoom) - actor.ThrowPulse * 0.14f);
            kick = Mathf.MoveTowards(kick, 0f, dt * 0.2f);
            float tension = Mathf.SmoothStep(0f, 1f, (focusCharge - 0.45f) / 0.55f) * 0.012f;
            offset += new Vector3(Mathf.Sin(Time.time * 37f), Mathf.Cos(Time.time * 43f), 0f) * (kick + tension);
            motionFov = Mathf.Lerp(motionFov, player.MovementAmount * 3f + (player.IsDiving ? 2f : 0f), 1f - Mathf.Exp(-5f * dt));
            lens.fieldOfView = Mathf.Lerp(66f + motionFov, 54f - focusCharge * 11f, zoom) + actor.ThrowPulse * 1.7f;
            transform.SetPositionAndRotation(ResolveBoom(anchor, rotation * offset), rotation);
            RefreshAim();
            if (focusVolume)
            {
                // Volume enum overrides switch on for any nonzero weight. Disable the
                // volume explicitly at rest so an exponential tail cannot leave blur on.
                focusVolume.enabled = focusCharge > 0.05f;
                // Blur begins behind the aimed-at surface, keeping the target and the ball clear.
                focusDistance = Mathf.Lerp(focusDistance, Mathf.Clamp(Vector3.Distance(transform.position, AimPoint), 5f, 28f), 1f - Mathf.Exp(-6f * dt));
                depthOfField.gaussianStart.Override(focusDistance + 3f);
                depthOfField.gaussianEnd.Override(focusDistance + 18f);
                depthOfField.gaussianMaxRadius.Override(Mathf.Lerp(0.5f, 0.7f, focusCharge));
                focusVolume.weight = 1f;
            }
        }

        Vector3 ResolveBoom(Vector3 pivot, Vector3 offset)
        {
            bool inLocker = DodgeCourt.InRest(player.transform.position);
            float near = lens.nearClipPlane;
            float halfHeight = near * Mathf.Tan(lens.fieldOfView * .5f * Mathf.Deg2Rad);
            float radius = Mathf.Max(.22f, Mathf.Sqrt(near * near + halfHeight * halfHeight * (1f + lens.aspect * lens.aspect)) + .025f);
            if (inLocker) pivot = ClearPivot(pivot, radius);

            float length = offset.magnitude;
            Vector3 direction = offset / length;
            float travel = ClearDistance(pivot, direction, length, radius, inLocker);
            if (inLocker && travel < 1.7f)
            {
                // At a wall the normal pivot is inside the player's head. Crane over the
                // shoulder only as the boom retracts, keeping the original yaw and aim.
                float fraction = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.65f, 1.7f, travel));
                float rise = ClearDistance(pivot, Vector3.up, 1.35f * fraction, radius, true);
                pivot += Vector3.up * rise;
                travel = ClearDistance(pivot, direction, travel, radius, true);
            }
            return pivot + direction * travel;
        }

        bool BlocksCamera(Collider collider, bool inLocker)
        {
            if (collider.TryGetComponent<DodgeSurface>(out _)) return true;
            if (!inLocker) return false;
            if (collider.TryGetComponent<DodgeCameraObstacle>(out _)) return true;
            return collider.TryGetComponent<DodgeHitbox>(out var part) && part.actor && part.actor != actor;
        }

        float ClearDistance(Vector3 from, Vector3 direction, float distance, float radius, bool inLocker)
        {
            if (distance <= .001f) return 0;
            int count;
            var triggers = inLocker ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore;
            while ((count = Physics.SphereCastNonAlloc(from, radius, direction, obstructionHits, distance, ~0, triggers)) == obstructionHits.Length)
                System.Array.Resize(ref obstructionHits, obstructionHits.Length * 2);
            for (int i = 0; i < count; i++)
            {
                var hit = obstructionHits[i];
                if (BlocksCamera(hit.collider, inLocker))
                    distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - .035f));
            }
            return distance;
        }

        Vector3 ClearPivot(Vector3 pivot, float radius)
        {
            // A cast cannot see a collider already containing its start. This can happen
            // on a turn beside a thin partition, or when a teammate walks into the pivot.
            for (int pass = 0; pass < 4; pass++)
            {
                int count;
                while ((count = Physics.OverlapSphereNonAlloc(pivot, radius, anchorOverlaps, ~0, QueryTriggerInteraction.Collide)) == anchorOverlaps.Length)
                    System.Array.Resize(ref anchorOverlaps, anchorOverlaps.Length * 2);
                bool moved = false;
                for (int i = 0; i < count; i++)
                {
                    var other = anchorOverlaps[i];
                    if (!BlocksCamera(other, true)) continue;
                    Vector3 nearest = other.ClosestPoint(pivot);
                    Vector3 delta = pivot - nearest;
                    float separation = delta.magnitude;
                    if (separation >= radius) continue;
                    if (separation > .0001f) pivot = nearest + delta * ((radius + .012f) / separation);
                    else pivot = EscapeInterior(other, pivot, radius);

                    moved = true;
                }
                if (!moved) break;
            }
            return pivot;
        }

        static Vector3 EscapeInterior(Collider shape, Vector3 point, float radius)
        {
            // ClosestPoint returns the point itself inside a primitive. Cast in from
            // outside its bounds to find the nearest exit, including rotated thin panels.
            float reach = shape.bounds.size.magnitude + radius;
            Vector3 best = point;
            float bestDistance = float.PositiveInfinity;
            foreach (var localDirection in exitDirections)
            {
                Vector3 direction = shape.transform.TransformDirection(localDirection);
                var ray = new Ray(point + direction * reach, -direction);
                if (!shape.Raycast(ray, out var hit, reach + .001f)) continue;
                Vector3 candidate = hit.point + hit.normal * (radius + .012f);
                float distance = (candidate - point).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = candidate;
            }
            return best;
        }

        public void SetView(float yaw, float pitch)
        {
            Yaw = yaw;
            Pitch = Mathf.Clamp(pitch, -32f, 65f);
            UpdateView(1f);
        }

        public void LookAtPoint(Vector3 point)
        {
            Vector3 anchor = player.transform.position + Vector3.up * 1.45f;
            Vector3 direction = (point - anchor).normalized;
            Yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            Pitch = -Mathf.Asin(direction.y) * Mathf.Rad2Deg;
            // Correct for the camera's shoulder offset using the actual camera location.
            for (int i = 0; i < 5; i++)
            {
                UpdateView(1f);
                direction = (point - transform.position).normalized;
                Yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                Pitch = -Mathf.Asin(direction.y) * Mathf.Rad2Deg;
            }
            UpdateView(1f);
        }

        public void RefreshAim()
        {
            Vector3 origin = transform.position;
            Vector3 direction = transform.forward;
            AimPoint = origin + direction * 75f;
            AimedAtTarget = false;
            float nearest = 75f;
            int count = Physics.RaycastNonAlloc(origin, direction, aimHits, nearest, ~0, QueryTriggerInteraction.Collide);
            DodgeActor self = player.GetComponent<DodgeActor>();
            for (int i = 0; i < count; i++)
            {
                var part = aimHits[i].collider.GetComponent<DodgeHitbox>();
                var drop = aimHits[i].collider.GetComponent<DodgeAirdrop>();
                var spectator=aimHits[i].collider.GetComponent<DodgeSpectatorHitbox>();
                if (part && part.actor == self) continue;
                if (!part && !drop && !spectator && !aimHits[i].collider.GetComponent<DodgeSurface>()) continue;
                if (aimHits[i].distance >= nearest) continue;
                nearest = aimHits[i].distance;
                AimPoint = aimHits[i].point;
                AimedAtTarget = part != null || drop != null || spectator != null;
            }
        }

        void OnDestroy()
        {
            if (focusProfile)
            {
                foreach (var component in focusProfile.components) if (component) Destroy(component);
                Destroy(focusProfile);
            }
        }
    }
}
