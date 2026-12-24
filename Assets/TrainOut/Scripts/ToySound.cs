using UnityEngine;

namespace TrainOut
{
    // Names also identify the imported clips in Resources/TrainOut/Audio.
    internal enum Cue
    {
        Click, Chuff, Wheel, Stretch, Pop, Bump, Exit, Roll, Ice, Rock, Door, Key, Win, Lose,
        Tunnel, Layer, Blocked, Heart, Button, Switch, Tick, Cable, Rebound, Link
    }

    internal sealed class ToySound
    {
        const string Folder="TrainOut/Audio/";
        const string SoundKey="TrainOut.Sound", HapticKey="TrainOut.Haptics", MusicKey="TrainOut.Music";
        readonly AudioClip[] clips=new AudioClip[System.Enum.GetValues(typeof(Cue)).Length];
        readonly float[] next;
        readonly AudioSource[] voices=new AudioSource[12];
        readonly AudioSource music,menu;
        readonly GameObject root;
        float time,lastExit=-10,lastPulse=-1,duck;
        bool paused,musicPlaying;
        int streak,voice;
        public bool Audible { get; private set; }
        public bool Haptics { get; private set; }
        public bool Music { get; private set; }

        public ToySound(Transform parent)
        {
            root=new GameObject("Toy sounds"){hideFlags=HideFlags.DontSave};
            root.transform.SetParent(parent,false);
            if(!Object.FindAnyObjectByType<AudioListener>()) root.AddComponent<AudioListener>();
            next=new float[clips.Length];
            for(int i=0;i<clips.Length;i++)
                clips[i]=Resources.Load<AudioClip>(Folder+(Cue)i);
            for(int i=0;i<voices.Length;i++) voices[i]=Source();
            menu=Source();
            music=Source();
            music.loop=true;
            music.volume=0;
            music.clip=Resources.Load<AudioClip>(Folder+"MiniatureRailway");
            Audible=PlayerPrefs.GetInt(SoundKey,1)!=0;
            Haptics=PlayerPrefs.GetInt(HapticKey,1)!=0;
            // Respect players who muted the game before music was added.
            Music=PlayerPrefs.GetInt(MusicKey,Audible ? 1 : 0)!=0;
        }

        AudioSource Source()
        {
            var source=root.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            return source;
        }
        public void Dispose()
        {
            root.SetActive(false);
            ToyKit.Release(root);
        }
        public void Reset()
        {
            foreach(var v in voices) v.Stop();
            System.Array.Clear(next,0,next.Length);
            lastExit=-10;
            time=duck=streak=0;
            lastPulse=-1;
            paused=false;
        }

        // Keep the music playhead across levels. Attenuate under important
        // one-shots, with a faster attack than release.
        public void Tick(float dt)
        {
            if(!paused) time+=dt;
            duck=Mathf.Max(0,duck-dt);
            if(Music && !musicPlaying && music.clip)
            {
                music.Play();
                musicPlaying=true;
            }
            if(!musicPlaying) return;
            float target=!Music ? 0 : paused ? .095f : duck>0 ? .065f : .18f;
            music.volume=Mathf.MoveTowards(music.volume,target,dt*(target<music.volume ? 1.45f : .36f));
            if(!Music && music.volume==0)
            {
                music.Stop();
                musicPlaying=false;
            }
        }
        public void Pause(bool pause)
        {
            paused=pause;
            foreach(var v in voices)
                if(pause) v.Pause(); else v.UnPause();
            Play(Cue.Button);
        }
        public void ToggleMusic()
        {
            Music=!Music;
            PlayerPrefs.SetInt(MusicKey,Music ? 1 : 0);
            PlayerPrefs.Save();
            Play(Cue.Switch);
        }
        public void Toggle(bool audio)
        {
            if(audio)
            {
                Audible=!Audible;
                if(!Audible)
                {
                    foreach(var v in voices) v.Stop();
                    menu.Stop();
                }
                PlayerPrefs.SetInt(SoundKey,Audible?1:0);
                if(!PlayerPrefs.HasKey(MusicKey)) PlayerPrefs.SetInt(MusicKey,Music?1:0);
            }
            else
            {
                Haptics=!Haptics;
                PlayerPrefs.SetInt(HapticKey,Haptics?1:0);
                if(Haptics) Pulse(false);
            }
            PlayerPrefs.Save();
            Play(Cue.Switch);
        }

