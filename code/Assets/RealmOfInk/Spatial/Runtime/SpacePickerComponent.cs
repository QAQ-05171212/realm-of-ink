using System;
using RealmOfInk.Shared;
using RealmOfInk.Space;
using UnityEngine;
using N = System.Numerics;

namespace RealmOfInk.Spatial
{
    [RequireComponent(typeof(Camera))]
    public sealed class SpacePickerComponent : MonoBehaviour, ISpacePicker
    {
        [SerializeField] private Vector3 planePoint = Vector3.zero;
        [SerializeField] private Vector3 planeNormal = Vector3.up;
        private Camera viewCamera;

        public Camera ViewCamera
        {
            get { if (viewCamera == null) viewCamera = GetComponent<Camera>(); return viewCamera; }
        }

        public void SetPlane(Vector3 point, Vector3 normal)
        {
            if (!SpaceMath.Finite(CameraSpace.ToMath(point)) || !SpaceMath.Finite(CameraSpace.ToMath(normal)) || normal.sqrMagnitude < 1e-12f)
                throw new ArgumentException("Drawing plane requires a finite point and nonzero normal.");
            planePoint=point;
            planeNormal=normal.normalized;
        }

        public bool TryScreenRay(Vector2 pixel, out Ray ray)
        {
            ray = default(Ray);
            Camera camera = ViewCamera;
            if (camera == null || camera.pixelWidth <= 0 || camera.pixelHeight <= 0) return false;
            SpaceRay candidate;
            if (!RayPicker.TryScreenRay(new N.Vector2(pixel.x,pixel.y),CameraSpace.View(camera),CameraSpace.Projection(camera),CameraSpace.Viewport(camera),out candidate)) return false;
            ray = new Ray(CameraSpace.ToUnity(candidate.Origin),CameraSpace.ToUnity(candidate.Direction));
            return true;
        }

        public bool TryDrawPoint(Vector2 pixel, out Vector3 point)
        {
            point = default(Vector3);
            Ray ray;
            if (!TryScreenRay(pixel,out ray)) return false;
            N.Vector3 hit;
            float distance;
            if (!RayPicker.TryPlane(new SpaceRay(CameraSpace.ToMath(ray.origin),CameraSpace.ToMath(ray.direction)),CameraSpace.ToMath(planePoint),CameraSpace.ToMath(planeNormal),out hit,out distance)) return false;
            point = CameraSpace.ToUnity(hit);
            return true;
        }
    }
}
