using UnityEngine;

namespace RealmOfInk.Spatial
{
    public sealed class OrbitCamera : MonoBehaviour
    {
        private Transform follow;
        private float yaw;
        private float eyePitch;
        public bool SchoolView { get; set; }
        bool turnNorth;
        public void FaceAvenue() { turnNorth=true; }
        public void FaceSchool() { yaw=90; eyePitch=-9; turnNorth=false; }
        public bool FirstPerson { get; private set; }

        public void SetFirstPerson(bool active)
        {
            FirstPerson = active;
            if (follow == null || !enabled) return;
            pivot = follow.position + Vector3.up * 0.65f;
            Reposition(1);
        }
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
            yaw = SchoolView?90:0;
            eyePitch=SchoolView?-9:0;
            pitch = 26;
            distance = 5.65f;
            pivot = target.position + Vector3.up * 0.65f;
            Reposition(1);
        }

        public void ResetHeading()
        {
            yaw = eyePitch = 0;
            if (follow) pivot = follow.position + Vector3.up * .65f;
        }

        public void Turn(float horizontal, float vertical)
        {
            if(Mathf.Abs(horizontal)+Mathf.Abs(vertical)>.16f) turnNorth=false;
            yaw += horizontal * 3;
            if (FirstPerson) eyePitch = Mathf.Clamp(eyePitch - vertical * 2.5f, -78, 78);
            else pitch = Mathf.Clamp(pitch - vertical * 2.5f, 13, 68);
        }

        public void ReadInput()
        {
            if (FirstPerson ? Cursor.lockState == CursorLockMode.Locked : Input.GetMouseButton(SchoolView?2:1))
                Turn(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            if (!FirstPerson) distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y * 0.5f, 3.25f, 8.0f);
        }

        private void LateUpdate()
        {
            if (follow == null) return;
            float response = 1 - Mathf.Exp(-12 * Time.deltaTime);
            if(turnNorth)
            {
                yaw=Mathf.LerpAngle(yaw,0,response*.33f);
                eyePitch=Mathf.Lerp(eyePitch,8,response*.33f);
                if(Mathf.Abs(Mathf.DeltaAngle(yaw,0))<.1f) turnNorth=false;
            }
            pivot = Vector3.Lerp(pivot, follow.position + Vector3.up * 0.65f, response);
            Reposition(response);
        }

        private void Reposition(float response)
        {
            if (SchoolView)
            {
                Vector3 start = follow.position - Vector3.up * .9f;
                if (FirstPerson)
                    transform.SetPositionAndRotation(start+Vector3.up*1.72f,Quaternion.Euler(eyePitch,yaw,0));
                else
                {
                    transform.position=start+Vector3.up*3.2f-Forward*7.6f;
                    transform.LookAt(start+Vector3.up*(3.2f-7.6f*Mathf.Tan((eyePitch+9)*Mathf.Deg2Rad)));
                }
                return;
            }
            if (FirstPerson)
            {
                transform.SetPositionAndRotation(follow.position + Vector3.up * .82f, Quaternion.Euler(eyePitch, yaw, 0));
                return;
            }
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
