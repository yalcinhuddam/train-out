using System.Collections.Generic;
using UnityEngine;

namespace TrainOut
{
    // One camera-aligned batch per layer. Artwork and hit targets use the
    // same top-down, safe-area-centred coordinates on phones and tablets.
    sealed class StationUI
    {
        public enum Face { Solid, Art, Sign, Red, Ink, Letter, Portrait, Shadow, Sun, Ring, Gloss, Star, LifeFlash, Hand, Moon, Lesson }
        const int FontSize=64;
        const string Alphabet=" ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!?:.,'-";
        readonly Font font;
        readonly Mesh mesh;
        readonly Material material;
        readonly MeshRenderer renderer;
        readonly List<Vector3> points=new List<Vector3>(1024);
        readonly List<Vector4> uv=new List<Vector4>(1024),shapes=new List<Vector4>(1024);
        readonly List<Color32> colors=new List<Color32>(1024);
        readonly List<int> indices=new List<int>(1536);
        public float Zoom=1, Alpha=1, Offset;
        public Vector2 Origin;
        public float Scale {get;private set;}
        public Vector2 Centre {get;private set;}
        public float Height {get;private set;}
        public static readonly Color Ink=new Color32(22,50,86,255);
        public static readonly Color Shade=new Color(.035f,.107f,.21f,.34f);

        public StationUI(ToyKit kit,int queue)
        {
            mesh=kit.NewMesh(queue<4000 ? "Station clock" : "Station panels");
            mesh.MarkDynamic();
            renderer=kit.Draw(null,mesh);
            renderer.sharedMaterial=material=kit.Own(new Material(Resources.Load<Shader>("TrainOut/StationUI")));
            material.renderQueue=queue;
            material.mainTexture=Resources.Load<Texture2D>("TrainOut/StationArt");
            if(queue==4000) material.SetTexture("_Hand",Resources.Load<Texture2D>("TrainOut/TapHand"));
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        public static Rect Safe(Camera cam)=>cam.targetTexture || !Application.isPlaying ? cam.pixelRect : Screen.safeArea;
        public static float Units(Rect safe)=>Mathf.Min(safe.width/444,safe.height/660);
        public Vector2 Local(Vector2 screen)
        {
            var d=(screen-Centre)/Scale;
            return new Vector2(d.x,-d.y-Offset)/Zoom;
        }
        public void Begin(Camera cam)
        {
            points.Clear(); uv.Clear(); shapes.Clear(); colors.Clear(); indices.Clear();
            var safe=Safe(cam);
            Scale=Units(safe);
            Height=safe.height/Scale;
            Centre=safe.center;
            Zoom=Alpha=1;
            Offset=0;
            Origin=Vector2.zero;
            var t=renderer.transform;
            t.SetPositionAndRotation(cam.ScreenToWorldPoint(new Vector3(Centre.x,Centre.y,2)),cam.transform.rotation);
            t.localScale=Vector3.one*(Scale*2*cam.orthographicSize/cam.pixelHeight);
        }
        public void End()
        {
            renderer.enabled=points.Count>0;
            if(!renderer.enabled) return;
            mesh.Clear(false);
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetUVs(0,uv);
            mesh.SetUVs(1,shapes);
            mesh.SetTriangles(indices,0);
        }
        public void Portrait(RenderTexture rt,float y,float width)
        {
            material.SetTexture("_Portrait",rt);
            Quad(0,y,width,width*rt.height/rt.width,Color.white,0,Face.Portrait);
        }
        string lessonSheet;
        Texture2D lessonTexture;
        public void ReleaseLesson()
        {
            if(material && lessonSheet!=null) material.SetTexture("_Lessons",null);
            if(lessonTexture) Resources.UnloadAsset(lessonTexture);
            lessonTexture=null;
            lessonSheet=null;
        }
        public void LessonImage(string sheet,float x,float y,float width,float height,Rect uvRect)
        {
            if(lessonSheet!=sheet)
            {
                ReleaseLesson();
                lessonTexture=Resources.Load<Texture2D>(sheet);
                material.SetTexture("_Lessons",lessonTexture);
                lessonSheet=sheet;
            }
            Quad(x,y,width,height,Color.white,12,Face.Lesson,0,uvRect);
        }
        public void Art(float x,float y,float w,float h,Rect src,float radius=0,Face face=Face.Art,float angle=0)
            =>Quad(x,y,w,h,Color.white,radius,face,angle,src);
        public void Shadow(float x,float y,float w,float h,float blur)
            =>Quad(x,y,w+4*blur,h+4*blur,Shade,blur,Face.Shadow);
        public void Quad(float x,float y,float w,float h,Color color,float radius=0,Face face=Face.Solid,
            float angle=0,Rect src=default,CharacterInfo glyph=default)
        {
            float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
            x+=Origin.x;
            y+=Origin.y;
            var shape=new Vector4(w*.5f,h*.5f,radius,(int)face);
            color.a*=Alpha;
            int first=points.Count;
            for(int i=0;i<4;i++)
            {
                int u=i==1 || i==2 ? 1 : 0,v=i>=2 ? 1 : 0;
                float dx=(u-.5f)*w,dy=(v-.5f)*h;
                points.Add(new Vector3((x+c*dx-s*dy)*Zoom,-Offset-(y+s*dx+c*dy)*Zoom,0));
                Vector2 coord;
                if(face==Face.Letter) coord=i==0 ? glyph.uvTopLeft : i==1 ? glyph.uvTopRight :
                    i==2 ? glyph.uvBottomRight : glyph.uvBottomLeft;
                else if(face==Face.Lesson) coord=new Vector2(src.x+src.width*u,1-(src.y+src.height*v));
                else if(face==Face.Portrait || face==Face.Hand) coord=new Vector2(u,1-v);
                else coord=new Vector2((src.x+src.width*u)/1774,1-(src.y+src.height*v)/887);
                uv.Add(new Vector4(2*u-1,2*v-1,coord.x,coord.y));
                shapes.Add(shape);
                colors.Add(color);
            }
            indices.Add(first); indices.Add(first+1); indices.Add(first+2);
            indices.Add(first); indices.Add(first+2); indices.Add(first+3);
        }
        public void Text(string text,float x,float y,float size,float width,Color color)
        {
            font.RequestCharactersInTexture(Alphabet,FontSize,FontStyle.Bold);
            material.SetTexture("_FontTex",font.material.mainTexture);
            int length=0;
            foreach(char ch in text)
            {
                font.GetCharacterInfo(ch,out var g,FontSize,FontStyle.Bold);
                length+=g.advance;
            }
            float scale=Mathf.Min(size/FontSize,width/Mathf.Max(length,1));
            x-=length*scale*.5f;
            foreach(char ch in text)
            {
                font.GetCharacterInfo(ch,out var g,FontSize,FontStyle.Bold);
                if(ch!=' ') Quad(x+(g.minX+g.maxX)*.5f*scale,y+(23-(g.minY+g.maxY)*.5f)*scale,
                    g.glyphWidth*scale,g.glyphHeight*scale,color,0,Face.Letter,0,default,g);
                x+=g.advance*scale;
            }
        }
    }
}
