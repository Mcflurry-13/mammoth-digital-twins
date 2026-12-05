using UnityEngine;
namespace Mammoth {
 public partial class MammothGameFlow {
  MammothAcornPresentation acornPresentation;
  Texture2D acornSoftDisc;
  void EnsureAcornPresentation(GameObject source=null) {
   if(acornPresentation!=null)return;
   if(!source)source=practiceAcornTemplate;
   if(!source){var reward=FindFirstObjectByType<MammothReward>();if(reward)source=reward.gameObject;}
   if(source)acornPresentation=new MammothAcornPresentation(source);
  }
  void SoftAcornDisc(Rect rect,Color color) {
   if(!acornSoftDisc){const int size=128;acornSoftDisc=new Texture2D(size,size,TextureFormat.RGBA32,false);acornSoftDisc.wrapMode=TextureWrapMode.Clamp;var pixels=new Color[size*size];
    for(int y=0;y<size;y++)for(int x=0;x<size;x++){float d=Vector2.Distance(new Vector2((x+.5f)/size,(y+.5f)/size),new Vector2(.5f,.5f))*2;float a=Mathf.Pow(Mathf.Clamp01(1-d*d),3);pixels[y*size+x]=new Color(1,1,1,a);}acornSoftDisc.SetPixels(pixels);acornSoftDisc.Apply();}
   var old=GUI.color;GUI.color=old*color;GUI.DrawTexture(rect,acornSoftDisc);GUI.color=old;
  }
  void DrawAcorn3D(Rect rect,float yaw,float tilt) {EnsureAcornPresentation();if(acornPresentation!=null&&acornPresentation.Valid)acornPresentation.Draw(rect,yaw,tilt);else Art(rect,"acorn",tilt);}
  void DrawCaughtAcorn(float x,float t) {
   // Figma 57:758: shared 0/.12/.24/.36/.5 shake and 0/.15/.3 pop tracks.
   float tilt=reducedMotion?0:Track(t,new[]{0f,.12f,.24f,.36f,.5f},new[]{10f,-10f,7f,-5f,0f});
   float scale=reducedMotion?1:Track(t,new[]{0f,.15f,.3f},new[]{.8f,1.12f,1f});
   float glow=reducedMotion?.45f:Track(t,new[]{0f,.2f,.8f,1f},new[]{.3f,1f,.7f,0f});
   SoftAcornDisc(new Rect(x,30,140,140),new Color(1,.78f,.29f,.36f*glow));
   Art(new Rect(x,30,140,140),"reward-rays",reducedMotion?0:-30*MotionEase(t),new Color(1,1,1,.65f*glow));
   // Approved shared HUD icon, within the small top feedback group. No world trophy.
   Art(new Rect(x+70-42*scale,100-42*scale,84*scale,84*scale),"acorn",tilt);
   Confetti(t,new Rect(x+10,40,280,100),9);
  }
  void DrawResultAcorn(float x,float elapsed) {
   // Figma 117:1639: 2s loop, peak at 1.5s; 18px in 1080 reference = 12 here.
   float phase=elapsed%2;float wave=reducedMotion?0:phase<=1.5f?Mathf.SmoothStep(0,1,phase/1.5f):Mathf.SmoothStep(1,0,(phase-1.5f)/.5f);
   float yaw=reducedMotion?25:25+elapsed*45;
   SoftAcornDisc(new Rect(x-155,100-12*wave,310,285),new Color(1,.79f,.33f,.42f+.04f*wave));
   float width=Mathf.Lerp(170,195,wave)*(1+.06f*Mathf.Sin(yaw*Mathf.Deg2Rad));
   var shadow=new Rect(x-width/2+5*Mathf.Sin(yaw*Mathf.Deg2Rad),371,width,27+7*wave);
   Rotate(shadow,6*Mathf.Sin(yaw*Mathf.Deg2Rad),()=>SoftAcornDisc(shadow,new Color(.29f,.23f,.32f,Mathf.Lerp(.38f,.24f,wave))));
   DrawAcorn3D(new Rect(x-130,126-12*wave,260,260),yaw,reducedMotion?0:Mathf.Lerp(8,-8,wave));
  }
  void DisposeAcornPresentation(){acornPresentation?.Dispose();acornPresentation=null;if(acornSoftDisc)Destroy(acornSoftDisc);}
 }
}
