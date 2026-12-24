using System.Collections.Generic;
using UnityEngine;

namespace TrainOut
{
    public sealed partial class Playfield
    {
        readonly List<RailRoll> rolls=new List<RailRoll>();
        Material trailMaterial;
        Track queuedRail;
        public bool RollingRails {get;private set;}

        // The last controller is already inside. Other tracks can still play,
        // and a Sync from another exit must not hide this arch mid-roll.
        internal void StartRoll(Track track,bool continuing=false)
        {
            var route=board.Passage;
            if(route!=null && track==route.Engine.Track && board.Empty(route.Destination))
                queuedRail=route.Destination;
            var roll=rolls.Find(r=>!r.Active);
            if(roll==null)
            {
                if(!trailMaterial) trailMaterial=kit.Own(new Material(Resources.Load<Shader>("TrainOut/RailTrail")));
                rolls.Add(roll=new RailRoll(kit,trailMaterial));
            }
            roll.Begin(track,portals[track],route?.Engine.Track==track,
                continuing ? route.Engine.Track.Length*.01f : 0,continuing ? gates.Exit : default);
            RollingRails=true;
        }

        void UpdateRolls(float dt)
        {
            if(!RollingRails) return;
            RollingRails=false;
            foreach(var roll in rolls)
            {
                if(roll.Active) roll.Advance(dt,this);
                RollingRails|=roll.Active;
            }
            // Keep the downstream track intact until the inlet has actually
            // closed. Reuse the finished roller before exposing an idle frame.
            if(queuedRail!=null && !portals[board.Passage.Engine.Track].Rolling)
            {
                var next=queuedRail;
                queuedRail=null;
                Paths[next].gameObject.SetActive(false);
                StartRoll(next,true);
                gates.Glow=1;
            }
        }

        // Reuse the two dynamic meshes across exits. The board's static
        // meshes and its camera bounds are never edited by the animation.
        sealed class RailRoll
        {
            const float RailHeight=.14f, Core=.095f, Pitch=.185f/(2*Mathf.PI);
            const float CloseTime=.17f, MaxRadius=.38f;
            const float TrailScale=1.15f;
            const int Sides=12;
            readonly ToyKit kit;
            readonly Mesh mesh,shadow,ribbon;
            readonly MeshRenderer surface,contact,trail;
            float trailEnd;
            readonly Vector3[] tieVertices,tieNormals;
            readonly int[] tieIndices;
            readonly Color32[] tieColors;
            readonly List<Vector3> vertices=new List<Vector3>(),normals=new List<Vector3>(),shade=new List<Vector3>();
            readonly List<Color32> colors=new List<Color32>();
            readonly List<Vector2> finish=new List<Vector2>();
            readonly List<Vector4> fades=new List<Vector4>();
            readonly List<int> triangles=new List<int>(),patches=new List<int>();
            readonly Vector2[] circle=new Vector2[Sides];
            Track track;
            Portal portal;
            float elapsed,duration,travel,units,baseZ,dustAt;
            float carried;
            bool emerging;
            int previous;
            public bool Active=>portal!=null;

            public RailRoll(ToyKit kit,Material trailMaterial)
            {
                this.kit=kit;
                mesh=kit.NewMesh("Rolling rail");
                shadow=kit.NewMesh("Rolling rail contact");
                mesh.MarkDynamic();
                shadow.MarkDynamic();
                surface=kit.Draw(null,mesh);
                contact=kit.Draw(null,shadow,true);
                ribbon=kit.NewMesh("Rail trail");
                trail=kit.Draw(null,ribbon);
                trail.sharedMaterial=trailMaterial;
                var tie=kit["Sleeper"];
                tieVertices=tie.vertices;
                tieNormals=tie.normals;
                tieIndices=tie.triangles;
                tieColors=tie.colors32;
                for(int i=0;i<Sides;i++)
                {
                    float angle=2*Mathf.PI*i/Sides;
                    circle[i]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                }
            }

