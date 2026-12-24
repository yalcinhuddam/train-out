using System.Collections.Generic;
using UnityEngine;

namespace TrainOut
{
    // Toy parts face +Y, with local X across the screen and Z pointing up.
    sealed class ToyMould
    {
        readonly List<Vector3> vertices=new List<Vector3>(),normals=new List<Vector3>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> triangles=new List<int>();

        // Rounded moulding with a rolled edge and a gently crowned front.
        public void Panel(float x,float z,float width,float height,float depth,
                          float radius,float bevel,Color32 paint,bool gloss=false,float wall=0)
        {
            int steps=width==height ? 16 : 5;
            int ring=4*(steps+1);
            int start=vertices.Count;
            float dx=width*.5f-radius,dz=height*.5f-radius;
            // Raised keys extend the outer bevel down to the housing.
            int firstRow=wall>0 ? -1 : 0;
            for(int row=firstRow;row<=5;row++)
            {
                float angle=Mathf.Max(0,row)*Mathf.PI*.1f;
                float edge=Mathf.Cos(angle),front=Mathf.Sin(angle);
                float r=radius-bevel*(1-edge);
                for(int i=0;i<ring;i++)
                {
                    int corner=i/(steps+1);
                    float a=(corner+(i%(steps+1))/(float)steps)*Mathf.PI*.5f;
                    float u=Mathf.Cos(a),v=Mathf.Sin(a);
                    float px=(corner==0 || corner==3 ? dx:-dx)+u*r;
                    float pz=(corner<2 ? dz:-dz)+v*r;
                    float y=depth-bevel*(1-front)-(row<0 ? wall : 0);
                    float slope=pz/height;
                    vertices.Add(new Vector3(x+px,y,z+pz));
                    normals.Add(new Vector3(u*edge,front,v*edge+front*slope*.48f).normalized);
                    Color color=(Color)paint*((.65f+.35f*front)*(1+.35f*slope));
                    if(wall>0)
                    {
                        // Keep the enamel saturated along the vertical side.
                        color=Color.Lerp(row<0 ? (Color)paint*.82f : paint,color,front);
                    }
                    if(gloss && row==4)
                        color=Color.Lerp(color,Color.white,Mathf.Max(0,v)*(.55f-.44f*px/width));
                    color.a=0;
                    colors.Add(color);
                    if(row==firstRow) continue;
                    int b=start+(row-firstRow)*ring, j=b+i, k=b+(i+1)%ring;
                    triangles.Add(j-ring); triangles.Add(j); triangles.Add(k-ring);
                    triangles.Add(k-ring); triangles.Add(j); triangles.Add(k);
                }
            }
            int last=start+(5-firstRow)*ring;
            for(int i=1;i<ring-1;i++)
            {
                triangles.Add(last); triangles.Add(last+i+1); triangles.Add(last+i);
            }
        }

        // The roof rolls towards the back at its upper edge. Taper the entire
        // course together so adjacent tiles keep their shared seams.
        public void CurveHood(float width)
        {
            for(int i=0;i<vertices.Count;i++)
            {
                var p=vertices[i];
                float t=Mathf.Clamp01((p.z+.18f)/.64f);
                float inset=.54f*t*t;
                p.x*=1-inset*2/width;
                p.y-=inset*.37f;
                vertices[i]=p;
                normals[i]=Quaternion.Euler(28*t,0,0)*normals[i];
            }
        }

        // Sweep a round section along a path in the face plane. Rounded ends
        // keep the teeth and the open shackle solid during a turn.
        public void Tube(Vector2[] path,float radius,Color32 paint,bool loop=false)
        {
            const int sides=14;
            int first=vertices.Count;
            void Section(Vector2 centre,Vector2 tangent,float slope)
            {
                int start=vertices.Count;
                for(int i=0;i<sides;i++)
                {
                    float angle=2*Mathf.PI*i/sides;
                    var normal=new Vector3(tangent.y*Mathf.Cos(angle),Mathf.Sin(angle),-tangent.x*Mathf.Cos(angle));
                    normal=normal*Mathf.Cos(slope)+new Vector3(tangent.x,0,tangent.y)*Mathf.Sin(slope);
                    vertices.Add(new Vector3(centre.x,0,centre.y)+radius*normal);
                    normals.Add(normal);
                    colors.Add(paint);
                    if(start==first) continue;
                    int a=start+i,b=start+(i+1)%sides;
                    triangles.Add(a-sides); triangles.Add(b-sides); triangles.Add(a);
                    triangles.Add(b-sides); triangles.Add(b); triangles.Add(a);
                }
            }
            int n=path.Length;
            for(int i=0;i<(loop?n+1:n);i++)
            {
                Vector2 p=path[i%n];
                Vector2 before=!loop && i==0 ? p:path[(i+n-1)%n];
                Vector2 after=!loop && i==n-1 ? p:path[(i+1)%n];
                Vector2 tangent=((p-before).normalized+(after-p).normalized).normalized;
                if(!loop && i==0)
                    for(int j=-4;j<0;j++) Section(p,tangent,j*Mathf.PI/8);
                Section(p,tangent,0);
                if(!loop && i==n-1)
                    for(int j=1;j<=4;j++) Section(p,tangent,j*Mathf.PI/8);
            }
        }

        // Wind a wire around local Y. The pedal compresses only the pitch.
        public void Spring(float radius,float pitch,float wire,int turns,Color32 paint)
        {
            const int sides=12, steps=32;
            for(int j=0;j<=turns*steps;j++)
            {
                float t=(float)j/steps, angle=t*2*Mathf.PI;
                var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var centre=radius*radial+Vector3.up*(pitch*t);
                int start=vertices.Count;
                for(int i=0;i<sides;i++)
                {
                    float a=i*2*Mathf.PI/sides;
                    var normal=radial*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a);
                    vertices.Add(centre+wire*normal);
                    normals.Add(normal);
                    colors.Add(paint);
                    if(j==0) continue;
                    int x=start+i,y=start+(i+1)%sides;
                    triangles.Add(x-sides); triangles.Add(y-sides); triangles.Add(x);
                    triangles.Add(x); triangles.Add(y-sides); triangles.Add(y);
                }
            }
        }

        public Mesh Build(ToyKit kit,string name)
        {
            var mesh=kit.NewMesh(name);
            mesh.SetVertices(vertices); mesh.SetNormals(normals);
            mesh.SetColors(colors); mesh.SetTriangles(triangles,0);
            return mesh;
        }
    }

}
