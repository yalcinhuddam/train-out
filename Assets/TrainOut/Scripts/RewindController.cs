using UnityEngine;

namespace TrainOut
{
    public sealed class RewindController
    {
        public readonly Piece Engine,Crossing;
        public readonly Vector2 Origin,Bay;
        readonly Vector2[] red,blue;
        float elapsed;
        public bool Parked {get;private set;}
        public bool Moving {get;private set;}
        public bool NeedsRewind=>!Parked && !Moving;
        public Vector2 Position=>Vector2.LerpUnclamped(Origin,Bay,Progress);
        public Vector2 Button=>Engine.Outlet+new Vector2(39,71);
        internal float Feed=>.084f*Progress;
        Vector2 Socket=>Engine.Outlet+new Vector2(Feed*200,-3);
        internal float Progress {get;private set;}
        internal float Press=>Mathf.SmoothStep(0,1,elapsed/.085f)-Mathf.SmoothStep(0,1,(elapsed-.115f)/.14f);

        internal RewindController(Piece engine,Piece crossing,Vector2 bay)
        {
            Engine=engine;
            Crossing=crossing;
            Origin=engine.Home;
            Bay=bay;
            engine.HasReel=true;
            crossing.BottomJack=true;
            red=new Vector2[engine.Wire.Length];
            blue=new Vector2[crossing.Wire.Length];
            Sample(blue,false,crossing.Home+Vector2.up*42,crossing.Outlet);
            Sample(red,true,Origin+new Vector2(-53,7),Socket);
        }

        public void Begin()
        {
            if(NeedsRewind) Moving=true;
        }

        public void Advance(float dt)
        {
            if(!Moving) return;
            elapsed+=dt;
            float t=(elapsed-.072f)/.76f;
            Progress=1.012f*Mathf.SmoothStep(0,1,t)-.012f*Mathf.SmoothStep(0,1,(t-1)/.19f);
            if(t>=1.19f)
            {
                Progress=1;
                Engine.ParkAt(Bay);
                Parked=true;
                Moving=false;
            }
            Sample(red,true,Position+new Vector2(-53,7),Socket);
        }

        internal Vector2[] Wire(Piece piece)=>piece==Engine ? red : piece==Crossing ? blue : piece.RestWire;
        static Vector2 Curve(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float t)
        {
            float u=1-t;
            return a*(u*u*u)+b*(3*u*u*t)+c*(3*u*t*t)+d*(t*t*t);
        }

        // Both the swept collision test and the visible tube use these bends.
        // At the bay the long horizontal span folds into a short vertical S.
        static Vector2 Point(bool reel,Vector2 a,Vector2 b,float t)
        {
            if(!reel)
            {
                // Unfold the U before the engine passes the pad. The final
                // tangent must always approach its lower socket from below.
                Vector2 low=a+new Vector2((b.x-a.x)*.36f,49);
                Vector2 corner=new Vector2(b.x,a.y-48);
                var u=t<.18f ? Curve(a,a+Vector2.up*43,low-Vector2.right*49,low,t/.18f)
                    : t<.43f ? Curve(low,low+Vector2.right*101,corner+Vector2.up*82,corner,(t-.18f)/.25f)
                    : Vector2.Lerp(corner,b,(t-.43f)/.57f);
                var shortLoop=Curve(a,a+Vector2.up*122,b+Vector2.up*97,b,t);
                return Vector2.Lerp(u,shortLoop,Mathf.SmoothStep(0,1,(211-a.y+b.y)/159));
            }
            float span=Mathf.Max(0,a.x-b.x);
            Vector2 mid=new Vector2((a.x+b.x)*.5f+26,b.y-51);
            var tangent=new Vector2(-span*.37f,11);
            var longLead=t<.5f ? Curve(a,a+new Vector2(-42,0),mid-tangent,mid,t*2)
                : Curve(mid,mid+tangent*1.64f,b-Vector2.up*41,b,t*2-1);
            Vector2 knee=a+new Vector2(-26,52);
            Vector2 bend=new Vector2(1,89);
            var compact=t<.28f ? Curve(a,a-Vector2.right*23,knee-bend*.37f,knee,t/.28f)
                : Curve(knee,knee+bend,b-Vector2.up*57,b,(t-.28f)/.72f);
            return Vector2.Lerp(compact,longLead,Mathf.SmoothStep(0,1,span/183));
        }

        static void Sample(Vector2[] wire,bool reel,Vector2 a,Vector2 b)
        {
            for(int i=0;i<wire.Length;i++) wire[i]=Point(reel,a,b,i/(float)(wire.Length-1));
        }

        internal void Guide(Piece piece,Vector2[] path,CableTow tow,CableImpact impact)
        {
            if(piece!=Engine && piece!=Crossing) return;
            int last=path.Length-1;
            float blend=Mathf.SmoothStep(0,1,(tow?.ExitProgress??0)/.32f);
            for(int i=1;i<last && blend<1;i++)
            {
                var pt=Point(piece==Engine,path[0],path[last],i/(float)last);
                if(impact!=null)
                    pt+=(impact.Displacement(i/2)+impact.Displacement((i+1)/2))*.5f;
                path[i]=Vector2.Lerp(pt,path[i],blend);
            }
        }
    }
}
