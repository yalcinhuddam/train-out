using UnityEngine;

namespace TrainOut
{
    public sealed partial class Playfield
    {
        // All motion here is cosmetic. The puzzle, tap targets and cable
        // collision samples stay in board space.
        float clock;

        struct Puff
        {
            public MeshRenderer Shape;
            public Vector3 From,Drift;
            public float Life,Age,Radius;
        }
        readonly Puff[] puffs=new Puff[48];
        int cursor;
        Mesh cloud;
        void Dust(Vector3 from,int count,bool steam=false)
        {
            if(!cloud) cloud=RockKit.Round(kit,"Toy puff",2,0,0);
            for(int j=0;j<count;j++)
            {
                ref Puff p=ref puffs[cursor];
                cursor=(cursor+1)%puffs.Length;
                if(!p.Shape) p.Shape=kit.Draw(null,cloud);
                kit.Tint(p.Shape,steam ? new Color32(207,225,239,255) : new Color32(231,210,181,255));
                p.From=from;
                p.Shape.enabled=true;
                p.Shape.transform.position=from;
                p.Shape.transform.localScale=Vector3.one*.014f;
                float side=(j%2==0 ? 1 : -1)*(.15f+.06f*j);
                // The second pair rises above the first instead of hiding behind it.
                float rise=steam && j>=2 ? .225f : .11f;
                p.Drift=BoardPlane*new Vector3(side*(steam ? .57f : 1),rise,steam ? .26f+.08f*j : .04f*j);
                p.Life=steam ? .36f : .24f;
                p.Radius=steam ? .080f-.018f*(j%2) : .043f+.006f*j;
                p.Age=0;
            }
        }

        void UpdateDetails(float dt)
        {
            clock+=dt;
            if(board.Passage!=null) TickPortals(dt);
            float phase=clock%5.6f;
            kit.Solid.SetFloat("_RailLight",phase<2 ? 18*(phase-1) : -100);
            foreach(var portal in portals.Values)
            {
                if(portal.Shake<=0) continue;
                portal.Shake=Mathf.Max(0,portal.Shake-dt);
                float s=portal.Shake/.18f;
                portal.Root.position=portal.Rest+BoardPlane*Vector3.right*(.024f*s*Mathf.Sin(s*4*Mathf.PI));
            }
            for(int i=0;i<puffs.Length;i++)
            {
                ref Puff p=ref puffs[i];
                if(!p.Shape || !p.Shape.enabled) continue;
                p.Age+=dt;
                float t=p.Age/p.Life;
                if(t>=1) { p.Shape.enabled=false; continue; }
                p.Shape.transform.position=p.From+p.Drift*(t*(2-t));
                p.Shape.transform.localScale=Vector3.one*(p.Radius*Mathf.Sin(Mathf.PI*t));
            }
        }

        // One spring cycle combines a broad lateral roll with a smaller,
        // delayed nod that reads even when the engine is exactly side-on.
        internal static Quaternion BodyRock(float time,float weight)
        {
            if(weight<=0) return Quaternion.identity;
            float phase=time*(2*Mathf.PI*2.55f);
            float roll=4.8f*Mathf.Sin(phase);
            float nod=2.45f*Mathf.Sin(phase-1.16f);
            return Quaternion.AngleAxis(nod*weight,Vector3.forward)*
                   Quaternion.AngleAxis(roll*weight,Vector3.right);
        }

        internal void Drive(Piece p,CableTow tow,float time,float runOut)
        {
            var v=Trains[p];
            float prev=time-tow.StepSeconds;
            float end=tow.TravelTime;
            float after=time-end;
            bool Cross(float at)=>prev<at && time>=at;
            float pull=5.5f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(time/.095f));
            float bob=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.055f,.19f,time));
            var direction=p.Track.Direction(Mathf.Min(p.Track.Length,p.Start+tow.Distance));
            v.Paint.transform.localPosition=v.Rest+(At(p.Home-direction*pull)-At(p.Home))+Vector3.up*(.035f*bob);
            v.Paint.transform.rotation=RailPose(p.Track,direction)*Quaternion.AngleAxis(2.1f*bob-.38f*pull,Vector3.forward);
            float slip=tow.Clear ? 0 : 19*Mathf.Sin(Mathf.PI*Mathf.Clamp01(after/.17f));
            var portal=portals[p.Passage?.Destination??p.Track];
            float left=(p.Passage?.Length??p.Run)+portal.Offset-tow.Distance-runOut-(v.Hitch ? RailFerry.Spacing : 0);
            float weight=Mathf.SmoothStep(0,1,time/.105f);
            if(tow.Docking) weight*=Mathf.SmoothStep(0,1,-after/.13f);
            else if(tow.Clear)
            {
                // Keep a full beat on short runs, then settle before the cab reaches the arch.
                float fade=Mathf.Clamp(p.Run*.25f,36,94);
                weight*=Mathf.SmoothStep(0,1,(left-42)/fade);
            }
            else weight*=Mathf.SmoothStep(0,1,tow.Distance/65f)*Mathf.SmoothStep(0,1,tow.ReturnRemaining/.13f);
            var rock=BodyRock(time,weight);
            Roll(p,tow.Distance+runOut+slip,rock);

            if(tow.Clear && left<38 && !v.Arrived)
            {
                portal.Shake=.18f;
                v.Arrived=true;
            }
            if(after<0 && left>62 && (p.Passage==null || tow.Distance<p.Run-62 || tow.Distance>p.Passage.Transfer+60) && (Cross(.07f) || (int)(time/.24f)>(int)(prev/.24f)))
                Dust(v.Paint.transform.TransformPoint(ToyKit.SteamOutlet(p.Track.Vertical,rock)),4,true);
            if(p.Follower) return;
            // Tie the clacks to distance along the track, including bends.
            // Skip any joints passed in a single slow frame.
            const float joint=116;
            if(after<0 && left>30 && (int)(tow.Distance/joint)>(int)(tow.PreviousDistance/joint))
            {
                float speed=(tow.Distance-tow.PreviousDistance)/Mathf.Max(tow.StepSeconds,.001f);
                kit.Sound?.Play(Cue.Wheel,p.Paint,Mathf.Lerp(.82f,1.13f,speed/900));
            }
            if(v.Pad && prev<.135f)
            {
                float press=Mathf.Sin(Mathf.PI*Mathf.Clamp01(time/.089f));
                float rebound=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.089f,.135f,time));
                PosePad(v,p.Outlet,0,0);
                v.Pad.position+=Vector3.up*(.033f*rebound-.058f*press);
                kit.Effect(v.Controller,"_Button",press);
            }
            if(!tow.Clear)
            {
                if(Cross(end)) kit.Sound?.Play(tow.ReturnsFromCable ? Cue.Cable : Cue.Bump);
                if(tow.ReturnsFromCable && Cross(end+CableImpact.PressTime+CableImpact.Hold))
                    kit.Sound?.Play(Cue.Rebound);
                return;
            }
            if(tow.Docking) return;
            kit.Effect(v.Cord.Renderer,"_Sweep",Mathf.Lerp(-.12f,1.12f,(after+.16f)/.215f));
            if(v.Pad && Cross(end+.055f))
            {
                Dust(v.PadShadow.position,4);
                kit.Sound?.Play(Cue.Pop,p.Paint);
            }
        }
    }
}
