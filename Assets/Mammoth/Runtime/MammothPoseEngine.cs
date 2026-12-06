using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
using UnityEngine.Networking;

namespace Mammoth
{
    // MediaPipe points are adapted to the existing 17-point overlay layout.
    // This is an index conversion only; recognition is exclusively MediaPipe.
    struct PoseDetection
    {
        public float[] kpX, kpY, kpConf;
    }

    public struct ZoneObservation
    {
        public float height;
        public float leftHeight, rightHeight;
        public bool handsValid, jumpValid, clapValid;
        public float handDistance;
        /// <summary>Shoulder tilt: (screen-left shoulder y - screen-right
        /// shoulder y) / shoulder width. Positive = leaning to the screen left.</summary>
        public float tilt;
        public bool shouldersValid;
    }

    /// <summary>
    /// MediaPipe Pose Landmarker runs in the project's local Python bridge.
    /// Unity keeps the existing gameplay mapping and preview. The bridge starts
    /// only when camera setup is entered, binds loopback, and ends with this component.
    /// </summary>
    public class MammothPoseEngine : MonoBehaviour
    {
        public int cameraDeviceIndex = 0;
        public bool autoStartBridge = true;
        [Tooltip("Optional path to this project's .venv Python. Empty uses the default project .venv.")]
        public string pythonExecutable = "";
        public int bridgePort = 8766;
        public string bridgeToken = "";
        const int KpNose = 0, KpLShoulder = 5, KpRShoulder = 6, KpLWrist = 9, KpRWrist = 10;
        const int NumKeypoints = 17;
        static readonly int[] MediaPipeIndices = { 0, 2, 5, 7, 8, 11, 12, 13, 14, 15, 16, 23, 24, 25, 26, 27, 28 };
        [Serializable] public class Person { public float[] x, y, confidence; }
        [Serializable] public class Packet
        {
            public string service, status, jpegBase64;
            public long frameId;
            public bool running;
            public float ageSeconds;
            public Person[] people;
        }
        readonly List<PoseDetection> detections = new List<PoseDetection>();
        Texture2D preview;
        System.Diagnostics.Process bridge;
        long lastFrame = -1;
        float lastFresh = -100;
        bool frameRunning;
        public bool CameraReady => frameRunning && preview != null && Time.unscaledTime - lastFresh < .5f;
        public int PersonCount => CameraReady ? detections.Count : 0;
        public Texture CameraTexture => CameraReady ? preview : null;
        public bool CameraVerticallyMirrored => false;
        public string Status { get; private set; } = "MediaPipe camera off";

        public bool GetPerson(int i, Vector2[] pts, float[] conf)
        {
            if (!CameraReady || i < 0 || i >= detections.Count) return false;
            var d = detections[i];
            for (int k = 0; k < NumKeypoints && k < pts.Length && k < conf.Length; k++)
            { pts[k] = new Vector2(d.kpX[k], d.kpY[k]); conf[k] = d.kpConf[k]; }
            return true;
        }

        void OnEnable()
        {
            lastFrame = -1; lastFresh = -100; frameRunning = false; detections.Clear();
            Status = "Starting MediaPipe...";
            if (autoStartBridge && !LaunchBridge()) return;
            StartCoroutine(PollBridge());
        }

