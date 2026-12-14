using UnityEngine;

namespace RealmOfInk.Combat
{
    public static class Rotation
    {
        public static Quaternion ShortArc(Quaternion a, Quaternion b, float t)
        {
            a = a.normalized;
            b = b.normalized;
            t = Mathf.Clamp01(t);
            float dot = Quaternion.Dot(a, b);
            if (dot < 0)
            {
                b = new Quaternion(-b.x, -b.y, -b.z, -b.w);
                dot = -dot;
            }
            float x = 1 - t, y = t;
            if (dot < .9995f)
            {
                float theta = Mathf.Acos(dot), divisor = Mathf.Sin(theta);
                x = Mathf.Sin(x * theta) / divisor;
                y = Mathf.Sin(y * theta) / divisor;
            }
            return new Quaternion(a.x*x+b.x*y, a.y*x+b.y*y, a.z*x+b.z*y, a.w*x+b.w*y).normalized;
        }

        public static Quaternion Key(Vector3 start, Vector3 apex, Vector3 end, float t, float peak)
        {
            Quaternion mid = Quaternion.Euler(apex);
            return t < peak ? ShortArc(Quaternion.Euler(start), mid, t / peak)
                : ShortArc(mid, Quaternion.Euler(end), (t - peak) / (1 - peak));
        }

        public static Quaternion Sample(float t, bool spherical)
        {
            Vector3 a = new Vector3(0, 350, 0), b = new Vector3(0, 10, 0);
            return spherical ? ShortArc(Quaternion.Euler(a), Quaternion.Euler(b), t)
                : Quaternion.Euler(Vector3.Lerp(a, b, t));
        }
    }
}
