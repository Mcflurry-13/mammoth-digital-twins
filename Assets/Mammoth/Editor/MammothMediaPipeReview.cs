using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;

namespace Mammoth.EditorTools
{
    public static class MammothMediaPipeReview
    {
        static void Check(bool condition, string reason) { if (!condition) throw new Exception(reason); }
        static MammothPoseEngine.Person Person(float mirroredCenter)
        {
            var p = new MammothPoseEngine.Person { x = new float[33], y = new float[33], confidence = new float[33] };
            for (int i = 0; i < 33; i++) { p.x[i] = 1 - mirroredCenter; p.y[i] = .5f; p.confidence[i] = 1; }
            p.x[11] -= .04f; p.x[12] += .04f;
            p.x[15] -= .06f; p.x[16] += .06f;
            p.y[15] = p.y[16] = .6f;
            return p;
        }
        [MenuItem("Mammoth/MediaPipe/Verify landmark adapter and grab regression")]
        public static void Run()
        {
            var go = new GameObject("Temporary MediaPipe adapter test"); go.SetActive(false);
            var tex = new Texture2D(2, 2); tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white }); tex.Apply();
            try
            {
                var engine = go.AddComponent<MammothPoseEngine>(); engine.autoStartBridge = false;
                var packet = new MammothPoseEngine.Packet { service = "colex-mediapipe-pose-v1", frameId = 1, running = true,
                    jpegBase64 = Convert.ToBase64String(tex.EncodeToPNG()), people = new[] { Person(.16f), Person(.5f), Person(.84f) } };
                engine.AcceptPacket(packet);
                var cfg = MammothSettingsAsset.Load(true);
                Check(engine.TryObserve(cfg, out var zones), "No camera frame from valid packet");
                Check(zones[0].HasValue && zones[1].HasValue && zones[2].HasValue, "Three-player zone mapping failed");
                Check(zones[0].Value.height < 0, "Lowered hands must remain below shoulders");
                var points = new Vector2[17]; var confidence = new float[17];
                Check(engine.GetPerson(0, points, confidence) && Mathf.Abs(points[0].x - .16f) < .001f, "Mirror exactly once");
                Check(Mathf.Abs(points[5].x - (1 - packet.people[0].x[11])) < .001f, "Shoulder index mapping failed");
                // Invalid wrist confidence removes that player's hand-driven role.
                packet.frameId++; packet.people[2].confidence[15] = .01f; engine.AcceptPacket(packet);
                engine.TryObserve(cfg, out zones); Check(!zones[2].HasValue, "Untracked wrist must not grab/jump");
                // Two people in one zone must never choose an arbitrary controller.
                packet.frameId++; packet.people = new[] { Person(.16f), Person(.16f), Person(.5f), Person(.84f) }; engine.AcceptPacket(packet);
                engine.TryObserve(cfg, out zones); Check(!zones[0].HasValue && zones[1].HasValue && zones[2].HasValue, "Ambiguous zone should be disabled");
                // Duplicate responses cannot revive a stale frame.
                typeof(MammothPoseEngine).GetField("lastFresh", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(engine, Time.unscaledTime - 1);
                engine.AcceptPacket(packet); Check(!engine.CameraReady && engine.PersonCount == 0, "Old pose stayed alive");
                packet.frameId++; packet.running = false; engine.AcceptPacket(packet);
                Check(!engine.TryObserve(cfg, out zones) && engine.CameraTexture == null, "Lost camera must clear tracking and preview");
                Debug.Log("MEDIAPIPE_ADAPTER_OK: 33-point mapping, mirroring, 3 roles, invalid wrists, ambiguous zones, stale/failed frames.");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(tex); }
            MammothGrabRegression.Run();
        }
    }
}
