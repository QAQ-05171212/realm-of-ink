using System;
using System.Numerics;

namespace RealmOfInk.Space
{
    public enum ProjectionStatus { Visible, Outside, BehindCamera, Degenerate }

    public struct Viewport
    {
        public readonly float X, Y, Width, Height;

        public Viewport(float x, float y, float width, float height)
        {
            if (!SpaceMath.Finite(x) || !SpaceMath.Finite(y) ||
                !SpaceMath.Finite(width) || !SpaceMath.Finite(height) || width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException("viewport");
            X = x; Y = y; Width = width; Height = height;
        }

        public bool Contains(Vector2 pixel)
        {
            // Unity converts pixelRect through a normalized rect. Accept the
            // resulting subpixel roundoff at an otherwise exact screen edge.
            const float tolerance = 0.001f;
            return SpaceMath.Finite(pixel.X) && SpaceMath.Finite(pixel.Y) &&
                pixel.X >= X-tolerance && pixel.Y >= Y-tolerance &&
                pixel.X <= X+Width+tolerance && pixel.Y <= Y+Height+tolerance;
        }

        public bool IsValid { get { return Width > 0 && Height > 0; } }
    }

    public struct ProjectedPoint
    {
        public Vector2 Pixel;
        public float NdcDepth;
        public ProjectionStatus Status;
    }

    public struct SpaceRay
    {
        public readonly Vector3 Origin;
        public readonly Vector3 Direction;

        public SpaceRay(Vector3 origin, Vector3 direction)
        {
            if (!SpaceMath.Finite(origin) || !SpaceMath.Finite(direction) || direction.LengthSquared() < 1e-12f)
                throw new ArgumentException("A ray needs a finite origin and nonzero direction.");
            Origin = origin;
            Direction = Vector3.Normalize(direction);
        }
    }
}
