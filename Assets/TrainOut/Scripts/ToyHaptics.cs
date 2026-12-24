using UnityEngine;

namespace TrainOut
{
    // Higher priority events replace smaller, simultaneous clicks.
    internal enum Haptic
    {
        None, Soft, Light, Medium, Rigid, Heavy, Layers, Ice, LockHit, Life, Win, Fail
    }

    internal sealed class ToyHaptics
    {
        Haptic pending,sequence;
        int beat;
        float cooldown;

        public void Request(Haptic effect)
        {
            if(effect>pending && effect>=sequence) pending=effect;
        }

        public void Cancel()
        {
            pending=sequence=Haptic.None;
            cooldown=0;
        }

        // Flush once after all trains and panels have advanced. A pattern owns
        // its remaining beats, so secondary animations cannot retrigger it.
        public void Tick(float dt)
        {
            cooldown-=dt;
            if(cooldown>0) return;
            if(pending!=Haptic.None)
            {
                sequence=pending;
                pending=Haptic.None;
                beat=0;
            }
            if(sequence==Haptic.None) return;
            Haptic impact=sequence switch
            {
                Haptic.Layers=>beat==0 ? Haptic.Light : Haptic.Rigid,
                Haptic.Ice=>beat==0 ? Haptic.Medium : Haptic.Light,
                Haptic.LockHit=>beat==0 ? Haptic.Rigid : Haptic.Light,
                Haptic.Life=>beat==0 ? Haptic.Medium : Haptic.Soft,
                Haptic.Win=>beat==0 ? Haptic.Light : beat==1 ? Haptic.Medium : Haptic.Heavy,
                Haptic.Fail=>beat==0 ? Haptic.Heavy : Haptic.Soft,
                _=>sequence
            };
            Emit(impact);
            cooldown=sequence switch
            {
                Haptic.Win=>.13f, Haptic.Fail=>.17f, Haptic.Life=>.14f, _=>.10f
            };
            if(++beat>=(sequence==Haptic.Win ? 3 : sequence>=Haptic.Layers ? 2 : 1))
                sequence=Haptic.None;
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void TrainOutImpact(int style);
#endif
        static void Emit(Haptic impact)
        {
#if UNITY_IOS && !UNITY_EDITOR
            TrainOutImpact(impact switch
            {
                Haptic.Soft=>3, Haptic.Light=>0, Haptic.Medium=>1, Haptic.Rigid=>4, _=>2
            });
#elif UNITY_ANDROID && !UNITY_EDITOR
            // Android HapticFeedbackConstants. Use the view's system feedback
            // policy without requesting vibration permissions.
            int style=impact switch
            {
                Haptic.Heavy=>0, // LONG_PRESS
                Haptic.Rigid=>1, // VIRTUAL_KEY
                Haptic.Medium=>3, // KEYBOARD_TAP
                _=>4 // CLOCK_TICK
            };
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            if(activity==null) return;
            activity.Call("runOnUiThread",new AndroidJavaRunnable(()=>{
                using var current=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var a=current.GetStatic<AndroidJavaObject>("currentActivity");
                if(a==null) return;
                using var window=a.Call<AndroidJavaObject>("getWindow");
                using var view=window?.Call<AndroidJavaObject>("getDecorView");
                view?.Call<bool>("performHapticFeedback",style);
            }));
#endif
        }
    }
}
