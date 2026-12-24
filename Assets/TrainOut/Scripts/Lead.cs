using UnityEngine;

namespace TrainOut
{
    // The tube and shadow share the same path, including the guided exit.
    public sealed class Lead
    {
        public const int Sides=12;
        const float Radius=.044f;
        const float ShadowRadius=Radius*2.8f;
        readonly Piece piece;
        readonly Mesh tube, shade;
        readonly Color32[] colors;
        readonly CableGuide guide;
        CableClearance clearance;
        internal float PadDistance=>guide.PadDistance;
        readonly Vector3[] vertices,normals,centres,strip,ground;
        static readonly Vector3 view=Quaternion.Euler(Playfield.Angle,0,0)*Vector3.forward;
        readonly int count;
        public readonly MeshRenderer Renderer;
        readonly float height;
        internal Lead(ToyKit kit,Transform parent,Playfield field,Piece p,float height,CableGuide guide)
        {
            this.guide=guide;
            this.field=field;
            piece=p;
            this.height=height;
            tube=kit.NewMesh("Flex");
            shade=kit.NewMesh("Flex shadow");
            tube.MarkDynamic();
            shade.MarkDynamic();
            count=(p.Wire.Length-1)*2+1;
            arc=new float[p.Wire.Length];
            Path=new Vector2[count];
            source=new Vector2[p.Wire.Length];
            vertices=new Vector3[count*Sides];
            normals=new Vector3[vertices.Length];
            centres=new Vector3[count];
            strip=new Vector3[count*2];
            ground=new Vector3[count];
            colors=new Color32[vertices.Length];
            var finish=new Vector2[vertices.Length];
            for(int i=0;i<finish.Length;i++)
                finish[i]=new Vector2(6,(i/Sides)/(float)(count-1));
            var uv=new Vector4[count*2];
            var triangles=new int[(count-1)*Sides*6];
            var st=new int[(count-1)*6];
            for(int j=0;j<count;++j)
            {
                for(int a=0;a<2;a++) uv[2*j+a]=new Vector4(a*2-1,0,.095f,0);
                if(j==count-1) continue;
                Quad(st,j*6,2*j,2*j+1,2);
                for(int k=0;k<Sides;k++)
                    Quad(triangles,(j*Sides+k)*6,j*Sides+k,j*Sides+(k+1)%Sides,Sides);
            }
            Render();
            tube.uv2=finish;
            tube.triangles=triangles;
            shade.SetUVs(0,uv); shade.triangles=st;
            Renderer=kit.Draw(parent,tube);
            kit.Draw(parent,shade,true);
        }
        static void Quad(int[] a,int n,int x,int y,int stride)
        {
            a[n]=x; a[n+1]=y; a[n+2]=x+stride;
            a[n+3]=y; a[n+4]=y+stride; a[n+5]=x+stride;
        }
        // Sample the original puzzle curve by distance, keeping enough rings
        // for the bends at both sockets even on a long lead.
        readonly float[] arc;
        readonly Vector2[] source;
        internal readonly Vector2[] Path;
        readonly Playfield field;

        Vector2 Sample(float distance,Vector2[] curve=null)
        {
            curve??=source;
            int i=System.Array.BinarySearch(arc,distance);
            if(i>=0) return curve[i];
            i=Mathf.Clamp(~i,1,source.Length-1);
            return Vector2.Lerp(curve[i-1],curve[i],Mathf.InverseLerp(arc[i-1],arc[i],distance));
        }

        static Vector2 Cubic(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float t)
        {
            float u=1-t;
            return a*(u*u*u)+b*(3*u*u*t)+c*(3*u*t*t)+d*(t*t*t);
        }

