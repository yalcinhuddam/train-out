using UnityEngine;

namespace TrainOut
{
    // Guide the rendered cable around its own tunnel without changing
    // the authored wire, puzzle contacts or the tension solver.
    internal sealed class CableGuide
    {
        readonly struct Mouth
        {
            readonly Vector2 centre,axis,side,portal;
            readonly float offset,clearance;
            public readonly Vector2 Approach;
            public Mouth(Piece train,Vector2 portal,float socketOffset=8)
            {
                axis=train.Track.Direction(train.Track.Length);
                this.portal=portal;
                centre=portal+Vector2.up*socketOffset;
                offset=Vector2.Dot(portal-train.Track.Exit,axis);
                // Allow for the projected roof, the rounded turn and the controller.
                clearance=train.Track.Straight ? 106 : 120;
                Approach=centre-axis*clearance;
                side=Vector2.Perpendicular(axis);
            }

            public float Light(Vector2 point) => Mathf.SmoothStep(.09f,1,((point-centre).magnitude-6)/72);

            public float Remaining(Piece p,float travel)=>p.Run-travel+offset;

            // A controller behind a tunnel can pull a long lead across the
            // roof well before the locomotive arrives. Detect the whole span.
            public float Proximity(Vector2[] wire)
            {
                float nearest=120*120;
                for(int i=1;i<wire.Length;i++)
                {
                    var a=wire[i-1]-centre;
                    var line=wire[i]-wire[i-1];
                    float t=Mathf.Clamp01(-Vector2.Dot(a,line)/Mathf.Max(.001f,line.sqrMagnitude));
                    nearest=Mathf.Min(nearest,(a+t*line).sqrMagnitude);
                }
                return Mathf.SmoothStep(0,1,(120-Mathf.Sqrt(nearest))/35);
            }

            // Once the rear socket is hidden, keep the visible end in the bore.
            public float GuideSocket(ref Vector2 socket,float left)
            {
                // A winding track can cross the exit plane long before entry.
                if(left>=165) return 0;
                float depth=Vector2.Dot(socket-portal,axis);
                if(depth>=0) socket=centre-axis;
                return Mathf.SmoothStep(0,1,(depth+130)/55);
            }

            public int Append(Vector2[] path,int index,int step,Vector2 hitch,Vector2 target,Vector2 bow)
            {
                path[index]=hitch;
                index+=step;
                if(Vector2.Dot(hitch-Approach,axis)>0)
                {
                    path[index]=Approach;
                    index+=step;
                }
                float u=Vector2.Dot(target-centre,axis);
                float v=Vector2.Dot(target-centre,side);
                // Avoid a second, almost coincident guide at the lip. It would
                // force the full-width pad through a very tight turn.
                if(u<=-clearance+16) return index;
                // Tangent past the near corner. When the other end is behind
                // the tunnel, continue round the far corner on the same side.
                float sign=Mathf.Sign(Mathf.Abs(v)>45 ? v : Vector2.Dot(bow-centre,side));
                // A side-on arch extends much farther above the rails than
                // below them. The lead can pass just under its lower jamb.
                float skirt=sign*side.y>.99f && u>0 ? Mathf.Min(37,u*.28f) : 0;
                var outside=side*(sign*(clearance-skirt));
                float bend=Mathf.Clamp01((u+clearance)/55);
                var corner=Approach+outside*bend;
                path[index]=corner;
                index+=step;
                if(u>0 && Mathf.Abs(v)<clearance)
                {
                    path[index]=centre+axis*Mathf.Min(u,clearance)+outside;
                    index+=step;
                }
                return index;
            }
        }

