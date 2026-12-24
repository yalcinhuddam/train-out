using UnityEngine;

namespace TrainOut
{
    sealed class GarageDoor
    {
        readonly Transform root,cap,medal,backing,lip;
        readonly Transform[] guides=new Transform[2],slats;
        readonly MeshFilter[] digits=new MeshFilter[2],shadows=new MeshFilter[2];
        readonly ToyKit kit;
        readonly float bottom,top,pitch,unit;
        readonly Rect area;
        int count=-1;
        float pulse,elapsed;
        public bool Opening {get;private set;}
        public bool Covers(Vector2 point) => Opening &&
            point.y<area.center.y-lip.localPosition.z*unit*100+34;
        const float Unlatch=.13f,Lift=.64f,Retract=.16f;
        static readonly Color32 Iron=new Color32(49,52,58,0);
        static readonly Color32 Brick=new Color32(227,96,43,0);
        static readonly Color32 Clay=new Color32(136,54,27,0);
        static readonly Color32 Blue=new Color32(35,172,236,0);

        public GarageDoor(ToyKit kit,Rect area,Quaternion plane,Puzzle board)
        {
            this.kit=kit;
            this.area=area;
            // Keep the same moulding proportions on wide, narrow and double doors.
            unit=Mathf.Min(area.width/810,area.height/679);
            float w=area.width*.01f/unit,h=area.height*.01f/unit;
            root=kit.Node("Garage door");
            root.rotation=plane;
            // The bottom edge must still cover tall pieces on the inclined board.
            root.position=Playfield.At(area.center,252+area.height*.5f*Mathf.Cos(Playfield.Angle*Mathf.Deg2Rad));
            root.localScale=Vector3.one*unit;
            bottom=-h*.5f+.08f;
            top=h*.5f-.55f;
            // Leave room for cables crossing just above the nominal shutter area.
            foreach(var piece in board.Pieces)
            {
                if(board.Hidden(piece.Track)) continue;
                foreach(var p in piece.RestWire)
                {
                    if(p.x<area.xMin-12*unit || p.x>area.xMax+12*unit || p.y>area.yMin) continue;
                    float clearance=(area.center.y-p.y)*.01f/unit;
                    top=Mathf.Min(top,clearance-.86f-.16f);
                }
            }
            float rise=top-bottom;
            float span=w-1.03f;

            var jamb=new ToyMould();
            jamb.Panel(0,0,.51f,rise+.23f,.08f,.07f,.05f,Iron);
            jamb.Panel(-.068f,0,.37f,rise+.21f,.14f,.07f,.05f,Clay);
            int bricks=Mathf.RoundToInt(rise/.56f);
            float step=(rise+.20f)/bricks;
            for(int i=0;i<bricks;i++)
                jamb.Panel(-.068f,(i+.5f-bricks*.5f)*step,.35f,step-.009f,.26f,.065f,.049f,Brick);
            var post=jamb.Build(kit,"Brick jamb");
            for(int i=0;i<2;i++)
            {
                var guide=kit.Draw(root,post).transform;
                guide.localPosition=new Vector3((i==0?-1:1)*(w*.5f-.255f),0,(bottom+top)*.5f);
                if(i==1) guide.localRotation=Quaternion.Euler(0,180,0);
                guides[i]=guide;
            }

            var hood=new ToyMould();
            hood.Panel(0,-.14f,w-.47f,.78f,.57f,.19f,.08f,Iron);
            hood.Panel(0,0,w+.12f,.87f,.64f,.27f,.11f,Clay);
            int tiles=Mathf.RoundToInt(w/.90f);
            float tile=(w+.13f)/tiles;
            for(int i=0;i<tiles;i++)
            {
                float x=(i+.5f-tiles*.5f)*tile;
                hood.Panel(x,.27f,tile-.008f,.36f,.76f,.096f,.072f,Brick);
                hood.Panel(x,-.11f,tile-.007f,.645f,.89f,.134f,.121f,Brick,true);
            }
            hood.CurveHood(w+.13f);
            cap=kit.Draw(root,hood.Build(kit,"Roller housing")).transform;
            cap.localPosition=Vector3.forward*(top+.42f);

            var liner=new ToyMould();
            liner.Panel(0,.5f,span+.06f,1,-.16f,.02f,.012f,new Color32(17,53,79,0));
            backing=kit.Draw(root,liner.Build(kit,"Door lining")).transform;
            var shade=new Shadows();
            shade.Patch(.04f,-.075f,w+.54f,.63f,.31f,.65f);
            shade.Patch(0,-.02f,w+.13f,.32f,.42f,.86f);
            lip=shade.Build(kit,root).transform;

            slats=new Transform[Mathf.RoundToInt(rise/.86f)];
            pitch=rise/slats.Length;
            var strip=new ToyMould();
            strip.Panel(0,0,span,pitch-.014f,.105f,.26f,.232f,Blue,true);
            var mesh=strip.Build(kit,"Rolling slat");
            for(int i=0;i<slats.Length;i++) slats[i]=kit.Draw(root,mesh).transform;
            var grip=new ToyMould();
            grip.Panel(0,-.14f,1.05f,.46f,.18f,.155f,.065f,Iron);
            grip.Panel(0,-.14f,.86f,.30f,.21f,.10f,.04f,new Color32(28,29,35,0));
            var silver=new Color32(222,219,215,0);
            grip.Panel(0,-.17f,.70f,.14f,.30f,.068f,.057f,silver);
            foreach(int side in new[]{-1,1})
                grip.Panel(side*.294f,-.092f,.112f,.132f,.29f,.05f,.036f,silver);
            kit.Draw(slats[0],grip.Build(kit,"Pull handle"));

            var badge=new ToyMould();
            badge.Panel(0,-.042f,1.82f,1.82f,0,.905f,.078f,Iron);
            badge.Panel(0,0,1.80f,1.80f,.14f,.895f,.105f,new Color32(255,183,6,0),true);
            badge.Panel(0,0,1.45f,1.45f,.16f,.72f,.06f,new Color32(44,57,83,0));
            medal=kit.Draw(root,badge.Build(kit,"Garage countdown")).transform;
            medal.localPosition=new Vector3(0,.25f,.015f);
            var shadeMedal=new Shadows();
            shadeMedal.Patch(.015f,-.098f,2.43f,2.42f,.63f,0,-.12f);
            shadeMedal.Build(kit,medal);
            Roll(0);
        }

