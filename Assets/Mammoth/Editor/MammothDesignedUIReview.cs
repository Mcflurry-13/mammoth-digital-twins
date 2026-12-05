using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mammoth.EditorTools
{
    // Editor-only review. Preview scores are memory-only and never call RecordRun.
    [InitializeOnLoad]
    public static class MammothDesignedUIReview
    {
        const string Scene = "Assets/Scenes/Mammoth_UI_Design.unity";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static int step;
        static int lastReviewFrame=-1;
        static double next;
        static readonly string[] Cases = { "home", "rules", "setup", "practice", "intro", "ready", "hud", "tutorial", "results-1", "results-2", "results-5", "countdown" };
        static MammothDesignedUIReview() { EditorApplication.update += Tick; }

        [MenuItem("Mammoth/Designed UI/Open working scene")]
        public static void Prepare()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            if (!File.Exists(Scene) && !AssetDatabase.CopyAsset("Assets/Scenes/Cora_SunsetDescent_ArtSample.unity", Scene))
                throw new InvalidOperationException("Could not create UI work scene.");
            var scene = EditorSceneManager.OpenScene(Scene);
            var flow = UnityEngine.Object.FindFirstObjectByType<MammothGameFlow>();
            var controller = UnityEngine.Object.FindFirstObjectByType<MammothController>();
            if (flow == null || controller == null) throw new InvalidOperationException("Missing game flow/controller.");
            flow.useDesignedUI = true;
            string[] assets = { "acorn", "clock", "flag", "crown", "ice", "mud", "coral", "blue", "lilac", "duo", "pin", "speed", "steer", "jump", "grab", "hit", "clear", "log", "jump-arc", "reward-rays", "crown-silver", "crown-bronze" };
            foreach (var name in assets)
            {
                var path = "Assets/Mammoth/Resources/DesignedUI/" + name + ".png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                if (Resources.Load<Texture2D>("DesignedUI/" + name) == null) throw new Exception("Missing asset: " + name);
            }
            if (Resources.Load<Font>("DesignedUI/NunitoExtraBold") == null) throw new Exception("Missing font.");
            EditorUtility.SetDirty(flow);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("DESIGNED_UI_PREPARE_OK: 22 assets, Nunito ExtraBold, flow/controller, separate work scene.");
        }

        [MenuItem("Mammoth/Designed UI/Capture review screens")]
        public static void Review()
        {
            Prepare();
            SessionState.SetBool("Mammoth.UIReview", true);
            step = 0; next = EditorApplication.timeSinceStartup + 4;
            EditorApplication.isPlaying = true;
        }
        static void Set(MammothGameFlow f, string name, object value) => typeof(MammothGameFlow).GetField(name, Private).SetValue(f, value);
        static void Call(MammothGameFlow f, string name, params object[] args) => typeof(MammothGameFlow).GetMethod(name, Private).Invoke(f, args);
        static void Tick()
        {
            if (!SessionState.GetBool("Mammoth.UIReview", false) || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
            EditorApplication.QueuePlayerLoopUpdate(); UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            if(Time.frameCount==lastReviewFrame)return;lastReviewFrame=Time.frameCount;
            var f = UnityEngine.Object.FindFirstObjectByType<MammothGameFlow>();
            if (f == null) return;
            var c = UnityEngine.Object.FindFirstObjectByType<MammothController>();
            int index = step / 2;
            var output = Path.GetFullPath("../../work/unity-ui-review");
            Directory.CreateDirectory(output);
            if (index >= Cases.Length)
            {
                SessionState.SetBool("Mammoth.UIReview", false);
                Debug.Log("DESIGNED_UI_REVIEW_OK: screenshots saved; preview scores were not persisted.");
                EditorApplication.isPlaying = false;
                return;
            }
            if (step % 2 == 0)
            {
                Call(f, "UseKeyboard", true);
                switch (Cases[index])
                {
                    case "home": Call(f, "EnterHome"); break;
                    case "rules": Call(f, "EnterRules", false); break;
                    case "setup": Call(f, "EnterSetup", false); break;
                    case "practice": Call(f, "EnterPractice", MammothPracticeRole.Speed); break;
                    case "intro": Call(f, "EnterIntro"); break;
                    case "ready": Call(f, "EnterReady"); break;
                    case "hud": f.DebugPreview(MammothFlowState.Playing); c.moveForward = false; c.clockRunning = false; Set(f, "goStart", -100f); break;
                    case "tutorial": f.DebugPreview(MammothFlowState.Tutorial); Set(f, "tutorialStep", 1); break;
                    case "countdown": Call(f, "EnterCountdown", false); if (c.clockRunning) throw new Exception("Countdown clock is running!"); break;
                    default:
                        int count = int.Parse(Cases[index].Substring(8));
                        var rows = (List<Vector2>)typeof(MammothGameFlow).GetField("ranking", Private).GetValue(f);
                        rows.Clear(); for (int i = 0; i < count; i++) rows.Add(new Vector2(154 + i * 14, 18 - i));
                        Set(f, "lastRank", count == 1 ? 0 : 1);
                        typeof(MammothGameFlow).GetProperty("State").SetValue(f, MammothFlowState.Results);
                        break;
                }
                next = EditorApplication.timeSinceStartup + .45;
            }
            else { ScreenCapture.CaptureScreenshot(Path.Combine(output, Cases[index] + ".png")); next = EditorApplication.timeSinceStartup + .65; }
            step++;
        }
    }
}
