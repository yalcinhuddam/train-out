using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrainOut
{
    // Mesh instances are shared by all locomotives. Runtime allocations belong to the kit.
    public sealed class ToyKit : IDisposable
    {
        readonly Dictionary<string,Mesh> parts = new Dictionary<string,Mesh>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        public readonly Material Solid, Soft, Entering, EnteringShadow;
        readonly MaterialPropertyBlock props = new MaterialPropertyBlock();
        readonly Transform root;
        internal ToySound Sound;
        public ToyKit(Transform root, TextAsset data,Shader solid,Shader soft)
        {
            this.root=root;
            Solid=Own(new Material(solid));
            Solid.SetVector(StackId,SideStack);
            Soft=Own(new Material(soft));
            Entering=Own(new Material(Solid));
            EnteringShadow=Own(new Material(Soft));
            Entering.EnableKeyword("TRAIN_ENTRY");
            EnteringShadow.EnableKeyword("TRAIN_ENTRY");
            using var r=new BinaryReader(new MemoryStream(data.bytes));
            var format=new string(r.ReadChars(4));
            if(format!="TOY2" && format!="TOY1") throw new InvalidDataException("Incorrect model kit");
            int count=r.ReadInt32();
            for(int m=0;m<count;m++)
            {
                string id=r.ReadString();
                var mesh=NewMesh(id);
                int n=r.ReadInt32(), k=r.ReadInt32();
                var pos=new Vector3[n];
                var nor=new Vector3[n];
                var rgb=new Color32[n];
                var tri=new int[k];
                var drive=id=="Engine" ? new byte[n] : null;
                for(int j=0;j<n;j++)
                {
                    pos[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    nor[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    rgb[j]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                    if(drive!=null && format=="TOY2") drive[j]=r.ReadByte();
                }
                for(int j=0;j<k;++j) tri[j]=r.ReadUInt16();
                if(id=="Rail")
                {
                    // Painted highlights across the curved rail head, before combining the track.
                    for(int j=0;j<n;j++)
                    {
                        float t=Mathf.InverseLerp(.085f,.198f,pos[j].y);
                        float crown=1-Mathf.SmoothStep(0,1,Mathf.Abs(pos[j].z)/.05f);
                        rgb[j]=Color.Lerp(new Color32(84,78,81,0),new Color32(230,229,236,0),t*(.79f+.21f*crown));
                    }
                }
                mesh.vertices=pos; mesh.normals=nor; mesh.colors32=rgb; mesh.triangles=tri;
                if(drive!=null)
                {
                    var profile=new Vector3[n];
                    for(int j=0;j<n;j++)
                    {
                        var p=pos[j];
                        // Negative part IDs ride the suspension. The nose keeps
                        // its original enamel finish, including the dark lamp.
                        int surface=drive[j]>>3;
                        if(surface!=0)
                        {
                            profile[j]=new Vector3(surface==6 ? 1 : 7+surface,p.y,-1);
                            continue;
                        }
                        profile[j]=new Vector3(1,p.y,drive[j]);
                        if(rgb[j].a!=0 || p.y<=.38f || p.y>=.635f || rgb[j].b<=rgb[j].r || rgb[j].r>70) continue;
                        float stripe=Mathf.Abs(p.z)>.24f ? -Mathf.Sign(p.z)*(p.x+.20f) : -p.z;
                        profile[j]=new Vector3(2,stripe-(p.y-.565f),0);
                    }
                    mesh.SetUVs(1,profile);
                }
                if(id=="Sleeper")
                {
                    var profile=new Vector2[n];
                    for(int j=0;j<n;j++) profile[j]=new Vector2(7,pos[j].z);
                    mesh.uv2=profile;
                }
                if(id=="Gamepad" || id=="Rail")
                {
                    var profile=new Vector2[n];
                    if(id=="Rail") Array.Fill(profile,new Vector2(5,0));
                    else
                    {
                        // Identify the entire moving key before a bottom-exit
                        // pad relocates the other painted part (the sleeve).
                        for(int j=0;j<n;j++)
                            profile[j]=new Vector2(4,rgb[j].a>0 && pos[j].z<.15f ? 1 : 0);
                    }
                    mesh.uv2=profile;
                }
                parts.Add(id,mesh);
            }
        }
        public T Own<T>(T item) where T:UnityEngine.Object
        {
            item.hideFlags=HideFlags.DontSave;
            owned.Add(item);
            return item;
        }
        public void Dispose()
        {
            foreach(var item in owned) Release(item);
            owned.Clear();
        }
        public static void Release(UnityEngine.Object item)
        {
            if(!item) return;
            if(Application.isPlaying) UnityEngine.Object.Destroy(item);
            else UnityEngine.Object.DestroyImmediate(item);
        }
        public Mesh NewMesh(string id)=>Own(new Mesh{name=id});
        public Mesh this[string id]=>parts[id];
        public Transform Node(string id, Transform parent=null)
        {
            var t=new GameObject(id).transform;
            t.SetParent(parent ? parent : root,false);
            return t;
        }
        public MeshRenderer Draw(Transform parent,Mesh mesh,bool soft=false)
        {
            var t=Node(mesh.name,parent);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;
            r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            r.sharedMaterial=soft?Soft:Solid;
            return r;
        }
        // The wheel, eccentric, slider and link share a single Engine mesh.
        // Local dimensions match the upper dead centre pose in create_models.py.
        public const float WheelRadius=.185f, CrankRadius=.034f, RodLength=.19f, BoreRise=.031f;
        static readonly float RestRun=Mathf.Sqrt(RodLength*RodLength-BoreRise*BoreRise);
        static readonly int WheelId=Shader.PropertyToID("_Wheel"), PistonId=Shader.PropertyToID("_Piston");
        public static void DrivePose(float travel,out Vector4 wheel,out Vector4 piston)
        {
            float angle=-travel*.01f/WheelRadius;
            float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
            // The polished pins start just above the axles in the shared mesh.
            float x=-CrankRadius*s,y=CrankRadius*(c-1);
            wheel=new Vector4(c,s,x,y);
            // Horizontal crosshead constrained to the bore, fixed length rod.
            float rise=BoreRise-y;
            float run=Mathf.Sqrt(RodLength*RodLength-rise*rise);
            float inv=1/(RodLength*RodLength);
            piston=new Vector4((run*RestRun+rise*BoreRise)*inv,
                (rise*RestRun-run*BoreRise)*inv,x+run-RestRun,0);
        }

        // Blender's stack axis, posed axis, longitudinal and lateral scale.
        // The steeper view down a straight track foreshortens the neck and
        // exposes too much of the bore. Pose only that part of the shared mesh.
        static readonly int StackId=Shader.PropertyToID("_StackPose");
        const float StackX=.256f;
        static readonly Vector4 SideStack=new Vector4(StackX,StackX,1,.89f);
        static readonly Vector4 EndStack=new Vector4(StackX,.368f,.612f,1.078f);
        static readonly int BodyRockId=Shader.PropertyToID("_BodyRock");
        internal static Vector3 SteamOutlet(bool vertical,Quaternion rock)
        {
            var outlet=new Vector3((vertical ? EndStack : SideStack).y,.931f,0);
            var pivot=Playfield.View.RearSocket;
            return pivot+rock*(outlet-pivot);
        }
        internal void SetEndStack(MeshRenderer engine)
        {
            engine.GetPropertyBlock(props);
            props.SetVector(StackId,EndStack);
            engine.SetPropertyBlock(props);
            props.Clear();
        }

        public void Roll(MeshRenderer engine,float travel,Quaternion rock)
        {
            DrivePose(travel,out var wheel,out var piston);
            engine.GetPropertyBlock(props);
            props.SetVector(WheelId,wheel);
            props.SetVector(PistonId,piston);
            props.SetVector(BodyRockId,new Vector4(rock.x,rock.y,rock.z,rock.w));
            engine.SetPropertyBlock(props);
            props.Clear();
        }
        public void Tint(Renderer r,Color color,float flash=0)
        {
            r.GetPropertyBlock(props);
            props.SetColor("_Paint",color);
            props.SetFloat("_Flash",flash);
            r.SetPropertyBlock(props);
            props.Clear();
        }
        internal void Effect(Renderer renderer,string key,float value)
        {
            renderer.GetPropertyBlock(props);
            props.SetFloat(key,value);
            renderer.SetPropertyBlock(props);
            props.Clear();
        }
        public void Enter(Renderer renderer,Vector4 plane,bool shadow)
        {
            renderer.sharedMaterial=shadow?EnteringShadow:Entering;
            renderer.GetPropertyBlock(props);
            props.SetVector("_TunnelPlane",plane);
            renderer.SetPropertyBlock(props);
            props.Clear();
        }
        public Mesh Combine(string label,List<CombineInstance> pieces)
        {
            Mesh m=NewMesh(label);
            int vertices=0;
            foreach(var part in pieces) vertices+=part.mesh.vertexCount;
            if(vertices>ushort.MaxValue) m.indexFormat=IndexFormat.UInt32;
            m.CombineMeshes(pieces.ToArray());
            return m;
        }
    }

    public sealed class Shadows
    {
        readonly List<Vector3> v=new List<Vector3>();
        readonly List<Vector4> uv=new List<Vector4>();
        readonly List<int> triangles=new List<int>();
        public void Patch(float x,float z,float width,float depth,float opacity,float square=.2f,float elevation=0)
        {
            int k=v.Count;
            for(int i=0;i<4;i++)
            {
                int a=i%2*2-1,b=i/2*2-1;
                v.Add(new Vector3(x+a*width/2,elevation,z+b*depth/2));
                uv.Add(new Vector4(a,b,opacity,square));
            }
            triangles.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});
        }
        public MeshRenderer Build(ToyKit kit,Transform parent)
        {
            Mesh mesh=kit.NewMesh("Soft shadow");
            mesh.SetVertices(v); mesh.SetUVs(0,uv); mesh.SetTriangles(triangles,0);
            return kit.Draw(parent,mesh,true);
        }
    }
}
