using System.Collections.Generic;
using UnityEngine;

namespace TrainOut
{
    public enum Paint { Sky, Sun, Violet, Red, Pink, Orange, Lime, Blue, Green, Brown }

    // All distances are measured along the rail in the projected board plane.
    public sealed class Track
    {
        public readonly Vector2[] Points;
        public readonly float[] Arc;
        public Vector2 Start => Points[0];
        public Vector2 Exit => Points[Points.Length-1];
        public float Length => Arc[Arc.Length-1];
        public bool Straight => Points.Length==2;
        public bool Vertical => Straight && Start.x==Exit.x;
        public readonly int Gate, Key, Lock;
        public readonly Shutter Cover;
        public Track(List<Vector2> points,int gate,int key,int padlock,Shutter cover)
        {
            Gate=gate; Key=key; Lock=padlock; Cover=cover;
            Points=points.ToArray();
            Arc=new float[Points.Length];
            for(int i=1;i<Arc.Length;i++) Arc[i]=Arc[i-1]+Vector2.Distance(Points[i-1],Points[i]);
        }
        public float Nearest(Vector2 p)
        {
            float best=float.PositiveInfinity,at=0;
            for(int i=1;i<Points.Length;i++)
            {
                Vector2 span=Points[i]-Points[i-1];
                float t=Mathf.Clamp01(Vector2.Dot(p-Points[i-1],span)/span.sqrMagnitude);
                float dist=(Points[i-1]+span*t-p).sqrMagnitude;
                if(dist>=best) continue;
                best=dist;
                at=Mathf.Lerp(Arc[i-1],Arc[i],t);
            }
            return at;
        }
        public Vector2 At(float distance)
        {
            int i=System.Array.BinarySearch(Arc,distance);
            if(i>=0) return Points[i];
            i=Mathf.Clamp(~i,1,Points.Length-1);
            return Vector2.Lerp(Points[i-1],Points[i],Mathf.InverseLerp(Arc[i-1],Arc[i],distance));
        }
        public Vector2 Direction(float distance) => (At(distance+12)-At(distance-12)).normalized;
    }

    public sealed class Shutter
    {
        public readonly Rect Area;
        public readonly int Cost;
        public readonly List<Piece> Top;
        public Shutter(Rect area,int cost,List<Piece> top=null){ Area=area; Cost=cost; Top=top; }
        public bool Closed(int cleared)=>Top==null ? cleared<Cost : Top.Exists(p=>!p.Gone);
    }

