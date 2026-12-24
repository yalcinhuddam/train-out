using UnityEngine;

namespace TrainOut
{
    // A single broad bend follows the nose. A short hold makes contact readable,
    // then the cord swings back as the train retreats.
    public sealed class CableImpact
    {
        public const float PressTime=.15f, Hold=.04f, ReturnTime=.275f, Duration=.51f;
        internal const float BendReach=215;
        const float Release=PressTime+Hold;
        readonly float[] weights;
        readonly Vector2 axis;
        readonly float approach, peak;
        readonly float recoil, rebound, recoilTime, reboundTime;
        float bend;
        public float TrainTravel { get; private set; }
        public float Deflection => Mathf.Abs(bend);
        public Vector2 Displacement(int index) => axis*(bend*weights[index]);

        public CableImpact(Piece train,Move hit,float incomingSpeed)
        {
            axis=train.Passage!=null ? Vector2.right : train.Track.Direction(train.Start+hit.Distance);
            approach=TrainTravel=hit.Distance;
            peak=Mathf.Lerp(55,62,Mathf.InverseLerp(200,1200,incomingSpeed));
            // On a short approach the returning nose still occupies the bend.
            // Leave half the gap free and delay both swings until it clears.
            recoil=Mathf.Min(peak*.27f,approach*.5f);
            rebound=recoil*(.12f/.27f);
            // SmoothStep(u) <= 3u² for the remaining fraction of the return.
            float clearance=(approach-recoil)/(approach+peak);
            float clearTime=ReturnTime*(1-Mathf.Sqrt(clearance/3));
            recoilTime=Release+Mathf.Max(.145f,clearTime);
            reboundTime=Mathf.Lerp(recoilTime,Duration,.11f/.175f);
            var wire=hit.Obstacle.RestWire;
            int contact=hit.WireIndex;
            weights=new float[wire.Length];
            // Measure along the actual cord so the other side of a loop stays put.
            for(int i=1;i<wire.Length;i++)
                weights[i]=weights[i-1]+Vector2.Distance(wire[i-1],wire[i]);
            float centre=weights[contact], total=weights[weights.Length-1];
            for(int i=1;i<wire.Length-1;i++)
            {
                float reach=Mathf.Min(BendReach,i<contact?centre:total-centre);
                float t=Mathf.Abs(weights[i]-centre)/Mathf.Max(.001f,reach);
                weights[i]=1-Mathf.SmoothStep(0,1,(t-.07f)/.93f);
            }
            weights[weights.Length-1]=0;
        }

        public void AdvanceTo(float seconds)
        {
            float t=Mathf.Clamp01(seconds/PressTime);
            float push=peak*t*(2-t);
            float back=Mathf.SmoothStep(0,1,(seconds-Release)/ReturnTime);
            TrainTravel=(approach+push)*(1-back);
            float swing;
            if(seconds<=recoilTime)
                swing=Mathf.SmoothStep(push,-recoil,(seconds-Release)/(recoilTime-Release));
            else if(seconds<reboundTime)
                swing=Mathf.SmoothStep(-recoil,rebound,(seconds-recoilTime)/(reboundTime-recoilTime));
            else
                swing=Mathf.SmoothStep(rebound,0,(seconds-reboundTime)/(Duration-reboundTime));
            bend=Mathf.Max(TrainTravel-approach,swing);
            if(seconds>=Duration) bend=TrainTravel=0;
        }
    }
}
