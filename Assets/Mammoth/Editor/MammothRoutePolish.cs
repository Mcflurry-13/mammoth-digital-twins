using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Mammoth.EditorTools {
 public static class MammothRoutePolish {
  const string Folder="Assets/Mammoth/GeneratedTerrain";
  public static void Apply(MammothController c, MammothArtPath path) {
   if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Mammoth","GeneratedTerrain");
   var report=new StringBuilder();
   // Keep the existing patches, now visibly conforming to the actual ground.
   // The continuous cave ice chute also counts as ice across its full extent.
   c.terrain=new[]{ Segment(50,70,1),Segment(95,115,2),Segment(140,160,1),Segment(185,205,2),
    Segment(path.DistanceAtWorldZ(327.5f),path.DistanceAtWorldZ(420),1),Segment(345,365,2),Segment(390,410,1),Segment(435,455,2)};
   c.iceSpeedFactor=1.3f;
   var group=GameObject.Find("Gameplay surface patches"); if(!group)group=new GameObject("Gameplay surface patches");
   for(int i=0;i<c.terrain.Length;i++) {
    var s=c.terrain[i]; bool ice=s.type==MammothTerrainType.Ice;
    string name="Surface "+i+" "+s.type;
    var child=group.transform.Find(name);var go=child?child.gameObject:new GameObject(name);go.transform.SetParent(group.transform,false);
    var mf=go.GetComponent<MeshFilter>();if(!mf)mf=go.AddComponent<MeshFilter>();var mr=go.GetComponent<MeshRenderer>();if(!mr)mr=go.AddComponent<MeshRenderer>();
    var mesh=new Mesh {name=name};var verts=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
    const int rows=80,cols=8;
    for(int j=0;j<=rows;j++)for(int k=0;k<=cols;k++) {
     float t=j/(float)rows,d=Mathf.Lerp(s.startZ,s.endZ,t),lane=Mathf.Lerp(-3.8f,3.8f,k/(float)cols);
     // Small edge variation, while preserving all playable lanes.
     lane*=1+.025f*Mathf.Sin(j*.73f+i);
     verts.Add(path.Position(d,lane)+Vector3.up*.045f);uv.Add(new Vector2(k/(float)cols,t));
    }
    for(int j=0;j<rows;j++)for(int k=0;k<cols;k++){int a=j*(cols+1)+k;tris.AddRange(new[]{a,a+cols+1,a+1,a+1,a+cols+1,a+cols+2});}
    mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
    string meshPath=Folder+"/Surface"+i+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
    if(saved){EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);}else{saved=mesh;AssetDatabase.CreateAsset(saved,meshPath);} mf.sharedMesh=saved;
    bool caveIce=ice && i==4;
    string matPath=Folder+(caveIce?"/CaveIce.mat":ice?"/Ice.mat":"/Mud.mat");var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
    if(!mat){mat=new Material(Shader.Find("Standard"));mat.SetColor("_Color",ice?new Color(.36f,.72f,.88f):new Color(.33f,.19f,.10f));mat.SetFloat("_Glossiness",ice?.8f:.1f);AssetDatabase.CreateAsset(mat,matPath);}
    if(caveIce){mat.SetColor("_Color",new Color(.14f,.30f,.38f));mat.SetFloat("_Glossiness",.12f);mat.SetFloat("_SpecularHighlights",0);mat.SetFloat("_GlossyReflections",0);mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");mat.EnableKeyword("_GLOSSYREFLECTIONS_OFF");EditorUtility.SetDirty(mat);}
    mr.sharedMaterial=mat;EditorUtility.SetDirty(saved);report.AppendLine($"SURFACE {s.type}: logical {s.startZ:F1}..{s.endZ:F1}; visible mesh and gameplay share boundaries");
   }
   var obstacles=Object.FindObjectsByType<MammothObstacle>(FindObjectsSortMode.None);
   var blockers=new List<Bounds>();
   foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    if(!r.enabled||!r.gameObject.activeInHierarchy||r.GetComponentInParent<MammothReward>())continue;
    string n=r.name.ToLowerInvariant();
    // Whole cave walls have bounds spanning empty playable space; do not treat that box as a solid rock.
    bool smallProp = Mathf.Max(r.bounds.size.x,Mathf.Max(r.bounds.size.y,r.bounds.size.z)) < 20;
    if(r.GetComponentInParent<MammothObstacle>() || (smallProp && (n.Contains("iceberg")||n.Contains("boulder")||n.Contains("rock")||n.Contains("ice debris"))))blockers.Add(r.bounds);
   }
   // Replace only the UI working scene's chute materials; preserve source art assets.
   var chute=GameObject.Find("Suspended curved ice chute");
   if(chute){var renderer=chute.GetComponent<MeshRenderer>();var matte=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/CaveIce.mat");if(renderer&&matte){renderer.sharedMaterials=renderer.sharedMaterials.Select(_=>matte).ToArray();EditorUtility.SetDirty(renderer);}}
   var flow=Object.FindFirstObjectByType<MammothGameFlow>();
   // Find a clear 16 m demonstration corridor, including both lean directions.
   bool corridor=false;
   for(float start=0;start<465;start+=1){
    bool clear=true;
    for(float d=start;d<=start+16&&clear;d+=.5f){
     if(c.terrain.Any(t=>t.Contains(d))) {clear=false;break;}
     for(float lane=-1.5f;lane<=1.5f;lane+=.5f){var box=new Bounds(path.Position(d,lane)+Vector3.up*1.4f,new Vector3(2.4f,2.8f,3.8f));if(blockers.Any(b=>b.Intersects(box))){clear=false;break;}}
    }
    if(clear){flow.introRouteStart=start;EditorUtility.SetDirty(flow);report.AppendLine("INTRO_CLEAR_CORRIDOR: "+start+".."+(start+16));corridor=true;break;}
   }
   if(!corridor)throw new Exception("No clear intro corridor found");
   c.grabWindow=0.45f;c.reachForward=3.8f;c.reachBack=2.0f;c.reachLateral=1.5f;EditorUtility.SetDirty(c);
   var occupied=new List<Vector3>();int moved=0,index=0;float previous=-100;

   foreach(var r in Object.FindObjectsByType<MammothReward>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(r=>!r.practice).OrderBy(r=>r.id)) {
    if(index>=16){r.gameObject.SetActive(false);EditorUtility.SetDirty(r.gameObject);continue;}
    r.gameObject.SetActive(true);
    var a=r.GetComponent<MammothRouteAnchor>();float originalD=24+index*30,originalLane=index%2==0?-2.7f:2.7f;Vector3 original=r.transform.position;
    int side=index%2==0?-1:1;

    bool Safe(float d,float lane) {
     var p=path.Position(d,lane)+Vector3.up*a.height;
     var item=new Bounds(p,Vector3.one*1.5f);var body=new Bounds(path.Position(Mathf.Max(0,d-1.5f),lane)+Vector3.up*1.2f,new Vector3(2.2f,2.4f,2.2f));
     foreach(var b in blockers) if(b.Intersects(item)||b.Intersects(body))return false;
     foreach(var p2 in occupied)if(Vector3.Distance(p,p2)<3)return false;
     return true;
    }
    bool found=false;float best=float.PositiveInfinity,bd=originalD,bl=originalLane;
    for(int shift=-20;shift<=20;shift++)for(int lane=-6;lane<=6;lane++) {
     float d=originalD+shift*.5f,l=lane*.5f;if(d<6||d>495||d-previous<24||l*side<2.0f)continue;
     float cost=Mathf.Abs(d-originalD)+Mathf.Abs(l-originalLane)*1.5f;
     if(cost>=best||!Safe(d,l))continue;best=cost;bd=d;bl=l;found=true;
    }
    if(originalD-previous>=24&&Safe(originalD,originalLane)){bd=originalD;bl=originalLane;found=true;}
    if(!found)throw new Exception("No unobstructed reachable placement for acorn "+r.id);
    a.distance=bd;a.lateral=bl;r.transform.position=path.Position(bd,bl)+Vector3.up*a.height;r.transform.rotation=path.Heading(bd);occupied.Add(r.transform.position);previous=bd;index++;
    report.AppendLine($"ACORN {r.id}: distance={bd:F1} lane={bl:F1} high={r.high}");
    if(Vector3.Distance(original,r.transform.position)>.01f){moved++;report.AppendLine($"MOVED acorn {r.id}: {original} -> {r.transform.position}; high={r.high}");}
    EditorUtility.SetDirty(a);EditorUtility.SetDirty(r.transform);
   }
   flow.totalAcorns=occupied.Count;EditorUtility.SetDirty(flow);
   report.AppendLine($"PLACEMENT_OK: {occupied.Count} acorns; {moved} moved; clear of rendered obstacle bounds with 0.75m acorn envelope and body approach clearance.");
   File.WriteAllText(Path.GetFullPath("../../work/route-polish-report.txt"),report.ToString());AssetDatabase.SaveAssets();
   Debug.Log("ROUTE_POLISH_OK: surfaces aligned, reward clearance checked; moved="+moved);
  }
  static MammothTerrainSegment Segment(float a,float b,int type)=>new MammothTerrainSegment{startZ=a,endZ=b,type=(MammothTerrainType)type};
 }
}
