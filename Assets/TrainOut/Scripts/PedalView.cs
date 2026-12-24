using UnityEngine;

namespace TrainOut
{
    public sealed partial class Playfield
    {
        sealed class PedalParts
        {
            public Transform Root,Hinge,Spring,Rays;
            public MeshRenderer Rim,Light;
            public float Hint,Arrival;
            public bool Closed;
        }
        readonly System.Collections.Generic.Dictionary<TriggerPedal,PedalParts> switches=new();

        void MakePedal(TriggerPedal trigger)
        {
            var root=kit.Node("Track pedal",Paths[trigger.Driver.Track]);
            var pedal=switches[trigger]=new PedalParts{Root=root};
            bool deck=trigger.Driver==board.Ferry?.Crossing;
            root.position=At(trigger.Centre+Vector2.up*(deck ? -18 : 14),deck ? 110 : 24);
            root.rotation=Quaternion.Euler(9,0,0);
            var blue=Palette[(int)trigger.Receiver.Paint];
            var basePlate=new ToyMould();
            basePlate.Panel(0,0,1.22f,.257f,-.021f,.072f,.021f,new Color32(44,43,52,0),wall:.045f);
            kit.Draw(root,basePlate.Build(kit,"Pedal seat"));
            var socket=Trains[trigger.Receiver].ReelJack=kit.Node("Pedal jack",root);
            socket.position=At(trigger.Receiver.Outlet,deck ? 107 : 14);
            socket.rotation=BoardPlane;
            var sleeve=new ToyMould();
            sleeve.Panel(0,-.30f,.145f,.47f,.012f,.048f,.023f,new Color32(0,64,162,0),wall:.04f);
            sleeve.Panel(0,-.127f,.208f,.325f,.06f,.097f,.056f,blue,true,.06f);
            kit.Draw(socket,sleeve.Build(kit,"Blue socket"));

            var hinge=pedal.Hinge=kit.Node("Pivot",root);
            hinge.localPosition=Vector3.right*(TriggerPedal.Hinge*.01f);
            var tread=new ToyMould();
            tread.Panel(.575f,0,1.238f,.391f,.096f,.119f,.045f,blue,true,.091f);
            for(int i=0;i<3;i++)
                tread.Panel(.86f+i*.102f,0,.062f,.245f,.128f,.031f,.021f,
                    (Color)blue*.74f,true,.012f);
            kit.Draw(hinge,tread.Build(kit,"Ribbed tread"));

            var axle=new ToyMould();
            axle.Panel(0,0,.206f,.206f,.168f,.103f,.02f,blue,true,.311f);
            axle.Panel(0,0,.241f,.241f,.217f,.12f,.026f,Steel,true,.041f);
            axle.Panel(0,0,.131f,.131f,.247f,.065f,.018f,Steel,true,.02f);
            kit.Draw(hinge,axle.Build(kit,"Hinge pin")).transform.localRotation=Quaternion.Euler(-90,0,0);
            var coil=new ToyMould();
            coil.Spring(.107f,.098f,.03f,4,new Color32(147,141,138,0));
            pedal.Spring=kit.Draw(root,coil.Build(kit,"Compression spring")).transform;
            pedal.Spring.localPosition=new Vector3(.355f,-.026f,0);
            hinge.localRotation=Quaternion.Euler(0,0,22);

            var light=kit.Own(new Material(Resources.Load<Shader>("TrainOut/PedalGlow")));
            MeshRenderer Glow(string name,Vector2 extent)
            {
                var mesh=kit.NewMesh(name);
                float x=extent.x+.29f,z=extent.y+.29f;
                mesh.vertices=new[]{new Vector3(-x,0,-z),new Vector3(-x,0,z),new Vector3(x,0,z),new Vector3(x,0,-z)};
                mesh.SetUVs(0,new[]{new Vector4(-x,-z,extent.x,extent.y),new Vector4(-x,z,extent.x,extent.y),
                    new Vector4(x,z,extent.x,extent.y),new Vector4(x,-z,extent.x,extent.y)});
                mesh.triangles=new[]{0,1,2,0,2,3};
                var glow=kit.Draw(root,mesh);
                glow.sharedMaterial=light;
                glow.enabled=false;
                return glow;
            }
            pedal.Rim=Glow("Contact light",new Vector2(.555f,.069f));
            pedal.Rim.transform.localPosition=new Vector3(.017f,.108f,0);
            pedal.Light=Glow("Cable signal",Vector2.zero);
            pedal.Light.transform.rotation=BoardPlane;
            var marks=new ToyMould();
            for(int i=-1;i<=1;i++)
            {
                float a=.59f*i+.34f;
                var dir=new Vector2(Mathf.Sin(a),Mathf.Cos(a));
                marks.Tube(new[]{dir*.083f,dir*(i==0 ? .32f : .255f)},.037f,new Color32(255,184,12,0));
            }
            pedal.Rays=kit.Draw(root,marks.Build(kit,"Click rays")).transform;
            pedal.Rays.rotation=BoardPlane;
            pedal.Rays.gameObject.SetActive(false);
        }

