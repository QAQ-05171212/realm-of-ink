using UnityEngine;

namespace RealmOfInk.Art
{
    public sealed class KangleyuanArtMotion : MonoBehaviour
    {
        public Transform dragon;
        public Transform[] fish = new Transform[0];
        public Camera exhibitCamera;
        public Transform exhibitTarget;
        private Vector3 dragonOrigin;
        private float yaw = -28f;
        private float pitch = 20f;
        private float distance = 39f;

        private void Start()
        {
            if (dragon) dragonOrigin = dragon.localPosition;
        }

        private void LateUpdate()
        {
            float time = Time.time;
            if (dragon)
            {
                dragon.localPosition = dragonOrigin + Vector3.up * (Mathf.Sin(time * .24f) * .3f);
                dragon.localRotation = Quaternion.Euler(0f, Mathf.Sin(time * .1f) * 2f, 0f);
            }
            for (int i = 0; i < fish.Length; i++)
            {
                if (!fish[i]) continue;
                float angle = time * .09f + i * .9f;
                fish[i].localPosition = new Vector3(Mathf.Sin(angle) * 12f, 6f + Mathf.Sin(angle * 2f + i), 6f + Mathf.Cos(angle) * 12f);
                fish[i].localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(angle), 0f, -Mathf.Sin(angle)), Vector3.up);
            }
            if (!exhibitCamera || !exhibitTarget) return;
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxisRaw("Mouse X") * 2.5f;
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2f, 3f, 75f);
            }
            distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y * 2f, 8f, 75f);
            Vector3 direction = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
            Vector3 destination = exhibitTarget.position - direction * distance;
            exhibitCamera.transform.position = Vector3.Lerp(exhibitCamera.transform.position, destination, 1f - Mathf.Exp(-10f * Time.deltaTime));
            exhibitCamera.transform.rotation = Quaternion.LookRotation(exhibitTarget.position - exhibitCamera.transform.position, Vector3.up);
        }
    }
}
