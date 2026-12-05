using System;
using System.Collections.Generic;
using UnityEngine;
namespace Mammoth {
 // One isolated render of the existing world acorn mesh; no gameplay scripts or lights are cloned.
 public sealed class MammothAcornPresentation : IDisposable {
  readonly GameObject root;
  readonly Transform model;
  readonly Camera camera;
  readonly RenderTexture target;
  readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
  int renderedFrame=-1;
  public bool Valid {get;private set;}
  public MammothAcornPresentation(GameObject source) {
   root=new GameObject("Acorn UI / isolated 3D stage");root.hideFlags=HideFlags.HideAndDontSave;root.transform.position=new Vector3(10000,10000,10000);
   model=new GameObject("Shared world acorn").transform;model.SetParent(root.transform,false);
   var filters=source?source.GetComponentsInChildren<MeshFilter>(true):Array.Empty<MeshFilter>();
   var parts=new List<(Mesh mesh,Material[] materials)>();var bounds=new Bounds();bool first=true;
   foreach(var f in filters){var r=f.GetComponent<MeshRenderer>();if(!r||!r.enabled||!f.sharedMesh||!(f.name.StartsWith("Acorn ")||f.name=="Golden nut"||f.name=="Brown cap"||f.name=="Cap rim"||f.name=="Stem"||f.name=="Leaf"))continue;
    var mesh=UnityEngine.Object.Instantiate(f.sharedMesh);owned.Add(mesh);
    var matrix=source.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;var vertices=mesh.vertices;
    for(int i=0;i<vertices.Length;i++){vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);if(first){bounds=new Bounds(vertices[i],Vector3.zero);first=false;}else bounds.Encapsulate(vertices[i]);}
    mesh.vertices=vertices;mesh.RecalculateNormals();parts.Add((mesh,r.sharedMaterials));
   }
   float factor=2/Mathf.Max(.01f,Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z)));
   var shader=Resources.Load<Shader>("DesignedUI/AcornPresentation");
   foreach(var part in parts){var vertices=part.mesh.vertices;for(int i=0;i<vertices.Length;i++)vertices[i]=(vertices[i]-bounds.center)*factor;part.mesh.vertices=vertices;part.mesh.RecalculateBounds();
    var go=new GameObject("Acorn mesh");go.layer=31;go.transform.SetParent(model,false);go.AddComponent<MeshFilter>().sharedMesh=part.mesh;
    var materials=new Material[part.mesh.subMeshCount];for(int i=0;i<materials.Length;i++){var mat=new Material(shader);owned.Add(mat);var original=part.materials[Mathf.Min(i,part.materials.Length-1)];mat.color=original&&original.HasProperty("_Color")?original.GetColor("_Color"):Color.white;materials[i]=mat;}
    go.AddComponent<MeshRenderer>().sharedMaterials=materials;
   }
   target=new RenderTexture(512,512,24,RenderTextureFormat.ARGB32){name="Acorn presentation",antiAliasing=4};target.Create();
   camera=new GameObject("Acorn UI camera").AddComponent<Camera>();camera.transform.SetParent(root.transform,false);camera.transform.localPosition=new Vector3(0,0,-5);camera.orthographic=true;camera.orthographicSize=1.35f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<31;camera.nearClipPlane=.1f;camera.farClipPlane=10;camera.targetTexture=target;camera.enabled=false;camera.allowHDR=false;
   Valid=parts.Count>0;
  }
  public void Draw(Rect rect,float yaw,float tilt){if(!Valid)return;if(Event.current.type==EventType.Repaint&&renderedFrame!=Time.frameCount){model.localRotation=Quaternion.Euler(10,yaw,tilt);camera.Render();renderedFrame=Time.frameCount;}GUI.DrawTexture(rect,target,ScaleMode.ScaleToFit,true);}
  public void Dispose(){if(target){target.Release();UnityEngine.Object.Destroy(target);}foreach(var asset in owned)UnityEngine.Object.Destroy(asset);if(root)UnityEngine.Object.Destroy(root);}
 }
}
