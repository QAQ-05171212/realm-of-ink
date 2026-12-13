using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmOfInk.Shared
{
    public enum WorldKind { Reality, Ink }
    public enum DrawKind { Sword, Shield, Bridge }
    public enum InputMode { Gameplay, Drawing, Menu }
    public enum ShadowDepthDirection { NearZeroFarOne, NearOneFarZero }

    public interface ISpacePicker
    {
        bool TryScreenRay(Vector2 pixel, out Ray ray);
        bool TryDrawPoint(Vector2 pixel, out Vector3 point);
    }

    public struct DrawEntity
    {
        public GameObject Root;
        public Mesh Mesh;
        public Collider Collider;
        public DrawKind Kind;
    }

    public interface IDrawFactory
    {
        bool TryCreate(DrawKind kind, IReadOnlyList<Vector3> worldPoints, out DrawEntity entity);
    }

    public interface ICurveSampler
    {
        Vector3 Position(float t);
        Vector3 Tangent(float t);
    }

    public struct WorldTransition
    {
        public WorldKind From;
        public WorldKind Target;
        public float Progress;
        public Vector3 Origin;
    }

    public interface IWorldVisual
    {
        void SetTransition(WorldTransition transition);
    }

    public interface IWorldEvents
    {
        WorldKind ActiveWorld { get; }
        event Action<WorldKind> WorldChanged;
    }

    public interface ILevelEvents
    {
        event Action<string> GateOpened;
    }

    public interface ILockTarget
    {
        bool IsAvailable { get; }
        Vector3 WorldPosition { get; }
    }

    public interface ICombatEvents
    {
        event Action<string> BossDefeated;
    }

    public struct ShadowFrame
    {
        public Texture DepthTexture;
        public Matrix4x4 WorldToShadowTexture;
        public ShadowDepthDirection DepthDirection;
        public Vector2 TexelSize;
        public float DepthBias;
    }

    public interface IShadowProvider
    {
        bool TryGetFrame(out ShadowFrame frame);
    }

    public interface IDebugModule
    {
        string Id { get; }
        string DisplayName { get; }
        void SetVisible(bool visible);
    }
}
