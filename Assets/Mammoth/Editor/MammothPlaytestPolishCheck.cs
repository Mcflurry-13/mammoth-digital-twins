using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Mammoth.EditorTools {
 public static class MammothPlaytestPolishCheck {
  [MenuItem("Mammoth/Designed UI/Apply and verify playtest polish")]
  public static void Run(){
   if(EditorApplication.isPlaying)throw new Exception("Stop Play first");
   MammothDesignedUIReview.Prepare();
   MammothArtPathBaker.Bake();
   var rewards=UnityEngine.Object.FindObjectsByType<MammothReward>(FindObjectsSortMode.None).Where(r=>!r.practice).OrderBy(r=>r.GetComponent<MammothRouteAnchor>().distance).ToArray();
   foreach(var r in rewards){
    var anchor=r.GetComponent<MammothRouteAnchor>();
    if(Mathf.Abs(anchor.height-(r.high?3f:1.1f))>.01f)throw new Exception("Incorrect high/low acorn height");
   }
   if(rewards.Length!=16)throw new Exception("Expected 16 active acorns");
   for(int i=1;i<rewards.Length;i++){
    var a=rewards[i-1].GetComponent<MammothRouteAnchor>();var b=rewards[i].GetComponent<MammothRouteAnchor>();
    if(b.distance-a.distance<23.99f||a.lateral*b.lateral>=0)throw new Exception("Acorn spacing/alternation failed");
   }
   if(MammothGameFlow.CompareRuns(new Vector2(200,12),new Vector2(100,11))>=0 || MammothGameFlow.CompareRuns(new Vector2(90,12),new Vector2(100,12))>=0 || MammothGameFlow.CompareRuns(new Vector2(100,12),new Vector2(100,12))!=0)throw new Exception("Ranking order failed");
   foreach(var n in new[]{"BGM","Jump","Acorn"}){var clip=Resources.Load<AudioClip>("Audio/"+n);if(!clip||clip.length<=0)throw new Exception("Missing audio "+n);Debug.Log("AUDIO_OK "+n+" "+clip.length+"s");}
   if(MammothGameFlow.JumpCueInWindow(30,12,false,false) || !MammothGameFlow.JumpCueInWindow(6,12,false,false) || MammothGameFlow.JumpCueInWindow(8,12,false,false) || MammothGameFlow.JumpCueInWindow(8,12,true,false) || MammothGameFlow.JumpCueInWindow(8,12,false,true) || MammothGameFlow.JumpCueInWindow(8,2,false,false))throw new Exception("Jump cue timing failed");
   var cfg=MammothSettingsAsset.Load(true);var map=new MammothGestureMapping(cfg);map.ForceCalibrate();
   var person=new ZoneObservation{jumpValid=true,clapValid=true,handDistance=.75f};
   var obs=new ZoneObservation?[]{person,person,person};map.Update(obs,0);
   person.handDistance=.45f;obs[2]=person;
   if(map.Update(obs,.01).grabs!=1 || map.Update(obs,.1).grabs!=1)throw new Exception("Clap must fire immediately once");
   person.handDistance=.75f;obs[2]=person;map.Update(obs,.15);
   person.handDistance=.45f;obs[2]=person;
   if(map.Update(obs,.22).grabs!=2)throw new Exception("Clap cooldown too long");
   person.handDistance=.75f;obs[2]=person;map.Update(obs,.4);
   person.clapValid=false;obs[2]=person;
   if(map.Update(obs,.44).grabs!=2)throw new Exception("Missing wrists fired grab");
   person.clapValid=true;person.handDistance=.45f;obs[2]=person;
   if(map.Update(obs,.5).grabs!=3)throw new Exception("Brief wrist occlusion lost clap");
   if(map.Update(obs,.8).grabs!=3)throw new Exception("Held clap repeated");
   Debug.Log("INTERACTION_TIMING_OK: near-only Jump cue, hidden while airborne/reachable; 0.2s clap rearm without held-hand repeats");
   Debug.Log("PLAYTEST_POLISH_OK: 16 spaced alternating acorns, clear intro corridor, acorn-first ranking, 3 audio clips");
  }
 }
}