        bool LaunchBridge()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string script = Path.Combine(root, "Tracking", "pose_bridge.py");
            string python = string.IsNullOrEmpty(pythonExecutable)
                ? Path.Combine(root, ".venv", Application.platform == RuntimePlatform.WindowsEditor || Application.platform == RuntimePlatform.WindowsPlayer ? "Scripts/python.exe" : "bin/python")
                : pythonExecutable;
            if (!File.Exists(script) || !File.Exists(python))
            {
                Status = "MediaPipe setup required: run python3 Tools/setup_mediapipe.py";
                Debug.LogWarning("[Mammoth] " + Status); return false;
            }
            try
            {
                // Reserve an available port for this play session (no conflicts with old projects).
                var socket = new TcpListener(IPAddress.Loopback, 0); socket.Start();
                bridgePort = ((IPEndPoint)socket.LocalEndpoint).Port; socket.Stop();
                bridgeToken = Guid.NewGuid().ToString("N");
                var start = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = python,
                    Arguments = "\"" + script + "\" --port " + bridgePort + " --camera " + Mathf.Max(0, cameraDeviceIndex)
                        + " --parent " + System.Diagnostics.Process.GetCurrentProcess().Id + " --token " + bridgeToken,
                    WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true,
                };
                start.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";
                bridge = System.Diagnostics.Process.Start(start);
                return bridge != null;
            }
            catch (Exception e) { Status = "Could not start MediaPipe: " + e.Message; return false; }
        }

        void OnDisable()
        {
            StopAllCoroutines();
            frameRunning = false; detections.Clear();
            if (bridge != null)
            {
                try { if (!bridge.HasExited) bridge.Kill(); } catch (Exception) { }
                bridge.Dispose(); bridge = null;
            }
            if (preview != null) Destroy(preview);
            preview = null; Status = "MediaPipe camera off";
        }

        IEnumerator PollBridge()
        {
            while (enabled)
            {
                using (var request = UnityWebRequest.Get("http://127.0.0.1:" + bridgePort + "/pose"))
                {
                    request.SetRequestHeader("X-CoLex-Token", bridgeToken);
                    request.timeout = 2;
                    yield return request.SendWebRequest();
                    if (request.result == UnityWebRequest.Result.Success)
                    {
                        try { AcceptPacket(JsonUtility.FromJson<Packet>(request.downloadHandler.text)); }
                        catch (Exception e) { frameRunning = false; detections.Clear(); Status = "Invalid MediaPipe frame: " + e.Message; }
                    }
                    else
                    {
                        frameRunning = false; detections.Clear();
                        Status = "Waiting for MediaPipe. Check Python camera access / setup.";
                    }
                }
                yield return new WaitForSecondsRealtime(.02f);
            }
        }

        public void AcceptPacket(Packet packet)
        {
            if (packet == null || packet.service != "colex-mediapipe-pose-v1")
                throw new ArgumentException("Unexpected pose service");
            Status = packet.status;
            if (!packet.running || packet.ageSeconds < 0 || packet.ageSeconds >= .5f || float.IsNaN(packet.ageSeconds))
            { frameRunning = false; detections.Clear(); return; }
            // Repeated HTTP responses must not extend the life of an old pose.
            if (packet.frameId <= lastFrame) return;
            lastFrame = packet.frameId;
            detections.Clear();
            foreach (var person in packet.people ?? Array.Empty<Person>())
            {
                if (person == null || person.x == null || person.y == null || person.confidence == null
                    || person.x.Length != 33 || person.y.Length != 33 || person.confidence.Length != 33) continue;
                var d = new PoseDetection { kpX = new float[17], kpY = new float[17], kpConf = new float[17] };
                for (int i = 0; i < NumKeypoints; i++)
                {
                    int k = MediaPipeIndices[i];
                    float x = person.x[k], y = person.y[k], confidence = person.confidence[k];
                    bool finite = !float.IsNaN(x) && !float.IsInfinity(x) && !float.IsNaN(y) && !float.IsInfinity(y)
                        && !float.IsNaN(confidence) && !float.IsInfinity(confidence);
                    d.kpX[i] = finite ? 1f - x : -1;
                    d.kpY[i] = finite ? y : -1;
                    d.kpConf[i] = finite ? Mathf.Clamp01(confidence) : 0;
                }
                detections.Add(d);
            }
            if (string.IsNullOrEmpty(packet.jpegBase64)) { frameRunning = false; return; }
            if (preview == null) preview = new Texture2D(2, 2, TextureFormat.RGB24, false);
            frameRunning = ImageConversion.LoadImage(preview, Convert.FromBase64String(packet.jpegBase64));
            if (frameRunning) lastFresh = Time.unscaledTime - packet.ageSeconds;
        }

        public bool TryObserve(MammothSettings cfg, out ZoneObservation?[] zones)
        {
            zones = new ZoneObservation?[3];
            if (!CameraReady) return false;
            BuildZones(cfg, zones);
            return true;
        }

        bool Good(PoseDetection d, int[] ids, float confidence)
        {
            foreach (int i in ids)
            {
                if (d.kpConf[i] < confidence) return false;
                if (d.kpX[i] < 0 || d.kpX[i] > 1 || d.kpY[i] < 0 || d.kpY[i] > 1) return false;
            }
            return true;
        }

        void BuildZones(MammothSettings cfg, ZoneObservation?[] zones)
        {
            // One list per zone, length = how many people landed there this
            // frame; a zone only resolves to a single ZoneObservation when
            // exactly one person was assigned to it (same rule as observe()).
            var lists = new List<ZoneObservation?>[3] { new(), new(), new() };

            foreach (var d in detections)
            {
                if (!Good(d, new[] { KpLShoulder, KpRShoulder }, cfg.confidence)) continue;
                float x = (d.kpX[KpLShoulder] + d.kpX[KpRShoulder]) / 2f;
                if (!(x >= 0 && x < 1)) continue;
                int zone = Mathf.Min(2, (int)(x * 3));
                if (Mathf.Min(Mathf.Abs(x - 1f / 3f), Mathf.Abs(x - 2f / 3f)) < cfg.margin) continue;

                float sy = (d.kpY[KpLShoulder] + d.kpY[KpRShoulder]) / 2f;
                float width = Mathf.Max(Mathf.Abs(d.kpX[KpLShoulder] - d.kpX[KpRShoulder]), 0.035f);
                bool hands = Good(d, new[] { KpLWrist, KpRWrist }, cfg.confidence);

                int left = d.kpX[KpLShoulder] < d.kpX[KpRShoulder] ? KpLWrist : KpRWrist;
                int right = left == KpLWrist ? KpRWrist : KpLWrist;
                int ls = left == KpLWrist ? KpLShoulder : KpRShoulder;
                int rs = left == KpLWrist ? KpRShoulder : KpLShoulder;

                var value = new ZoneObservation
                {
                    height = hands ? (sy - (d.kpY[KpLWrist] + d.kpY[KpRWrist]) / 2f) / width : 0,
                    leftHeight = hands ? (d.kpY[ls] - d.kpY[left]) / width : 0,
                    rightHeight = hands ? (d.kpY[rs] - d.kpY[right]) / width : 0,
                    handsValid = hands,
                    jumpValid = hands,
                    clapValid = hands,
                    handDistance = hands
                        ? Vector2.Distance(new Vector2(d.kpX[KpLWrist], d.kpY[KpLWrist]), new Vector2(d.kpX[KpRWrist], d.kpY[KpRWrist])) / width
                        : 0,
                    tilt = (d.kpY[ls] - d.kpY[rs]) / width,
                    shouldersValid = true,
                };

                // Direction is steered by leaning the shoulders, so it only needs
                // the shoulders in view; the other roles still need both hands.
                bool validForZone = zone == 0 ? Good(d, new[] { KpNose, KpLWrist, KpRWrist }, cfg.confidence)
                                  : zone == 1 ? true
                                  : hands;
                lists[zone].Add(validForZone ? value : (ZoneObservation?)null);
            }

            for (int z = 0; z < 3; z++)
                zones[z] = lists[z].Count == 1 ? lists[z][0] : null;
        }
    }
}
