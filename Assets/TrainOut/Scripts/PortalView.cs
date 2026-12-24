using UnityEngine;

namespace TrainOut
{
    public sealed partial class Playfield
    {
        sealed class PairedGates
        {
            public Material Finish,Light,Particles;
            public Transform Outlet;
            public float Close;
            public Vector4 Entry,Exit;
            public Vector2 Start,End,Jack;
            public Transform Upper,Lower,Arrows;
            public Lead ReturnLead;
            public readonly Transform[] Stars=new Transform[5];
            public int EngineClip=-1,PadClip=-1;
            public float Glow,Burst;
            public Vector2 Origin;
        }
        PairedGates gates;

        void MakePortals(PortalRoute route)
        {
            var v=Trains[route.Engine];
            var inlet=portals[route.Engine.Track].Root;
            var outlet=kit.Node("Portal outlet");
            outlet.position=At(route.Outlet,62);
            outlet.rotation=BoardPlane*Quaternion.Euler(0,180,0);
            tunnels.Draw(kit,outlet,Vector2.left,true,false,0);
            var shell=inlet.GetComponentInChildren<MeshRenderer>();
            gates=new PairedGates {
                Outlet=outlet,
                Particles=kit.Own(new Material(Resources.Load<Shader>("TrainOut/PortalParticles"))),
                Finish=kit.Own(new Material(shell.sharedMaterial)),
                Start=route.Inlet+new Vector2(-15,5),
                End=route.Outlet+new Vector2(15,5),
                Jack=Project(v.Jack),
                Upper=v.Cord.Renderer.transform.parent,
                Lower=kit.Node("Emerging cable",v.Group)
            };
            gates.Finish.SetFloat("_Portal",1);
            // Draw the luminous faces after contact shadows, retaining depth testing.
            gates.Light=kit.Own(new Material(gates.Finish){renderQueue=3001});
            gates.Entry=new Vector4(1,0,0,-At(gates.Start).x);
            gates.Exit=new Vector4(-1,0,0,At(gates.End).x);
            portals[route.Engine.Track].Plane=gates.Entry;
            shell.sharedMaterial=outlet.GetComponentInChildren<MeshRenderer>().sharedMaterial=gates.Finish;
            Mesh Card(string name,float kind,float height)
            {
                var m=kit.NewMesh(name);
                m.vertices=new[]{new Vector3(-1,0,-1),new Vector3(-1,0,1),new Vector3(1,0,1),new Vector3(1,0,-1)};
                m.SetUVs(0,new[]{new Vector4(-1,-1,height,kind),new Vector4(-1,1,height,kind),
                    new Vector4(1,1,height,kind),new Vector4(1,-1,height,kind)});
                m.triangles=new[]{0,1,2,0,2,3};
                return m;
            }
            Transform Stamp(Transform parent,Mesh mesh)
            {
                var renderer=kit.Draw(parent,mesh);
                renderer.sharedMaterial=gates.Light;
                return renderer.transform;
            }
            var core=Card("Portal depth",3,.235f);
            var sparks=PortalParticles();
            foreach(var root in new[]{inlet,outlet})
            {
                var disc=Stamp(root,core);
                disc.localPosition=new Vector3(-.15f,0,root==inlet ? -.05f : .05f);
                disc.localScale=new Vector3(.204f,1,.456f);
                var field=kit.Draw(root,sparks);
                field.transform.localPosition=disc.localPosition;
                field.sharedMaterial=gates.Particles;
                kit.Effect(field,"_Flow",root==inlet ? 1 : -1);
            }
            var sparkle=Card("Portal star",4,1.95f);
            for(int i=0;i<gates.Stars.Length;i++)
            {
                var star=gates.Stars[i]=Stamp(v.Group,sparkle);
                star.rotation=BoardPlane;
                star.position=At(gates.End,145);
                star.localScale=Vector3.zero;
            }
            gates.Arrows=Stamp(v.Group,Card("Through route",5,1.95f));
            gates.Arrows.rotation=BoardPlane;
            gates.Arrows.position=At(gates.End+Vector2.right*210,135);
            gates.Arrows.localScale=Vector3.zero;
            gates.ReturnLead=new Lead(kit,gates.Lower,this,route.Engine,38,
                new CableGuide(route.Engine,route.Destination.Exit,default));
            kit.Tint(gates.ReturnLead.Renderer,v.Color);
            gates.Lower.gameObject.SetActive(false);
        }