        const int BendRings=28;
        // Keep each wrap on its chosen side of the housing until the lead
        // unwinds. The direction of the distant span can change mid-turn.
        float trainSide,otherSide;
        Vector2 previousBack;
        internal float ControllerSide=>otherSide;
        void Bend(int start,int step,Vector2 socket,Vector2 outward,float reach,bool pad,float influence,Vector2[] rest)
        {
            float Distance(float t)=>start==0 ? reach*t : arc[arc.Length-1]-reach*t;
            Vector2 join=Sample(Distance(1));
            Vector2 tangent=(join-Sample(Distance(.93f))).normalized;
            // A pushed span can cross the socket's centreline. Choose the
            // wrap from the unloaded route, but flex towards the moving join.
            Vector2 delta=Sample(Distance(1),rest)-socket;
            float along=Vector2.Dot(delta,outward);
            Vector2 side=Vector2.Perpendicular(outward);
            float across=Vector2.Dot(delta,side);
            float tight=Mathf.Clamp01(reach/100);
            // A lead that doubles back first clears the wheels or the handgrip.
            float turn=Mathf.SmoothStep(0,1,(20-along)/100)*tight;
            if(pad) turn*=Mathf.SmoothStep(0,1,(130-Mathf.Abs(across))/70);
            ref float winding=ref (start==0 ? ref trainSide : ref otherSide);
            if(winding==0 || turn*influence<.01f) winding=Mathf.Sign(across);
            side*=winding;
            float width=(pad ? 68 : 60)*tight;
            var corner=socket+side*width-outward*(pad?12:40)*tight;
            float handle=Mathf.Min(reach*.38f,54);
            for(int k=0;k<BendRings;k++)
            {
                float t=k/(float)BendRings;
                var point=Cubic(socket,socket+outward*handle,join-tangent*handle,join,t);
                if(turn>0)
                {
                    var arcPoint=t<.5f
                        ? Cubic(socket,socket+outward*width*.76f,corner+outward*width*.82f,corner,2*t)
                        : Cubic(corner,corner-outward*handle*.70f,join-tangent*handle*.68f,join,2*t-1);
                    point=Vector2.Lerp(point,arcPoint,turn);
                }
                Path[start+k*step]=Vector2.Lerp(Sample(Distance(t)),point,influence);
            }
            Path[start]=socket;
            // Keep a short lead pointing out of the housing even when the
            // next section of the route bends back towards it.
            for(int i=1;i<=6;i++)
            {
                int j=start+i*step;
                float projection=Vector2.Dot(Path[j]-socket,outward);
                float clearance=Mathf.Min(reach*.16f,13)*Mathf.Sin(i*Mathf.PI/7)*influence;
                Path[j]+=outward*Mathf.Max(0,clearance-projection);
            }
        }

        // A long lead can bow far beyond the board during a clear move.
        // Ease just the excess back towards the span between the sockets.
        // Keep the camera fixed, and leave the contact geometry untouched.
        void FitLooseSpan()
        {
            var bounds=field.BoardBounds;
            float left=bounds.xMin-bounds.width*.01f;
            float right=bounds.xMax+bounds.width*.01f;
            int last=count-1;
            float scale=1;
            for(int i=1;i<last;i++)
            {
                float x=Path[i].x;
                if(x>=left && x<=right) continue;
                float chord=Mathf.Lerp(Path[0].x,Path[last].x,i/(float)last);
                float edge=x<left ? left : right;
                scale=Mathf.Min(scale,Mathf.InverseLerp(chord,x,edge));
            }
            if(scale>=1) return;
            for(int i=1;i<last;i++)
            {
                float chord=Mathf.Lerp(Path[0].x,Path[last].x,i/(float)last);
                float weight=Mathf.SmoothStep(0,1,Mathf.Min(i,last-i)/(float)BendRings);
                Path[i].x=Mathf.Lerp(Path[i].x,chord,(1-scale)*weight);
            }
        }

