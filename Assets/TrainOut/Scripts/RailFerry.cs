using UnityEngine;

namespace TrainOut
{
    // Two independent moves. The blue flatcar stays in play until the
    // crossing train, controller and rails have all cleared the deck.
    public sealed class RailFerry
    {
        public readonly Piece Carrier,Crossing;
        public readonly Vector2 Centre;
        public readonly float Travel;
        public bool Docked {get;private set;}
        public void Dock()
        {
            Docked=true;
            Guide(Carrier,Centre+new Vector2(0,50));
        }

        void Guide(Piece p,Vector2 rear)
        {
            var path=p.FixedPath??=new Vector2[p.Wire.Length];
            Handles(p,rear,out var a,out var b);
            for(int j=0;j<path.Length;j++)
            {
                float t=j/(float)(path.Length-1),u=1-t;
                path[j]=rear*(u*u*u)+a*(3*u*u*t)+b*(3*t*t*u)+p.Outlet*(t*t*t);
            }
        }
        internal const float Spacing=120, HalfGap=97, LockTime=.43f;
        // The crossing train rides above the board for its entire run.
        internal const float DeckRise=28;
        public static Vector2 EngineOffset=>Vector2.down*Spacing; // board Y points down

        internal void Handles(Piece piece,Vector2 rear,out Vector2 first,out Vector2 last)
        {
            var jack=piece.Outlet;
            if(piece==Carrier)
            {
                float drop=Mathf.Clamp((jack.y-rear.y)*.65f,137,255);
                float slack=Mathf.SmoothStep(0,1,Mathf.InverseLerp(145,356,jack.y-rear.y));
                first=rear+Vector2.up*(drop+slack*56);
                last=jack-Vector2.up*(drop-slack*56);
            }
            else
            {
                float t=Mathf.InverseLerp(Crossing.Home.x-52,Centre.x-55,rear.x);
                first=new Vector2(Mathf.Min(rear.x-Mathf.Lerp(184,139,t),jack.x+62),rear.y);
                last=jack+new Vector2(Mathf.Lerp(107,54,t),-80);
            }
        }

        internal RailFerry(Piece carrier,Piece crossing)
        {
            Carrier=carrier;
            Crossing=crossing;
            Centre=new Vector2(carrier.Home.x,crossing.Home.y);
            Travel=carrier.Home.y-Centre.y;
            var rail=crossing.Track;
            rail.BarrierAt=Centre.x-rail.Start.x-HalfGap;
            rail.BarrierStop=rail.BarrierAt-Puzzle.Nose(rail,0);
            Guide(carrier,carrier.Home+new Vector2(0,50));
            Guide(crossing,crossing.Home+new Vector2(-53,-DeckRise));
        }
    }

    public sealed partial class Playfield
    {
        MeshRenderer flatcar,flatcarShadow;
        Transform catches;
        Transform[] glints;
        static readonly Color32 Gold=new Color32(255,195,0,255);
        static readonly Color32 Steel=new Color32(197,195,204,255);
        static readonly Color32 Rim=new Color32(99,98,107,255);

        // Use the same profile and sleeper pitch for the moving and fixed rails.
        static void DeckRail(ToyMould mould,Shadows shade,float x,float width)
        {
            bool wagon=x==0;
            int n=wagon ? 5 : Mathf.Max(1,Mathf.RoundToInt(width/.32f));
            for(int i=0;i<n;i++)
            {
                float tie=x+width*((i+.5f)/n-.5f);
                float w=wagon ? .175f : .15f;
                shade.Patch(tie,-.033f,w+.175f,.82f,.40f,.7f,.318f);
                mould.Panel(tie,-.015f,w+.023f,.576f,.329f,.04f,.032f,
                    wagon ? new Color32(14,70,145,255) : new Color32(154,132,122,255));
                mould.Panel(tie,0,w,.542f,.348f,.036f,.028f,new Color32(203,190,184,255));
            }
            foreach(int sign in new[]{-1,1})
            {
                shade.Patch(x,sign*.15f-.05f,width+.12f,.24f,.53f,.94f,.355f);
                mould.Panel(x,sign*.15f-.018f,width,.102f,.361f,.033f,.021f,Rim);
                mould.Panel(x,sign*.15f,width,.092f,.394f,.04f,.038f,new Color32(212,210,216,255),true);
            }
        }

        void MakeBanks(Transform root,Track track,float length)
        {
            var centre=board.Ferry.Centre;
            root.position=At(centre)+BoardPlane*Vector3.up*.606f;
            root.rotation=BoardPlane;
            var banks=new ToyMould();
            var pins=new ToyMould();
            var shade=new Shadows();
            var sparkle=new ToyMould();
            sparkle.Panel(0,0,.068f,.34f,.62f,.032f,.025f,new Color32(255,236,127,255),true);
            sparkle.Panel(0,0,.25f,.068f,.63f,.033f,.025f,new Color32(255,252,209,255),true);
            var shine=sparkle.Build(kit,"Pin glint");
            glints=new Transform[4];
            int index=0;
            foreach(int sign in new[]{-1,1})
            {
                float edge=RailFerry.HalfGap*.01f;
                // Let the wing of the moving platform nest under each fixed end.
                float width=(sign<0 ? centre.x-track.Start.x : track.Start.x+length-centre.x)*.01f-edge;
                float x=sign*(edge+width*.5f);
                banks.Panel(x,-.145f,width,.78f,.23f,.065f,.036f,new Color32(234,203,171,255));
                banks.Panel(x,-.072f,width,.604f,.295f,.064f,.043f,new Color32(255,235,221,255),true);
                DeckRail(banks,shade,x,width);
                shade.Patch(x+.04f,-.32f,width+.45f,1.08f,.47f,.83f);
                shade.Patch(x,-.5f,width+.10f,.31f,.35f,.88f);
                foreach(int end in new[]{-1,1})
                {
                    float px=sign*(edge+.108f),z=end*.23f;
                    pins.Panel(px,z,.196f,.196f,.414f,.098f,.04f,new Color32(159,99,19,255));
                    var glint=glints[index++]=kit.Draw(root,shine).transform;
                    glint.localPosition=new Vector3(sign*edge,.09f,end*.26f);
                    glint.gameObject.SetActive(false);
                    pins.Panel(px,z,.188f,.167f,.466f,.081f,.04f,new Color32(255,213,0,255),true);
                }
            }
            kit.Draw(root,banks.Build(kit,"Bridge approaches"));
            catches=kit.Draw(root,pins.Build(kit,"Locking pins")).transform;
            shade.Build(kit,root);
        }

