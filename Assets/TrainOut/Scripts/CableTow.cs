using UnityEngine;

namespace TrainOut
{
    // The plug stays pinned until the last bit of slack has been pulled out.
    public sealed class CableTow
    {
        readonly Piece train;
        readonly Move plan;
        readonly CableImpact impact;
        const float TautHold=.055f;
        readonly int last;
        readonly float period, swing;
        public readonly Vector2[] Points;
        public readonly float TravelTime, Duration;
        float elapsed;
        internal float StepSeconds { get; private set; }
        internal bool Clear=>plan.Clear;
        internal float ReturnRemaining=>plan.Clear ? float.PositiveInfinity : Mathf.Max(0,TravelTime+Duration-elapsed);
        public float Distance { get; private set; }
        public float ExitProgress { get; private set; }
        public float Pop { get; private set; }
        public float Reel { get; private set; }
        public Vector2 Plug => Points[last];
        public Vector2 PlugDirection => (Points[last-1]-Plug).normalized;
        public static float TravelSeconds(float distance) => .135f+distance/880f;

        // Keep rolling through the portal. Only the cable stops at its reach limit.
        const float ExitSlope=.68f;
        public float RunOut(float after)=>after*ExitSlope*plan.Distance/TravelTime;

        public static float ClearProgress(float t)
        {
            if(t>=1) return 1;
            return t*(.52f+t*((1.96f-ExitSlope)-(1.48f-ExitSlope)*t));
        }

        public CableTow(Piece piece,Move move,CableImpact obstacle)
        {
            train=piece;
            plan=move;
            impact=obstacle;
            TravelTime=TravelSeconds(Mathf.Max(move.Distance,piece.Partner?.Run??0));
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
            else Duration=impact!=null?CableImpact.Duration:.36f;
        }

        public void AdvanceTo(float seconds)
        {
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
            if(plan.Clear && after>TautHold)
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
            if(plan.Clear)
                return plan.Distance*ClearProgress(t);
            if(t<=1) return plan.Distance*t*(.52f+.48f*t);
            float after=seconds-TravelTime;
            if(impact!=null)
            {
                impact.AdvanceTo(after);
                return impact.TrainTravel;
            }
            float kick=Mathf.Sin(Mathf.Clamp01(after/.19f)*Mathf.PI);
            return (plan.Distance+kick*8)*(1-Mathf.SmoothStep(0,1,(after-.072f)/.245f));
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
            float rise=Mathf.Clamp01(t/.2f);
            float overshoot=1-rise;
            Pop=(1+overshoot*overshoot*(2.1f-3.1f*overshoot))*(1-Mathf.SmoothStep(0,1,(t-.70f)/.26f));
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