    public sealed class Piece
    {
        public readonly Track Track;
        public readonly Paint Paint;
        public readonly Vector2 Home, Outlet;
        public readonly float Start;
        public readonly Vector2[] Wire;
        public readonly float CableLength;
        readonly float[] remainingReach;
        readonly float exitReach;
        readonly Vector2[] offsets;
        readonly float[] along;
        public readonly int Ice;
        public bool Gone;
        public Piece Partner { get; internal set; }
        public bool Follower { get; internal set; }
        public float Run=>Track.Length-Start;
        internal bool Departing;
        public Piece(Track track,Paint paint,Vector2 centre,Vector2 outlet,float? bottom,int ice,float bend,float? bowOverride,float lean,Track partnerTrack=null)
        {
            bool linked=partnerTrack!=null;
            if(linked) outlet+=Vector2.up*26;
            Track=track; Paint=paint; Outlet=outlet; Ice=ice;
            Start=track.Nearest(centre);
            Home=track.At(Start);
            float side=outlet.x<Home.x?-1:1;
            Vector2 delta=outlet-Home;
            float verticalSide=delta.y < -40 ? -1 : 1;
            Wire=new Vector2[49];
            if(bottom.HasValue) Route(side,bottom.Value,bend);
            else
            {
                var hitch=Home+new Vector2(Mathf.Clamp(delta.x*.4f,-19,19),verticalSide*(track.Vertical?18:30));
                if(linked) hitch=Home+Vector2.up*26;
                var span=outlet-hitch;
                float bow=bowOverride??Mathf.Min(30,span.magnitude*.11f);
                if(linked)
                {
                    bow=Mathf.Min(310,span.magnitude*.26f);
                    // With side-by-side exits keep the curve between the
                    // hitches. Above a quarter of the drop it loops back up.
                    if(!track.Vertical && Mathf.Approximately(track.Exit.x,partnerTrack.Exit.x))
                        bow=Mathf.Min(bow,Mathf.Abs(span.y)*.21f);
                }
                if(Mathf.Abs(bow)<.001f) bow=1;
                var normal=new Vector2(-span.y,span.x).normalized*(side*verticalSide);
                if(linked) normal=Vector2.up;
                for(int j=0;j<Wire.Length;j++)
                {
                    float t=j/(float)(Wire.Length-1);
                    Wire[j]=Vector2.Lerp(hitch,outlet,t)+normal*(4*bow*t*(1-t));
                }
            }

            // The cable must reach every hitch position, including the outside
            // of a turn. A straight track has its maximum at one of its ends.
            float run=Track.Length-Start;
            exitReach=Vector2.Distance(Attachment(run),linked?partnerTrack.Exit+Vector2.up*26:Outlet);
            float reach=exitReach;
            if(!track.Straight)
            {
                int steps=Mathf.Max(1,Mathf.CeilToInt(run/.5f));
                remainingReach=new float[steps+1];
                for(int j=steps;j>=0;j--)
                {
                    reach=Mathf.Max(reach,Vector2.Distance(Attachment(run*j/steps),Outlet));
                    remainingReach[j]=reach;
                }
            }
            int last=Wire.Length-1;
            along=new float[Wire.Length];
            offsets=new Vector2[Wire.Length];
            for(int j=1;j<=last;j++) along[j]=along[j-1]+Vector2.Distance(Wire[j-1],Wire[j]);
            float authored=along[last];
            CableLength=Mathf.Max(reach,authored);
            Vector2 chord=Outlet-Wire[0];
            var axis=chord.normalized;
            var normalAxis=new Vector2(-axis.y,axis.x);
            for(int j=1;j<last;j++)
            {
                along[j]/=authored;
                var offset=Wire[j]-Wire[0]-chord*along[j];
                offsets[j]=new Vector2(Vector2.Dot(offset,axis)+lean*offset.magnitude,Vector2.Dot(offset,normalAxis));
            }
            if(CableLength>authored || lean!=0) Shape(0,Wire);
        }

