using System;
using System.Collections.Generic;
using UnityEngine;
namespace PcFixLab
{
    public enum SoundCue { Click, Success, Error }
    // Componente reutilizable: genera audio original y conserva preferencias de volumen.
    public sealed class WorkshopAudio : MonoBehaviour
    {
        AudioSource effects, music;
        readonly List<AudioClip> clips=new List<AudioClip>();
        public float MusicVolume {get;private set;}
        public float EffectsVolume {get;private set;}
        public void Initialize()
        {
            foreach(var clip in clips)if(clip!=null)Destroy(clip);clips.Clear();
            var sources=GetComponents<AudioSource>();
            effects=sources.Length>0?sources[0]:gameObject.AddComponent<AudioSource>();
            music=sources.Length>1?sources[1]:gameObject.AddComponent<AudioSource>();
            effects.Stop();music.Stop();effects.playOnAwake=false;music.playOnAwake=false;
            clips.Add(Tone(620,.045f));clips.Add(Tone(880,.18f));clips.Add(Tone(190,.10f));
            clips.Add(Ambient());music.clip=clips[3];music.loop=true;music.spatialBlend=0;
            SetVolumes(PlayerPrefs.GetFloat("UIPC_MUSIC",.20f),PlayerPrefs.GetFloat("UIPC_SFX",.65f),false);music.Play();
        }
        public void SetVolumes(float ambient,float sfx,bool persist=true)
        {MusicVolume=Mathf.Clamp01(ambient);EffectsVolume=Mathf.Clamp01(sfx);if(persist)try{PlayerPrefs.SetFloat("UIPC_MUSIC",MusicVolume);PlayerPrefs.SetFloat("UIPC_SFX",EffectsVolume);}catch(PlayerPrefsException){Debug.LogWarning("U-iPC: volumen temporal; el perfil de Windows impidió guardar preferencias.");}}
        public void SetMuted(bool muted)
        {if(music!=null)music.volume=muted?0:MusicVolume*.35f;if(effects!=null)effects.volume=muted?0:EffectsVolume*.24f;}
        public void Play(SoundCue cue){if(effects!=null&&clips.Count>=3)effects.PlayOneShot(clips[(int)cue]);}
        static AudioClip Tone(float hz,float seconds)
        {int n=(int)(22050*seconds);var data=new float[n];for(int i=0;i<n;i++)data[i]=Mathf.Sin(i*hz*2*Mathf.PI/22050)*Mathf.Sin(Mathf.PI*i/n)*.35f;var clip=AudioClip.Create("U-iPC SFX original",n,1,22050,false);clip.SetData(data,0);return clip;}
        static AudioClip Ambient()
        {
            // Motivo de ocho compases, sin muestras ni grabaciones de terceros.
            const int rate=22050,seconds=16;var data=new float[rate*seconds];
            float[] roots={130.8128f,110,87.3071f,97.9989f};int[] melody={0,7,12,7,4,7,12,16};
            for(int i=0;i<data.Length;i++)
            {float t=(float)i/rate;int chord=(int)(t/4)%4;float root=roots[chord];float phase=t%4;
             float envelope=Mathf.Sin(Mathf.PI*phase/4);float pad=(Mathf.Sin(2*Mathf.PI*root*t)+.45f*Mathf.Sin(2*Mathf.PI*root*1.5f*t))*.10f*envelope;
             float beat=t%.5f;float hz=root*2*Mathf.Pow(2,melody[(int)(t*2)%8]/12f);float note=Mathf.Sin(2*Mathf.PI*hz*t)*Mathf.Exp(-beat*13)*.055f;
             float edge=Mathf.Min(1,Mathf.Min(t,seconds-t)*8);data[i]=(pad+note)*edge;}
            var clip=AudioClip.Create("Banco de trabajo - composición original U-iPC",data.Length,1,rate,false);clip.SetData(data,0);return clip;
        }
        void OnDestroy(){foreach(var clip in clips)if(clip!=null)Destroy(clip);}
    }
}
