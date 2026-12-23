using System.Collections.Generic;
using UnityEngine;

namespace TrainOut
{
    // The fixed side camera permits a direct projection of the approved artwork.
    // Contours are (row, left edge, right edge) in the original 1824 x 862 image.
    // The rails, ties, train and cable remain live geometry in the opening.
    sealed class SideTunnel
    {
        const float Scale=.54f;
        const float ArtworkUnit=.00314f;
        // The rear edge is at x=159 and the opening starts at x=840.
        public const float BackLength=(840-159)*ArtworkUnit*Scale*100;
        readonly Material finish;
        readonly Mesh left,right;

        public SideTunnel(ToyKit kit)
        {
            finish=kit.Own(new Material(Resources.Load<Shader>("TrainOut/TunnelPrint")));
            finish.mainTexture=Resources.Load<Texture2D>("TrainOut/TunnelSide");
            left=Build(kit,1);
            right=Build(kit,-1);
        }

        public void Draw(ToyKit kit,Transform parent,bool facesRight)
        {
            var r=kit.Draw(parent,facesRight ? left : right);
            r.sharedMaterial=finish;
            // Preserve the original dome and arch proportions at board scale.
            r.transform.localScale=Vector3.one*Scale;
        }

        static Mesh Build(ToyKit kit,int sign)
        {
            var mesh=kit.NewMesh(sign>0 ? "TunnelLeft" : "TunnelRight");
            var points=new List<Vector3>();
            var uv=new List<Vector3>();
            var indices=new List<int>();
            const float wall=1.40f,far=.10f;
            // The end of the rail is the inside edge of the near jamb.
            void Point(float x,float y,float u,float v,float height)
            {
                points.Add(new Vector3(840-x,0,sign*(y-589))*ArtworkUnit);
                uv.Add(new Vector3(u/1824,1-v/862,height-.62f));
            }
            void Strip(float height,params (int y,int l,int r)[] rows)
            {
                int start=points.Count;
                foreach(var (y,l,r) in rows)
                {
                    int n=points.Count;
                    float v=height<0 && y>510 ? 510+(y-510)*.5f : y;
                    // Wrap the arch in depth over the cab without warping its silhouette.
                    float front=920+Mathf.Max(0,280-y)*.85f;
                    void Column(float x)
                    {
                        float depth=height==wall ? Mathf.Lerp(wall,far,Mathf.InverseLerp(front,front+180,x)) : height;
                        Point(x,y,x,v,depth);
                    }
                    Column(l);
                    Column(Mathf.Clamp(front,l,r));
                    Column(Mathf.Clamp(front+180,l,r));
                    Column(r);
                    if(n==start) continue;
                    for(int i=n;i<n+3;i++)
                    {
                        indices.Add(i-4); indices.Add(i-3); indices.Add(i);
                        indices.Add(i); indices.Add(i-3); indices.Add(i+1);
                    }
                }
            }
            // Crown, short projecting roof and front wall.
            Strip(wall,(23,598,642),(25,570,670),(30,535,701),(40,495,740),
                (50,466,768),(65,436,800),(80,411,821),(100,376,857),(120,348,885),
                (140,332,907),(150,319,918),(166,302,933),(170,299,1140),
                (180,290,1173),(190,282,1191),(200,274,1207),(220,261,1230),
                (230,257,1239),(246,246,1250));
            Strip(wall,(163,982,1079),(166,934,1111),(171,923,1139));
            Strip(wall,(246,246,1100),(250,243,1071),(260,237,1040),(275,228,1010),
                (300,215,975),(320,206,953),(340,200,935),(360,195,920),
                (380,187,906),(400,180,894),(420,174,883),(440,170,873),
                (460,168,864),(480,169,858),(500,163,853),(520,161,848),
                (540,159,845),(550,159,840),(560,159,841),(580,159,841),
                (610,162,840),(620,165,840),(640,174,840),(650,181,840),
                (670,203,839),(680,217,840),(690,235,840),(700,257,840),
                (710,283,840),(720,319,840),(730,353,840),(740,404,840),
                (745,435,840),(750,472,840),(755,528,838),(758,568,835),
                (760,614,830),(762,717,823),(766,744,809),(770,775,795));
            // The dark interior sits beneath the sleepers. The opposite jamb
            // is above the floor but behind both the train and the rail heads.
            Strip(-.03f,(246,838,1101),(250,838,1138),(260,838,1167),(275,838,1187),
                (300,838,1196),(320,838,1208),(350,838,1222),(390,838,1234),
                (430,838,1239),(510,838,1239),(655,838,1239));
            Strip(far,(246,1099,1250),(250,1135,1254),(260,1164,1261),
                (275,1184,1269),(300,1191,1281),(320,1204,1286),(350,1218,1297),
                (390,1230,1303),(420,1235,1301),(440,1236,1306),(480,1236,1306));
            mesh.SetVertices(points);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            return mesh;
        }
    }
}
