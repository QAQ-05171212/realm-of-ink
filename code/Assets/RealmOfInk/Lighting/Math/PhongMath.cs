using System;
using System.Numerics;

namespace RealmOfInk.Lighting
{
    // Pure Phong (Blinn-Phong) reflection model. Uses System.Numerics only so the
    // exact same source is compiled by both Unity and the standalone regression
    // tests (mirrors RealmOfInk.SpaceMath in the Spatial module).
    public static class PhongMath
    {
        // Directions point FROM the surface: toLight toward the light, toView
        // toward the viewer. Colors are linear RGB; the caller applies the light
        // intensity by scaling the light color. Returns the summed radiance
        // (ambient + diffuse + specular), unclamped.
        public static Vector3 Evaluate(
            Vector3 normal,
            Vector3 toLight,
            Vector3 toView,
            Vector3 ambient,
            Vector3 diffuseColor,
            Vector3 specularColor,
            float shininess)
        {
            if (!Finite(normal) || !Finite(toLight) || !Finite(toView))
                throw new ArgumentException("Phong directions must be finite.");
            if (!Finite(ambient) || !Finite(diffuseColor) || !Finite(specularColor))
                throw new ArgumentException("Phong colors must be finite.");
            if (float.IsNaN(shininess) || float.IsInfinity(shininess) || shininess < 0)
                throw new ArgumentOutOfRangeException("shininess");

            Vector3 n = Vector3.Normalize(normal);
            Vector3 l = Vector3.Normalize(toLight);
            Vector3 v = Vector3.Normalize(toView);

            float ndotl = Math.Max(0f, Vector3.Dot(n, l));
            Vector3 diffuse = diffuseColor * ndotl;

            // Blinn-Phong half vector keeps the highlight stable for a single view.
            Vector3 h = Vector3.Normalize(l + v);
            // Gate the specular highlight on the surface being lit (N·L > 0);
            // otherwise the unlit back side shows a specular term, which is
            // physically impossible.
            float ndoth = ndotl > 0f ? Math.Max(0f, Vector3.Dot(n, h)) : 0f;
            Vector3 specular = specularColor * (float)Math.Pow(ndoth, shininess);

            return ambient + diffuse + specular;
        }

        private static bool Finite(Vector3 v)
        {
            return !float.IsNaN(v.X) && !float.IsInfinity(v.X) &&
                !float.IsNaN(v.Y) && !float.IsInfinity(v.Y) &&
                !float.IsNaN(v.Z) && !float.IsInfinity(v.Z);
        }
    }
}
