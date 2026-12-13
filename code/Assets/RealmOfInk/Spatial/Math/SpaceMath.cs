using System;
using System.Numerics;

namespace RealmOfInk.Space
{
    public static class SpaceMath
    {
        private const float Epsilon = 1e-6f;

        public static bool Finite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        public static bool Finite(Vector3 value)
        {
            return Finite(value.X) && Finite(value.Y) && Finite(value.Z);
        }

        public static bool Finite(Matrix4x4 m)
        {
            return Finite(m.M11) && Finite(m.M12) && Finite(m.M13) && Finite(m.M14) &&
                Finite(m.M21) && Finite(m.M22) && Finite(m.M23) && Finite(m.M24) &&
                Finite(m.M31) && Finite(m.M32) && Finite(m.M33) && Finite(m.M34) &&
                Finite(m.M41) && Finite(m.M42) && Finite(m.M43) && Finite(m.M44);
        }

        // System.Numerics supplies the container; this operation uses column vectors.
        public static Vector4 Transform(Matrix4x4 m, Vector4 v)
        {
            return new Vector4(
                m.M11*v.X + m.M12*v.Y + m.M13*v.Z + m.M14*v.W,
                m.M21*v.X + m.M22*v.Y + m.M23*v.Z + m.M24*v.W,
                m.M31*v.X + m.M32*v.Y + m.M33*v.Z + m.M34*v.W,
                m.M41*v.X + m.M42*v.Y + m.M43*v.Z + m.M44*v.W);
        }

        public static Matrix4x4 View(Vector3 eye, Vector3 target, Vector3 up)
        {
            if (!Finite(eye) || !Finite(target) || !Finite(up) || (target-eye).LengthSquared() < 1e-12f || up.LengthSquared() < 1e-12f)
                throw new ArgumentException("View requires distinct eye and target and a nonzero up vector.");
            Vector3 forward = Vector3.Normalize(target-eye);
            Vector3 right = Vector3.Cross(Vector3.Normalize(up), forward);
            if (right.LengthSquared() < 1e-10f)
            {
                Vector3 alternate = Math.Abs(forward.Y) < 0.99f ? Vector3.UnitY : Vector3.UnitX;
                right = Vector3.Cross(alternate, forward);
            }
            right = Vector3.Normalize(right);
            Vector3 actualUp = Vector3.Cross(forward, right);
            return new Matrix4x4(
                right.X, right.Y, right.Z, -Vector3.Dot(right,eye),
                actualUp.X, actualUp.Y, actualUp.Z, -Vector3.Dot(actualUp,eye),
                -forward.X, -forward.Y, -forward.Z, Vector3.Dot(forward,eye),
                0, 0, 0, 1);
        }

        public static Matrix4x4 Perspective(float verticalFovDegrees, float aspect, float near, float far)
        {
            ValidateDepth(near, far);
            if (!Finite(verticalFovDegrees) || verticalFovDegrees <= 0 || verticalFovDegrees >= 180 || !Finite(aspect) || aspect <= 0)
                throw new ArgumentOutOfRangeException("perspective");
            float scale = 1f / (float)Math.Tan(verticalFovDegrees * Math.PI / 360.0);
            return new Matrix4x4(
                scale/aspect, 0, 0, 0,
                0, scale, 0, 0,
                0, 0, -(far+near)/(far-near), -2*far*near/(far-near),
                0, 0, -1, 0);
        }

        public static Matrix4x4 Orthographic(float left, float right, float bottom, float top, float near, float far)
        {
            ValidateDepth(near, far);
            if (!Finite(left) || !Finite(right) || !Finite(bottom) || !Finite(top) || right <= left || top <= bottom)
                throw new ArgumentOutOfRangeException("orthographic");
            return new Matrix4x4(
                2/(right-left), 0, 0, -(right+left)/(right-left),
                0, 2/(top-bottom), 0, -(top+bottom)/(top-bottom),
                0, 0, -2/(far-near), -(far+near)/(far-near),
                0, 0, 0, 1);
        }