        // Both mouths share one batch of quads. The vertex shader advances
        // each spark from a stable seed using the pausable board clock.
        Mesh PortalParticles()
        {
            const int count=64;
            var mesh=kit.NewMesh("Portal motes");
            var positions=new Vector3[4*count];
            var uv=new Vector4[4*count];
            var triangles=new int[6*count];
            for(int i=0;i<count;i++)
            {
                int v=4*i,k=6*i;
                float phase=Mathf.Repeat(i*.618034f,1);
                for(int j=0;j<4;j++)
                    uv[v+j]=new Vector4(j<2 ? -1 : 1,j==0 || j==3 ? -1 : 1,phase,i);
                triangles[k]=v; triangles[k+1]=v+1; triangles[k+2]=v+2;
                triangles[k+3]=v; triangles[k+4]=v+2; triangles[k+5]=v+3;
            }
            mesh.vertices=positions;
            mesh.SetUVs(0,uv);
            mesh.triangles=triangles;
            mesh.bounds=new Bounds(new Vector3(-.06f,0,0),new Vector3(.74f,.01f,1.16f));
            return mesh;
        }

        void TickPortals(float dt)
        {
            gates.Glow=Mathf.Max(0,gates.Glow-dt*2.5f);
            if(portals[board.Passage.Destination].Rolling && gates.Outlet.gameObject.activeSelf)
            {
                gates.Close+=dt;
                float size=1-Mathf.SmoothStep(0,1,(gates.Close-.105f)/.13f);
                gates.Outlet.localScale=Vector3.one*size;
                if(size<=0) gates.Outlet.gameObject.SetActive(false);
            }
            gates.Particles.SetFloat("_Clock",clock);
            gates.Particles.SetFloat("_Glow",gates.Glow);
            gates.Light.SetFloat("_Glow",gates.Glow);
            gates.Finish.SetFloat("_Glow",gates.Glow);
            if(gates.Burst<=0) return;
            gates.Burst=Mathf.Max(0,gates.Burst-dt/.56f);
            float t=1-gates.Burst;
            for(int i=0;i<gates.Stars.Length;i++)
            {
                var star=gates.Stars[i];
                float angle=1.61f+i*.236f;
                var ray=new Vector2(-Mathf.Cos(angle),-Mathf.Sin(angle));
                if(gates.Origin==gates.Start) ray.x=-ray.x;
                star.position=At(gates.Origin+ray*(56+60*t),145);
                star.localScale=Vector3.one*((i%2==0 ? .167f : .087f)*Mathf.Sin(t*Mathf.PI));
            }
        }

        void ClipPassage(MeshRenderer body,MeshRenderer shadow,int stage,ref int current)
        {
            if(stage==current) return;
            current=stage;
            var plane=stage==0 ? gates.Entry : stage==1 ? gates.Exit : portals[board.Passage.Destination].Plane;
            kit.Enter(body,plane,false);
            kit.Effect(body,"_PortalLight",stage==2 ? 0 : 1);
            kit.Enter(shadow,plane,true);
        }

