using UnityEngine;

namespace TrainOut
{
    public sealed partial class TrainGame
    {
        Camera portrait;
        MeshRenderer model;
        Transform resultTrack;
        readonly Transform[] steam=new Transform[3];

        void StartPanel(bool won)
        {
            panelTime=0;
            ResetButtons();
            // The track and engine share one local +X axis, even during the
            // turn into the victory pose. Only the wheels travel along it.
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
            if(home || confirm || State==Mode.Lost && panelTime>2.2f && dt>0) return;
            bool win=State==Mode.Won;
            float t=panelTime;
            float brake=1-Mathf.Pow(1-Mathf.Clamp01(t/.68f),3);
            float x=win ? -.24f*(1-brake)+.024f*Mathf.Sin(t*4) : -.22f*(1-brake);
            resultTrack.localRotation=Quaternion.Euler(0,win ? 34-10*brake : 10,0);
            model.transform.localPosition=new Vector3(x,.198f,0);
            model.transform.localRotation=Quaternion.Euler(0,0,win ? 0 : -3.5f*Mathf.Sin(brake*Mathf.PI));
            kit.Roll(model,win ? 120*t : 22*brake);
            for(int i=0;i<steam.Length;i++)
            {
                float f=Mathf.Repeat(t*.78f+i/3f,1);
                float size=.116f*Mathf.Sin(Mathf.PI*f)*(win ? 1 : Mathf.Clamp01(2.1f-t));
                steam[i].localScale=new Vector3(1.12f,1,1)*size;
                steam[i].localPosition=new Vector3(x+.27f+(win ? -.27f : .48f)*f*f,1.052f+(win ? .36f : .23f)*f,0);
            }
            portrait.Render();
        }
    }
}
