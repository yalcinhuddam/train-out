using UnityEngine;

namespace TrainOut
{
    // One independent key and padlock per colour. The tip is the key's pivot,
    // so the inserted end stays in the keyhole while the bow turns.
    sealed class KeyGate
    {
        enum Phase { Ready, Parking, Waiting, Flying, Turning, Open }
        Phase phase;
        public readonly Track Source,Target;
        public readonly Transform Lock;
        readonly Transform key,shadow,body,shackle;
        readonly Quaternion plane;
        readonly Vector2 home,socket;
        Vector2 start,end,bow;
        float elapsed,duration,heading;
        const float RestAngle=37,Depth=185,Insert=.105f,Turn=.26f,Release=.29f;
        const float CentreToTip=.68f;
        public bool Busy=>phase==Phase.Parking || phase==Phase.Flying || phase==Phase.Turning;
        public bool Latched=>phase!=Phase.Open;
        public bool Unlocking=>phase!=Phase.Ready && Latched;
        float shake;
        const float ShakeDuration=.23f;
        public void Impact()=>shake=ShakeDuration;

        static (Color32 dark,Color32 light) Enamel(int id)
        {
            switch(id)
            {
                case 1:return (new Color32(11,77,216,0),new Color32(92,162,255,0));
                case 2:return (new Color32(222,22,109,0),new Color32(255,125,186,0));
                case 3:return (new Color32(9,157,77,0),new Color32(102,234,150,0));
                case 4:return (new Color32(129,38,210,0),new Color32(191,136,255,0));
                default:throw new System.ArgumentOutOfRangeException(nameof(id));
            }
        }

        public KeyGate(ToyKit kit,Track source,Track target,Vector2 home,Vector2 socket,Quaternion plane)
        {
            Source=source; Target=target;
            this.home=home; this.socket=socket; this.plane=plane;
            var (dark,light)=Enamel(source.Key);
            Color ink=(Color)dark*.28f;
            var metal=new ToyMould();
            var ring=new Vector2[36];
            for(int i=0;i<ring.Length;i++)
            {
                float a=2*Mathf.PI*i/ring.Length;
                ring[i]=new Vector2(-1.02f+.247f*Mathf.Cos(a),.247f*Mathf.Sin(a));
            }
            metal.Tube(ring,.104f,light,true);
            metal.Tube(new[]{new Vector2(-.74f,0),new Vector2(-.085f,0)},.091f,dark);
            metal.Tube(new[]{new Vector2(-.41f,0),new Vector2(-.41f,-.20f)},.079f,dark);
            metal.Tube(new[]{new Vector2(-.185f,0),new Vector2(-.185f,-.27f)},.081f,dark);
            key=kit.Draw(null,metal.Build(kit,"Key "+source.Key)).transform;
            Pose(Playfield.At(home,Depth),RestAngle,0,1);
            var shade=new Shadows();
            shade.Patch(-.93f,-.10f,.99f,.90f,.34f,0,-.14f);
            shade.Patch(-.31f,-.16f,1.04f,.54f,.4f,.22f,-.14f);
            shadow=shade.Build(kit,key).transform;

            Lock=kit.Node("Padlock "+source.Key);
            Lock.position=Playfield.At(socket,Depth);
            Lock.rotation=plane;
            var shell=new ToyMould();
            shell.Panel(0,0,.885f,.724f,.155f,.16f,.138f,dark);
            shell.Panel(0,-.018f,.489f,.489f,.172f,.242f,.04f,ink);
            shell.Panel(0,0,.465f,.465f,.222f,.23f,.049f,light);
            shell.Panel(0,.042f,.155f,.155f,.237f,.077f,.012f,ink);
            shell.Panel(0,-.06f,.097f,.15f,.236f,.026f,.012f,ink);
            body=kit.Draw(Lock,shell.Build(kit,"Lock body")).transform;
            var arch=new Vector2[23];
            // The hinge leg stays seated in the body even at full extension.
            arch[0]=new Vector2(0,-.38f);
            for(int j=0;j<=20;j++)
            {
                float a=Mathf.PI*j/20;
                arch[j+1]=new Vector2(.236f*(1-Mathf.Cos(a)),.087f+.236f*Mathf.Sin(a));
            }
            arch[22]=new Vector2(.472f,-.11f);
            var hook=new ToyMould();
            hook.Tube(arch,.092f,light);
            shackle=kit.Draw(body,hook.Build(kit,"Shackle")).transform;
            Lift(0);
            var contact=new Shadows();
            contact.Patch(.025f,-.351f,1.36f,.44f,.37f,.36f,-.09f);
            contact.Patch(0,-.343f,.94f,.19f,.42f,.55f,-.08f);
            contact.Build(kit,body);
        }

