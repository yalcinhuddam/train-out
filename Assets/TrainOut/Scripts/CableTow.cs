using UnityEngine;

namespace TrainOut
{
    // The plug stays pinned until the last bit of slack has been pulled out.
    public sealed class CableTow
    {
        readonly Piece train;
        readonly Move plan;
        readonly float startDistance;
        internal readonly bool Docking;
        readonly CableImpact impact;
        const float TautHold=.055f;
        readonly int last;
        readonly float period, swing;
        public readonly Vector2[] Points;
        public readonly float TravelTime, Duration;
        float elapsed;
        internal float StepSeconds { get; private set; }
        internal bool Clear=>plan.Clear;
        internal bool ReturnsFromCable=>impact!=null;
        internal float ReturnRemaining=>plan.Clear ? float.PositiveInfinity : Mathf.Max(0,TravelTime+Duration-elapsed);
        public float Distance { get; private set; }
        internal float PreviousDistance { get; private set; }
        public float ExitProgress { get; private set; }
        public float Pop { get; private set; }
        public float Reel { get; private set; }
        public Vector2 Plug => Points[last];
        public Vector2 PlugDirection => (Points[last-1]-Plug).normalized;
        public static float TravelSeconds(float distance) => .135f+distance/880f;

        // Keep rolling through the portal. Only the cable stops at its reach limit.
        const float ExitSlope=1.12f;
        public float RunOut(float after)=>after*ExitSlope*(plan.Distance-startDistance)/TravelTime;

        public static float ClearProgress(float t)
        {
            if(t>=1) return 1;
            // Ease off the starting block and keep the wheels turning through the arch.
            const float start=.06f;
            return t*(start+t*((3-2*start-ExitSlope)-(2-start-ExitSlope)*t));
        }

        public CableTow(Piece piece,Move move,CableImpact obstacle,float startDistance=0,bool docking=false,float pace=1)
        {
            this.startDistance=Distance=startDistance;
            Docking=docking;
            train=piece;
            plan=move;
            impact=obstacle;
            float distance=move.Distance-startDistance;
            if(piece.Partner!=null)
                distance=Mathf.Max(piece.Run,piece.Partner.Run)*(move.Distance/piece.Run);
            TravelTime=TravelSeconds(distance)*pace;
            if(piece.Passage!=null) TravelTime*=1.65f;
            Points=(Vector2[])piece.Wire.Clone();
            last=Points.Length-1;
            // Longer leads swing a little more slowly. A short nudge should
            // not send a full wave down the cord.
            period=Mathf.Lerp(.32f,.58f,Mathf.InverseLerp(180,1200,piece.CableLength));
            var pull=piece.Track.Direction(piece.Start);
            float side=Vector2.Dot(pull,piece.Wire[0]-piece.Outlet)<0 ? -1 : 1;
            swing=side*Mathf.Min(.18f,140f/piece.CableLength)*Mathf.Clamp01(move.Distance/160f);
            if(move.Clear)
            {
                Duration=piece.Partner!=null ? .38f : .31f+Mathf.Clamp(Vector2.Distance(piece.Track.Exit,piece.Outlet)/2400f,.045f,.16f);
            }
            else if(move.Barrier!=null) Duration=.36f+Mathf.Min(.55f,distance/1200);
            else Duration=impact!=null?CableImpact.Duration:.36f;
            if(piece.Passage!=null && !move.Clear) Duration+=distance/690f;
        }

        // Another train can clear the barrier during the approach.
        // Resume the new trajectory at the same point on the rail.
        internal float TimeAtDistance(float distance)
        {
            float lo=0,hi=TravelTime;
            for(int i=0;i<16;i++)
            {
                float mid=(lo+hi)*.5f;
                if(Travel(mid)<distance) lo=mid;
                else hi=mid;
            }
            AdvanceTo(lo);
            return lo;
        }

