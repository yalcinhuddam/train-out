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
        public void Dock()=>Docked=true;
        internal const float Spacing=121, HalfGap=99, LockTime=.43f;
        public static Vector2 EngineOffset=>Vector2.down*Spacing; // board Y points down

        internal void Handles(Piece piece,Vector2 rear,out Vector2 first,out Vector2 last)
        {
            var jack=piece.Outlet;
            if(piece==Carrier)
            {
                float drop=Mathf.Clamp((jack.y-rear.y)*.68f,94,257);
                first=rear+Vector2.up*drop;
                last=jack-Vector2.up*drop;
            }
            else
            {
                first=new Vector2(Mathf.Min(rear.x-131,jack.x-34),rear.y);
                last=jack+new Vector2(24,-109);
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
        }
    }

    public sealed partial class Playfield
    {
        MeshRenderer flatcar,flatcarShadow;
        Transform catches;
        Transform[] glints;
        static readonly Color32 Gold=new Color32(255,181,0,255);
        static readonly Color32 Steel=new Color32(196,202,216,255);
        static readonly Color32 Rim=new Color32(99,98,107,255);

        // Use the same profile and sleeper pitch for the moving and fixed rails.
        static void DeckRail(ToyMould mould,float x,float width)
        {
            int n=Mathf.Max(1,Mathf.RoundToInt(width/.33f));
            for(int i=0;i<n;i++)
                mould.Panel(x+width*((i+.5f)/n-.5f),0,.144f,.60f,.34f,.035f,.03f,new Color32(185,171,166,255));
            foreach(int sign in new[]{-1,1})
            {
                mould.Panel(x,sign*.15f-.025f,width,.116f,.356f,.028f,.022f,Rim);
                mould.Panel(x,sign*.15f,width,.095f,.39f,.038f,.035f,Steel,true);
            }
        }

        void MakeBanks(Transform root,Track track,float length)
        {
            var centre=board.Ferry.Centre;
            root.position=At(centre)+BoardPlane*Vector3.up*.49f;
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
                float width=(sign<0 ? centre.x-track.Start.x : track.Start.x+length-centre.x)*.01f-edge;
                float x=sign*(edge+width*.5f);
                banks.Panel(x,-.095f,width,.81f,.23f,.065f,.05f,new Color32(202,169,139,255));
                banks.Panel(x,0,width,.77f,.295f,.064f,.043f,new Color32(255,238,209,255),true);
                DeckRail(banks,x,width);
                shade.Patch(x+.04f,-.22f,width+.38f,1.14f,.44f,.85f);
                foreach(int end in new[]{-1,1})
                {
                    float px=sign*(edge+.108f),z=end*.23f;
                    pins.Panel(px,z,.196f,.196f,.414f,.098f,.04f,new Color32(159,99,19,255));
                    var glint=glints[index++]=kit.Draw(root,shine).transform;
                    glint.localPosition=new Vector3(sign*.99f,.09f,end*.26f);
                    glint.gameObject.SetActive(false);
                    pins.Panel(px,z,.17f,.17f,.466f,.085f,.064f,Gold,true);
                }
            }
            kit.Draw(root,banks.Build(kit,"Bridge approaches"));
            catches=kit.Draw(root,pins.Build(kit,"Locking pins")).transform;
            shade.Build(kit,root);
        }

        void MakeFlatcar(View v,Piece p)
        {
            var offset=At(p.Home+RailFerry.EngineOffset)-At(p.Home);
            v.Paint.transform.localScale=Vector3.one*1.055f;
            v.Rest+=offset;
            v.Paint.transform.localPosition=v.Rest;
            v.Shadow.transform.localPosition+=offset;
            var deck=kit.Node("Transfer wagon",v.Chassis);
            deck.position=At(p.Home)+BoardPlane*Vector3.up*.49f;
            deck.rotation=BoardPlane;
            var body=new ToyMould();
            body.Panel(0,.60f,.15f,.53f,.285f,.069f,.054f,Rim);
            body.Panel(0,.60f,.085f,.50f,.315f,.035f,.03f,Steel,true);
            foreach(int sign in new[]{-1,1})
            {
                float x=sign*.57f;
                body.Panel(x,-.55f,.36f,.36f,.255f,.18f,.071f,new Color32(34,36,45,255));
                body.Panel(x,-.55f,.198f,.198f,.274f,.099f,.04f,Rim);
                body.Panel(x,-.55f,.143f,.143f,.29f,.071f,.045f,Steel,true);
            }
            float width=RailFerry.HalfGap*.02f;
            body.Panel(0,-.09f,width-.025f,.87f,.264f,.126f,.065f,new Color32(5,69,160,255));
            body.Panel(0,0,width-.025f,.85f,.30f,.115f,.069f,new Color32(19,137,255,255),true);
            body.Panel(0,-.415f,width-.22f,.086f,.34f,.041f,.035f,Gold,true);
            body.Panel(0,-.55f,.247f,.178f,.36f,.075f,.065f,new Color32(19,137,255,255),true);
            DeckRail(body,0,width);
            flatcar=kit.Draw(deck,body.Build(kit,"Flatcar and crossing rails"));
            v.Hitch=kit.Node("Rear cable socket",deck);
            v.Hitch.localPosition=new Vector3(0,.348f,-.572f);
            var shade=new Shadows();
            shade.Patch(.046f,-.23f,2.32f,1.49f,.48f,.68f);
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
            catches.localScale=new Vector3(1-.144f*snap-.025f*spring,1,1);
            catches.localPosition=Vector3.up*(.077f*Mathf.Sin(snap*Mathf.PI)-.04f*spring);
            flatcar.transform.localPosition=Vector3.back*(.045f*spring);
            float burst=Mathf.InverseLerp(.44f,1,t);
            foreach(var star in glints)
            {
                star.gameObject.SetActive(burst>0 && burst<1);
                var pos=star.localPosition;
                pos.x=Mathf.Sign(pos.x)*(.95f+.26f*burst);
                pos.z=Mathf.Sign(pos.z)*(.22f+.38f*burst);
                star.localPosition=pos;
                star.localRotation=Quaternion.Euler(0,55*burst,0);
                float size=Mathf.Sin(Mathf.PI*burst);
                star.localScale=new Vector3(size,1,size);
            }
            const float click=RailFerry.LockTime*.55f;
            if(after>=click && after-dt<click) kit.Sound?.Play(Cue.Link);
        }
    }
}
