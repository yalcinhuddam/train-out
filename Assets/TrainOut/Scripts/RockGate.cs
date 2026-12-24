using System.Collections.Generic;
using UnityEngine;

namespace TrainOut
{
    // All numbered exits on a board share the same geometry and four finishes.
    sealed class RockKit
    {
        public readonly Mesh Stone,Chunk,Dust;
        public readonly Material[] Stages=new Material[4];

        public RockKit(ToyKit kit)
        {
            var shader=Resources.Load<Shader>("TrainOut/Boulder");
            for(int i=0;i<Stages.Length;i++)
            {
                Stages[i]=kit.Own(new Material(shader));
                Stages[i].SetFloat("_Damage",i);
            }
            Stone=Round(kit,"Boulder",3,.025f,.36f);
            Chunk=Round(kit,"Rock fragment",1,.19f,.80f);
            Dust=Round(kit,"Dust puff",2,0,0);
        }

        // Subdivide an octahedron. Shared corners get identical displacement,
        // while the face normals keep the small planes of the stone visible.
        internal static Mesh Round(ToyKit kit,string name,int depth,float roughness,float facet)
        {
            var vertices=new List<Vector3>();
            var normals=new List<Vector3>();
            var triangles=new List<int>();
            var rotation=Quaternion.Euler(17,32,8);
            Vector3 Shape(Vector3 v)
            {
                v=rotation*v;
                v*=1+roughness*Mathf.Sin(v.x*6+v.z*3)*Mathf.Cos(v.y*5-v.z);
                if(roughness>0) v.z=Mathf.Max(v.z,-.925f);
                return v;
            }
            void Triangle(Vector3 a,Vector3 b,Vector3 c,int steps)
            {
                if(steps>0)
                {
                    var ab=(a+b).normalized;
                    var bc=(b+c).normalized;
                    var ca=(c+a).normalized;
                    Triangle(a,ab,ca,steps-1);
                    Triangle(ab,b,bc,steps-1);
                    Triangle(ca,bc,c,steps-1);
                    Triangle(ab,bc,ca,steps-1);
                    return;
                }
                a=Shape(a); b=Shape(b); c=Shape(c);
                var face=Vector3.Cross(b-a,c-a).normalized;
                void Corner(Vector3 v)
                {
                    triangles.Add(vertices.Count);
                    vertices.Add(v);
                    normals.Add(Vector3.Lerp(v.normalized,face,facet).normalized);
                }
                Corner(a); Corner(b); Corner(c);
            }
            var rim=new[]{Vector3.right,Vector3.back,Vector3.left,Vector3.forward};
            for(int j=0;j<4;j++)
            {
                Triangle(Vector3.up,rim[j],rim[(j+1)%4],depth);
                Triangle(Vector3.down,rim[(j+1)%4],rim[j],depth);
            }
            var mesh=kit.NewMesh(name);
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles,0);
            return mesh;
        }
    }

    sealed class RockGate
    {
        readonly ToyKit kit;
        readonly RockKit art;
        public readonly Transform Node;
        readonly Transform body,number,contact;
        readonly MeshRenderer rock;
        readonly MeshFilter[] digits=new MeshFilter[2],shadows=new MeshFilter[2];
        readonly Transform[] pebbles=new Transform[2];
        Transform[] debris;
        float hit,burst;
        int count;
        const float Duration=.60f,HitTime=.19f;

        public RockGate(ToyKit kit,RockKit art,Vector2 centre,Quaternion plane)
        {
            this.kit=kit;
            this.art=art;
            Node=kit.Node("Rock gate");
            Node.position=Playfield.At(centre,187);
            Node.rotation=plane;
            body=kit.Node("Barrier",Node);
            rock=kit.Draw(body,art.Stone);
            rock.transform.localScale=new Vector3(.59f,.50f,.565f);
            var shade=new Shadows();
            shade.Patch(.035f,-.47f,1.58f,.59f,.39f);
            shade.Patch(0,-.49f,1.06f,.28f,.52f);
            contact=shade.Build(kit,Node).transform;
            contact.gameObject.SetActive(false);
            number=kit.Node("Countdown",body);
            number.localPosition=Vector3.up*.54f;
            for(int j=0;j<2;j++)
            {
                var chip=Fragment(body);
                chip.localPosition=new Vector3(j==0?-.48f:.44f,.23f,j==0?-.425f:-.49f);
                chip.localScale=Vector3.one*(j==0?.107f:.079f);
                chip.localRotation=Quaternion.Euler(25,j*70,10);
                pebbles[j]=chip;
            }
            body.gameObject.SetActive(false);
        }

        Transform Fragment(Transform parent)
        {
            var part=kit.Draw(parent,art.Chunk);
            part.sharedMaterial=art.Stages[0];
            return part.transform;
        }

        void Counter(int value)
        {
            bool pair=value>=10;
            for(int i=0;i<2;i++)
            {
                if(i==1 && !pair)
                {
                    if(digits[i]) digits[i].gameObject.SetActive(false);
                    continue;
                }
                var mesh=kit["Digit"+(pair && i==0 ? value/10 : value%10)];
                if(!digits[i])
                {
                    var face=kit.Draw(number,mesh);
                    var shadow=kit.Draw(face.transform,mesh);
                    kit.Tint(face,Color.white);
                    kit.Tint(shadow,new Color32(44,54,68,255));
                    shadow.transform.localPosition=new Vector3(.006f,-.022f,-.018f);
                    digits[i]=face.GetComponent<MeshFilter>();
                    shadows[i]=shadow.GetComponent<MeshFilter>();
                }
                digits[i].sharedMesh=shadows[i].sharedMesh=mesh;
                digits[i].transform.localScale=Vector3.one*(pair?1.42f:1.76f);
                digits[i].transform.localPosition=Vector3.right*(pair?(i==0?-.18f:.18f):0);
            }
        }

        public void Sync(bool visible,int left)
        {
            int next=visible?Mathf.Max(0,left):0;
            if(next==count) return;
            body.gameObject.SetActive(next>0);
            contact.gameObject.SetActive(visible);
            if(next>0)
            {
                Counter(next);
                rock.sharedMaterial=art.Stages[Mathf.Clamp(4-next,0,3)];
                foreach(var pebble in pebbles) pebble.gameObject.SetActive(next==1);
                if(count>0) hit=HitTime;
            }
            else if(visible)
            {
                kit.Sound?.Play(Cue.Rock);
                kit.Sound?.Feel(Haptic.Heavy);
                hit=0;
                burst=Duration;
                debris=new Transform[14];
                for(int i=0;i<8;i++) debris[i]=Fragment(Node);
                for(int i=8;i<debris.Length;i++)
                {
                    var dust=kit.Draw(Node,art.Dust);
                    kit.Tint(dust,new Color32(249,238,221,255));
                    debris[i]=dust.transform;
                }
                Animate(0);
            }
            count=next;
        }

        internal void Impact()
        {
            if(count>0) hit=HitTime;
        }

        public void Animate(float dt)
        {
            if(hit>0)
            {
                hit=Mathf.Max(0,hit-dt);
                float f=hit/HitTime;
                body.localPosition=Vector3.right*(.055f*f*Mathf.Sin(f*4*Mathf.PI));
                number.localScale=Vector3.one*(1+.16f*Mathf.Sin(f*Mathf.PI));
            }
            if(burst<=0) return;
            burst=Mathf.Max(0,burst-dt);
            if(burst==0)
            {
                contact.gameObject.SetActive(false);
                foreach(var part in debris) ToyKit.Release(part.gameObject);
                debris=null;
                return;
            }
            float t=1-burst/Duration;
            float fade=1-Mathf.SmoothStep(0,1,(t-.55f)/.45f);
            contact.localScale=new Vector3((1+.8f*t)*fade,1,fade);
            contact.localPosition=Vector3.back*(.54f*(1-fade));
            for(int i=0;i<debris.Length;i++)
            {
                var part=debris[i];
                float side=i%2==0?-1:1;
                if(i>=8)
                {
                    int k=(i-8)/2;
                    float size=(.15f+.045f*k)*Mathf.Sin(Mathf.PI*Mathf.Min(1,t*1.25f));
                    part.localScale=Vector3.one*size;
                    part.localPosition=new Vector3(side*(.11f+.07f*k+.4f*t),.12f,
                        -.52f+.33f*k+.67f*t+side*.11f);
                    continue;
                }
                // Heavy chunks bounce near the ground. Smaller pieces fan
                // up and out so the larger silhouettes stay distinct.
                int row=i/2;
                float radius=.41f-.078f*row;
                float start=-.20f+.16f*row;
                float speed=(row switch { 0=>1.16f, 1=>2.95f, 2=>3.65f, _=>4.02f })+side*.11f;
                float floor=-.65f+radius-.045f*(i%3);
                float land=(speed+Mathf.Sqrt(speed*speed+20*(start-floor)))/10;
                float h=t<land ? start+t*(speed-5*t) :
                    floor+Mathf.Max(0,(t-land)*(.33f*(10*land-speed)-5*(t-land)));
                float reach=row switch { 0=>.54f, 1=>.97f, 2=>.69f, _=>.26f };
                float x=side*Mathf.Lerp(.16f,reach,1-Mathf.Pow(1-t,5));
                part.localPosition=new Vector3(x,.29f+.12f*(i%3),h);
                part.localRotation=Quaternion.Euler(31*i+305*t,side*276*t,54*i+side*214*t);
                float scale=radius*Mathf.SmoothStep(.6f,1,t/.22f)*fade;
                part.localScale=new Vector3(scale,scale,(i%2==0?.80f:1.17f)*scale);
            }
        }
    }
}
