using UnityEngine;

namespace RealmOfInk.Spatial
{
    public sealed class OrbitCamera : MonoBehaviour
    {
        private Transform follow;
        private float yaw;
        private float pitch = 26;
        private float distance = 5.65f;
        private Vector3 pivot;

        public Vector3 Forward
        {
            get { return Quaternion.Euler(0, yaw, 0) * Vector3.forward; }
        }

        public void Bind(Transform target)
        {
            follow = target;
            yaw = 0;
            pitch = 26;
            distance = 5.65f;
            pivot = target.position + Vector3.up * 0.65f;
            Reposition(1);
        }

        public void ReadInput()
        {
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxisRaw("Mouse X") * 3.0f;
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2.5f, 13, 68);
            }
            distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y * 0.5f, 3.25f, 8.0f);
        }

        private void LateUpdate()
        {
            if (follow == null) return;
            float response = 1 - Mathf.Exp(-12 * Time.deltaTime);
            pivot = Vector3.Lerp(pivot, follow.position + Vector3.up * 0.65f, response);
            Reposition(response);
        }

        private void Reposition(float response)
        {
            Vector3 look = Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
            float available = distance;
            if (Physics.SphereCast(pivot, 0.2f, -look, out RaycastHit hit, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                available = Mathf.Max(0.2f, hit.distance - 0.17f);
            Vector3 desired = pivot - look * available;
            // Shorten immediately at a new obstruction, then ease back into open space.
            float current = Vector3.Distance(transform.position, pivot);
            if (available < current && available < distance) response = 1;
            transform.position = Vector3.Lerp(transform.position, desired, response);
            transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
        }
    }
}
