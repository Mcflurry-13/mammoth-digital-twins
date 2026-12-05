using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace Mammoth.EditorTools {
 public static class MammothGrabRegression {
  const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
  static void Set(MammothController c,string n,object v)=>typeof(MammothController).GetField(n,F).SetValue(c,v);
  static void Call(MammothController c,string n)=>typeof(MammothController).GetMethod(n,F).Invoke(c,null);
  [MenuItem("Mammoth/Designed UI/Verify grab then jump feedback")]
  public static void Run(){
   var go=new GameObject("Temporary grab regression");var acorn=new GameObject("Temporary acorn");
   try{
    go.transform.position=Vector3.one*10000;acorn.transform.position=go.transform.position;
    var c=go.AddComponent<MammothController>();c.acceptActions=true;
    Set(c,"cfg",MammothSettingsAsset.Load(true));
    var r=acorn.AddComponent<MammothReward>();r.practice=true;
    if(!MammothReward.Active.Contains(r))MammothReward.Active.Add(r);
    int caught=0,miss=0;c.OnCollected+=_=>caught++;c.OnEmptyGrab+=()=>miss++;
    Call(c,"HandleGrab");
    if(caught!=1)throw new Exception("Fixture did not collect");
    Call(c,"HandleGrab");Set(c,"clock",.25d);Call(c,"HandleGrab");
    if(c.GrabAttempts!=1)throw new Exception("Duplicate post-success grab was accepted");
    Set(c,"clock",.3d);Call(c,"HandleJump");Set(c,"clock",5d);Call(c,"UpdateGrabWindow");
    if(caught!=1||miss!=0)throw new Exception("Successful grab reopened during jump");
    Set(c,"clock",6d);Call(c,"HandleGrab");Set(c,"clock",6.1d);Call(c,"HandleGrab");Call(c,"HandleJump");
    Set(c,"clock",6.5d);Call(c,"UpdateGrabWindow");
    if(miss!=0)throw new Exception("Pending airborne grab ended too early");
    Set(c,"clock",10d);Call(c,"UpdateGrabWindow");Call(c,"UpdateGrabWindow");
    if(miss!=0)throw new Exception("Early/empty grab must not emit MISS");
    r.practice=false;r.id=987654;acorn.SetActive(true);
    if(!MammothReward.Active.Contains(r))MammothReward.Active.Add(r);
    acorn.transform.position=go.transform.position+Vector3.forward*8f;
    Set(c,"distance",c.RouteDistance(r.transform)-8f);Call(c,"UpdateMissedRewards");
    Set(c,"clock",10.5d);Call(c,"HandleGrab");Set(c,"clock",11.2d);Call(c,"UpdateGrabWindow");
    if(miss!=0)throw new Exception("Attempt before reaching an acorn emitted MISS");
    Set(c,"clock",12d);Set(c,"distance",c.RouteDistance(r.transform)+6f);
    Call(c,"UpdateMissedRewards");Call(c,"UpdateMissedRewards");
    if(miss!=1)throw new Exception("Passed acorn must emit exactly one MISS");
    Debug.Log("GRAB_JUMP_REGRESSION_OK: success stays closed; early attempts stay silent; passed acorn emits MISS exactly once.");
   }finally{var r=acorn.GetComponent<MammothReward>();if(r)MammothReward.Active.Remove(r);UnityEngine.Object.DestroyImmediate(acorn);UnityEngine.Object.DestroyImmediate(go);}
  }
 }
}
