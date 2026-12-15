using System.Collections.Generic;
using RealmOfInk.Shared;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Geometry
{
    public sealed class DrawFactory : MonoBehaviour, IDrawFactory
    {
        public bool TryCreate(DrawKind kind, IReadOnlyList<Vector3> worldPoints, out DrawEntity entity)
        {
            entity = default;
            if (worldPoints == null || worldPoints.Count < 2) return false;
            float distance = 0;
            for (int i = 0; i < worldPoints.Count; i++)
            {
                if (!float.IsFinite(worldPoints[i].sqrMagnitude)) return false;
                if (i > 0) distance += Vector3.Distance(worldPoints[i - 1], worldPoints[i]);
            }
            if (!float.IsFinite(distance) || distance < 0.01f) return false;
            Vector3 start = worldPoints[0];
            Vector3 direction = worldPoints[worldPoints.Count - 1] - start;
            if (kind == DrawKind.Sword && direction.sqrMagnitude < 0.0001f) return false;
            if (kind != DrawKind.Bridge && kind != DrawKind.Sword && kind != DrawKind.Shield) return false;

            var root = new GameObject("Drawn" + kind);
            root.SetActive(false);
            SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            root.transform.position = start;
            if (kind == DrawKind.Bridge)
            {
                var bridge = root.AddComponent<ProceduralBridge>();
                if (!bridge.SetStroke(worldPoints))
                {
                    Destroy(root);
                    return false;
                }
                root.AddComponent<BridgeTimber>();
            }
            else
            {
                var effect = root.AddComponent<DrawnEffect>();
                if (kind == DrawKind.Sword)
                {
                    root.transform.rotation = Quaternion.LookRotation(direction,
                        Mathf.Abs(direction.normalized.y) > 0.99f ? Vector3.right : Vector3.up);
                    effect.BuildSword();
                }
                else
                {
                    var bounds = new Bounds(start, Vector3.zero);
                    foreach (var point in worldPoints) bounds.Encapsulate(point);
                    root.transform.position = bounds.center;
                    effect.BuildShield();
                }
            }
            root.SetActive(true);
            entity = new DrawEntity
            {
                Kind = kind, Root = root,
                Mesh = root.GetComponent<MeshFilter>().sharedMesh,
                Collider = root.GetComponent<Collider>()
            };
            return true;
        }
    }
}