        void Route(float side,float bottom,float bend)
        {
            var outlet=Outlet;
            var anchor=Home+new Vector2(side*19,Track.Vertical?21:30);
            // Two cubic spans share the horizontal tangent at the lowest point.
            float dx=Mathf.Abs(anchor.x-outlet.x);
            float mid=Mathf.Lerp(anchor.x,outlet.x,bend);
            float low=Mathf.Max(bottom,Mathf.Max(anchor.y,outlet.y));
            var sag=new Vector2(mid,low);
            void Span(int i,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
            {
                for(int j=0;j<=24;j++)
                {
                    float t=j/24f,u=1-t;
                    Wire[i+j]=a*(u*u*u)+b*(3*u*u*t)+c*(3*u*t*t)+d*(t*t*t);
                }
            }
            float width=Mathf.Max(8,dx*.245f);
            Span(0,anchor,new Vector2(anchor.x,Mathf.Lerp(anchor.y,low,.62f)),
                sag-Vector2.right*side*width*2*bend,sag);
            Span(24,sag,sag+Vector2.right*side*width*2*(1-bend),
                new Vector2(outlet.x,Mathf.Lerp(outlet.y,low,.62f)),outlet);
        }
        float Fraction(float travel)=>Mathf.Clamp01(travel/Mathf.Max(.001f,Track.Length-Start));

        // A winch can take in surplus on an approach, but never pays out
        // extra cable as the train moves away. Keep enough for later bends.
        public float FreeLength(float travel)
        {
            float t=Fraction(travel);
            float length=Mathf.Lerp(CableLength,exitReach,t);
            if(remainingReach==null) return length;
            float index=t*(remainingReach.Length-1);
            int i=Mathf.Min((int)index,remainingReach.Length-2);
            return Mathf.Max(length,Mathf.Lerp(remainingReach[i],remainingReach[i+1],index-i));
        }

        public void Shape(float travel,Vector2[] points,float sway=0)
        {
            int last=points.Length-1;
            var end=Partner==null ? Outlet : Partner.Attachment(Partner.Run*Fraction(travel));
            Vector2 front=Attachment(travel),span=end-front;
            points[0]=front;
            points[last]=end;
            float width=span.magnitude;
            var axis=width>.001f ? span.normalized : Vector2.right;
            var normal=new Vector2(-axis.y,axis.x);
            float target=FreeLength(travel);
            // Let the low point move away from the plug as the train pulls.
            float bias=1-Fraction(travel);
            // Shift the belly along the span before fitting the length. The
            // two halves lean in opposite directions, with both ends pinned.
            for(int j=1;j<last;j++)
            {
                var bend=offsets[j];
                bend.x=bend.x*bias+Mathf.Abs(bend.y)*sway;
                bend.y*=1+sway*(2*along[j]-1);
                points[j]=bend;
            }
            // Fit the sampled curve, so length is measured on exactly the
            // polyline used for drawing and collision. Zero bow is taut.
            float Length(float scale)
            {
                float sum=0;
                var prev=Vector2.zero;
                for(int j=1;j<last;j++)
                {
                    var pt=points[j]*scale;
                    pt.x+=width*along[j];
                    sum+=Vector2.Distance(prev,pt);
                    prev=pt;
                }
                return sum+Vector2.Distance(prev,new Vector2(width,0));
            }
            float lo=0,hi=1;
            if(target>width+.001f)
            {
                // Bound the search even for a hand-authored straight lead.
                while(hi<65536 && Length(hi)<target) hi*=2;
                for(int n=0;n<20;n++)
                {
                    float mid=(lo+hi)*.5f;
                    if(Length(mid)<target) lo=mid;
                    else hi=mid;
                }
            }
            for(int j=1;j<last;j++)
                points[j]=front+span*along[j]+(axis*points[j].x+normal*points[j].y)*lo;
        }

        public Vector2 Position(float travel)=>Track.At(Start+travel);
        public Vector2 Attachment(float travel)
        {
            if(Track.Straight) return Wire[0]+(Position(travel)-Home);
            Vector2 dir=Track.Direction(Start+travel);
            Vector2 a=Track.Direction(Start);
            Vector2 delta=Wire[0]-Home;
            return Position(travel)+delta*Vector2.Dot(a,dir)+new Vector2(-delta.y,delta.x)*(a.x*dir.y-a.y*dir.x);
        }
    }

    public readonly struct Move
    {
        public readonly float Distance;
        public readonly Piece Obstacle;
        public readonly int WireIndex;
        public readonly bool Locked;
        public bool Clear => !Locked && Obstacle==null;
        public Move(float distance,Piece other=null,int wireIndex=-1,bool locked=false)
        {
            Distance=distance;Obstacle=other;WireIndex=wireIndex;Locked=locked;
        }
    }

    public sealed class Puzzle
    {
        public readonly List<Piece> Pieces=new List<Piece>();
        public readonly List<Track> Tracks=new List<Track>();
        public readonly List<Shutter> Shutters=new List<Shutter>();
        public readonly int Seconds;
        public Puzzle(int seconds){Seconds=seconds;}
        public bool Empty(Track track)=>!Pieces.Exists(p=>p.Track==track && !p.Gone);
        public bool Won=>Pieces.TrueForAll(p=>p.Gone);
        public int Cleared
        {
            get { int count=0; foreach(var p in Pieces) if(p.Gone) count++; return count; }
        }
        public bool Hidden(Track track)=>track.Cover!=null && track.Cover.Closed(Cleared);
        public int Frozen(Piece p)
        {
            if(p.Ice==0) return 0;
            var cover=p.Track.Cover;
            if(cover?.Top==null) return Mathf.Max(0,p.Ice+(cover?.Cost??0)-Cleared);
            int remaining=p.Ice;
            foreach(var other in Pieces)
                if(other.Track.Cover==cover && other.Gone) remaining--;
            return Mathf.Max(0,remaining);
        }
        public bool NeedsKey(Track rail)=>rail.Lock!=0 && !Pieces.Exists(p=>p.Track.Key==rail.Lock && p.Gone);
        public bool Locked(Piece p)=>Held(p) || p.Partner!=null && Held(p.Partner);
        public bool Held(Piece p)=>Hidden(p.Track)||Frozen(p)>0||p.Track.Gate>Cleared||NeedsKey(p.Track);
        internal static float Nose(Track track,float lateral)=>(track.Vertical?56f:61f)-.016f*lateral*lateral;

