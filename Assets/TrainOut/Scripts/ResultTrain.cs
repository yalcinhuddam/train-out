using UnityEngine;

namespace TrainOut
{
    public sealed partial class TrainGame
    {
        Camera portrait;
        MeshRenderer model;
        Transform resultTrack, approach;
        const float StopTime=.93f, FirstPuff=StopTime+.14f;
        // Match the whistle attacks in real time even with the slower panel clock.
        const float PuffGap=.15f*AnimationSpeed, PuffLife=.42f, PaperLife=2.45f;
        float arrivalTime;
        readonly Transform[] steam=new Transform[6];

        void StartPanel(bool won)
        {
            panelTime=0;
            ResetButtons();
            arrivalTime=0;
            // The model advances along the track's local X axis.
            resultTrack=kit.Node("Result track");
            resultTrack.position=Vector3.right*300;
            float length=won ? 1.79f : 2.02f;
            for(int side=-1;side<=1;side+=2)
            {
                var rail=kit.Draw(resultTrack,kit["Rail"]).transform;
                rail.localScale=new Vector3(length,1,1);
                rail.localPosition=Vector3.forward*(side*.19f);
            }
            for(int j=-3;j<=3;j++)
                kit.Draw(resultTrack,kit["Sleeper"]).transform.localPosition=Vector3.right*(j*(length-.24f)/6);
            if(won)
            {
                // A short extension supports the rear axle during the entrance.
                // Anchor its right end so the final display track never moves.
                approach=kit.Node("Approach",resultTrack);
                approach.localPosition=Vector3.left*(length*.5f);
                for(int side=-1;side<=1;side+=2)
                    kit.Draw(approach,kit["Rail"]).transform.localPosition=new Vector3(-.5f,0,side*.19f);
                for(int j=0;j<4;j++)
                    kit.Draw(approach,kit["Sleeper"]).transform.localPosition=Vector3.left*((j+.5f)*.25f);
            }
            model=kit.Draw(resultTrack,kit["Engine"]);
            kit.Tint(model,won ? new Color32(0,177,235,255) : new Color32(255,156,14,255));
            var puff=RockKit.Round(kit,"Steam",3,0,0);
            for(int i=0;i<steam.Length;i++)
            {
                var cloud=kit.Draw(resultTrack,puff);
                kit.Tint(cloud,new Color32(245,249,255,255));
                steam[i]=cloud.transform;
            }

            portrait=kit.Node("Result portrait").gameObject.AddComponent<Camera>();
            portrait.enabled=false;
            portrait.orthographic=true;
            portrait.orthographicSize=.81f;
            portrait.farClipPlane=8;
            portrait.allowHDR=false;
            portrait.clearFlags=CameraClearFlags.SolidColor;
            portrait.backgroundColor=Color.clear;
            portrait.targetTexture=kit.Own(new RenderTexture(648,432,24){antiAliasing=4});
            portrait.aspect=1.5f;
            portrait.transform.rotation=Quaternion.Euler(won ? 20 : 15,0,0);
            portrait.transform.position=resultTrack.position+Vector3.up*.615f-portrait.transform.forward*4;
            AnimatePanel(0);
        }

        void AnimatePanel(float dt)
        {
            panelTime+=dt;
            if(home || confirm) return;
            if(State==Mode.Won)
            {
                // The panel spring can restart on dismissing Play Again.
                // The arrival and its two sounds run only once per victory.
                float previous=arrivalTime;
                arrivalTime+=Mathf.Min(dt,.1f);
                if(previous>=FirstPuff+PuffGap+PuffLife && portrait.targetTexture.IsCreated()) return;
                VictoryArrival(previous,arrivalTime);
            }
            else
            {
                if(panelTime>2.2f && dt>0) return;
                FailureBrake(panelTime);
            }
            portrait.Render();
        }

        // Land before the next whistle, then linger a little longer on the second hop.
        static float WhistleLift(int burst,float age)
        {
            float phase=Mathf.Clamp01(age/(burst==0 ? PuffGap*.92f : PuffGap*1.4f));
            return (burst==0 ? .055f : .068f)*4*phase*(1-phase);
        }

        void VictoryArrival(float previous,float t)
        {
            const float start=-1.94f;
            float progress=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.07f,StopTime,t));
            float x=start*(1-progress);
            resultTrack.localRotation=Quaternion.Euler(0,24,0);
            float extension=Mathf.SmoothStep(0,1,(-x-.4f)/.62f);
            approach.localScale=new Vector3(extension,1,1);
            approach.gameObject.SetActive(extension>0);
            var onRails=new Vector3(x,.198f,0);
            float lift=0;
            var rock=Playfield.BodyRock(t,2.08f*progress*(1-progress));
            kit.Roll(model,(x-start)*100,rock);

            var mouth=onRails+ToyKit.SteamOutlet(false,rock);
            for(int burst=0;burst<2;burst++)
            {
                float at=FirstPuff+burst*PuffGap;
                if(previous<at && t>=at)
                {
                    sound.Play(Cue.VictoryWhistle,speed:burst==0 ? 1.10f : 1.17f);
                    sound.Feel(Haptic.Light);
                }
                float age=t-at;
                lift+=WhistleLift(burst,age);
                for(int j=0;j<3;j++)
                {
                    var cloud=steam[burst*3+j];
                    // A cloud leaves at the chimney's height and floats independently of the landing.
                    float delay=.019f*j;
                    float f=Mathf.Clamp01((age-delay)/(PuffLife-delay));
                    float rise=1-(1-f)*(1-f)*(1-f);
                    float height=Mathf.Lerp(WhistleLift(burst,delay),.258f-.048f*j,rise);
                    float size=(.134f-.026f*j)*Mathf.SmoothStep(0,1,f/.16f)*
                               (1-Mathf.SmoothStep(0,1,(f-.44f)/.56f));
                    float spread=(j==0 ? 0 : j==1 ? -.135f : .104f)*rise;
                    // Give each cloud its own arc inside the portrait's top edge.
                    float drift=(burst==0 ? -.35f : .115f)*f;
                    cloud.localPosition=mouth+new Vector3(drift+spread,height,0);
                    cloud.localScale=new Vector3(1.16f,1,1)*size;
                }
            }
            model.transform.localPosition=onRails+Vector3.up*lift;
        }

        void FailureBrake(float t)
        {
            float brake=1-Mathf.Pow(1-Mathf.Clamp01(t/.68f),3);
            resultTrack.localRotation=Quaternion.Euler(0,10,0);
            model.transform.localPosition=new Vector3(-.22f*(1-brake),.198f,0);
            model.transform.localRotation=Quaternion.Euler(0,0,-3.5f*Mathf.Sin(brake*Mathf.PI));
            var rock=Playfield.BodyRock(t*.65f,.35f*Mathf.Sin(brake*Mathf.PI));
            kit.Roll(model,22*brake,rock);
            var outlet=model.transform.localPosition+model.transform.localRotation*ToyKit.SteamOutlet(false,rock);
            for(int i=0;i<steam.Length;i++)
            {
                float f=Mathf.Repeat(t*.78f+(float)i/steam.Length,1);
                float size=.116f*Mathf.Sin(Mathf.PI*f)*Mathf.Clamp01(2.1f-t);
                steam[i].localScale=new Vector3(1.12f,1,1)*size;
                float spread=(i%2==0 ? 1 : -1)*.054f*Mathf.Sin(Mathf.PI*f);
                steam[i].localPosition=outlet+new Vector3(.48f*f*f+spread,.23f*f,0);
            }
        }
    }
}
