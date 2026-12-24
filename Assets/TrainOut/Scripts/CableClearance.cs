using UnityEngine;

namespace TrainOut
{
    // Clearance in the projected playfield, in the same units as the rails.
    // Only the rendered departure changes. Puzzle.Probe still sees the resting lead.
    internal sealed class CableClearance
    {
        struct Body
        {
            public Vector2 Centre;
            public float Radius;
        }
        readonly Body[] bodies;
        int used;
        readonly Vector2[] redistributed;
        readonly float[] distances;
        readonly Vector2[] saved;
        bool locked,pulling;
        float turn;

        public CableClearance(Playfield field,Vector2[] initial)
        {
            bodies=new Body[2*field.Trains.Count];
            distances=new float[initial.Length];
            redistributed=new Vector2[initial.Length];
            saved=(Vector2[])initial.Clone();
        }

        public void Gather(Playfield field,Piece owner)
        {
            used=0;
            foreach(var entry in field.Trains)
            {
                var p=entry.Key;
                if(p==owner || p==owner.Partner || p.Gone) continue;
                var v=entry.Value;
                if(!v.Group.gameObject.activeSelf) continue;
                if(v.Chassis.gameObject.activeSelf)
                    bodies[used++]=new Body{Centre=p.Home+Playfield.Project(v.Chassis.position)-Playfield.Project(v.Home),Radius=68*p.Track.Gauge};
                if(v.Controller!=null)
                    bodies[used++]=new Body{Centre=Playfield.Project(v.Controller.transform.position),Radius=54};
            }
        }

        // During the initial turn, a corner of the pad sweeps farther than
        // its jack. Offset both the pad and its shadow, then bind to the actual jack.
        public void Steer(Playfield.View view,float release)
        {
            if(release<=0 || used==0) return;
            var origin=Playfield.Project(view.Controller.transform.position);
            var axis=(Playfield.Project(view.Controller.transform.position+view.Controller.transform.right)-origin).normalized;
            var centre=origin;
            for(int pass=0;pass<3;pass++)
            for(int k=0;k<used;k++)
            {
                var body=bodies[k];
                var delta=centre-body.Centre;
                float along=Mathf.Clamp(Vector2.Dot(delta,axis),-25,25);
                var off=delta-along*axis;
                float limit=body.Radius+26;
                if(off.sqrMagnitude>=limit*limit) continue;
                centre+=(limit-off.magnitude)*off.normalized;
            }
            var shift=Playfield.At(centre)-Playfield.At(origin);
            view.Pad.position+=shift;
            view.PadShadow.position+=shift;
        }

        // Keep the lead on the side of the obstacle on which it started.
        // Once the free curve would hit something, pull the existing curve
        // from the two sockets instead of interpolating through the board.
        static Rect Bounds(Vector2[] path,float margin)
        {
            Vector2 lo=path[0],hi=path[0];
            for(int i=1;i<path.Length;i++)
            {
                lo=Vector2.Min(lo,path[i]);
                hi=Vector2.Max(hi,path[i]);
            }
            return Rect.MinMaxRect(lo.x-margin,lo.y-margin,hi.x+margin,hi.y+margin);
        }

        bool Near(Vector2[] path,float margin)
        {
            var box=Bounds(path,margin+106);
            for(int k=0;k<used;k++)
            {
                var c=bodies[k].Centre;
                if(!box.Contains(c)) continue;
                float radius=bodies[k].Radius+margin;
                for(int i=1;i<path.Length;i++)
                {
                    var a=path[i-1]-c;
                    var v=path[i]-path[i-1];
                    float u=Mathf.Clamp01(-Vector2.Dot(a,v)/Mathf.Max(.001f,v.sqrMagnitude));
                    if((a+v*u).sqrMagnitude<radius*radius) return true;
                }
            }
            return false;
        }

        // Redistribute samples by distance as the hitch travels. Endpoints
        // stay attached even when the train rounds a corner at low frame rates.
        void Resample(Vector2[] p)
        {
            int end=p.Length-1;
            for(int i=1;i<=end;i++)
                distances[i]=distances[i-1]+Vector2.Distance(p[i],p[i-1]);
            int j=1;
            for(int i=1;i<end;i++)
            {
                float d=distances[end]*i/end;
                while(j<end && distances[j]<d) j++;
                redistributed[i]=Vector2.Lerp(p[j-1],p[j],Mathf.InverseLerp(distances[j-1],distances[j],d));
            }
            System.Array.Copy(redistributed,1,p,1,end-1);
        }

        void Relax(Vector2[] p,float margin,int passes)
        {
            int end=p.Length-1;
            var box=Bounds(p,2*(margin+106));
            for(int pass=0;pass<passes;pass++)
            {
                var a=p[0];
                int stride=pass<passes/2 ? 4 : 1;
                for(int i=1;i<end;i++)
                {
                    int span=Mathf.Min(stride,Mathf.Min(i,end-i));
                    Vector2 q=p[i];
                    p[i]=q*.5f+(p[i+span]+(span==1?a:p[i-span]))*.25f;
                    a=q;
                }
                for(int k=0;k<used;k++)
                {
                    var c=bodies[k].Centre;
                    if(!box.Contains(c)) continue;
                    float r=bodies[k].Radius+margin;
                    float fromStart=(p[0]-c).magnitude,fromEnd=(p[end]-c).magnitude;
                    for(int i=1;i<end;i++)
                    {
                        var off=p[i]-c;
                        if(off.sqrMagnitude>=r*r) continue;
                        float radius=Mathf.Min(r,Mathf.Min(fromStart+i*6,fromEnd+(end-i)*6));
                        if(off.sqrMagnitude<radius*radius)
                            p[i]=c+off.normalized*radius;
                    }
                }
            }
        }

        // Follow the existing curve as tension builds. The end of the
        // original path stays at the outlet, even after its visible tip
        // starts to move. CableGuide cuts the excess off by arc length.
        public bool Guide(Vector2 rear,Vector2 tip,float remaining,float exit,Vector2[] path,out int end)
        {
            end=saved.Length-1;
            if(!pulling) return false;
            if(!locked)
            {
                saved[0]=rear;
                saved[end]=tip;
                Resample(saved);
                Relax(saved,60*Mathf.SmoothStep(0,1,(310-remaining)/285),8);
                locked=exit>0;
            }
            System.Array.Copy(saved,path,end+1);
            return true;
        }

        public float Release(float excess,float exit,float dt)
        {
            float target=.30f*Mathf.SmoothStep(0,1,(excess+45)/45);
            turn=Mathf.Max(turn,Mathf.Min(target,turn+dt*2.6f));
            return Mathf.Lerp(turn,1,exit);
        }

        public void Fit(Vector2[] path,float remaining,float exit,bool paired)
        {
            if(used==0 && !pulling) return;
            float margin=paired ? 0 : 60*Mathf.SmoothStep(0,1,(310-remaining)/285);
            if(!pulling && Near(path,margin+12)) pulling=true;
            if(paired && pulling && exit==0)
            {
                System.Array.Copy(saved,1,path,1,path.Length-2);
                Resample(path);
                Relax(path,0,8);
            }
            else if(pulling && Near(path,0)) Relax(path,0,5);
            if(!pulling || paired) System.Array.Copy(path,saved,path.Length);
        }
    }
}