            public void Begin(Track path,Portal exit,bool violetExit,float wound,Vector4 outlet)
            {
                track=path;
                portal=exit;
                carried=wound;
                emerging=carried>0;
                portal.Rolling=true;
                elapsed=0;
                dustAt=.05f;
                baseZ=track.Straight ? (track.Vertical ? -.17f : -.22f) : -.2f;
                units=track.Straight ? Vector3.Distance(At(track.Start),At(track.Exit))/track.Length : .01f;
                travel=track.Length+exit.Offset;
                duration=Mathf.Clamp(.395f+.025f*travel*units,.46f,.79f);
                kit.Sound?.Play(Cue.Roll,speed:.62f*TrainGame.AnimationSpeed/duration);
                surface.sharedMaterial=kit.Solid;
                contact.sharedMaterial=kit.Soft;
                surface.enabled=contact.enabled=true;
                if(emerging)
                {
                    kit.Enter(surface,outlet,false);
                    kit.Enter(contact,outlet,true);
                }
                kit.Effect(surface,"_PortalLight",emerging || violetExit ? 1 : 0);
                WriteTrail();
                trail.enabled=false;
                Draw(Front(0));
            }

            float Front(float t)
            {
                // Lift the first few sleepers gently, keep momentum as
                // the last turn runs through the portal's clipping plane.
                float front=(travel+78)*t*(.45f+t*(1.55f-t));
                return carried>0 ? front-38*(1-t) : front;
            }

            // Use distance along the rail so the tail follows bends and stays
            // short even as the roller accelerates. Convert board distances to world units.
            void WriteTrail()
            {
                vertices.Clear();
                fades.Clear();
                triangles.Clear();
                float length=Mathf.Min(travel,portal.RailLength);
                float tail=TrailScale*Mathf.Min(276f,length*.468f);
                trailEnd=length+tail;
                int steps=track.Straight ? 1 : Mathf.Max(4,Mathf.CeilToInt(length/12));
                for(int i=0;i<=steps;i++)
                {
                    float s=length*i/steps;
                    var centre=Ground(s)+Vector3.up*RailHeight;
                    var side=Pose(s)*Vector3.forward;
                    int n=vertices.Count;
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        vertices.Add(centre+side*(sign*.50f));
                        fades.Add(new Vector4(sign,100f/tail,s*.01f,(length-s)*.01f));
                    }
                    if(n>0)
                    {
                        triangles.Add(n-2); triangles.Add(n); triangles.Add(n-1);
                        triangles.Add(n-1); triangles.Add(n); triangles.Add(n+1);
                    }
                }
                ribbon.Clear();
                ribbon.SetVertices(vertices);
                ribbon.SetUVs(0,fades);
                ribbon.SetTriangles(triangles,0);
            }

            public void Advance(float dt,Playfield field)
            {
                elapsed+=dt;
                // Let even the longest tail clear the mouth before the arch closes.
                float front=elapsed<duration ? Front(elapsed/duration)
                    : Front(1)+Mathf.Max((travel+78)/duration,(trailEnd-Front(1))/CloseTime)*(elapsed-duration);
                trail.enabled=front>0 && front<trailEnd;
                if(trail.enabled) kit.Effect(trail,"_Progress",front*.01f);
                if(elapsed<duration)
                {
                    if(emerging && front>86)
                    {
                        emerging=false;
                        surface.sharedMaterial=kit.Solid;
                        contact.sharedMaterial=kit.Soft;
                        kit.Effect(surface,"_PortalLight",0);
                    }
                    Draw(front);
                    if(elapsed>=dustAt && front>=0 && front<travel-45)
                    {
                        field.Dust(Ground(front),2);
                        dustAt=elapsed+.11f;
                    }
                    return;
                }
                if(surface.enabled && (field.queuedRail==null || track!=field.board.Passage.Engine.Track))
                    kit.Sound?.Feel(Haptic.Light);
                surface.enabled=contact.enabled=false;
                float close=(elapsed-duration)/CloseTime;
                float squeeze=Mathf.Sin(Mathf.PI*Mathf.Clamp01(close/.42f));
                float size=1-Mathf.SmoothStep(0,1,(close-.32f)/.68f);
                portal.Root.localScale=new Vector3(1+.09f*squeeze,1,1-.16f*squeeze)*(size*track.Gauge);
                if(close<1) return;
                trail.enabled=false;
                portal.Root.gameObject.SetActive(false);
                portal.Rolling=false;
                portal=null;
            }

