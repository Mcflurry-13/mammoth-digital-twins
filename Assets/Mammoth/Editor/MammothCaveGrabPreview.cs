using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Mammoth.EditorTools {
 [InitializeOnLoad] public static class MammothCaveGrabPreview {
 const string Key="Mammoth.CaveGrabPreview";
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static int stage,frame,lastFrame=-1,caught,miss; static double at,nextCapture,deadline;
 static MammothReward target,next; static string Dir=>Path.GetFullPath("../../work/cave-grab-preview");
 static void Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n,F).Invoke(o,a);
 static void Log(string s){File.AppendAllText(Path.Combine(Dir,"report.txt"),s+"\n");Debug.Log("CAVE_GRAB "+s);}
 static MammothCaveGrabPreview(){EditorApplication.update+=Tick;}
 [MenuItem("Mammoth/Designed UI/Record cave grab check")]
 public static void Run(){Directory.CreateDirectory(Dir);File.WriteAllText(Path.Combine(Dir,"report.txt"),"Real cave rewards; simulated grab input; no saved scores.\n");File.WriteAllText(Path.Combine(Dir,"timing.tsv"),"");stage=frame=caught=miss=0;lastFrame=-1;at=deadline=nextCapture=0;SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying)return;
 try{
 Application.runInBackground=true;EditorApplication.QueuePlayerLoopUpdate();UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
 if(lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;
 var f=Object.FindFirstObjectByType<MammothGameFlow>();var c=Object.FindFirstObjectByType<MammothController>();if(!f||!c||!c.artPath||!c.artPath.Valid)return;
 double now=EditorApplication.timeSinceStartup;if(deadline==0){deadline=now+75;at=now;}if(now>deadline)throw new Exception("Timed out stage "+stage);
 if(stage==0){if(now-at<2)return;Call(f,"UseKeyboard",true);f.suppressRecordPersistence=true;Call(f,"EnterCountdown",false);Call(f,"EnterPlaying");
 var rr=MammothReward.Active.Where(r=>!r.practice&&r.transform.position.z>285&&r.transform.position.z<455&&!r.high).OrderBy(r=>c.RouteDistance(r.transform)).ToArray();if(rr.Length<2)throw new Exception("Need two cave acorns");target=rr[0];next=rr[1];
 c.DebugJumpTo(c.RouteDistance(target.transform)-13);c.demoSpeed=3;c.demoSteer=0;c.OnCollected+=r=>{caught++;Log("CAUGHT id="+r.id+" distance="+c.Distance);};c.OnEmptyGrab+=()=>{miss++;Log("MISS distance="+c.Distance);};
 Log("targets "+target.id+" / "+next.id);stage=1;at=now;return;}
 if(now>=nextCapture){ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"frame-"+frame.ToString("D5")+".png"));File.AppendAllText(Path.Combine(Dir,"timing.tsv"),frame+"\t"+now.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+"\t"+stage+"\n");frame++;nextCapture=now+1.0/12;}
 var steerTarget=stage<4?target:next;float lane=steerTarget.GetComponent<MammothRouteAnchor>().lateral;c.demoSteer=Mathf.Clamp((lane-c.EffectiveLateral)*1.2f,-1,1);
 if(stage==1&&now-at>1){Call(c,"HandleGrab");Log("EARLY attempt gap="+(c.RouteDistance(target.transform)-c.Distance));stage=2;at=now;}
 if(stage==2&&now-at>1){if(miss!=0||caught!=0)throw new Exception("Early attempt produced feedback");Log("PASS early attempt silent");stage=3;}
 if(stage==3&&target.reachable){Call(c,"HandleGrab");if(caught!=1||miss!=0)throw new Exception("Catch feedback incorrect");Log("PASS caught without MISS");stage=4;at=now;}
 if(stage==4&&c.Distance>c.RouteDistance(next.transform)+6){if(miss!=1)throw new Exception("Expected one missed acorn, got "+miss);Log("PASS passed uncollected acorn -> one MISS");stage=5;at=now;c.holdPosition=true;}
 if(stage==5&&now-at>2){if(miss!=1||caught!=1)throw new Exception("Duplicate feedback");Log("CAVE_GRAB_OK");SessionState.SetBool(Key,false);c.demoSteer=float.NaN;Call(f,"EnterPause",false);}
 }catch(Exception e){Log("FAIL "+e);SessionState.SetBool(Key,false);EditorApplication.isPaused=true;}
 }
 }
}