        internal void PointToPedal(TriggerPedal trigger)=>switches[trigger].Hint=.34f;

        internal void StowPedal(TriggerPedal trigger,float reel)
        {
            var pedal=switches[trigger];
            float scale=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.94f,reel));
            pedal.Root.localScale=Vector3.one*scale;
            if(scale==0) pedal.Root.gameObject.SetActive(false);
        }

        internal void TickPedal(float dt)
        {
            foreach(var entry in switches) TickSwitch(entry.Key,entry.Value,dt);
        }

        void TickSwitch(TriggerPedal trigger,PedalParts pedal,float dt)
        {
            if(!pedal.Root.gameObject.activeSelf) return;
            float press=trigger.Press,t=trigger.Signal;
            float angle=22*(1-press);
            pedal.Hinge.localRotation=Quaternion.Euler(0,0,angle);
            pedal.Spring.localScale=new Vector3(1,Mathf.Max(.015f,Mathf.Tan(angle*Mathf.Deg2Rad)/.404f),1);
            if(!pedal.Closed && press>=1)
            {
                pedal.Closed=true;
                kit.Sound?.Play(Cue.Click,trigger.Receiver.Paint);
                kit.Sound?.Feel(Haptic.Rigid);
            }

            pedal.Hint=Mathf.Max(0,pedal.Hint-dt);
            float pop=pedal.Hint>0 ? Mathf.Sin(Mathf.PI*pedal.Hint/.34f) :
                Mathf.Sin(Mathf.PI*Mathf.Clamp01(t*1.85f));
            pedal.Rays.gameObject.SetActive(pop>.01f);
            if(pop>.01f)
            {
                pedal.Rays.position=At(trigger.Centre+new Vector2(65,(trigger.Driver==board.Ferry?.Crossing ? -49 : -17)-35*(1-press)),94);
                pedal.Rays.localScale=Vector3.one*Mathf.Sqrt(pop);
            }
            pedal.Rim.enabled=press>=1;
            if(pedal.Rim.enabled) kit.Effect(pedal.Rim,"_Energy",Mathf.Lerp(.95f,.22f,t));
            var receiver=Trains[trigger.Receiver];
            if(trigger.Powered) pedal.Arrival+=dt;
            float energy=1-Mathf.SmoothStep(0,1,pedal.Arrival/.16f);
            pedal.Light.enabled=pedal.Closed && energy>0;
            if(trigger.Powered && pedal.Arrival<=.16f+dt)
                kit.Tint(receiver.Paint,Color.Lerp(receiver.Color,new Color(.21f,.94f,1),energy));
            if(!pedal.Light.enabled) return;
            pedal.Light.transform.position=At(receiver.Cord.SignalPoint(t),104);
            pedal.Light.transform.localScale=Vector3.one*(1.38f+.96f*(1-energy));
            kit.Effect(pedal.Light,"_Energy",energy);
            if(!trigger.Powered) kit.Effect(receiver.Cord.Renderer,"_Sweep",1-t);
        }
    }
}
