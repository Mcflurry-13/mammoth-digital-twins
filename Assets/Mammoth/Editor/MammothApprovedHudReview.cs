using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Mammoth.EditorTools {
 [InitializeOnLoad] public static class MammothApprovedHudReview {
  const string Key="Mammoth.ApprovedHudReview";
  const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
  static int stage;static double at;static int lastFrame=-1;
  static string Output=>Path.GetFullPath("../../work/approved-hud-review");
  static MammothApprovedHudReview(){EditorApplication.update+=Tick;}
  [MenuItem("Mammoth/Designed UI/Review approved Figma HUD")]
  static void Run(){MammothDesignedUIReview.Prepare();Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"report.txt"),"Current Unity HUD; test input; scores not persisted.\n");SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
  static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying)return;
   try{
    EditorApplication.QueuePlayerLoopUpdate(); UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
    var f=Object.FindFirstObjectByType<MammothGameFlow>();if(!f)return;var c=Object.FindFirstObjectByType<MammothController>();
    if(stage==0){Application.runInBackground=true;f.suppressRecordPersistence=true;f.DebugPreview(MammothFlowState.Playing);c.moveForward=false;c.clockRunning=false;typeof(MammothGameFlow).GetField("goStart",Flags).SetValue(f,-100f);typeof(MammothGameFlow).GetField("terrainNoticeAt",Flags).SetValue(f,-100f);at=EditorApplication.timeSinceStartup;stage=1;return;}
    double elapsed=EditorApplication.timeSinceStartup-at;
    if(stage==1&&elapsed>1){typeof(MammothGameFlow).GetField("terrainNoticeAt",Flags).SetValue(f,-100f);ScreenCapture.CaptureScreenshot(Path.Combine(Output,"hud-final.png"),2);at=EditorApplication.timeSinceStartup;stage=2;}
    else if(stage==2&&elapsed>.4&&File.Exists(Path.Combine(Output,"hud-final.png"))){typeof(MammothGameFlow).GetMethod("SetDesignedFeedback",Flags).Invoke(f,new object[]{"miss"});at=EditorApplication.timeSinceStartup;stage=3;}
    else if(stage==3&&elapsed>.25){ScreenCapture.CaptureScreenshot(Path.Combine(Output,"miss-final.png"),2);at=EditorApplication.timeSinceStartup;stage=4;}
    else if(stage==4&&elapsed>1.5&&File.Exists(Path.Combine(Output,"miss-final.png"))){var reward=Object.FindFirstObjectByType<MammothReward>();typeof(MammothGameFlow).GetMethod("HandleCollected",Flags).Invoke(f,new object[]{reward});var rider=Object.FindFirstObjectByType<MammothRider>();if(rider)typeof(MammothRider).GetMethod("ShowCatch",Flags).Invoke(rider,new object[]{reward});if(GameObject.Find("Caught Acorn"))throw new Exception("Legacy world trophy remains visible");at=EditorApplication.timeSinceStartup;stage=5;}
    else if(stage==5&&elapsed>.3){ScreenCapture.CaptureScreenshot(Path.Combine(Output,"caught-final.png"),2);at=EditorApplication.timeSinceStartup;stage=6;}
    else if(stage==6&&elapsed>1&&File.Exists(Path.Combine(Output,"caught-final.png"))){File.AppendAllText(Path.Combine(Output,"report.txt"),"PASS HUD / MISS / caught captured; direct rider catch creates no duplicate world trophy.\n");SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;Debug.Log("APPROVED_HUD_REVIEW_OK");}
   }catch(Exception e){File.AppendAllText(Path.Combine(Output,"report.txt"),"FAIL "+e);SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;Debug.LogException(e);}
  }
 }
}