        void MakeFlatcar(View v,Piece p)
        {
            var offset=At(p.Home+RailFerry.EngineOffset)-At(p.Home);
            v.Paint.transform.localScale=new Vector3(1.225f,1.105f,1.10f);
            v.Rest+=offset;
            v.Paint.transform.localPosition=v.Rest;
            v.Shadow.transform.localPosition+=offset;
            var deck=kit.Node("Transfer wagon",v.Chassis);
            deck.position=At(p.Home)+BoardPlane*Vector3.up*.508f;
            deck.rotation=BoardPlane;
            var body=new ToyMould();
            body.Panel(0,.579f,.17f,.39f,.285f,.069f,.054f,Rim);
            body.Panel(0,.666f,.285f,.214f,.33f,.092f,.06f,new Color32(59,56,59,255));
            body.Panel(0,.666f,.224f,.17f,.36f,.081f,.058f,Steel,true);
            body.Panel(0,.54f,.085f,.335f,.315f,.035f,.03f,Steel,true);
            foreach(int sign in new[]{-1,1})
            {
                float x=sign*.62f;
                body.Panel(x,-.628f,.453f,.399f,.288f,.196f,.06f,new Color32(34,36,45,255));
                body.Panel(x,-.628f,.241f,.241f,.30f,.12f,.038f,new Color32(54,49,49,255));
                body.Panel(x,-.628f,.205f,.186f,.328f,.094f,.065f,new Color32(175,170,169,255),true);
            }
            float width=2.245f;
            body.Panel(0,-.14f,width-.025f,.93f,.264f,.126f,.068f,new Color32(6,89,195,255));
            body.Panel(0,0,width-.025f,.86f,.30f,.115f,.07f,new Color32(67,172,255,255),true);
            body.Panel(0,0,width-.16f,.723f,.313f,.066f,.035f,new Color32(15,122,239,255));
            body.Panel(0,-.46f,width-.22f,.091f,.34f,.041f,.035f,Gold,true);
            body.Panel(0,-.58f,.247f,.178f,.36f,.075f,.065f,new Color32(19,137,255,255),true);
            var shade=new Shadows();
            DeckRail(body,shade,0,width-.20f);
            flatcar=kit.Draw(deck,body.Build(kit,"Flatcar and crossing rails"));
            v.Hitch=kit.Node("Rear cable socket",deck);
            v.Hitch.localPosition=new Vector3(0,.348f,-.61f);
            shade.Patch(.046f,-.39f,2.56f,1.62f,.46f,.58f);
            foreach(int sign in new[]{-1,1})
                shade.Patch(sign*.62f,-.77f,.71f,.41f,.62f,.36f);
            shade.Patch(.02f,-.36f,2.08f,.93f,.47f,.82f);
            flatcarShadow=shade.Build(kit,deck);
        }

        internal void Latch(float after,float dt)
        {
            if(after<=0) return;
            // Slide all four pins inwards. A short overshoot and a vertical
            // press make the engagement readable without shifting the rail.
            float t=Mathf.Clamp01(after/RailFerry.LockTime);
            float snap=Mathf.SmoothStep(0,1,t/.58f);
            float spring=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.58f,1,t));
            catches.localScale=new Vector3(1-.115f*snap-.025f*spring,1,1);
            catches.localPosition=Vector3.up*(.077f*Mathf.Sin(snap*Mathf.PI)-.04f*spring);
            var press=Vector3.back*(.045f*spring);
            flatcar.transform.localPosition=flatcarShadow.transform.localPosition=press;
            float burst=Mathf.InverseLerp(.44f,1,t);
            foreach(var star in glints)
            {
                star.gameObject.SetActive(burst>0 && burst<1);
                var pos=star.localPosition;
                pos.x=Mathf.Sign(pos.x)*(RailFerry.HalfGap*.01f-.04f+.26f*burst);
                pos.z=Mathf.Sign(pos.z)*(.22f+.38f*burst);
                star.localPosition=pos;
                star.localRotation=Quaternion.Euler(0,55*burst,0);
                float size=Mathf.Sin(Mathf.PI*burst);
                star.localScale=new Vector3(size,1,size);
            }
            const float click=RailFerry.LockTime*.55f;
            if(after>=click && after-dt<click)
            {
                kit.Sound?.Play(Cue.Link);
                kit.Sound?.Feel(Haptic.Heavy);
            }
        }
    }
}
