using UnityEngine;

namespace TrainOut
{
    public sealed class Dashboard
    {
        readonly Transform root;
        readonly Transform floor;
        readonly Shader finish;
        readonly MeshRenderer[] hearts = new MeshRenderer[3];
        readonly MeshFilter[] digits = new MeshFilter[5];
        readonly ToyKit kit;
        readonly Camera lens;
        float relativeSize,relativeOffset;
        int seconds=-1, lives=-1;
        public Vector2 Gear {get;private set;}
        public float Scale=>root.localScale.x;
        enum Art { Floor, Level, Heart, Gear }

        MeshRenderer Tile(Art art,int width,int height)
        {
            var mesh=kit.NewMesh(art.ToString());
            float x=width*.005f, z=height*.005f;
            mesh.vertices=new[]{new Vector3(-x,0,-z),new Vector3(x,0,-z),
                                new Vector3(-x,0,z),new Vector3(x,0,z)};
            float u=width*.5f, v=height*.5f;
            mesh.uv=new[]{new Vector2(-u,-v),new Vector2(u,-v),new Vector2(-u,v),new Vector2(u,v)};
            mesh.triangles=new[]{0,2,1,1,2,3};
            var material=kit.Own(new Material(finish));
            material.SetFloat("_Icon",(int)art);
            if(art==Art.Floor) material.renderQueue=2600;
            var r=kit.Draw(art==Art.Floor?null:root,mesh);
            r.sharedMaterial=material;
            return r;
        }

        public Dashboard(ToyKit kit,Camera lens,int level)
        {
            this.kit=kit;
            this.lens=lens;
            finish=Resources.Load<Shader>("TrainOut/Dashboard");
            root=kit.Node("Dashboard");
            root.rotation=lens.transform.rotation*Quaternion.Euler(-90,0,0);
            floor=Tile(Art.Floor,2,2).transform;
            floor.rotation=root.rotation;
            Color ink=new Color32(56,65,80,255);
            var shade=new Shadows();
            int[] centers={270,303,328,353,386};
            for(int j=0;j<5;j++)
            {
                float x=(centers[j]-582)*.01f;
                var r=kit.Draw(root,kit["Digit0"]);
                r.transform.localPosition=new Vector3(x,.06f,0);
                kit.Tint(r,ink);
                digits[j]=r.GetComponent<MeshFilter>();
                r.transform.localScale=Vector3.one*1.23f;
                shade.Patch(x,-.12f,j==2?.28f:.49f,.62f,.18f,.3f);
            }
            shade.Build(kit,root);
            for(int j=0;j<3;j++)
            {
                hearts[j]=j==0?Tile(Art.Heart,112,128):UnityEngine.Object.Instantiate(hearts[0],root);
                hearts[j].transform.localPosition=new Vector3((j-1)*.68f,0,0);
            }
            var gear=Tile(Art.Gear,128,128);
            gear.transform.localPosition=new Vector3(2.61f,0,0);
            kit.Tint(gear,ink);
            var plate=Tile(Art.Level,170,146);
            kit.Tint(plate,new Color32(11,108,174,255));
            plate.transform.localPosition=new Vector3(-4.09f,0,0);
            BoardBadge.DrawNumber(kit,plate.transform,level);
        }

        // Normalised viewport, origin at the bottom left. Keep the header
        // independent of the board size, camera zoom and phone cutouts.
        public Rect PlayArea()
        {
            Rect safe=new Rect(0,0,1,1);
            if(!lens.targetTexture && Application.isPlaying)
            {
                var pixels=Screen.safeArea;
                safe=Rect.MinMaxRect(pixels.xMin/Screen.width,pixels.yMin/Screen.height,
                    pixels.xMax/Screen.width,pixels.yMax/Screen.height);
            }
            relativeSize=Mathf.Min(1/6.755f,lens.aspect*safe.width/5.02f);
            relativeOffset=Mathf.Min(.66f+(6.265f-6.755f*.66f)*relativeSize,
                safe.yMax*2-1-.47f*relativeSize);
            float top=(1+relativeOffset-.94f*relativeSize)*.5f;
            float bottom=Mathf.Max(.04f,safe.yMin+.012f);
            return Rect.MinMaxRect(safe.xMin+.035f,bottom,safe.xMax-.035f,top);
        }

        public void Fit()
        {
            floor.position=lens.transform.position+lens.transform.forward*78;
            floor.localScale=new Vector3(lens.aspect,1,1)*(100*lens.orthographicSize);
            float size=lens.orthographicSize*relativeSize;
            root.localScale=Vector3.one*size;
            float offset=lens.orthographicSize*relativeOffset;
            root.position=lens.transform.position+lens.transform.forward*5+lens.transform.up*offset;
            Gear=new Vector2(582+261*size,675.5f-offset*100);
        }
        public void Show(float time,int life)
        {
            int n=Mathf.CeilToInt(time);
            if(n!=seconds)
            {
                seconds=n;
                int[] parts={n/600,n/60%10,10,n%60/10,n%10};
                for(int i=0;i<5;i++) digits[i].sharedMesh=kit["Digit"+parts[i]];
            }
            if(life==lives) return;
            lives=life;
            for(int j=0;j<3;j++)
                kit.Tint(hearts[j],j<life?new Color32(255,51,48,255):new Color32(215,222,231,255));
        }
    }
}