        internal void Traverse(PortalRoute r,CableTow tow,float time,float after,float runOut,float lift)
        {
            var v=Trains[r.Engine];
            float d=tow.Distance+runOut;
            bool across=r.Across(d);
            v.Chassis.position=v.Home+At(r.Position(d))-At(r.Engine.Home)+Vector3.up*lift;
            ClipPassage(v.Paint,v.Shadow,!across ? 0 : d<r.Transfer+155 ? 1 : 2,ref gates.EngineClip);
            if(d>r.Length+110) v.Chassis.gameObject.SetActive(false);
            Drive(r.Engine,tow,time,runOut);
            bool Cross(float s)=>(tow.PreviousDistance<s)!=(tow.Distance<s);
            // On recoil the lower mouth becomes the entrance. Follow the
            // engine's passage only, never the cable or the trailing pad.
            bool forward=tow.Distance>tow.PreviousDistance;
            if(Cross(forward ? r.Engine.Run : r.Transfer))
                PulsePortal(forward ? gates.Start : gates.End,Cue.PortalIn);
            if(Cross(forward ? r.Transfer : r.Engine.Run))
                PulsePortal(forward ? gates.End : gates.Start,Cue.PortalOut);
            float nudge=!tow.Clear ? 0 : Mathf.SmoothStep(0,1,(d-r.Transfer+20)/64)*Mathf.SmoothStep(0,1,(r.Transfer+145-d)/50);
            gates.Arrows.localScale=new Vector3(.304f,1,.249f)*nudge;
            gates.Arrows.position=At(gates.End+Vector2.right*(116+Mathf.Clamp(d-r.Transfer,0,150)*.82f),135);
            FollowThrough(r,v,across,tow.Clear ? after : 0);
        }

        void PulsePortal(Vector2 origin,Cue cue)
        {
            gates.Glow=gates.Burst=1;
            gates.Origin=origin;
            kit.Sound?.Play(cue);
            kit.Sound?.Feel(cue==Cue.PortalIn ? Haptic.Light : Haptic.Medium);
        }

        void FollowThrough(PortalRoute r,View v,bool across,float after)
        {
            // Keep the two visible spans independent, even when the carriage
            // reverses back through the pair after a blocked exit.
            var a=gates.Start;
            var b=gates.End;
            var finish=portals[r.Destination].Centre;
            float u=Mathf.InverseLerp(.055f,.56f,after);
            // Keep enough travel to hide the whole pad on either side before
            // switching planes. The remaining travel clears the orange exit.
            const float hidden=138;
            float tip=(after-.56f)*(hidden+finish.x-b.x+110)/(PortalRoute.FollowTime-.56f);
            bool switched=tip>=91;
            if(after>.055f && !r.Engine.Automatic)
            {
                Vector2 target;
                float angle=90;
                if(u<1)
                {
                    target=Lead.PortalPoint(gates.Jack,a,u);
                    var tangent=Lead.PortalPoint(gates.Jack,a,Mathf.Min(u+.02f,1))-target;
                    angle=Mathf.Lerp(Mathf.Atan2(tangent.x,-tangent.y)*Mathf.Rad2Deg,90,Mathf.SmoothStep(0,1,(u-.84f)/.16f));
                }
                else target=switched ? b+Vector2.right*(tip-hidden) : a+Vector2.right*tip;
                PosePad(v,target,.18f*Mathf.Sin(Mathf.PI*u),angle,1);
                ClipPassage(v.Controller,v.ControllerShadow,!switched ? 0 : tip<295 ? 1 : 2,ref gates.PadClip);
                if(u>.94f && tip<154) gates.Glow=1;
            }
            gates.Upper.gameObject.SetActive(u<1);
            if(u<1)
            {
                var rear=across || Project(v.Rear).x>=a.x ? At(a,34) : v.Rear;
                if(r.Engine.Automatic) v.Cord.PedalSpan(rear,v.Jack,u);
                else v.Cord.PortalSpan(rear,v.Jack,gates.Jack,u,true);
            }
            var from=r.Engine.Automatic ? At(b+Vector2.right*Mathf.Max(0,tip-hidden),34)
                : switched && Project(v.Jack).x>b.x ? v.Jack : At(b,34);
            var to=Project(v.Rear).x>finish.x ? At(finish,34) : v.Rear;
            bool visible=across && to.x>from.x+.002f;
            gates.Lower.gameObject.SetActive(visible);
            if(visible) gates.ReturnLead.PortalSpan(to,from,default,0,false);
        }
    }
}