        public void Render(CableTow tow=null,CableImpact impact=null,float? after=null)
        {
            var train=field.Trains[piece];
            var mate=piece.Partner==null ? null : field.Trains[piece.Partner];
            var startHeight=train.Rear.y*100;
            var rear=Playfield.Project(train.Rear);
            var other=mate==null ? default : Playfield.Project(mate.Rear);
            if(after.HasValue && piece.RetrievalPath==null && !guide.OnFerry)
            {
                clearance??=new CableClearance(field,Path);
                clearance.Gather(field,piece);
            }
            var points=guide.Route(piece,tow,after,ref rear,ref other,after.HasValue?clearance:null);
            float releaseProgress=guide.Release;
            float pop=mate==null ? CableTow.Lift(releaseProgress) : 0;
            if(mate==null && (after>0 || releaseProgress>0))
            {
                field.AimPad(piece,releaseProgress,pop,after.Value,points);
                clearance?.Steer(train,releaseProgress);
            }
            int last=count-1;
            float exit=tow?.ExitProgress ?? 0;
            float fade=mate==null ? Mathf.SmoothStep(0,1,(6-PadDistance)/6)
                                   : Mathf.SmoothStep(0,1,(exit-.24f)/.48f);
            for(int i=0;i<source.Length;i++)
            {
                source[i]=points[i]+(impact?.Displacement(i) ?? Vector2.zero);
                if(i>0) arc[i]=arc[i-1]+Vector2.Distance(points[i],points[i-1]);
            }
            float length=arc[arc.Length-1], reach=Mathf.Min(155,length*.4f);
            for(int j=BendRings;j<=last-BendRings;j++)
                Path[j]=Sample(Mathf.Lerp(reach,length-reach,(j-BendRings)/(float)(last-2*BendRings)));

            // Keep the real mesh contacts, even through turns, recoil and pop.
            // Only hand the rear endpoint to the tunnel once it is out of view.
            var back=-piece.Track.Direction(piece.Start+(tow?.Distance??0));
            Bend(0,1,rear,back,reach,false,1-guide.Approach,points);
            float endHeight;
            if(mate!=null)
            {
                float travel=piece.Partner.Run*(tow?.Distance??0)/Mathf.Max(.001f,piece.Run);
                Bend(last,-1,other,-piece.Partner.Track.Direction(piece.Partner.Start+travel),reach,false,1-guide.MateApproach,points);
                endHeight=mate.Rear.y*100;
            }
            else
            {
                var jack=Playfield.Project(train.Jack);
                var direction=(jack-Playfield.Project(train.Controller.transform.position)).normalized;
                Bend(last,-1,jack,direction,reach,true,1-Mathf.SmoothStep(0,1,releaseProgress/.30f),points);
                endHeight=train.Jack.y*100;
            }
            // A long loop passing near a tunnel can switch guides much faster
            // than its sockets move. Limit the bend relative to those sockets,
            // leaving the endpoints exact and the final reel-in unrestricted.
            if(tow!=null && exit<.30f && tow.StepSeconds>0)
            {
                var oldRear=Playfield.Project(centres[0]);
                var frontShift=Path[0]-oldRear;
                // Carry the rear bend with the cab through sharp recoil turns.
                float cos=Vector2.Dot(previousBack,back);
                float sin=Vector2.Dot(Vector2.Perpendicular(previousBack),back);
                var backShift=Path[last]-Playfield.Project(centres[last]);
                float step=2400*tow.StepSeconds;
                float travel=frontShift.magnitude+backShift.magnitude;
                // Spread any remaining lag over the time left on a blocked
                // move, so the final idle render never snaps back to rest.
                float settle=tow.StepSeconds/(tow.StepSeconds+tow.ReturnRemaining);
                float release=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.14f,.30f,exit));
                for(int i=1;i<last;i++)
                {
                    float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(BendRings,last-BendRings,i));
                    var shift=Vector2.Lerp(frontShift,backShift,u);
                    var previous=Playfield.Project(centres[i]);
                    var origin=previous+shift;
                    if(i<BendRings && !after.HasValue)
                    {
                        var offset=previous-oldRear;
                        float weight=Mathf.SmoothStep(0,1,2f*(BendRings-i)/BendRings);
                        origin+=weight*((cos-1)*offset+sin*Vector2.Perpendicular(offset));
                    }
                    // A blocked train can cover most of a long track on recoil.
                    // Let the middle travel freely with the returning carriage.
                    float middle=4*u*(1-u);
                    float catchUp=settle*Vector2.Distance(origin,Path[i]);
                    var limited=Vector2.MoveTowards(origin,Path[i],Mathf.Max(step+travel*middle,catchUp));
                    Path[i]=Vector2.Lerp(limited,Path[i],release);
                }
            }
            previousBack=back;
            if(tow!=null && tow.Clear && exit==0)
                FitLooseSpan();
            // Fair the joins without moving either endpoint.
            for(int pass=0;pass<4;pass++)
            {
                var previous=Path[0];
                for(int i=1;i<last;i++)
                {
                    var current=Path[i];
                    Path[i]=current*.5f+(previous+Path[i+1])*.25f;
                    previous=current;
                }
            }
            if(after.HasValue) clearance?.Fit(Path,piece.Run-tow.Distance,exit,mate!=null);
            for(int j=0;j<count;j++)
            {
                float t=j/(float)last;
                var pt=Path[j];
                float lift=height+Mathf.Sin(t*Mathf.PI)*4+50*pop*t*t;
                lift=Mathf.Lerp(startHeight,lift,Mathf.SmoothStep(0,1,j/16f));
                lift=Mathf.Lerp(endHeight,lift,Mathf.SmoothStep(0,1,(last-j)/16f));
                centres[j]=Playfield.At(pt,lift);
                ground[j]=Playfield.At(pt,height*.58f+50*pop*t*t);
                ground[j].y=.002f;
            }
            for(int j=0;j<count;j++)
            {
                Vector3 dir=(centres[Mathf.Min(j+1,count-1)]-centres[Mathf.Max(j-1,0)]).normalized;
                Vector3 right=Vector3.Cross(-view,dir).normalized;
                Vector3 up=Vector3.Cross(dir,right);
                float radius=Radius*(1-fade);
                byte light=(byte)(255*guide.Light(Path[j]));
                if(impact!=null) radius*=1-.14f*Mathf.Clamp01(impact.Displacement(j/2).magnitude/62);
                for(int k=0;k<Sides;k++)
                {
                    float a=k*(2*Mathf.PI/Sides);
                    Vector3 n=right*Mathf.Cos(a)+up*Mathf.Sin(a);
                    vertices[j*Sides+k]=centres[j]+n*radius;
                    normals[j*Sides+k]=n;
                    colors[j*Sides+k]=new Color32(light,light,light,255);
                }
                var floor=ground[j]+new Vector3(.087f,0,-.04f);
                Vector3 along=ground[Mathf.Min(j+1,count-1)]-ground[Mathf.Max(j-1,0)];
                var spread=Vector3.Cross(Vector3.up,along).normalized*(ShadowRadius*(1-fade));
                strip[2*j]=floor-spread;
                strip[2*j+1]=floor+spread;
            }
            tube.vertices=vertices; tube.normals=normals;
            tube.colors32=colors;
            shade.vertices=strip;
            tube.RecalculateBounds(); shade.RecalculateBounds();
        }
    }
}
