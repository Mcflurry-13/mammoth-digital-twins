using UnityEngine;
namespace Mammoth {
 public partial class MammothGameFlow {
  AudioSource musicSource, actionSource, countdownSource;
  AudioClip jumpSound, acornSound, countdownSound;
  int countdownAudioBeat = -1;
  void InitializeGameAudio() {
   musicSource=gameObject.AddComponent<AudioSource>(); musicSource.playOnAwake=false;
   musicSource.spatialBlend=0; musicSource.loop=true; musicSource.volume=.25f;
   musicSource.clip=Resources.Load<AudioClip>("Audio/BGM");
   actionSource=gameObject.AddComponent<AudioSource>(); actionSource.playOnAwake=false; actionSource.spatialBlend=0; actionSource.volume=.8f;
   jumpSound=Resources.Load<AudioClip>("Audio/Jump"); acornSound=Resources.Load<AudioClip>("Audio/Acorn");
   countdownSource=gameObject.AddComponent<AudioSource>(); countdownSource.playOnAwake=false;
   countdownSource.spatialBlend=0; countdownSource.volume=.7f;
   countdownSound=Resources.Load<AudioClip>("Audio/CountdownTick");
   if(controller){controller.OnJumped+=PlayJumpSound;controller.OnCollected+=PlayAcornSound;}
   if(musicSource.clip)musicSource.Play();
  }
  void PlayJumpSound(){if(actionSource&&jumpSound)actionSource.PlayOneShot(jumpSound);}
  void PlayAcornSound(MammothReward reward){if(actionSource&&acornSound)actionSource.PlayOneShot(acornSound);}
  void StartCountdownAudio(){
   countdownAudioBeat=-1;
   if(countdownSource)countdownSource.Stop();
   UpdateCountdownAudio();
  }
  void UpdateCountdownAudio(){
   if(State!=MammothFlowState.Countdown){
    if(countdownSource && countdownSource.isPlaying)countdownSource.Stop();
    return;
   }
   // The same unscaled clock as the displayed 3 / 2 / 1. Never replay skipped beats.
   int beat=Mathf.FloorToInt(Time.unscaledTime-countdownStart);
   if(beat<0 || beat>2 || beat==countdownAudioBeat)return;
   countdownAudioBeat=beat;
   if(countdownSource && countdownSound)countdownSource.PlayOneShot(countdownSound);
  }
  void UpdateGameAudio(){
   UpdateCountdownAudio();
   if(!musicSource)return;
   float target=State==MammothFlowState.Paused?.07f:State==MammothFlowState.Playing?.30f:.18f;
   musicSource.volume=Mathf.MoveTowards(musicSource.volume,target,Time.unscaledDeltaTime*.3f);
  }
  void DisposeGameAudio(){if(controller){controller.OnJumped-=PlayJumpSound;controller.OnCollected-=PlayAcornSound;}}
 }
}
