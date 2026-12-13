using RealmOfInk.Space;
using UnityEngine;
using N = System.Numerics;

namespace RealmOfInk.Spatial
{
    public static class CameraSpace
    {
        public static N.Vector3 ToMath(Vector3 v) { return new N.Vector3(v.x,v.y,v.z); }
        public static Vector3 ToUnity(N.Vector3 v) { return new Vector3(v.X,v.Y,v.Z); }

        public static N.Matrix4x4 View(Camera camera)
        {
            Transform t = camera.transform;
            return SpaceMath.View(ToMath(t.position),ToMath(t.position+t.forward),ToMath(t.up));
        }

        public static N.Matrix4x4 Projection(Camera camera)
        {
            if (camera.orthographic)
            {
                float h=camera.orthographicSize, w=h*camera.aspect;
                return SpaceMath.Orthographic(-w,w,-h,h,camera.nearClipPlane,camera.farClipPlane);
            }
            return SpaceMath.Perspective(camera.fieldOfView,camera.aspect,camera.nearClipPlane,camera.farClipPlane);
        }

        public static Viewport Viewport(Camera camera)
        {
            Rect r = camera.pixelRect;
            return new Viewport(r.x,r.y,r.width,r.height);
        }
    }
}
