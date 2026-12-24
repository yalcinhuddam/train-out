using System.Collections.Generic;
using UnityEngine;

namespace TrainOut
{
    public sealed partial class Playfield
    {
        sealed class Mark
        {
            public MeshRenderer Icon;
            public Piece Source;
            public bool Crossing;
            public float Age,Delay,Scale;
        }
        internal const float MarkDuration=.448f;
        const float IconScale=2f;
        readonly List<Mark> marks=new List<Mark>();
        Mesh crossMesh;
        Material crossMaterial;

        Mark MakeMark()
        {
            if(!crossMesh)
            {
                crossMesh=kit.NewMesh("Impact cross");
                crossMesh.vertices=new[]{new Vector3(-.76f,-.76f),new Vector3(.76f,-.76f),
                    new Vector3(-.76f,.76f),new Vector3(.76f,.76f)};
                // Local distances must survive Unity batching several icons into world space.
                crossMesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};
                crossMesh.triangles=new[]{0,2,1,1,2,3};
                crossMaterial=kit.Own(new Material(Resources.Load<Shader>("TrainOut/ImpactCross")));
            }
            var mark=new Mark{Icon=kit.Draw(null,crossMesh)};
            mark.Icon.sharedMaterial=crossMaterial;
            marks.Add(mark);
            return mark;
        }

        // Contact spacing uses the base width, independent of the icon's visual scale.
        static float Width(Camera lens)
        {
            float span=2*lens.orthographicSize*Mathf.Min(1,lens.aspect);
            return Mathf.Clamp(.365f,Mathf.Min(.7f,span*.026f),span*.113f);
        }

        void Pose(Mark mark,Camera lens)
        {
            float age=mark.Age-mark.Delay;
            float pop=Mathf.SmoothStep(0,1,age/.074f);
            float bounce=1.17f-.17f*Mathf.SmoothStep(0,1,(age-.074f)/.078f);
            float fade=Mathf.SmoothStep(0,1,(mark.Age-(MarkDuration-.18f))/.18f);
            var t=mark.Icon.transform;
            t.rotation=lens.transform.rotation*Quaternion.AngleAxis(11*Mathf.Sin(age*39)*Mathf.Exp(-6*age),Vector3.forward);
            t.localScale=Vector3.one*(mark.Scale*IconScale*Width(lens)*pop*bounce*(1-.32f*fade));
            kit.Effect(mark.Icon,"_Opacity",1-fade);
        }

        internal void TickMarks(float dt,Camera lens)
        {
            foreach(var mark in marks)
            {
                if(!mark.Icon.enabled) continue;
                mark.Age+=dt;
                if(mark.Age>=MarkDuration) mark.Icon.enabled=false;
                else Pose(mark,lens);
            }
        }

        void ShowMark(Piece source,bool crossing,Vector2 point,float age,Camera lens,float scale=1)
        {
            Mark free=null,mark=null;
            foreach(var slot in marks)
            {
                if(!slot.Icon.enabled) free=slot;
                else if(slot.Source==source && slot.Crossing==crossing) { mark=slot; break; }
            }
            // A snag can form partway through the push. Give it its own pop.
            if(mark==null)
            {
                mark=free??MakeMark();
                mark.Delay=crossing ? Mathf.Max(age-.025f,0) : 0;
            }
            mark.Scale=scale;
            mark.Age=age;
            mark.Source=source;
            mark.Crossing=crossing;
            mark.Icon.enabled=true;
            mark.Icon.transform.position=At(point);
            Pose(mark,lens);
        }

        // The solver samples a coarser wire. Project the displaced contact back onto
        // the actual smoothed cord, including its curved controller and cab ends.
        static int OnCord(Vector2[] path,Vector2 target,out Vector2 point)
        {
            point=path[0];
            float best=float.PositiveInfinity;
            int segment=1;
            for(int i=1;i<path.Length;i++)
            {
                var d=path[i]-path[i-1];
                float t=Mathf.Clamp01(Vector2.Dot(target-path[i-1],d)/Mathf.Max(.0001f,d.sqrMagnitude));
                var candidate=path[i-1]+d*t;
                float distance=(target-candidate).sqrMagnitude;
                if(distance>=best) continue;
                best=distance;
                point=candidate;
                segment=i;
            }
            return segment;
        }

        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;

        // Only the two cords involved in a failed move are candidates. Walk
        // along the pressed section in both directions, ignoring unrelated loops.
        static bool Snag(Vector2[] wire,int segment,Vector2 point,Vector2[] other,float spacing,out Vector2 knot)
        {
            knot=default;
            float best=CableImpact.BendReach;
            for(int step=-1;step<=1;step+=2)
            {
                float arc=0;
                var a=point;
                for(int i=step<0 ? segment-1 : segment;i>=0 && i<wire.Length && arc<best;i+=step)
                {
                    var d=wire[i]-a;
                    float length=d.magnitude;
                    for(int j=1;j<other.Length;j++)
                    {
                        var e=other[j]-other[j-1];
                        float det=Cross(d,e);
                        if(Mathf.Abs(det)<.0001f) continue;
                        var delta=other[j-1]-a;
                        float t=Cross(delta,e)/det;
                        if(t<0 || t>1 || arc+length*t>=best) continue;
                        float u=Cross(delta,d)/det;
                        if(u<0 || u>1) continue;
                        var hit=a+d*t;
                        if((hit-point).sqrMagnitude<spacing*spacing) continue;
                        best=arc+length*t;
                        knot=hit;
                    }
                    arc+=length;
                    a=wire[i];
                }
            }
            return best<CableImpact.BendReach;
        }

        internal void MarkBlock(Piece moving,Move plan,CableImpact impact,float age,Camera lens)
        {
            var wire=Trains[plan.Obstacle].Cord.Path;
            var target=plan.WirePoint+(impact?.Displacement(plan.WireIndex)??Vector2.zero);
            int segment=OnCord(wire,target,out var point);
            ShowMark(moving,false,point,age,lens);
            if(Snag(wire,segment,point,Trains[moving].Cord.Path,Width(lens)*120,out var knot))
                ShowMark(moving,true,knot,age,lens);
        }
    }
}
