using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mammoth.EditorTools
{
    public static class MammothArtPathBaker
    {
        // Same horizontal centerline as the validated art-review camera tour.
        static float X(float worldZ)
        {
            float z = worldZ < 280 ? worldZ : worldZ < 462.7f ? 280 + (worldZ - 280) / 2.1f : worldZ - 95.7f;
            float t = z - 154;
            if (z < 280) return .05f * t + 11 * Mathf.Sin(t * .046f);
            t = z - 280;
            return .05f * 126 + 11 * Mathf.Sin(126 * .046f) + 6.08f * (1 - Mathf.Exp(-t / 14)) + 3 * Mathf.Sin(t * .021f) + 48 * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 87)), 2);
        }
        [MenuItem("Mammoth/Designed UI/Bake art route and align gameplay")]
        public static void Bake()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before baking.");
            if (!EditorSceneManager.GetActiveScene().path.EndsWith("Mammoth_UI_Design.unity")) throw new InvalidOperationException("Open the UI working scene first.");
            // Art placements already follow the bent road. Read their original world
            // coordinates from the untouched art scene; never remap a previous bake.
            // Repeated Acorn / Rock names need sibling indices to stay distinct.
            string Key(Transform t) { string key = t.name + "[" + t.GetSiblingIndex() + "]"; while (t.parent) { t = t.parent; key = t.name + "[" + t.GetSiblingIndex() + "]/" + key; } return key; }
            var originals = new Dictionary<string, Vector3>();
            var source = EditorSceneManager.OpenScene("Assets/Scenes/Cora_SunsetDescent_ArtSample.unity", OpenSceneMode.Additive);
            foreach (var root in source.GetRootGameObjects()) {
                foreach (var r in root.GetComponentsInChildren<MammothReward>(true)) originals[Key(r.transform)] = r.transform.position;
                foreach (var o in root.GetComponentsInChildren<MammothObstacle>(true)) originals[Key(o.transform)] = o.transform.position;
            }
            EditorSceneManager.CloseScene(source, true);
            var probes = new List<MeshCollider>(); var temporary = new List<MeshCollider>();
            foreach (string name in new[] { "Continuous valley floor and rising mountain flank", "Wind scoured snow pass without constructed road borders", "Continuous descent - shallow ice trough to forest and camp", "Suspended curved ice chute" })
            {
                var go = GameObject.Find(name);
                if (!go || !go.GetComponent<MeshFilter>()) continue; // Some reviewed scene revisions omit the old snow-pass overlay.
                var col = go.GetComponent<MeshCollider>();
                if (!col) { col = go.AddComponent<MeshCollider>(); temporary.Add(col); }
                col.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh; probes.Add(col);
            }
            Physics.SyncTransforms();
            var path = Object.FindFirstObjectByType<MammothArtPath>();
            if (!path) path = new GameObject("Gameplay path / baked from art surface").AddComponent<MammothArtPath>();
            const int n = 1025;
            var center = new Vector3[n]; var left = new float[n]; var right = new float[n];
            float Sample(float x, float z)
            {
                float y = float.NegativeInfinity;
                foreach (var c in probes) if (c.Raycast(new Ray(new Vector3(x, 300, z), Vector3.down), out var hit, 600)) y = Mathf.Max(y, hit.point.y);
                if (float.IsNegativeInfinity(y)) throw new Exception($"No road surface at x={x:F2}, z={z:F2}. Bake stopped; no fallback height fabricated.");
                return y;
            }
            try
            {
                for (int i = 0; i < n; i++)
                {
                    float z = Mathf.Lerp(90, 614, i / (n - 1f)), x = X(z);
                    center[i] = new Vector3(x, Sample(x, z), z);
                    left[i] = Sample(x - MammothRoute.SteerLimit, z); right[i] = Sample(x + MammothRoute.SteerLimit, z);
                }
                path.center = center; path.leftY = left; path.rightY = right;
                var controller = Object.FindFirstObjectByType<MammothController>(); controller.artPath = path; controller.enabled = true;
                void Place(Transform tr)
                {
                    var a = tr.GetComponent<MammothRouteAnchor>();
                    if (!a) a = tr.gameObject.AddComponent<MammothRouteAnchor>();
                    if (!originals.TryGetValue(Key(tr), out var original)) throw new Exception("Missing original placement: " + Key(tr));
                    var reward = tr.GetComponent<MammothReward>();
                    var obstacle = tr.GetComponent<MammothObstacle>();
                    if (reward || (obstacle && obstacle.jumpOver)) {
                        // The art contains no continuous playable floor before world z90.
                        // Preserve event order over the complete playable stretch, and
                        // preserve the authored lane offset relative to its curved centerline.
                        a.distance = Mathf.Clamp01(original.z / 614f) * MammothRoute.FinishZ;
                        a.lateral = Mathf.Clamp(original.x - X(original.z), -MammothRoute.SteerLimit, MammothRoute.SteerLimit);
                        a.height = reward ? (reward.high ? 3.0f : 1.1f) : .35f;
                        tr.position = path.Position(a.distance, a.lateral) + Vector3.up * a.height;
                        tr.rotation = path.Heading(a.distance);
                    } else {
                        // Environmental rock geometry remains exactly where the artist put it.
                        a.distance = path.DistanceAtWorldZ(original.z);
                        a.lateral = original.x - path.Position(a.distance).x;
                        a.height = original.y - path.Position(a.distance, a.lateral).y;
                        tr.position = original;
                        if (original.z < 90 || original.z > 614) obstacle.enabled = false;
                    }
                    EditorUtility.SetDirty(tr); EditorUtility.SetDirty(a);
                }
                foreach (var r in Object.FindObjectsByType<MammothReward>(FindObjectsInactive.Include,FindObjectsSortMode.None)) if (!r.practice) { r.enabled = true; Place(r.transform); EditorUtility.SetDirty(r); }
                foreach (var o in Object.FindObjectsByType<MammothObstacle>(FindObjectsSortMode.None)) { o.enabled = true; Place(o.transform); EditorUtility.SetDirty(o); }
                MammothRoutePolish.Apply(controller, path);
                controller.transform.position = path.Position(0); controller.transform.rotation = path.Heading(0);
                var camera = Object.FindFirstObjectByType<MammothFollowCamera>(); camera.enabled = true; camera.Snap();
                EditorUtility.SetDirty(camera);
                EditorUtility.SetDirty(controller); EditorUtility.SetDirty(path);
                Debug.Log($"ART_PATH_BAKE_OK: {n} samples × 3 lanes; start={center[0]}, finish={center[n-1]}.");
            }
            finally { foreach (var c in temporary) Object.DestroyImmediate(c); }
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }
    }
}
