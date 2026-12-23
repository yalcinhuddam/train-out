using UnityEngine;

namespace TrainOut
{
    // One set of meshes and materials for every frozen train on this board.
    sealed class IceKit
    {
        public readonly Material Shell,Engine;
        public readonly Mesh Quad,Chip;
        public readonly System.Collections.Generic.List<Vector3> Vertices=new System.Collections.Generic.List<Vector3>();
        public readonly MaterialPropertyBlock Counter=new MaterialPropertyBlock();

        public IceKit(ToyKit kit)
        {
            Engine=kit.Own(new Material(kit.Solid));
            Engine.SetInt("_IceMask",1);
            Shell=kit.Own(new Material(Resources.Load<Shader>("TrainOut/Frozen")));
            Shell.mainTexture=Resources.Load<Texture2D>("TrainOut/IceBlock");
            Shell.SetTexture("_Digits",Resources.Load<Texture2D>("TrainOut/IceNumbers"));
            Quad=kit.NewMesh("Frosted ice");
            Quad.vertices=new[]{new Vector3(-.5f,-.5f),new Vector3(.5f,-.5f),
                new Vector3(-.5f,.5f),new Vector3(.5f,.5f)};
            Quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};
            Quad.triangles=new[]{0,2,1,1,2,3};
            Chip=kit.NewMesh("Crystal");
            var rim=new[]{new Vector3(-.45f,.12f,0),new Vector3(-.12f,.7f,0),
                new Vector3(.43f,.24f,0),new Vector3(.3f,-.34f,0),new Vector3(-.22f,-.51f,0)};
            var vertices=new Vector3[30];
            var colors=new Color32[30];
            var triangles=new int[30];
            for(int i=0;i<10;i++)
            {
                int j=i*3;
                vertices[j]=rim[i%5];
                vertices[j+1]=rim[(i+1)%5];
                vertices[j+2]=new Vector3(.04f,.03f,i<5?-.34f:.38f);
                triangles[j]=j;
                triangles[j+1]=i<5?j+1:j+2;
                triangles[j+2]=i<5?j+2:j+1;
                colors[j]=new Color32(72,208,255,0);
                colors[j+1]=new Color32(148,239,255,0);
                colors[j+2]=new Color32(231,254,255,0);
            }
            Chip.vertices=vertices;
            Chip.colors32=colors;
            Chip.triangles=triangles;
            Chip.RecalculateNormals();
        }
    }

    sealed class IceBlock
    {
        readonly Transform face;
        readonly MeshRenderer shell,engine;
        readonly Lead cable;
        readonly Vector3 originalScale,frozenScale;
        readonly ToyKit kit;
        readonly IceKit art;
        readonly float width;
        Transform[] chips;
        int count;
        float bounce,burst;
        const float BreakTime=.36f;
        public readonly Transform Node;
        bool Breaking=>burst>0;

        public IceBlock(ToyKit kit,IceKit art,Piece p,Playfield.View train,float width)
        {
            this.kit=kit;
            this.art=art;
            engine=train.Paint;
            cable=train.Cord;
            originalScale=engine.transform.localScale;
            this.width=width;
            Node=kit.Node("Ice");
            Node.rotation=Quaternion.Euler(Playfield.Angle,0,0);
            Node.position=Playfield.At(p.Home,167);
            // The cab, chimney and wheels are asymmetric. Centre on their
            // projected silhouette, including on bends and front/back views.
            var model=engine.transform;
            model.GetComponent<MeshFilter>().sharedMesh.GetVertices(art.Vertices);
            var toFace=Node.worldToLocalMatrix*model.localToWorldMatrix;
            var bounds=new Bounds(toFace.MultiplyPoint3x4(art.Vertices[0]),Vector3.zero);
            foreach(var vertex in art.Vertices) bounds.Encapsulate(toFace.MultiplyPoint3x4(vertex));
            float fit=Mathf.Min(1,width*.76f/Mathf.Max(bounds.size.x,bounds.size.y));
            frozenScale=originalScale*fit;
            Vector3 centre=Vector3.Lerp(toFace.MultiplyPoint3x4(Vector3.zero),bounds.center,fit);
            Node.Translate(centre.x,centre.y,0,Space.Self);

            shell=kit.Draw(Node,art.Quad);
            shell.sharedMaterial=art.Shell;
            face=shell.transform;
            face.localScale=Vector3.one*width;
            var shadow=kit.Node("Ice contact",face);
            shadow.localRotation=Quaternion.Euler(-90,0,0);
            var shade=new Shadows();
            shade.Patch(.025f,-.43f,1.10f,.29f,.27f,.42f);
            shade.Patch(.01f,-.445f,.87f,.17f,.32f,.38f);
            shade.Build(kit,shadow);
            face.gameObject.SetActive(false);
        }

        public void Sync(bool visible,int remaining)
        {
            int next=visible?remaining:0;
            if(count==next) return;
            if(next>0)
            {
                engine.sharedMaterial=cable.Renderer.sharedMaterial=art.Engine;
                engine.transform.localScale=frozenScale;
                art.Counter.SetFloat("_Count",next);
                shell.SetPropertyBlock(art.Counter);
                face.gameObject.SetActive(true);
                if(count>0) bounce=.15f;
            }
            else
            {
                engine.sharedMaterial=cable.Renderer.sharedMaterial=kit.Solid;
                engine.transform.localScale=originalScale;
                face.gameObject.SetActive(false);
                bounce=0;
                if(visible) Break();
            }
            // Freezing and thawing move the socket with the scaled cab.
            if(visible && (count>0)!=(next>0)) cable.Render();
            count=next;
        }

        void Break()
        {
            burst=BreakTime;
            chips=new Transform[8];
            for(int i=0;i<chips.Length;i++)
                chips[i]=kit.Draw(Node,art.Chip).transform;
            Animate(0);
        }

        public void Animate(float dt)
        {
            if(bounce>0)
            {
                bounce=Mathf.Max(0,bounce-dt);
                face.localScale=Vector3.one*(width*(1+.065f*Mathf.Sin(Mathf.PI*bounce/.15f)));
            }
            if(!Breaking) return;
            burst=Mathf.Max(0,burst-dt);
            float t=1-burst/BreakTime;
            for(int i=0;i<chips.Length;i++)
            {
                var shard=chips[i];
                if(!Breaking)
                {
                    ToyKit.Release(shard.gameObject);
                    continue;
                }
                // Different launch speeds, common gravity and no random state.
                float side=i%2==0?-1:1;
                float speed=.26f+.09f*((i*3)%5);
                float rise=.44f+.19f*((i*5)%7);
                float x=side*(.26f+speed*t);
                float y=-.28f+.18f*(i/2)+rise*t-1.18f*t*t;
                shard.localPosition=new Vector3(width*x,width*y,-.25f);
                shard.localRotation=Quaternion.Euler(i*21+410*t,side*330*t,i*47+side*240*t);
                shard.localScale=Vector3.one*(width*(.09f+.025f*(i%4))*(1-Mathf.SmoothStep(0,1,(t-.27f)/.73f)));
            }
            if(!Breaking) chips=null;
        }
    }
}