        static float Gain(Cue cue)=>cue switch
        {
            Cue.Wheel=>.104f, Cue.Tick=>.104f, Cue.Chuff=>.134f, Cue.Link=>.25f,
            Cue.Stretch=>.072f, Cue.Tunnel=>.073f, Cue.Rebound=>.075f,
            Cue.Pop=>.24f, Cue.Roll=>.17f, Cue.Exit=>.18f, Cue.Click=>.26f,
            Cue.Bump=>.51f, Cue.Cable=>.36f, Cue.Heart=>.26f, Cue.Blocked=>.24f,
            Cue.Ice=>.23f, Cue.Rock=>.47f, Cue.Key=>.35f, Cue.Door=>.25f,
            Cue.Layer=>.36f, Cue.Win=>.41f, Cue.Lose=>.35f,
            Cue.Button=>.26f, Cue.Switch=>.28f, _=>.25f
        };

        static readonly int[] notes={0,2,4,7,9,12};
        public void Play(Cue cue,Paint color=Paint.Sky,float speed=1)
        {
            bool ui=cue==Cue.Button || cue==Cue.Switch;
            int id=(int)cue;
            if(!ui && time<next[id]) return;
            next[id]=time+(cue switch
            {
                Cue.Wheel=>.112f, Cue.Chuff=>.14f, Cue.Roll or Cue.Tunnel=>.18f,
                Cue.Pop or Cue.Stretch or Cue.Heart=>.12f, Cue.Blocked=>.20f,
                Cue.Exit=>.095f, _=>.05f
            });
            float pitch=speed;
            if(cue==Cue.Exit)
            {
                streak=time-lastExit<1.55f ? Mathf.Min(streak+1,notes.Length-1) : 0;
                lastExit=time;
                pitch=Mathf.Pow(2,notes[streak]/12f);
                Pulse(false);
            }
            if(cue==Cue.Bump || cue==Cue.Cable)
            {
                lastExit=-10;
                Pulse(true);
            }
            if(!Audible || !clips[id]) return;
            if(cue==Cue.Win || cue==Cue.Lose) duck=1.48f;
            else if(cue==Cue.Bump || cue==Cue.Cable || cue==Cue.Ice || cue==Cue.Rock || cue==Cue.Key)
                duck=Mathf.Max(duck,.4f);
            if(cue==Cue.Chuff || cue==Cue.Wheel || cue==Cue.Click || cue==Cue.Pop)
                pitch*=.94f+.014f*(int)color;

            var v=ui ? menu : voices[voice++%voices.Length];
            v.clip=clips[id];
            v.pitch=pitch;
            // The bell gets brighter in a chain, so taper its level.
            v.volume=Gain(cue)*(cue==Cue.Exit ? 1-.075f*streak : 1);
            v.Play();
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void TrainOutImpact(int strong);
#endif
        void Pulse(bool strong)
        {
            if(!Haptics || (!strong && time-lastPulse<.1f)) return;
            lastPulse=time;
#if UNITY_IOS && !UNITY_EDITOR
            TrainOutImpact(strong?1:0);
#elif UNITY_ANDROID && !UNITY_EDITOR
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            if(activity==null) return;
            activity.Call("runOnUiThread",new AndroidJavaRunnable(()=>{
                using var current=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var a=current.GetStatic<AndroidJavaObject>("currentActivity");
                if(a==null) return;
                using var window=a.Call<AndroidJavaObject>("getWindow");
                using var view=window.Call<AndroidJavaObject>("getDecorView");
                // Android HapticFeedbackConstants: LONG_PRESS and CLOCK_TICK.
                view.Call<bool>("performHapticFeedback",strong?0:4);
            }));
#endif
        }
    }
}