        public Move Probe(Piece p,bool ignoreLocks=false)
        {
            if(!ignoreLocks && Locked(p)) return new Move(0,locked:true);
            var own=ProbeTrack(p,ignoreLocks);
            if(own.Clear && p.Partner!=null)
            {
                var partner=ProbeTrack(p.Partner,ignoreLocks);
                if(!partner.Clear) return partner;
            }
            return own;
        }

        Move ProbeTrack(Piece p,bool ignoreLocks)
        {
            var rail=p.Track;
            var hit=new Move(rail.Length-p.Start);
            foreach(var other in Pieces)
            {
                // A buried rail and the group covering it never coexist.
                if(ignoreLocks && other.Track.Cover?.Top?.Contains(p)==true) continue;
                if(other==p || other==p.Partner || other.Gone || (!ignoreLocks && Hidden(other.Track))) continue;
                // Followers on the same rail are spaced by TrainGame. Other
                // rails must still wait for this train's cable to clear.
                if(other.Track==rail && other.Departing) continue;
                if(other.Track==rail && other.Start>p.Start)
                {
                    float gap=Mathf.Max(2,other.Start-p.Start-105);
                    if(gap<hit.Distance) hit=new Move(gap,other);
                }
                if(other.Follower) continue;
                // Clip each segment of the cable against each swept rail segment.
                for(int k=1;k<rail.Points.Length;k++)
                {
                    if(rail.Arc[k]<=p.Start || rail.Arc[k-1]>p.Start+hit.Distance+62) continue;
                    Vector2 origin=rail.Points[k-1];
                    float len=rail.Arc[k]-rail.Arc[k-1];
                    var dir=(rail.Points[k]-origin)/len;
                    var across=new Vector2(-dir.y,dir.x);
                    var line=other.Wire;
                    for(int i=1;i<line.Length;i++)
                    {
                        Vector2 a=line[i-1]-origin,b=line[i]-origin;
                        float u=Vector2.Dot(a,across),v=Vector2.Dot(b,across);
                        const float radius=32;
                        if(Mathf.Min(u,v)>radius || Mathf.Max(u,v)<-radius) continue;
                        float lo=0,hi=1;
                        if(Mathf.Abs(u-v)>.0001f)
                        {
                            float s=(-radius-u)/(v-u),t=(radius-u)/(v-u);
                            lo=Mathf.Max(lo,Mathf.Min(s,t));hi=Mathf.Min(hi,Mathf.Max(s,t));
                        }
                        float forward=Vector2.Dot(b-a,dir),dv=v-u;
                        float at=Mathf.Abs(dv)<.0001f?(forward<0?hi:lo):
                            Mathf.Clamp((-forward/(.032f*dv)-u)/dv,lo,hi);
                        float x=Vector2.Dot(a,dir)+forward*at;
                        if(x<0 || x>len+6) continue;
                        float travel=rail.Arc[k-1]+x-p.Start;
                        if(travel<12) continue;
                        float distance=Mathf.Max(2,travel-Nose(rail,u+dv*at));
                        if(distance<hit.Distance) hit=new Move(distance,other,Mathf.Clamp(at<.5f?i-1:i,1,line.Length-2));
                    }
                }
            }
            return hit;
        }
    }
}
