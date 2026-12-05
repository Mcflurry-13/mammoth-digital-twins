using UnityEngine;

namespace Mammoth
{
    /// <summary>Baked surface of the art route. Logical race distance stays 0..512.
    /// No frame-by-frame physics query or change to the original art scene is needed.</summary>
    public class MammothArtPath : MonoBehaviour
    {
        public Vector3[] center = new Vector3[0];
        public float[] leftY = new float[0], rightY = new float[0];
        void Awake()
        {
            // The art lighting scripts animate their public sky material. Clone these
            // for the session so Play mode never rewrites shared .mat assets.
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) {
                var type = behaviour.GetType();
                if (type.Name != "AlpineDawnProgressV10" && type.Name != "DescendingDawnV12" && type.Name != "SunsetDescentMood" && type.Name != "HavenMood") continue;
                var field = type.GetField("sky");
                if (field != null && field.GetValue(behaviour) is Material material) field.SetValue(behaviour, new Material(material));
            }
        }
        public bool Valid => center != null && center.Length > 1;
        public Vector3 Position(float distance, float lateral = 0)
        {
            if (!Valid) return new Vector3(lateral, MammothRoute.Height(distance), distance);
            float f = Mathf.Clamp01(distance / MammothRoute.FinishZ) * (center.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(f), center.Length - 2); float t = f - i;
            Vector3 p = Vector3.Lerp(center[i], center[i + 1], t);
            var side = lateral < 0 ? leftY : rightY;
            if (side.Length == center.Length) p.y = Mathf.Lerp(p.y, Mathf.Lerp(side[i], side[i + 1], t), Mathf.Clamp01(Mathf.Abs(lateral) / MammothRoute.SteerLimit));
            p.x += lateral;
            return p;
        }
        public Quaternion Heading(float d)
        {
            var v = Position(Mathf.Min(MammothRoute.FinishZ, d + .5f)) - Position(Mathf.Max(0, d - .5f));
            return v.sqrMagnitude > .00001f ? Quaternion.LookRotation(v, Vector3.up) : Quaternion.identity;
        }
        public float DistanceAtWorldZ(float z)
        {
            if (!Valid) return z;
            int lo = 0, hi = center.Length - 1;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (center[mid].z < z) lo = mid; else hi = mid; }
            return (lo + Mathf.InverseLerp(center[lo].z, center[hi].z, z)) / (center.Length - 1) * MammothRoute.FinishZ;
        }
    }
}
