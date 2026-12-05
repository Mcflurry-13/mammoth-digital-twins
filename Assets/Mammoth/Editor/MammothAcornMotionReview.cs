using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Mammoth.EditorTools {
 [InitializeOnLoad] public static class MammothAcornMotionReview {
  const string Key="Mammoth.AcornMotionReview";
  const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
  static int stage,index;static double at;
  static string Output=>Path.GetFullPath("../../work/acorn-motion-review");
  static MammothAcornMotionReview(){EditorApplication.update+=Tick;}
  [MenuItem("Mammoth/Designed UI/Review restored acorn motion")]
  static void Run(){MammothDesignedUIReview.Prepare();Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"report.txt"),"Visual motion review; synthetic triggers; scores not persisted.\n");SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
  static void Call(MammothGameFlow f,string name,params object[] args)=>typeof(MammothGameFlow).GetMethod(name,Flags).Invoke(f,args);
  static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying)return;
   try{
    var f=Object.FindFirstObjectByType<MammothGameFlow>();if(!f)return;var c=Object.FindFirstObjectByType<MammothController>();
    if(stage==0){f.suppressRecordPersistence=true;f.DebugPreview(MammothFlowState.Playing);c.moveForward=false;c.clockRunning=false;typeof(MammothGameFlow).GetField("goStart",Flags).SetValue(f,-100f);Call(f,"HandleCollected",Object.FindFirstObjectByType<MammothReward>());at=EditorApplication.timeSinceStartup;stage=1;return;}
    double t=EditorApplication.timeSinceStartup-at;
    float[] times=stage==1?new[]{.15f,.4f,.8f,1.2f}:new[]{.2f,1.5f,3f,5f};
    if(index<times.Length&&t>=times[index]){ScreenCapture.CaptureScreenshot(Path.Combine(Output,(stage==1?"caught-":"results-")+index+".png"));index++;}
    if(t>(stage==1?1.6:5.5)){
     var presentation=(MammothAcornPresentation)typeof(MammothGameFlow).GetField("acornPresentation",Flags).GetValue(f);
     if(presentation==null||!presentation.Valid)throw new Exception("3D acorn mesh unavailable: fallback was used");
     if(GameObject.Find("Caught Acorn"))throw new Exception("Duplicate legacy catch trophy is visible");
     File.AppendAllText(Path.Combine(Output,"report.txt"),stage==1?"PASS collection: valid 3D mesh; no duplicate trophy; 4 motion samples.\n":"PASS results: valid 3D mesh; 4 rotation/float/shadow samples.\n");
     if(stage==1){f.DebugPreview(MammothFlowState.Results);at=EditorApplication.timeSinceStartup;index=0;stage=2;}
     else{SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;Debug.Log("ACORN_MOTION_REVIEW_OK");}
    }
   }catch(Exception ex){File.AppendAllText(Path.Combine(Output,"report.txt"),"FAIL "+ex);SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;Debug.LogException(ex);}
  }
 }
}