            Vector3 Ground(float s)
            {
                if(s<0) return At(track.Start+track.Direction(0)*s)+Vector3.forward*baseZ;
                var p=s>travel ? portal.Centre+track.Direction(track.Length)*(s-travel) :
                    s>track.Length ? track.Exit+track.Direction(track.Length)*(s-track.Length) : track.At(s);
                return At(p)+Vector3.forward*baseZ;
            }

            Quaternion Pose(float s)=>Heading(track.Direction(Mathf.Clamp(s,0,track.Length)));

            void Draw(float front)
            {
                vertices.Clear(); normals.Clear(); colors.Clear(); triangles.Clear();
                shade.Clear(); fades.Clear(); patches.Clear();
                previous=-1;
                var pose=Pose(front);
                var forward=pose*Vector3.right;
                var across=pose*Vector3.forward;
                var ground=Ground(front);
                var origin=ground+Vector3.up*RailHeight;
                // Tip the side view towards the camera to show the spiral.
                var tilt=Quaternion.AngleAxis(39f*forward.x,forward);
                var lift=tilt*Vector3.up;
                float approach=Mathf.SmoothStep(0,1,(front-travel+130)/115);
                var settle=BoardPlane*Vector3.back*((.105f+.13f*approach)*forward.x*forward.x);
                var axle=tilt*across;
                // Archimedean spiral measured along the two rail heads.
                // Pack excess track into the core so even long routes fit.
                float wound=front*units;
                float total=travel*units+carried;
                float capacity=(MaxRadius*MaxRadius-Core*Core)/(2*Pitch);
                // Feed the existing coil through the paired mouths. Keep the
                // lower ties fixed on their own track until the roll reaches them.
                float woundLength=Mathf.Min(wound+carried,total);
                // Keep growing even on long routes. Reserve the last part of
                // the radius for the run up to the mouth of the tunnel.
                float packed=Mathf.Lerp(Mathf.Min(woundLength,capacity),
                    woundLength*Mathf.Min(1,capacity/total),.42f);
                float radius=Mathf.Sqrt(Core*Core+2*Pitch*packed);
                float angle=(radius-Core)/Pitch;
                void Curl(float theta,out Vector3 centre,out Vector3 normal)
                {
                    float r=radius-Pitch*theta;
                    float c=Mathf.Cos(theta),s=Mathf.Sin(theta);
                    centre=origin-forward*(r*s)+lift*(radius-r*c)
                        +settle*Mathf.SmoothStep(0,1,theta*.82f);
                    normal=forward*s+lift*c;
                }
                // Close the exposed tips with a short rounded cap.
                Curl(angle,out var tip,out var tipUp);
                float tipBend=Mathf.SmoothStep(0,1,angle);
                var tipAcross=Vector3.Lerp(across,axle,tipBend);
                var end=Vector3.Cross(tipAcross,tipUp).normalized;
                Ring(tip+end*.055f,tipUp,tipAcross,tipBend,0);
                Ring(tip+end*.04f,tipUp,tipAcross,tipBend,.7f);
                int steps=Mathf.CeilToInt(angle*7);
                for(int i=steps;i>0;i--)
                {
                    Curl(angle*i/steps,out var point,out var normal);
                    float bend=Mathf.SmoothStep(0,1,angle*i/steps);
                    Ring(point,normal,Vector3.Lerp(across,axle,bend),bend);
                }
                Ring(origin,Vector3.up,across);
                float length=portal.RailLength;
                // Continue the very same tubes along the remaining track.
                if(front<length)
                {
                    int spans=track.Straight?1:Mathf.CeilToInt(length/34);
                    for(int i=Mathf.FloorToInt(front*spans/length)+1;i<=spans;i++)
                    {
                        float s=length*i/spans;
                        Ring(Ground(s)+Vector3.up*RailHeight,Vector3.up,Pose(s)*Vector3.forward);
                    }
                }
                float len=length*units;
                int intervals=track.Straight ? Mathf.Max(3,Mathf.RoundToInt((len-.2f)/.38f)) : Mathf.CeilToInt(length/34);
                float spacing=track.Straight ? (len-.455f)/intervals : len/intervals;
                int count=track.Straight?intervals+1:intervals;
                int previousTies=carried>0 ? Mathf.CeilToInt(Mathf.Min(carried,capacity+.4f)/spacing) : 0;
                for(int i=-previousTies;i<count;i++)
                {
                    float x=(track.Straight ? .235f : 0)+spacing*i;
                    float back=wound-x;
                    if(i<0 && back<=0) continue;
                    if(back>0)
                    {
                        float r2=radius*radius-2*Pitch*back;
                        if(r2<Core*Core-.00001f) continue;
                        float theta=(radius-Mathf.Sqrt(r2))/Pitch;
                        Curl(theta,out var centre,out var normal);
                        float bend=Mathf.SmoothStep(0,1,theta);
                        var rotation=Quaternion.Slerp(Quaternion.identity,tilt,bend)*pose;
                        float tuck=Mathf.SmoothStep(0,1,(packed-back+.06f)/.10f);
                        Tie(centre-normal*RailHeight,rotation*Quaternion.AngleAxis(-theta*Mathf.Rad2Deg,Vector3.forward),bend,tuck);
                    }
                    else
                    {
                        float s=x/units;
                        var basePoint=Ground(s);
                        var rot=Pose(s);
                        Tie(basePoint,rot);
                        Patch(basePoint+new Vector3(.045f,0,-.09f),rot,.48f,1.08f,.43f);
                    }
                }
                Patch(ground+new Vector3(.04f,0,-.08f),pose,2*radius+.42f,1.16f,.55f);
                Patch(ground,pose,.51f,.92f,.47f);
                if(travel-front<90 && surface.sharedMaterial!=kit.Entering)
                {
                    kit.Enter(surface,portal.Plane,false);
                    kit.Enter(contact,portal.Plane,true);
                }
                while(finish.Count<vertices.Count) finish.Add(new Vector2(5,0));
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetUVs(1,finish,0,vertices.Count);
                mesh.SetTriangles(triangles,0);
                shadow.Clear();
                shadow.SetVertices(shade);
                shadow.SetUVs(0,fades);
                shadow.SetTriangles(patches,0);
            }

