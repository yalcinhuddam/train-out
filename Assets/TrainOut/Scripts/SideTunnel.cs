using System.Collections.Generic;
using UnityEngine;

namespace TrainOut
{
    // The two brickwork islands in TunnelSide are 256x160 (front) and
    // 112x128 (side). The bore and everything passing through it are live.
    sealed class TunnelShell
    {
        public const float BackLength=70;
        readonly Material finish;
        readonly Mesh profile,arch;

        public TunnelShell(ToyKit kit)
        {
            finish=kit.Own(new Material(Resources.Load<Shader>("TrainOut/TunnelPrint")));
            finish.mainTexture=Resources.Load<Texture2D>("TrainOut/TunnelSide");
            profile=Build(kit,true);
            arch=Build(kit,false);
        }

        public void Draw(ToyKit kit,Transform root,Vector2 dir,bool side,bool wide,float rise)
        {
            var shell=kit.Draw(root,rise>0 ? Build(kit,true,rise) : side ? profile : arch);
            shell.sharedMaterial=finish;
            var shade=new Shadows();
            if(side)
            {
                float sign=Mathf.Sign(dir.x);
                shell.transform.localScale=new Vector3(1.065f,1,sign*1.06f);
                shade.Patch(.27f,-sign*.49f,1.42f,.71f,.24f,.46f,-.90f);
                shade.Patch(.24f,-sign*.54f,1.06f,.25f,.51f,.64f,-.83f);
                shade.Patch(.02f,-sign*.53f,.42f,.24f,.57f,.44f,-.81f);
                shade.Patch(.22f,0,1.45f,1.45f,.18f,.36f,-.89f);
                shade.Patch(.05f,0,.85f,1.10f,.64f,.45f,.28f);
            }
            else
            {
                float span=wide ? 1.06f : .63f;
                float depth=wide ? 1.055f : .79f;
                shell.transform.localScale=new Vector3(depth,1,span);
                float baseX=-.73f*depth;
                shade.Patch(-.12f,0,1.92f*depth,3.02f*span,.174f,.56f,-.90f);
                // Fade the live steel and sleepers as they recede into the vault.
                shade.Patch(0,0,1.60f*depth,2.13f*span,.76f,.66f,.27f);
                shade.Patch(baseX+.10f,0,.58f,2.79f*span,.25f,.88f,-.85f);
                foreach(float z in new[]{-1.05f,1.05f})
                {
                    shade.Patch(baseX,z*span,.24f,.54f*span,.68f,.51f,-.80f);
                    shade.Patch(baseX+.18f,z*span,.84f,.94f*span,.26f,.44f,-.84f);
                }
            }
            shade.Build(kit,root);
        }

        static Mesh Build(ToyKit kit,bool side,float rise=0)
        {
            var mesh=kit.NewMesh(side ? "Brick vault" : "Brick arch");
            var vertices=new List<Vector3>();
            var uv=new List<Vector4>();
            var indices=new List<int>();
            // Local X follows the rail into the exit. The roof covers the
            // locomotive. The back wall and far foot stay under the track.
            const float lining=-.08f;
            float wall=rise>0 ? 2.35f : 1.85f;
            void Strip(float height,params (float y,float l,float r)[] rows)
            {
                int first=vertices.Count;
                foreach(var (y,l,r) in rows)
                {
                    int i=vertices.Count;
                    void Point(float x)
                    {
                        // A raised train needs more headroom, but the feet and
                        // lining still meet the same stationary bank and rails.
                        float lift=rise*Mathf.InverseLerp(height==wall ? 286 : 206,178,y)/1.06f;
                        vertices.Add((side ? new Vector3(x-43,0,230-y+lift) :
                            new Vector3(79-y,0,128-x))*.01f);
                        float recess=side ? Mathf.InverseLerp(193,224,y) : Mathf.InverseLerp(80,147,y);
                        uv.Add(new Vector4(x/256,1-y/288,height-.62f,height==lining ? 1+recess : 0));
                    }
                    Point(l);
                    Point(r);
                    if(i==first) continue;
                    indices.Add(i-2);indices.Add(i-1);indices.Add(i);
                    indices.Add(i);indices.Add(i-1);indices.Add(i+1);
                }
            }
            if(side)
            {
                Strip(lining,(187,22,50),(195,13,58),(207,10,58),(214,10,58),(226,38,58),(253,40,58));
                Strip(.075f,(173,24,44),(178,17,47),(186,13,43),(196,10.6f,36),
                    (206,10.4f,30),(206.7f,14,27));
                Strip(wall,(165.5f,54,66),(166.6f,46,73),(169,36,79),(171,27,83),
                    (174,23,87),(178,22,91),(184,28,96),(192,34,101),(202,38.6f,104.5f),
                    (213,41.5f,106.6f),(226,43,108.5f),(239,43,108.6f),(253,41.7f,107),
                    (264,39,104.5f),(274,35.5f,100.5f),(280,34.5f,96),(283,35,88),(285,38,77),(285.8f,40,58));
            }
            else
            {
                Strip(lining,(78,80,176),(88,47,209),(108,31,225),(145.5f,31,225));
                Strip(wall,(5.7f,118,138),(6.6f,106,150),(9.8f,94,162),(14,81,175),
                    (20,69,187),(27,57,199),(35,46,210),(45,36,220),(55,27,229),
                    (67,19,237),(78,14,242),(82.2f,12.5f,243.5f));
                for(int sign=0;sign<2;sign++)
                {
                    float Mirror(float x)=>sign==0 ? x : 256-x;
                    Strip(wall,(82.2f,Mirror(12.5f),Mirror(128)),(83,Mirror(12),Mirror(103)),
                        (84.8f,Mirror(11.6f),Mirror(86)),(88,Mirror(10.6f),Mirror(73)),
                        (94,Mirror(9.3f),Mirror(60)),(100,Mirror(8.1f),Mirror(51.5f)),
                        (108,Mirror(7.6f),Mirror(43.5f)),(117,Mirror(7),Mirror(39)),
                        (126,Mirror(7),Mirror(36.5f)),(141,Mirror(7.7f),Mirror(35.5f)),
                        (151,Mirror(8.5f),Mirror(34.7f)),(154,Mirror(11),Mirror(32)));
                }
            }
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            return mesh;
        }
    }
}
