using System;
using System.Numerics;

namespace RealmOfInk.Space
{
    public static class RayPicker
    {
        public static bool TryScreenRay(Vector2 pixel, Matrix4x4 view, Matrix4x4 projection, Viewport viewport, out SpaceRay ray)
        {
            ray = default(SpaceRay);
            Matrix4x4 inverse;
            Vector3 near, far;
            if (!viewport.Contains(pixel) || !SpaceMath.TryInverse(projection*view, out inverse) ||
                !SpaceMath.TryUnproject(pixel,-1,inverse,viewport,out near) ||
                !SpaceMath.TryUnproject(pixel,1,inverse,viewport,out far) || (far-near).LengthSquared() < 1e-12f)
                return false;
            ray = new SpaceRay(near,far-near);
            return true;
        }

        public static bool TryPlane(SpaceRay ray, Vector3 planePoint, Vector3 planeNormal, out Vector3 point, out float distance)
        {
            point = default(Vector3);
            distance = 0;
            if (!SpaceMath.Finite(ray.Origin) || !SpaceMath.Finite(ray.Direction) || !SpaceMath.Finite(planePoint) ||
                !SpaceMath.Finite(planeNormal) || planeNormal.LengthSquared() < 1e-12f || ray.Direction.LengthSquared() < 1e-12f)
                return false;
            Vector3 normal = Vector3.Normalize(planeNormal);
            float denominator = Vector3.Dot(normal,ray.Direction);
            if (Math.Abs(denominator) < 1e-6f) return false;
            float t = Vector3.Dot(normal,planePoint-ray.Origin)/denominator;
            if (!SpaceMath.Finite(t) || t < 0) return false;
            Vector3 candidate = ray.Origin+t*ray.Direction;
            if (!SpaceMath.Finite(candidate)) return false;
            point = candidate;
            distance = t;
            return true;
        }
    }
}