        public void AdvanceTo(float seconds)
        {
            PreviousDistance=Distance;
            StepSeconds=seconds-elapsed;
            elapsed=seconds;
            bool finished=seconds+1e-6f>=TravelTime+Duration;
            if(finished && !plan.Clear)
            {
                impact?.AdvanceTo(CableImpact.Duration);
                Distance=0;
                System.Array.Copy(train.Wire,Points,Points.Length);
                return;
            }
            float after=finished?Duration:Mathf.Max(0,seconds-TravelTime);
            Distance=Travel(seconds);
            if(plan.Clear && !Docking && after>TautHold)
                Retract((after-TautHold)/(Duration-TautHold));
            else
            {
                float sway=Impulse(seconds);
                if(!plan.Clear)
                {
                    // Reverse the swing on contact and settle before going idle.
                    sway-=.7f*Impulse(after);
                    sway*=1-Mathf.SmoothStep(0,1,(after/Duration-.55f)/.45f);
                }
                train.Shape(Distance,Points,sway);
            }
        }

        float Impulse(float seconds)
        {
            float cycles=seconds/period;
            float onset=Mathf.SmoothStep(0,1,cycles/.12f);
            return swing*onset*Mathf.Sin(2*Mathf.PI*cycles)*Mathf.Exp(-1.6f*cycles);
        }

        float Travel(float seconds)
        {
            float t=seconds/TravelTime;
            if(Docking) return Mathf.SmoothStep(0,plan.Distance,t);
            if(plan.Clear)
                return startDistance+(plan.Distance-startDistance)*ClearProgress(t);
            if(t<=1) return plan.Distance*t*(.52f+.48f*t);
            float after=seconds-TravelTime;
            if(impact!=null)
            {
                if(train.Passage!=null)
                {
                    const float release=CableImpact.PressTime+CableImpact.Hold;
                    if(after>release) after=release+(after-release)*(CableImpact.Duration-release)/(Duration-release);
                }
                impact.AdvanceTo(after);
                return impact.TrainTravel;
            }
            if(plan.Barrier!=null)
                return Mathf.SmoothStep(plan.Distance,0,Mathf.InverseLerp(.075f,Duration-.045f,after));
            float kick=Mathf.Sin(Mathf.Clamp01(after/.19f)*Mathf.PI);
            return (plan.Distance+kick*8)*(1-Mathf.SmoothStep(0,1,(after-.072f)/(Duration-.115f)));
        }

        internal static float Lift(float t)
        {
            float overshoot=1-Mathf.Clamp01(t/.2f);
            return (1+overshoot*overshoot*(2.1f-3.1f*overshoot))*(1-Mathf.SmoothStep(0,1,(t-.70f)/.26f));
        }

        void Retract(float t)
        {
            ExitProgress=t;
            if(train.Partner!=null)
            {
                var from=train.Attachment(plan.Distance);
                var to=train.Partner.Attachment(train.Partner.Run);
                float shrink=Mathf.SmoothStep(0,1,(t-.08f)/.51f);
                for(int i=0;i<=last;i++)
                    Points[i]=Vector2.Lerp(from,to,Mathf.Lerp(i/(float)last,.5f,shrink));
                return;
            }
            Reel=Mathf.SmoothStep(0,1,(t-.13f)/.83f);
            Pop=Lift(t);
            // At release the cord is straight. The plug pops clear of the
            // socket and follows that line into the tunnel.
            var hitch=train.Attachment(plan.Distance);
            var front=Vector2.Lerp(hitch,train.Track.Exit,Mathf.SmoothStep(0,1,(t-.07f)/.5f));
            var span=(train.Outlet-front)*(1-Reel);
            float lift=Pop*(24+12*Mathf.Sin(Reel*Mathf.PI));
            for(int i=0;i<=last;i++)
            {
                float u=i/(float)last;
                Points[i]=front+span*u+Vector2.down*(lift*u*u);
            }
        }
    }
}