        public static Matrix4x4 Model(Vector3 position, Quaternion rotation, Vector3 scale)
        {
            float length = rotation.LengthSquared();
            if (!Finite(position) || !Finite(scale) || !Finite(length) || length < 1e-12f)
                throw new ArgumentException("Model transform requires finite values and a nonzero quaternion.");
            Quaternion q = Quaternion.Normalize(rotation);
            float x=q.X, y=q.Y, z=q.Z, w=q.W;
            return new Matrix4x4(
                (1-2*y*y-2*z*z)*scale.X, (2*x*y-2*z*w)*scale.Y, (2*x*z+2*y*w)*scale.Z, position.X,
                (2*x*y+2*z*w)*scale.X, (1-2*x*x-2*z*z)*scale.Y, (2*y*z-2*x*w)*scale.Z, position.Y,
                (2*x*z-2*y*w)*scale.X, (2*y*z+2*x*w)*scale.Y, (1-2*x*x-2*y*y)*scale.Z, position.Z,
                0, 0, 0, 1);
        }

        public static ProjectedPoint Project(Vector3 world, Matrix4x4 view, Matrix4x4 projection, Viewport viewport)
        {
            ProjectedPoint result = new ProjectedPoint { Status = ProjectionStatus.Degenerate };
            if (!viewport.IsValid || !Finite(world) || !Finite(view) || !Finite(projection)) return result;
            Vector4 camera = Transform(view, new Vector4(world,1));
            Vector4 clip = Transform(projection, camera);
            if (!Finite(clip.W) || Math.Abs(clip.W) < Epsilon) return result;
            Vector3 ndc = new Vector3(clip.X,clip.Y,clip.Z)/clip.W;
            if (!Finite(ndc)) return result;
            result.Pixel = new Vector2(viewport.X+(ndc.X+1)*viewport.Width/2, viewport.Y+(ndc.Y+1)*viewport.Height/2);
            result.NdcDepth = ndc.Z;
            bool inside = Math.Abs(ndc.X) <= 1+Epsilon && Math.Abs(ndc.Y) <= 1+Epsilon && Math.Abs(ndc.Z) <= 1+Epsilon;
            result.Status = camera.Z >= 0 ? ProjectionStatus.BehindCamera : (inside ? ProjectionStatus.Visible : ProjectionStatus.Outside);
            return result;
        }

        public static bool TryInverse(Matrix4x4 matrix, out Matrix4x4 inverse)
        {
            inverse = default(Matrix4x4);
            return Finite(matrix) && Matrix4x4.Invert(matrix, out inverse) && Finite(inverse);
        }

        public static bool TryUnproject(Vector2 pixel, float ndcDepth, Matrix4x4 inverseViewProjection, Viewport viewport, out Vector3 world)
        {
            world = default(Vector3);
            if (!viewport.IsValid || !Finite(pixel.X) || !Finite(pixel.Y) || !Finite(ndcDepth) ||
                ndcDepth < -1 || ndcDepth > 1 || !Finite(inverseViewProjection)) return false;
            Vector4 clip = new Vector4(2*(pixel.X-viewport.X)/viewport.Width-1, 2*(pixel.Y-viewport.Y)/viewport.Height-1, ndcDepth, 1);
            Vector4 value = Transform(inverseViewProjection, clip);
            if (!Finite(value.W) || Math.Abs(value.W) < Epsilon) return false;
            Vector3 candidate = new Vector3(value.X,value.Y,value.Z)/value.W;
            if (!Finite(candidate)) return false;
            world = candidate;
            return true;
        }

        private static void ValidateDepth(float near, float far)
        {
            if (!Finite(near) || !Finite(far) || near <= 0 || far <= near)
                throw new ArgumentOutOfRangeException("depth");
        }
    }
}