        readonly Mouth first,second;
        readonly RailFerry ferry;
        internal bool OnFerry=>ferry!=null;
        readonly bool paired;
        const int MaxControls=8;
        const int Steps=16;
        const int Capacity=(MaxControls-1)*Steps+1;
        readonly Vector2[] controls=new Vector2[MaxControls];
        readonly Vector2[] curve=new Vector2[Capacity];
        readonly float[] arc=new float[Capacity],spacing=new float[Capacity];
        readonly Vector2[] samples;
        int end;
        // Signed distance along the cable. Negative once the socket follows
        // the last bit of cable into the bore.
        public float PadDistance { get; private set; }
        // The last 65 board units carry the back of the pad beyond the clip plane.
        public const float RunInTime=.06f;
        const float RunInSpeed=700;

        public CableGuide(Piece p,Vector2 entrance,Vector2 partnerEntrance,RailFerry ferry=null)
        {
            this.ferry=p==ferry?.Carrier || p==ferry?.Crossing ? ferry : null;
            // Keep the lead on the raised socket line as it disappears into the side arch.
            first=ferry?.Crossing==p ? new Mouth(p,entrance,-RailFerry.DeckRise) : new Mouth(p,entrance);
            paired=p.Partner!=null;
            if(paired) second=new Mouth(p.Partner,partnerEntrance);
            samples=new Vector2[p.Wire.Length];
        }

        public float Release { get; private set; }
        public float Approach { get; private set; }
        public float MateApproach { get; private set; }
        public float Light(Vector2 point) => !paired ? first.Light(point)
            : Mathf.Min(first.Light(point),second.Light(point));

        void Line(Vector2 point)
        {
            float length=Vector2.Distance(point,curve[end]);
            if(length<.001f) return;
            arc[end+1]=arc[end]+length;
            // Keep enough rings on each corner, even on very long leads.
            spacing[end+1]=spacing[end]+Mathf.Min(length,128f/Steps);
            curve[++end]=point;
        }

        // Cubic Bézier spans share a tangent through each guide. Limit
        // the influence of long runs so they cannot pull a turn into a wall.
        void Round(int count)
        {
            end=0;
            curve[0]=controls[0];
            Vector2 Handle(int i) => Vector2.ClampMagnitude(controls[i+1]-controls[i],204)/6;
            var reach=Handle(0);
            for(int j=0;j<count-1;j++)
            {
                Vector2 a=controls[j], b=controls[j+1];
                var next=j+2<count ? Handle(j+1) : Vector2.zero;
                Vector2 start=curve[end];
                Vector2 c1=a+2*reach, c2=b-2*reach;
                Vector2 finish=j+2<count ? b-reach+next : b;
                for(int k=1;k<=Steps;k++)
                {
                    float t=k/(float)Steps, u=1-t;
                    Line(start*(u*u*u)+c1*(3*t*u*u)+c2*(3*t*t*u)+finish*(t*t*t));
                }
                reach=next;
            }
        }

