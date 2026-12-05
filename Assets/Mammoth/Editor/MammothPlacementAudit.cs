using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;
namespace Mammoth.EditorTools {
 public static class MammothPlacementAudit {
 [MenuItem("Mammoth/Designed UI/Audit terrain and rewards")]
 public static void Audit() {
 var s=new StringBuilder();
 foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
 if(r.name=="Mud Patch"||r.name=="Ice Slick"||r.name.Contains("chute")||r.name.Contains("trough")) s.AppendLine($"SURFACE {r.name} enabled={r.enabled} bounds={r.bounds} mats={string.Join(",",System.Array.ConvertAll(r.sharedMaterials,m=>m?m.name:"null"))}");
 }
 foreach(var r in Object.FindObjectsByType<MammothReward>(FindObjectsSortMode.None)) {
 s.AppendLine($"REWARD {r.id} high={r.high} at={r.transform.position}");
 foreach(var o in Object.FindObjectsByType<MammothObstacle>(FindObjectsSortMode.None)) foreach(var mesh in o.GetComponentsInChildren<MeshRenderer>()) {
 var b=mesh.bounds; b.Expand(1.2f); if(b.Contains(r.transform.position)) s.AppendLine($" OVERLAP {o.name} bounds={mesh.bounds}");
 }
 }
 File.WriteAllText(Path.GetFullPath("../../work/terrain-reward-audit.txt"),s.ToString()); Debug.Log("TERRAIN_REWARD_AUDIT_READY");
 }
 }
}
