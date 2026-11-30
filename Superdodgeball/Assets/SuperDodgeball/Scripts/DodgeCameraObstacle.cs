using UnityEngine;

namespace SuperDodgeball
{
    // Volumes for opaque set dressing. Players, balls and the referee keep their usual colliders.
    internal sealed class DodgeCameraObstacle : MonoBehaviour
    {
        internal static void Box(Transform parent, string label, Vector3 center, Vector3 size)
        {
            var volume = new GameObject(label, typeof(BoxCollider), typeof(DodgeCameraObstacle));
            volume.transform.SetParent(parent, false);
            volume.transform.localPosition = center;
            volume.layer = LayerMask.NameToLayer("Ignore Raycast");
            var box = volume.GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
        }
    }
}
