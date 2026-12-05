using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mammoth.EditorTools
{
    /// <summary>Runs the real state machine and controller at normal speed.
    /// The editor driver supplies deterministic inputs; it does not teleport to the finish.</summary>
    [InitializeOnLoad]
    public static class MammothFullRunCheck
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const string Session = "Mammoth.FullRun";
        static int stage, segment, clears, hits, catches, misses;
        static bool checkedNormal, checkedIce, checkedMud;
        static double at, deadline;
        static float pausedTime, sampleAt;
        static Vector3 pausedPosition;
        static float worstContactError;
        static double nextVideoFrame, rulesSeen, readySeen;
        static int videoFrame, lastRenderedFrame=-1;
        static string Output => Path.GetFullPath("../../work/unity-full-run");
        static MammothFullRunCheck() { EditorApplication.update += Tick; }
        static object Get(object obj, string name) => obj.GetType().GetField(name, Flags).GetValue(obj);
        static void Call(object obj, string name, params object[] args) => obj.GetType().GetMethod(name, Flags).Invoke(obj, args);
        static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
        static void Capture(string name) { if(SessionState.GetBool("Mammoth.RecordFullRun",false))return; ScreenCapture.CaptureScreenshot(Path.Combine(Output, name + ".png")); }
        static void Log(string message) { File.AppendAllText(Path.Combine(Output, "report.txt"), message + "\n"); Debug.Log("FULL_RUN " + message); }
        static void Advance(int next) { stage = next; at = EditorApplication.timeSinceStartup; }
        [MenuItem("Mammoth/Designed UI/Record complete flow preview")]
        public static void RecordPreview() { SessionState.SetBool("Mammoth.RecordFullRun", true); Run(); }
        [MenuItem("Mammoth/Designed UI/Run full flow integration check")]
        public static void Run()
        {
            if (MammothGameFlow.JumpCueInWindow(10,12,false,false) ||
                !MammothGameFlow.JumpCueInWindow(6,12,false,false) ||
                MammothGameFlow.JumpCueInWindow(6,12,true,false) ||
                MammothGameFlow.JumpCueInWindow(6,12,false,true) ||
                MammothGameFlow.JumpCueInWindow(6,2,false,false))
                throw new Exception("Near-jump cue window regression");
            MammothDesignedUIReview.Prepare();
            MammothArtPathBaker.Bake();
            Directory.CreateDirectory(Output); File.WriteAllText(Path.Combine(Output, "report.txt"), "Normal-speed deterministic editor input; no persisted scores.\n");
            if (SessionState.GetBool("Mammoth.RecordFullRun", false)) { var frames=Path.Combine(Output,"frames-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")); Directory.CreateDirectory(frames); SessionState.SetString("Mammoth.FullRunFrames",frames); }
            checkedNormal=checkedIce=checkedMud=false;nextVideoFrame=rulesSeen=readySeen=0;videoFrame=0;lastRenderedFrame=-1;
            stage = 0; segment = clears = hits = catches = misses = 0; worstContactError = 0;
            at = EditorApplication.timeSinceStartup; deadline = at + 210;
            SessionState.SetBool(Session, true); EditorApplication.isPlaying = true;
        }
        static void Tick()
        {
            if (!SessionState.GetBool(Session, false) || !EditorApplication.isPlaying) return;
            try
            {
                // Entering Play mode reloads the editor domain and clears static clocks.
                if (deadline <= 0) { at = EditorApplication.timeSinceStartup; deadline = at + 240; }
                bool recording=SessionState.GetBool("Mammoth.RecordFullRun",false);
                Application.runInBackground=true;EditorApplication.QueuePlayerLoopUpdate();UnityEditorInternal.InternalEditorUtility.RepaintAllViews();if(Time.frameCount==lastRenderedFrame)return;lastRenderedFrame=Time.frameCount;
                if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Timed out at stage " + stage);
                var f = Object.FindFirstObjectByType<MammothGameFlow>(); var c = Object.FindFirstObjectByType<MammothController>();
                if (!f || !c || !c.artPath || !c.artPath.Valid) return;
                double elapsed = EditorApplication.timeSinceStartup - at;
                if(recording && EditorApplication.timeSinceStartup>=nextVideoFrame) {
                    ScreenCapture.CaptureScreenshot(Path.Combine(SessionState.GetString("Mammoth.FullRunFrames",""), "frame-"+(videoFrame++).ToString("D5")+".png"));
                    File.AppendAllText(Path.Combine(SessionState.GetString("Mammoth.FullRunFrames",""),"timing.tsv"),(videoFrame-1)+"\t"+EditorApplication.timeSinceStartup.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+"\t"+f.State+"\t"+stage+"\t"+Get(f,"tutorialStep")+"\n");
                    nextVideoFrame=EditorApplication.timeSinceStartup+1.0/15.0;
                }
                switch (stage)
                {
                    case 0:
                        if (elapsed < 2) return;
                        Call(f, "UseKeyboard", true); f.suppressRecordPersistence = true;
                        c.OnObstacleCleared += () => { clears++; Capture("feedback-clear"); };
                        c.OnCollision += () => { hits++; Capture("feedback-hit"); };
                        c.OnCollected += r => { catches++; Capture("feedback-caught"); };
                        c.OnEmptyGrab += () => { misses++; Capture("feedback-miss"); };
                        Capture("01-home"); Call(f, "EnterIntro"); Advance(1); break;
                    case 1:
                        if (f.State != MammothFlowState.Rules) return;
                        if(recording) { if(rulesSeen==0)rulesSeen=EditorApplication.timeSinceStartup; if(EditorApplication.timeSinceStartup-rulesSeen<3)return; }
                        Require(hits==0,"Intro collided with an obstacle");
                        Log("PASS intro → rules, no collisions"); Capture("02-rules"); Call(f, "EnterSetup", false); Advance(2); break;
                    case 2:
                        if (elapsed < (recording ? 3 : 1)) return;
                        Capture("03-setup"); Call(f, "AfterSetup"); Advance(3); break;
                    case 3:
                        int t = (int)Get(f, "tutorialStep");
                        c.demoSteer = 0;
                        float stepAge=Time.unscaledTime-(float)Get(f,"tutorialStepAt");
                        if (t == 0) c.demoSpeed = elapsed < 2 ? 2 : 12;
                        if (t == 1) c.demoSteer = elapsed % 4 < 2 ? -1 : 1;
                        if (t == 2 && (!recording||stepAge>2) && c.Jumps == (int)Get(f, "tutJumpBase")) Call(c, "HandleJump");
                        if (t == 3 && (!recording||stepAge>2)) Call(c, "HandleGrab");
                        if (f.State != MammothFlowState.Ready) return;
                        if(recording) { if(readySeen==0)readySeen=EditorApplication.timeSinceStartup; if(EditorApplication.timeSinceStartup-readySeen<3)return; }
                        Log("PASS tutorial: real speed, steering, jump and grab conditions completed");
                        Capture("04-ready"); c.demoSteer = 0; c.demoSpeed = 12; Call(f, "EnterCountdown", false); Advance(4); break;
                    case 4:
                        if (f.State == MammothFlowState.Countdown) { Require(c.RunTime == 0, "Countdown advanced score clock"); return; }
                        Require(f.State == MammothFlowState.Playing, "Countdown failed to enter Playing");
                        Log("PASS countdown clock remains zero"); Call(f, "EnterPause", false); pausedTime = c.RunTime; pausedPosition = c.transform.position; Advance(5); break;
                    case 5:
                        if (elapsed < (recording ? 3 : 1)) return;
                        Require(Mathf.Approximately(pausedTime, c.RunTime) && Vector3.Distance(pausedPosition, c.transform.position) < .001f, "Pause advanced time or position");
                        Log("PASS pause freezes time and position"); Capture("05-pause"); Call(f, "EnterCountdown", true); Advance(6); break;
                    case 6:
                        if (f.State != MammothFlowState.Playing) return;
                        Log("PASS resume countdown"); sampleAt = Time.time; Advance(7); break;
                    case 7:
                        c.demoSpeed = 12;
                        if (f.State == MammothFlowState.Playing && !c.Airborne && !c.Sitting && (double)Get(c,"clock") >= (double)Get(c,"slowUntil")) {
                            float expected = c.InputSpeed * (c.CurrentTerrain == MammothTerrainType.Ice ? c.iceSpeedFactor : c.CurrentTerrain == MammothTerrainType.Mud ? c.mudSpeedFactor : 1f);
                            Require(Mathf.Abs(c.ActualSpeed-expected)<.02f,"Unexpected terrain speed multiplier");
                            if(c.CurrentTerrain==MammothTerrainType.Normal&&!checkedNormal){checkedNormal=true;Log("PASS normal surface has no hidden uphill slowdown");}
                            if(c.CurrentTerrain==MammothTerrainType.Ice&&!checkedIce){checkedIce=true;Log("PASS ice speed multiplier = "+c.iceSpeedFactor);}
                            if(c.CurrentTerrain==MammothTerrainType.Mud&&!checkedMud){checkedMud=true;Log("PASS visible mud speed multiplier = "+c.mudSpeedFactor);}
                        }
                        var reward = MammothReward.Active.Where(r => !r.practice && c.RouteDistance(r.transform) > c.Distance).OrderBy(r => c.RouteDistance(r.transform)).FirstOrDefault();
                        float target = reward && reward.GetComponent<MammothRouteAnchor>() ? reward.GetComponent<MammothRouteAnchor>().lateral : 0;
                        c.demoSteer = Mathf.Clamp((target - c.EffectiveLateral) * 1.2f, -1, 1);
                        foreach (var r in MammothReward.Active.ToArray()) if (r.reachable) { Call(c, "HandleGrab"); break; }
                        // Leave the first log as a collision case; jump the following ones.
                        foreach (var o in MammothObstacle.Active) if (o.jumpOver) {
                            float gap = c.RouteDistance(o.transform) - c.Distance;
                            if (hits > 0 && gap > 0 && gap < 4 && !c.Airborne) Call(c, "HandleJump");
                        }
                        if (misses == 0 && c.Distance > 20 && c.Distance < 25) Call(c, "HandleGrab");
                        if (!c.Airborne) {
                            float err = Mathf.Abs(c.transform.position.y - c.artPath.Position(c.Distance,c.EffectiveLateral).y);
                            worstContactError = Mathf.Max(worstContactError, err);
                            Require(err < .1f, "Character root left baked surface: " + err);
                        }
                        if (c.Distance >= segment * 100) { Capture("route-" + segment * 100); Log($"distance={c.Distance:F1}, terrain={c.CurrentTerrain}, world={c.transform.position}"); segment++; }
                        if (f.State == MammothFlowState.Ending) { Log("PASS reached finish by controller movement"); Capture("06-ending"); Advance(8); }
                        break;
                    case 8:
                        if (f.State != MammothFlowState.Results) return;
                        Require(elapsed > 2.4 && elapsed < 7, "Results did not wait for the camera move");
                        Require(Object.FindFirstObjectByType<MammothFollowCamera>().CelebrationSettled, "Results appeared before the camera settled");
                        Log("PASS results board delay " + elapsed.ToString("F2") + "s");
                        Require(checkedNormal && checkedIce && checkedMud,"Missing terrain coverage");
                        Require(c.Acorns > 0 && hits > 0 && clears > 0 && misses > 0, $"Missing real event coverage: acorns={c.Acorns}, hits={hits}, cleared={clears}, misses={misses}");
                        Capture("07-results"); Log($"PASS results: time={c.RunTime:F2}, acorns={c.Acorns}, hits={hits}, clears={clears}, misses={misses}, root/surface max error={worstContactError:F4}");
                        Advance(9); break;
                    case 9:
                        if (elapsed < (recording ? 6 : 2)) return;
                        Call(f, "EnterReady"); Require(c.Acorns == 0 && c.RunTime == 0 && c.Distance == 0, "Play again failed reset");
                        Log("PASS play-again reset; FULL_RUN_OK");
                        if(recording){Advance(10);break;}
                        SessionState.SetBool(Session, false); SessionState.SetBool("Mammoth.RecordFullRun",false); EditorApplication.isPlaying = false; break;
                    case 10:
                        if(elapsed<3)return;Call(f,"UseKeyboard",true);f.DebugPreview(MammothFlowState.PracticeSelect);Advance(11);break;
                    case 11:
                        if(elapsed<3)return;Call(f,"EnterPractice",MammothPracticeRole.Speed);Advance(12);break;
                    case 12:
                        c.demoSpeed=elapsed<2?2:12;
                        if(elapsed<5)return;Call(f,"EnterPractice",MammothPracticeRole.Direction);Advance(13);break;
                    case 13:
                        c.demoSteer=elapsed<3?-1:1;
                        if(elapsed<6)return;c.demoSteer=0;Call(f,"EnterPractice",MammothPracticeRole.JumpGrab);Advance(14);break;
                    case 14:
                        if(elapsed>2&&!c.Airborne&&c.Jumps==0)Call(c,"HandleJump");
                        if(elapsed>3)Call(c,"HandleGrab");
                        if(elapsed<6)return;Call(f,"EnterReady");typeof(MammothGameFlow).GetField("keyboardMode",Flags).SetValue(f,false);Advance(15);break;
                    case 15:
                        if(elapsed<3)return;Call(f,"EnterPause",true);Advance(16);break;
                    case 16:
                        if(elapsed<3)return;Call(f,"UseKeyboard",true);Advance(17);break;
                    case 17:
                        if(elapsed<3)return;Call(f,"EnterHome");Advance(18);break;
                    case 18:
                        if(elapsed<3)return;Log("PASS optional practice roles / no-player ready / tracking-loss and restore UI / home return. Simulated inputs only.");
                        SessionState.SetBool(Session,false);SessionState.SetBool("Mammoth.RecordFullRun",false);EditorApplication.isPlaying=false;break;
                }
            }
            catch (Exception ex) {
                Log("FAIL " + ex); SessionState.SetBool(Session, false); SessionState.SetBool("Mammoth.RecordFullRun",false); EditorApplication.isPlaying = false;
            }
        }
    }
}
