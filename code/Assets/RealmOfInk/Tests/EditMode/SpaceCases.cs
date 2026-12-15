using System;
using System.Collections.Generic;
using System.Numerics;
using RealmOfInk.Space;

namespace RealmOfInk.Tests
{
    // The standalone runner and Unity EditMode tests execute these same cases.
    public static class SpaceCases
    {
        private static readonly Viewport Screen = new Viewport(40,20,800,600);
        private static readonly Matrix4x4 View = SpaceMath.View(Vector3.Zero,Vector3.UnitZ,Vector3.UnitY);
        private static readonly Matrix4x4 Perspective = SpaceMath.Perspective(90,4f/3,1,101);

        public static IEnumerable<KeyValuePair<string,Action>> All()
        {
            foreach (var item in CourtyardCases.All()) yield return item;
            yield return Case("view_basis", () => Near(SpaceMath.Transform(View,new Vector4(1,2,3,1)),new Vector4(1,2,-3,1)));
            yield return Case("view_translation", () => {
                Vector3 eye = new Vector3(4,2,-3);
                Matrix4x4 m = SpaceMath.View(eye,eye+Vector3.UnitZ,Vector3.UnitY);
                Near(SpaceMath.Transform(m,new Vector4(eye,1)),new Vector4(0,0,0,1));
            });
            yield return Case("view_rotated", () => {
                Matrix4x4 m = SpaceMath.View(Vector3.Zero,Vector3.UnitX,Vector3.UnitY);
                Near(SpaceMath.Transform(m,new Vector4(3,2,0,1)),new Vector4(0,2,-3,1));
            });
            yield return Case("view_parallel_up_fallback", () => {
                Matrix4x4 m = SpaceMath.View(Vector3.Zero,Vector3.UnitY,Vector3.UnitY);
                Near(SpaceMath.Transform(m,new Vector4(0,3,0,1)),new Vector4(0,0,-3,1));
                True(Math.Abs(m.GetDeterminant()) > 0.99f);
            });
            yield return Case("perspective_center", () => Pixel(new Vector3(0,0,5),new Vector2(440,320)));
            yield return Case("perspective_top_right", () => Pixel(new Vector3(4f/3*5,5,5),new Vector2(840,620)));
            yield return Case("perspective_bottom_left", () => Pixel(new Vector3(-4f/3*5,-5,5),new Vector2(40,20)));
            yield return Case("perspective_near_far", () => {
                Near(SpaceMath.Project(new Vector3(0,0,1),View,Perspective,Screen).NdcDepth,-1);
                Near(SpaceMath.Project(new Vector3(0,0,101),View,Perspective,Screen).NdcDepth,1);
            });
            yield return Case("orthographic_off_center", () => {
                Matrix4x4 p = SpaceMath.Orthographic(-2,6,-3,1,1,101);
                ProjectedPoint result = SpaceMath.Project(new Vector3(2,-1,20),View,p,Screen);
                Near(result.Pixel,new Vector2(440,320));
                True(result.Status == ProjectionStatus.Visible);
            });
            yield return Case("orthographic_near_far", () => {
                Matrix4x4 p = SpaceMath.Orthographic(-2,2,-2,2,1,101);
                Near(SpaceMath.Project(Vector3.UnitZ,View,p,Screen).NdcDepth,-1);
                Near(SpaceMath.Project(101*Vector3.UnitZ,View,p,Screen).NdcDepth,1);
            });
            yield return Case("model_translation_rotation_scale", () => {
                Quaternion q = Quaternion.CreateFromAxisAngle(Vector3.UnitY,(float)Math.PI/2);
                Matrix4x4 m = SpaceMath.Model(new Vector3(1,2,3),q,new Vector3(2,3,4));
                Near(SpaceMath.Transform(m,new Vector4(1,0,0,1)),new Vector4(1,2,1,1));
                Near(SpaceMath.Transform(m,new Vector4(0,1,0,1)),new Vector4(1,5,3,1));
            });
            yield return Case("model_negative_scale", () => {
                Matrix4x4 m = SpaceMath.Model(Vector3.Zero,Quaternion.Identity,new Vector3(-1,2,3));
                Near(SpaceMath.Transform(m,new Vector4(1,1,1,1)),new Vector4(-1,2,3,1));
            });
            yield return Case("matrix_inverse_roundtrip", () => {
                Matrix4x4 m = SpaceMath.Model(new Vector3(1,2,3),Quaternion.CreateFromAxisAngle(Vector3.UnitX,0.4f),new Vector3(2,3,4));
                Matrix4x4 inverse;
                True(SpaceMath.TryInverse(m,out inverse));
                Near(SpaceMath.Transform(inverse,SpaceMath.Transform(m,new Vector4(2,3,4,1))),new Vector4(2,3,4,1));
            });
            yield return Case("fixed_seed_projection_roundtrip", RoundtripSweep);
            yield return Case("center_ray_near_origin", () => {
                SpaceRay ray;
                True(RayPicker.TryScreenRay(new Vector2(440,320),View,Perspective,Screen,out ray));
                Near(ray.Origin,Vector3.UnitZ);
                Near(ray.Direction,Vector3.UnitZ);
            });
            yield return Case("edge_ray", () => {
                SpaceRay ray;
                True(RayPicker.TryScreenRay(new Vector2(840,620),View,Perspective,Screen,out ray));
                Near(ray.Direction,Vector3.Normalize(new Vector3(4f/3,1,1)));
            });
            yield return Case("pixel_rect_roundoff_at_edges", () => {
                var rounded = new Viewport(40.000004f,20.000002f,799.99994f,599.99994f);
                foreach (var pixel in new[] {new Vector2(40,20),new Vector2(840,620)})
                {
                    SpaceRay ray;
                    True(RayPicker.TryScreenRay(pixel,View,Perspective,rounded,out ray));
                    True(SpaceMath.Finite(ray.Origin) && SpaceMath.Finite(ray.Direction));
                }
                SpaceRay outside;
                True(!RayPicker.TryScreenRay(new Vector2(840.01f,620),View,Perspective,rounded,out outside));
                True(!RayPicker.TryScreenRay(new Vector2(39.99f,20),View,Perspective,rounded,out outside));
            });
            yield return Case("orthographic_parallel_rays", () => {
                SpaceRay a,b;
                Matrix4x4 p = SpaceMath.Orthographic(-2,2,-2,2,1,101);
                True(RayPicker.TryScreenRay(new Vector2(40,20),View,p,Screen,out a));
                True(RayPicker.TryScreenRay(new Vector2(840,620),View,p,Screen,out b));
                Near(a.Direction,b.Direction);
                Near(a.Origin,new Vector3(-2,-2,1));
                Near(b.Origin,new Vector3(2,2,1));
            });
            yield return Case("ray_plane_hit", () => PlaneHit(new SpaceRay(Vector3.Zero,Vector3.UnitZ),new Vector3(0,0,5),Vector3.UnitZ,5));
            yield return Case("ray_plane_scaled_normal", () => PlaneHit(new SpaceRay(Vector3.Zero,7*Vector3.UnitZ),new Vector3(0,0,5),8*Vector3.UnitZ,5));
            yield return Case("ray_plane_origin_hit", () => PlaneHit(new SpaceRay(Vector3.Zero,Vector3.UnitZ),Vector3.Zero,Vector3.UnitZ,0));
            yield return Case("ray_plane_parallel", () => PlaneMiss(new SpaceRay(Vector3.Zero,Vector3.UnitX),Vector3.UnitZ,Vector3.UnitZ));
            yield return Case("ray_plane_coplanar", () => PlaneMiss(new SpaceRay(Vector3.Zero,Vector3.UnitX),Vector3.Zero,Vector3.UnitZ));
            yield return Case("ray_plane_behind", () => PlaneMiss(new SpaceRay(Vector3.Zero,Vector3.UnitZ),-Vector3.UnitZ,Vector3.UnitZ));
            yield return Case("ray_plane_zero_normal", () => PlaneMiss(new SpaceRay(Vector3.Zero,Vector3.UnitZ),Vector3.UnitZ,Vector3.Zero));
            yield return Case("ray_plane_default_ray", () => PlaneMiss(default(SpaceRay),Vector3.UnitZ,Vector3.UnitZ));
            yield return Case("ray_plane_nan", () => PlaneMiss(new SpaceRay(Vector3.Zero,Vector3.UnitZ),new Vector3(float.NaN,0,1),Vector3.UnitZ));
            yield return Case("singular_inverse", () => { Matrix4x4 m; True(!SpaceMath.TryInverse(default(Matrix4x4),out m)); });
            yield return Case("unproject_zero_w", () => { Vector3 p; True(!SpaceMath.TryUnproject(Vector2.Zero,0,default(Matrix4x4),Screen,out p)); });
            yield return Case("unproject_invalid_depth", () => { Vector3 p; True(!SpaceMath.TryUnproject(Vector2.Zero,2,Matrix4x4.Identity,Screen,out p)); });
            yield return Case("unproject_nan_pixel", () => { Vector3 p; True(!SpaceMath.TryUnproject(new Vector2(float.NaN,0),0,Matrix4x4.Identity,Screen,out p)); });
            yield return Case("outside_viewport_ray", () => { SpaceRay ray; True(!RayPicker.TryScreenRay(Vector2.Zero,View,Perspective,Screen,out ray)); });
            yield return Case("singular_screen_ray", () => { SpaceRay ray; True(!RayPicker.TryScreenRay(new Vector2(440,320),View,default(Matrix4x4),Screen,out ray)); });
            yield return Case("project_behind", () => True(SpaceMath.Project(-Vector3.UnitZ,View,Perspective,Screen).Status == ProjectionStatus.BehindCamera));
            yield return Case("project_outside", () => True(SpaceMath.Project(new Vector3(99,0,2),View,Perspective,Screen).Status == ProjectionStatus.Outside));
            yield return Case("project_camera_plane", () => True(SpaceMath.Project(Vector3.Zero,View,Perspective,Screen).Status == ProjectionStatus.Degenerate));
            yield return Case("project_nonfinite", () => True(SpaceMath.Project(new Vector3(float.PositiveInfinity,0,1),View,Perspective,Screen).Status == ProjectionStatus.Degenerate));
            yield return Case("reject_zero_view_direction", () => Throws(() => SpaceMath.View(Vector3.Zero,Vector3.Zero,Vector3.UnitY)));
            yield return Case("reject_zero_up", () => Throws(() => SpaceMath.View(Vector3.Zero,Vector3.UnitZ,Vector3.Zero)));
            yield return Case("reject_zero_ray", () => Throws(() => new SpaceRay(Vector3.Zero,Vector3.Zero)));
            yield return Case("reject_zero_quaternion", () => Throws(() => SpaceMath.Model(Vector3.Zero,default(Quaternion),Vector3.One)));
            yield return Case("reject_bad_fov", () => Throws(() => SpaceMath.Perspective(180,1,1,10)));
            yield return Case("reject_zero_aspect", () => Throws(() => SpaceMath.Perspective(60,0,1,10)));
            yield return Case("reject_zero_near", () => Throws(() => SpaceMath.Perspective(60,1,0,10)));
            yield return Case("reject_reversed_depth", () => Throws(() => SpaceMath.Perspective(60,1,10,1)));
            yield return Case("reject_infinite_depth", () => Throws(() => SpaceMath.Perspective(60,1,1,float.PositiveInfinity)));
            yield return Case("reject_orthographic_extent", () => Throws(() => SpaceMath.Orthographic(1,1,-1,1,1,10)));
            yield return Case("reject_empty_viewport", () => Throws(() => new Viewport(0,0,0,600)));
        }