        public Vector2[] Route(Piece p,CableTow tow,float? after,ref Vector2 rear,ref Vector2 mateRear,CableClearance clearance)
        {
            Release=tow?.ExitProgress ?? 0;
            var route=after.HasValue ? p.RetrievalPath : null;
            var mate=p.Partner;
            var wire=tow?.Points ?? p.Wire;
            float travel=tow?.Distance ?? 0;
            float left=first.Remaining(p,travel);
            float fraction=travel/Mathf.Max(.001f,p.Run);
            Approach=after.HasValue ? first.GuideSocket(ref rear,left) : 0;
            if(mate!=null)
            {
                float otherLeft=second.Remaining(mate,mate.Run*fraction);
                MateApproach=after.HasValue ? second.GuideSocket(ref mateRear,otherLeft) : 0;
                left=Mathf.Min(left,otherLeft);
            }
            // Resting leads only divert if their existing span meets a wall.
            // On a clear move, ease the hitch towards the rail behind the cab.
            float pickup=after.HasValue ? Mathf.SmoothStep(0,1,travel/Mathf.Min(46,p.Run)) : 0;
            float blend=pickup*Mathf.SmoothStep(0,1,(330-left)/195);
            if(route!=null) blend=Mathf.SmoothStep(0,1,travel/78);
            else if(blend<1)
            {
                blend=Mathf.Max(blend,first.Proximity(wire));
                if(mate!=null) blend=Mathf.Max(blend,second.Proximity(wire));
            }
            PadDistance=float.PositiveInfinity;
            bool follow=clearance!=null && !paired && clearance.Guide(rear,p.Outlet,left,tow.ExitProgress,curve,out end);
            if(OnFerry) blend=1;
            else if(follow) blend=1;
            else if(blend<=0) return wire;

            if(OnFerry)
            {
                // Keep the upper lead on the raised deck and the lower one
                // behind the wagon. The pad reels in along this same curve.
                end=0;
                curve[0]=rear;
                ferry.Handles(p,rear,out var c1,out var c2);
                for(int i=1;i<=3*Steps;i++)
                {
                    float t=i/(3f*Steps),u=1-t;
                    Line(rear*(u*u*u)+c1*(3*t*u*u)+c2*(3*t*t*u)+p.Outlet*(t*t*t));
                }
            }
            else if(!follow)
            {
                var bow=p.Wire[p.Wire.Length/2];
                int count=first.Append(controls,0,1,rear,mate==null?p.Outlet:second.Approach,bow);
                if(route!=null)
                {
                    foreach(var point in route) controls[count++]=point;
                }
                if(mate==null) controls[count++]=p.Outlet;
                else
                {
                    int start=second.Append(controls,controls.Length-1,-1,mateRear,first.Approach,bow)+1;
                    System.Array.Copy(controls,start,controls,count,controls.Length-start);
                    count+=controls.Length-start;
                }
                Round(count);
            }
            else
            {
                for(int i=1;i<=end;i++)
                {
                    float d=Vector2.Distance(curve[i-1],curve[i]);
                    arc[i]=arc[i-1]+d;
                    spacing[i]=spacing[i-1]+Mathf.Min(d,128f/Steps);
                }
            }

            // Trim by distance along this very curve. The pad follows the
            // remaining endpoint instead of taking a shortcut across a wall.
            float available=arc[end];
            if(route!=null)
            {
                // The detour uses up slack before the engine reaches the arch.
                // Rotate the pad first, then pull it along this same curve.
                float excess=available-p.CableLength;
                Release=Mathf.Lerp(.30f,1,Release)*Mathf.Min(blend,Mathf.SmoothStep(0,1,(excess+80)/80));
                available=Mathf.Min(available,p.CableLength);
            }
            if(follow)
            {
                Release=clearance.Release(available-p.CableLength,Release,tow.StepSeconds);
                available=Mathf.Min(available,p.CableLength);
            }
            float length=available*(1-(tow?.Reel??0));
            if(!paired && after.HasValue && tow.ExitProgress>0)
            {
                // Blend into steady forward motion instead of stopping at
                // the cable hitch. Only the pad travels past the cable end.
                float target=(tow.Duration+RunInTime-after.Value)*RunInSpeed-65;
                PadDistance=Mathf.Lerp(length,target,tow.Reel*tow.Reel);
                length=Mathf.Max(0,PadDistance);
            }
            while(end>1 && arc[end-1]>=length) end--;
            if(end>0)
            {
                float trim=Mathf.InverseLerp(arc[end-1],arc[end],length);
                curve[end]=Vector2.Lerp(curve[end-1],curve[end],trim);
                spacing[end]=Mathf.Lerp(spacing[end-1],spacing[end],trim);
            }
            int next=1;
            for(int i=0;i<samples.Length;i++)
            {
                float d=spacing[end]*i/(samples.Length-1);
                while(next<end && spacing[next]<d) next++;
                var pt=end==0 ? curve[0] : Vector2.Lerp(curve[next-1],curve[next],
                    Mathf.InverseLerp(spacing[next-1],spacing[next],d));
                samples[i]=Vector2.Lerp(wire[i],pt,blend);
            }
            return samples;
        }
    }
}
