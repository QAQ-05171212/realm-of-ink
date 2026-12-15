using System;
using UnityEngine;

namespace RealmOfInk.Shadow
{
    // CPU projection follows Unity/OpenGL clip coordinates. Stored colour depth is
    // always near=0, far=1, independently of the hardware depth attachment.
    public static class ShadowMath
    {
        public static Matrix4x4 View(Vector3 position, Quaternion rotation)
        {
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;
            Vector3 forward = rotation * Vector3.forward;
            Matrix4x4 view = Matrix4x4.identity;
            view.SetRow(0, new Vector4(right.x, right.y, right.z, -Vector3.Dot(right, position)));
            view.SetRow(1, new Vector4(up.x, up.y, up.z, -Vector3.Dot(up, position)));
            view.SetRow(2, new Vector4(-forward.x, -forward.y, -forward.z, Vector3.Dot(forward, position)));
            return view;
        }

        public static bool ValidFrustum(float halfExtent, float near, float far)
        {
            return float.IsFinite(halfExtent) && float.IsFinite(near) && float.IsFinite(far) &&
                halfExtent > 0 && near > 0 && far > near;
        }

        public static Matrix4x4 Projection(float halfExtent, float near, float far)
        {
            if (!ValidFrustum(halfExtent, near, far))
                throw new ArgumentOutOfRangeException(nameof(halfExtent), "Invalid light frustum.");
            Matrix4x4 projection = Matrix4x4.zero;
            projection.m00 = projection.m11 = 1 / halfExtent;
            projection.m22 = -2 / (far - near);
            projection.m23 = -(far + near) / (far - near);
            projection.m33 = 1;
            return projection;
        }

        public static Matrix4x4 TextureMatrix(Matrix4x4 view, Matrix4x4 projection)
        {
            Matrix4x4 remap = Matrix4x4.identity;
            remap.m00 = remap.m11 = remap.m22 = .5f;
            remap.m03 = remap.m13 = remap.m23 = .5f;
            return remap * projection * view;
        }
    }
}