        private static KeyValuePair<string,Action> Case(string name, Action test)
        { return new KeyValuePair<string,Action>(name,test); }

        private static void RoundtripSweep()
        {
            Random random = new Random(314159);
            Matrix4x4 view = SpaceMath.View(new Vector3(3,2,-4),new Vector3(0,1,2),Vector3.UnitY);
            Matrix4x4 cameraToWorld;
            True(SpaceMath.TryInverse(view,out cameraToWorld));
            float maximum = 0;
            for (int mode=0; mode<2; ++mode)
            {
                Matrix4x4 p = mode == 0 ? SpaceMath.Perspective(57,16f/9,0.3f,80) : SpaceMath.Orthographic(-8,8,-4.5f,4.5f,0.3f,80);
                Matrix4x4 inverse;
                True(SpaceMath.TryInverse(p*view,out inverse));
                for (int i=0; i<512; ++i)
                {
                    Vector4 local = new Vector4((float)(random.NextDouble()*4-2),(float)(random.NextDouble()*2-1),-(float)(random.NextDouble()*30+2),1);
                    Vector4 w = SpaceMath.Transform(cameraToWorld,local);
                    Vector3 world = new Vector3(w.X,w.Y,w.Z);
                    ProjectedPoint projected = SpaceMath.Project(world,view,p,Screen);
                    Vector3 restored;
                    True(SpaceMath.TryUnproject(projected.Pixel,projected.NdcDepth,inverse,Screen,out restored));
                    float error = Vector3.Distance(world,restored);
                    maximum = Math.Max(maximum,error);
                    True(error < 0.005f);
                }
            }
            Console.WriteLine("Roundtrip samples=1024 seed=314159 max_world_error="+maximum.ToString("G9",System.Globalization.CultureInfo.InvariantCulture));
        }