            void Tie(Vector3 centre,Quaternion rotation,float bend=0,float tuck=1)
            {
                var basis=Matrix4x4.TRS(Vector3.zero,rotation,tuck*new Vector3(1+.38f*bend,1,1-.26f*bend));
                int start=vertices.Count;
                for(int i=0;i<tieVertices.Length;i++)
                {
                    vertices.Add(centre+basis.MultiplyVector(tieVertices[i]));
                    normals.Add(rotation*tieNormals[i]);
                    colors.Add(tieColors[i]);
                }
                foreach(int index in tieIndices) triangles.Add(start+index);
            }

            void Ring(Vector3 centre,Vector3 up,Vector3 across,float bend=0,float cap=1)
            {
                int start=vertices.Count;
                for(int side=0;side<2;side++)
                {
                    float halfWidth=track.Vertical ? .165f : .19f;
                    var axis=centre+across*((side==0?-halfWidth:halfWidth)*(1+.24f*bend));
                    for(int i=0;i<Sides;i++)
                    {
                        var v=circle[i];
                        vertices.Add(axis+(up*(.0575f*v.x)+across*(.05f*v.y))*(cap*(1+.2f*bend)));
                        var n=up*v.x+across*v.y;
                        normals.Add(n);
                        colors.Add(Color32.Lerp(new Color32(99,93,96,0),new Color32(210,213,223,0),.5f+.5f*n.y));
                        if(previous<0) continue;
                        int a=previous+side*Sides+i,b=previous+side*Sides+(i+1)%Sides;
                        int c=a+2*Sides,d=b+2*Sides;
                        triangles.Add(a); triangles.Add(b); triangles.Add(c);
                        triangles.Add(b); triangles.Add(d); triangles.Add(c);
                    }
                }
                previous=start;
            }

            void Patch(Vector3 centre,Quaternion pose,float w,float h,float opacity)
            {
                int start=shade.Count;
                for(int i=0;i<4;i++)
                {
                    int x=i%2*2-1,z=i/2*2-1;
                    shade.Add(centre+pose*new Vector3(x*w*.5f,0,z*h*.5f));
                    fades.Add(new Vector4(x,z,opacity,.25f));
                }
                patches.Add(start); patches.Add(start+2); patches.Add(start+1);
                patches.Add(start+1); patches.Add(start+2); patches.Add(start+3);
            }
        }
    }
}