        public void Sync(Puzzle board)
        {
            if(phase==Phase.Ready) key.gameObject.SetActive(!board.Hidden(Source));
            Lock.gameObject.SetActive(Latched && !board.Hidden(Target));
        }

        public void Collect(bool covered)
        {
            if(phase!=Phase.Ready) return;
            shadow.gameObject.SetActive(false);
            if(covered)
            {
                // When the destination is still under a shutter, keep the key
                // in sight above its own lane until the door has rolled up.
                var area=Target.Cover.Area;
                Begin(home,new Vector2(socket.x,area.yMin-132),true);
            }
            else Begin(home,socket,false);
        }

        void Begin(Vector2 from,Vector2 to,bool park)
        {
            phase=park?Phase.Parking:Phase.Flying;
            start=from; end=to;
            elapsed=0;
            var delta=end-start;
            duration=Mathf.Clamp(.35f+delta.magnitude*.00028f,.42f,.68f);
            var normal=new Vector2(-delta.y,delta.x).normalized;
            if(Mathf.Abs(normal.y)<.1f && normal.x*(582-start.x)<0) normal=-normal;
            bow=normal*Mathf.Min(delta.magnitude*.245f,168);
            heading=delta.x>=0?-35:-145;
        }

        void Pose(Vector3 centre,float angle,float tilt,float scale)
        {
            key.rotation=plane*Quaternion.Euler(0,angle,0)*Quaternion.Euler(0,0,-tilt);
            key.localScale=Vector3.one*scale;
            key.position=centre+key.right*(CentreToTip*scale);
        }

        void Lift(float t)
        {
            shackle.localPosition=new Vector3(-.236f,0,.36f+.31f*t);
            shackle.localRotation=Quaternion.Euler(0,0,32*t*t);
        }

        public void Animate(float dt,bool covered,ToySound sound)
        {
            if(shake>0)
            {
                shake=Mathf.Max(0,shake-dt);
                float t=shake/ShakeDuration;
                body.localPosition=Vector3.right*(.065f*t*Mathf.Sin(4*Mathf.PI*t));
            }
            if(phase==Phase.Waiting && !covered) Begin(end,socket,false);
            if(!Busy) return;
            elapsed+=dt;
            if(phase==Phase.Flying || phase==Phase.Parking)
            {
                bool park=phase==Phase.Parking;
                float t=Mathf.SmoothStep(0,1,elapsed/duration);
                float arc=4*t*(1-t);
                float angle=park?RestAngle-32*arc:Mathf.Lerp(RestAngle,heading,t);
                float tilt=park?0:32*t;
                var centre=Playfield.At(Vector2.Lerp(start,end,t)+bow*arc,Depth);
                if(!park)
                {
                    // Ease the pivot, rather than the centre, onto the keyhole.
                    var axis=Quaternion.Euler(0,heading,0)*Quaternion.Euler(0,0,-32)*Vector3.right;
                    centre+=plane*(Vector3.up*.47f-axis*CentreToTip)*t;
                }
                Pose(centre+plane*Vector3.up*(arc*8),angle,tilt,1+.23f*arc);
                if(elapsed<duration) return;
                elapsed-=duration;
                phase=park?Phase.Waiting:Phase.Turning;
                if(park)
                {
                    if(!covered) Begin(end,socket,false);
                    return;
                }
            }

            if(elapsed>=Insert && elapsed-dt<Insert) sound?.Feel(Haptic.Light);
            if(elapsed>=Insert+Turn && elapsed-dt<Insert+Turn) sound?.Feel(Haptic.Rigid);
            float push=Mathf.SmoothStep(0,1,elapsed/Insert);
            float turn=Mathf.SmoothStep(0,1,(elapsed-Insert)/Turn);
            float open=Mathf.SmoothStep(0,1,(elapsed-Insert-Turn+.045f)/.13f);
            float outTime=Mathf.Clamp01((elapsed-Insert-Turn)/Release);
            float fade=1-Mathf.SmoothStep(0,1,(outTime-.38f)/.62f);
            Lift(open);
            float pop=1+.09f*Mathf.Sin(outTime*Mathf.PI);
            body.localScale=Vector3.one*(pop*fade);
            body.localPosition=Vector3.forward*(.10f*Mathf.Sin(Mathf.PI*outTime));
            key.position=body.position+plane*Vector3.up*(.47f-.29f*push+.46f*outTime);
            float twist=heading<-90?turn:-turn;
            key.rotation=plane*Quaternion.Euler(0,heading+112*twist,0)*
                Quaternion.Euler(0,0,-32-8*push)*Quaternion.Euler(48*twist,0,0);
            key.localScale=Vector3.one*fade;
            if(outTime<1) return;
            phase=Phase.Open;
            key.gameObject.SetActive(false);
            Lock.gameObject.SetActive(false);
        }
    }
}