        public void Sync(int remaining)
        {
            remaining=Mathf.Max(0,remaining);
            if(count==remaining) return;
            if(remaining==0)
            {
                pulse=0;
                Opening=count>0;
                if(Opening) kit.Sound?.Play(Cue.Door);
                if(!Opening) root.gameObject.SetActive(false);
            }
            else if(count>0) pulse=.18f;
            count=remaining;
            for(int i=0;i<2;i++)
            {
                if(i==1 && count<10)
                {
                    if(digits[i]) digits[i].gameObject.SetActive(false);
                    continue;
                }
                var mesh=kit["Digit"+(count>=10 && i==0 ? count/10 : count%10)];
                if(!digits[i])
                {
                    var face=kit.Draw(medal,mesh);
                    var shadow=kit.Draw(face.transform,mesh);
                    kit.Tint(face,Color.white);
                    kit.Tint(shadow,new Color32(23,35,54,255));
                    shadow.transform.localPosition=new Vector3(.006f,-.023f,-.021f);
                    digits[i]=face.GetComponent<MeshFilter>();
                    shadows[i]=shadow.GetComponent<MeshFilter>();
                }
                digits[i].sharedMesh=shadows[i].sharedMesh=mesh;
                digits[i].transform.localPosition=new Vector3(count<10?0:i==0?-.241f:.241f,.203f,0);
                digits[i].transform.localScale=Vector3.one*(count<10?2.53f:1.96f);
            }
        }

        // The slat centres follow the straight runners, then turn away around
        // a horizontal axle under the tiles. The handle rides the bottom slat.
        void Roll(float t)
        {
            float edge=Mathf.Lerp(bottom,top+.18f,t);
            float height=Mathf.Max(0,top-edge);
            backing.localPosition=Vector3.forward*edge;
            backing.localScale=new Vector3(1,1,height);
            lip.localPosition=Vector3.forward*edge;
            const float radius=.6f;
            float bend=top-.34f;
            for(int i=0;i<slats.Length;i++)
            {
                float z=edge+pitch*(i+.5f);
                float a=Mathf.Max(0,(z-bend)/radius);
                var slat=slats[i];
                if(a>=Mathf.PI*.5f)
                {
                    if(slat.gameObject.activeSelf) slat.gameObject.SetActive(false);
                    continue;
                }
                if(a>0) z=bend+radius*Mathf.Sin(a);
                slat.localPosition=new Vector3(0,radius*(Mathf.Cos(a)-1),z);
                slat.localRotation=Quaternion.Euler(a*Mathf.Rad2Deg,0,0);
            }
        }

        public void Animate(float dt)
        {
            if(!Opening)
            {
                if(pulse<=0) return;
                pulse=Mathf.Max(0,pulse-dt);
                medal.localScale=Vector3.one*(1+.09f*Mathf.Sin(Mathf.PI*pulse/.18f));
                return;
            }
            elapsed+=dt;
            float unlatch=Mathf.Clamp01(elapsed/Unlatch);
            medal.localScale=Vector3.one*((1+.16f*Mathf.Sin(unlatch*Mathf.PI))*
                (1-Mathf.SmoothStep(0,1,(unlatch-.38f)/.62f)));
            float progress=Mathf.Clamp01((elapsed-Unlatch)/Lift);
            Roll(.5f-.5f*Mathf.Cos(Mathf.PI*progress));
            if(progress<1) return;
            lip.gameObject.SetActive(false);
            float frame=1-Mathf.SmoothStep(0,1,(elapsed-Unlatch-Lift)/Retract);
            foreach(var guide in guides) guide.localScale=new Vector3(frame,frame,1);
            cap.localPosition=Vector3.forward*(top+.42f*frame);
            cap.localScale=new Vector3(1,frame,frame);
            if(frame>0) return;
            Opening=false;
            kit.Sound?.Feel(Haptic.Rigid);
            root.gameObject.SetActive(false);
        }
    }
}