        private static void Pixel(Vector3 point, Vector2 expected)
        {
            ProjectedPoint p = SpaceMath.Project(point,View,Perspective,Screen);
            Near(p.Pixel,expected,0.001f);
            True(p.Status == ProjectionStatus.Visible);
        }

        private static void PlaneHit(SpaceRay ray, Vector3 plane, Vector3 normal, float expected)
        {
            Vector3 point; float distance;
            True(RayPicker.TryPlane(ray,plane,normal,out point,out distance));
            Near(distance,expected);
            Near(point,ray.Origin+expected*ray.Direction);
        }

        private static void PlaneMiss(SpaceRay ray, Vector3 plane, Vector3 normal)
        { Vector3 point; float distance; True(!RayPicker.TryPlane(ray,plane,normal,out point,out distance)); }

        public static void True(bool condition)
        { if (!condition) throw new InvalidOperationException("Assertion failed."); }

        public static void Near(float actual, float expected, float tolerance=0.0001f)
        { if (!SpaceMath.Finite(actual) || Math.Abs(actual-expected)>tolerance) throw new InvalidOperationException("Expected "+expected+", actual "+actual); }

        public static void Near(Vector2 a, Vector2 b, float tolerance=0.0001f)
        { Near(a.X,b.X,tolerance); Near(a.Y,b.Y,tolerance); }

        public static void Near(Vector3 a, Vector3 b, float tolerance=0.0001f)
        { Near(a.X,b.X,tolerance); Near(a.Y,b.Y,tolerance); Near(a.Z,b.Z,tolerance); }

        public static void Near(Vector4 a, Vector4 b, float tolerance=0.0001f)
        { Near(a.X,b.X,tolerance); Near(a.Y,b.Y,tolerance); Near(a.Z,b.Z,tolerance); Near(a.W,b.W,tolerance); }

        private static void Throws(Action action)
        {
            try { action(); }
            catch (ArgumentException) { return; }
            throw new InvalidOperationException("Expected an argument exception.");
        }
    }
}
