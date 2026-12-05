using UnityEngine;
using System.Collections.Generic;
namespace Mammoth {
 public partial class MammothGameFlow {
  readonly Dictionary<string,Texture2D> hudSurfaces=new Dictionary<string,Texture2D>();
  // Geometry is measured from Figma 10:235, at 2/3 of its 1080px reference.
  static float HudDistance(Vector2 p,Vector2 size,Vector4 radii) {
   var q=p-size*.5f;float r=q.x<0?(q.y<0?radii.x:radii.w):(q.y<0?radii.y:radii.z);
   q=new Vector2(Mathf.Abs(q.x),Mathf.Abs(q.y))-size*.5f+Vector2.one*r;
   return new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-r;
  }
  static Color Over(Color a,Color b){float alpha=b.a+a.a*(1-b.a);return alpha<=0?Color.clear:new Color((b.r*b.a+a.r*a.a*(1-b.a))/alpha,(b.g*b.a+a.g*a.a*(1-b.a))/alpha,(b.b*b.a+a.b*a.a*(1-b.a))/alpha,alpha);}
  void HudSurface(Rect r,Vector4 radii,Color fill,Color edge,bool shadow=true,float outline=0) {
   string key=r.size+"/"+radii+"/"+fill+"/"+edge+"/"+shadow+"/"+outline;
   const int pad=20,res=2;
   if(!hudSurfaces.TryGetValue(key,out var tex)) {
    int w=Mathf.CeilToInt((r.width+pad*2)*res),h=Mathf.CeilToInt((r.height+pad*2)*res);tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};var px=new Color[w*h];
    for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
     var p=new Vector2((x+.5f)/res-pad,(h-y-.5f)/res-pad);float d=HudDistance(p,r.size,radii);Color c=Color.clear;
     if(shadow){float ds=HudDistance(p-new Vector2(0,8),r.size,radii);c=new Color(.22f,.20f,.30f,.18f*Mathf.Exp(-Mathf.Pow(Mathf.Max(0,ds)/6,2)));float de=HudDistance(p-new Vector2(1.33f,4.67f),r.size,radii);var e=edge;e.a*=Mathf.Clamp01(.5f-de*res);c=Over(c,e);}
     if(outline>0){var o=Paper;o.a*=Mathf.Clamp01(.5f-d*res);c=Over(c,o);d+=outline;}
     var f=fill;f.a*=Mathf.Clamp01(.5f-d*res);px[y*w+x]=Over(c,f);
    }tex.SetPixels(px);tex.Apply();hudSurfaces.Add(key,tex);
   }
   GUI.DrawTexture(new Rect(r.x-pad,r.y-pad,r.width+pad*2,r.height+pad*2),tex);
  }
  void HudTab(Rect r,string title,Color color,float angle,int size,Color? ink=null){Rotate(r,angle,()=>{HudSurface(r,Vector4.one*14.67f,color,new Color(0,0,0,.06f),false);Txt(r,title,size,ink??TextInk);});}
  static string HudTime(float seconds){int s=Mathf.FloorToInt(seconds);return (s/60).ToString("00")+":"+(s%60).ToString("00");}
  void ApprovedHudChrome() {
   var ac=new Rect(50.67f,57,194.67f,77.33f);
   Rotate(ac,-3,()=>{
    HudSurface(ac,new Vector4(36,28,38.67f,25.33f),Paper,Hex("#D9BA75"));
    SoftAcornDisc(new Rect(ac.x-20,ac.y-25,92,92),new Color(1,.8f,.22f,.18f));
    Art(new Rect(ac.x-16,ac.y-17.33f,88,88),"acorn",-14);
    Txt(new Rect(ac.x+83,ac.y+7,62,62),(controller?controller.Acorns:0).ToString(),43,Hex("#554C3C"));
    HudTab(new Rect(ac.x+77.12f,ac.y-14.67f,81.33f,25.33f),"ACORNS",Hex("#DDD7EF"),4,13);
   });
   var tm=new Rect(view.x-218.67f,56,168,58.67f);
   Rotate(tm,-2,()=>{
    HudSurface(tm,new Vector4(21.33f,26.67f,20,29.33f),Paper,Hex("#D4AC82"));
    Art(new Rect(tm.x-5.33f,tm.y+1.33f,48,53.33f),"clock",-8);
    Txt(new Rect(tm.x+56,tm.y+14,102,34),HudTime(controller?controller.RunTime:0),25,Hex("#554C3C"));
    HudTab(new Rect(tm.x+62.67f,tm.y-13.33f,56,24.67f),"TIME",Hex("#EDD4DA"),-5,12,Hex("#655B80"));
   });
   var pause=new Rect(20,view.y-285.33f,100,50.67f);
   if(State==MammothFlowState.Playing)Rotate(pause,4,()=>{HudSurface(pause,new Vector4(24,29.33f,21.33f,29.33f),Hex("#655B80"),Hex("#4B435F"),true,2);Txt(pause,"Pause",18,Paper);if(GUI.Button(pause,GUIContent.none,GUIStyle.none))EnterPause(false);});
   float distance=controller?controller.Distance:0;
   float world=controller&&controller.artPath&&controller.artPath.Valid?controller.transform.position.z:distance;
   string place=controller&&controller.artPath&&controller.artPath.Valid?world>=575?"Green Meadow":world>=462.7f?"Sunset Trail":world>=280?"Crystal Cavern":"Mountain Trail":distance>=325?"Green Meadow":"Mountain Trail";
   var jr=new Rect(view.x-317.33f,view.y-165.33f,266.67f,126.67f);
   Rotate(jr,2,()=>{
    HudSurface(jr,new Vector4(26.67f,36,21.33f,33.33f),Paper,Hex("#B5AACF"));
    HudTab(new Rect(jr.x+14.67f,jr.y-10.52f,116.67f,30),"To the Oasis",Hex("#DCD5ED"),-4,15,Hex("#655B80"));
    Txt(new Rect(jr.x+23.33f,jr.y+23.33f,226.67f,27.33f),place,20,Hex("#655B80"),TextAnchor.MiddleLeft);
    float progress=Mathf.Clamp01(distance/MammothRoute.FinishZ);var bar=new Rect(jr.x+23.33f,jr.y+94.67f,226.67f,10.67f);
    // Stretch a single cached pill, rather than allocating a texture for every progress value.
    Card(bar,Hex("#DCE5F3"),false);if(progress>0)Card(new Rect(bar.x,bar.y,Mathf.Max(7,bar.width*progress),bar.height),Hex("#70ACD7"),false);
    Art(new Rect(bar.x+bar.width*progress-21.33f,bar.y-42.45f,42.67f,47.79f),"pin");
    Art(new Rect(jr.x+224.67f,jr.y+39.33f,53.33f,53.33f),"flag",8);
   });
  }
  void DrawDesignedTrackingPreview(){
   var r=new Rect(20,view.y-212,252,192);HudSurface(r,Vector4.one*16,Paper,Color.clear,false);
   var inner=new Rect(r.x+6,r.y+6,240,180);HudSurface(inner,Vector4.one*11,Hex("#423E52"),Color.clear,false);
   if(!keyboardMode&&CameraImage(out var tex,out var uv)){
    var cam=Fit(new Rect(inner.x+3,inner.y+22,234,152),CameraAspect());GUI.DrawTextureWithTexCoords(cam,tex,uv);DrawSkeletons(cam,2.2f);DrawPlayerZones(cam,false);
   } else {
    for(int i=0;i<3;i++){
     var cell=new Rect(inner.x+6+i*80,inner.y+27,68,133);HudSurface(cell,Vector4.one*7,Hex("#4A455B"),Color.clear,false);
     Art(new Rect(cell.x+7,cell.y+18,54,65),RoleAsset[i],0,new Color(1,1,1,.65f));
     Txt(new Rect(cell.x,cell.y+95,68,28),keyboardMode?"Test input":"Not in view",10,RoleFill[i]);
    }
    Txt(new Rect(inner.x,inner.y+161,240,18),keyboardMode?"KEYBOARD PREVIEW":"STEP INTO VIEW",9,Paper);
   }
   for(int i=0;i<3;i++)Txt(new Rect(inner.x+6+i*80,inner.y+3,68,20),new[]{"LEFT","CENTER","RIGHT"}[i],10,RoleFill[i]);
  }
  void DisposeHudSurfaces(){foreach(var t in hudSurfaces.Values)if(t)Destroy(t);hudSurfaces.Clear();}
 }
}
