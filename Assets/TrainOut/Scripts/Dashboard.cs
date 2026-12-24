using UnityEngine;

namespace TrainOut
{
    public sealed class Dashboard
    {
        readonly Transform root;
        readonly Transform floor;
        readonly Shader finish;
        readonly MeshRenderer[] hearts = new MeshRenderer[3];
        readonly StationUI tray;
        readonly string number, difficulty;
        public readonly bool HasHint;
        public Vector2 HintScreen {get;private set;}
        const float HintX=150, HintY=56;
        public bool HintHit(Vector2 screen)
        {
            if(!HasHint) return false;
            var distance=(screen-HintScreen)/tray.Scale;
            return Mathf.Abs(distance.x)<=54 && Mathf.Abs(distance.y)<=22;
        }
        float clock, pulse, headerY;
        string timer;
        float drawnY=float.NaN,drawnPulse;
        int drawnSeconds;
        public Vector2 PauseScreen {get;private set;}
        readonly ToyKit kit;
        readonly Camera lens;
        int seconds=-1, lives=-1;
        readonly float[] breaking=new float[3];
        static readonly Color32 Full=new Color32(255,51,48,255), Empty=new Color32(215,222,231,255);
        public Vector2 Gear {get;private set;}
        public float Scale=>root.localScale.x;
        enum Art { Floor, Heart=2 }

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
            number=level.ToString();
            difficulty=Layouts.Difficulty(level);
            HasHint=level>=Layouts.HintLevel;
            tray=new StationUI(kit,3046);
            for(int j=0;j<3;j++)
            {
                hearts[j]=j==0?Tile(Art.Heart,112,128):UnityEngine.Object.Instantiate(hearts[0],root);
                hearts[j].transform.localPosition=new Vector3((62+j*34)/50f,0,0);
            }
        }

        public Rect PlayArea()
        {
            Rect safe=StationUI.Safe(lens);
            float unit=StationUI.Units(safe);
            headerY=36+29*Mathf.Clamp01((safe.height/safe.width-1.25f)/.75f);
            var view=lens.pixelRect;
            float top=(safe.yMax-view.yMin-(headerY+(HasHint ? 85 : 45))*unit)/view.height;
            float bottom=Mathf.Max(.04f,(safe.yMin-view.yMin)/view.height+.012f);
            return Rect.MinMaxRect((safe.xMin-view.xMin)/view.width+.035f,bottom,
                (safe.xMax-view.xMin)/view.width-.035f,top);
        }

        public void Fit()
        {
            floor.position=lens.transform.position+lens.transform.forward*78;
            floor.localScale=new Vector3(lens.aspect,1,1)*(100*lens.orthographicSize);
            tray.Begin(lens);
            float y=headerY-tray.Height*.5f;
            var center=tray.Centre-Vector2.up*(y*tray.Scale);
            HintScreen=center+new Vector2(HintX,-HintY)*tray.Scale;
            PauseScreen=center+Vector2.right*(181*tray.Scale);
            float unit=2*lens.orthographicSize/lens.pixelHeight;
            root.localScale=Vector3.one*(unit*tray.Scale*50);
            root.position=lens.ScreenToWorldPoint(new Vector3(center.x,center.y,5));
            var delta=(PauseScreen-lens.pixelRect.center)*unit*100;
            Gear=new Vector2(582+delta.x,675.5f-delta.y);

            if(y==drawnY && drawnPulse==pulse && drawnSeconds==seconds) return;
            drawnY=y;
            drawnPulse=pulse;
            drawnSeconds=seconds;
            tray.Shadow(1,y+5,406,53,7);
            tray.Quad(1,y+2,417,62,new Color32(187,170,153,255),29);
            tray.Quad(1,y,417,61,Color.white,29);
            tray.Quad(1,y+1,414,57,new Color32(250,243,234,255),28,StationUI.Face.Gloss);
            tray.Art(-196,y,12,12,new Rect(20,59,12,12),6);
            tray.Shadow(-121,y+3,118,37,3);
            // Reuse the blue part of the badge behind the number.
            tray.Art(-121,y,125,40,new Rect(39,45,125,40),16);
            bool triple=number.Length>=3;
            float gap=triple ? 42 : number.Length==1 ? 19 : 28;
            tray.Art(-73.5f-gap*.5f,y,gap,39,new Rect(129,45,2,39));
            if(triple) tray.Art(-144,y,62,30,new Rect(53,50,76,30));
            else if(number.Length==2) tray.Art(-137,y,74,30,new Rect(53,50,76,30));
            float labelX=triple ? -94 : -82;
            tray.Text(number,labelX,y+1,23,triple?38:25,StationUI.Ink);
            tray.Text(number,labelX,y-1,23,triple?38:25,Color.white);
            tray.Text(timer,-7,y,28+pulse*3,86,seconds<=10 ? Full : StationUI.Ink);
            tray.Shadow(181,y+3,42,41,3);
            tray.Art(181,y,45,45,new Rect(381,42,45,45),22);
            if(HasHint) DrawTools(y+HintY);
            tray.End();
        }

        void DrawTools(float y)
        {
            if(difficulty.Length>0)
            {
                Color32 tone=difficulty=="MEDIUM" ? new Color32(103,83,202,255)
                    : difficulty=="HARD" ? new Color32(208,88,18,255) : new Color32(198,43,68,255);
                tray.Shadow(-121,y+3,122,30,4);
                tray.Quad(-121,y,126,32,tone,16,StationUI.Face.Gloss);
                tray.Text(difficulty,-121,y,17,110,Color.white);
            }
            tray.Shadow(HintX,y+4,101,34,5);
            tray.Quad(HintX,y+2,104,36,new Color32(210,124,25,255),18);
            tray.Quad(HintX,y,104,36,new Color32(255,211,76,255),18,StationUI.Face.Gloss);
            float bulb=HintX-29;
            tray.Quad(bulb,y+9,8,4,StationUI.Ink,2);
            tray.Quad(bulb,y+4,10,5,Color.white,2);
            tray.Quad(bulb,y-3,17,17,Color.white,9);
            tray.Text("HINT",HintX+10,y,20,57,StationUI.Ink);
        }
        public void Tick(float dt)
        {
            clock+=dt;
            for(int j=0;j<3;j++)
            {
                float beat=Mathf.Repeat(clock-.09f*j,3.2f);
                float pop=j<lives && beat<.38f ? .105f*Mathf.Sin(beat*Mathf.PI/.38f) : 0;
                hearts[j].transform.localScale=Vector3.one*(1+pop);
                if(breaking[j]<=0) continue;
                breaking[j]=Mathf.Max(0,breaking[j]-dt);
                kit.Effect(hearts[j],"_Break",breaking[j]>0 ? 1-breaking[j]/.4f : 0);
                if(breaking[j]==0) kit.Tint(hearts[j],Empty);
            }
        }
        public void Show(float time,int life)
        {
            int n=Mathf.CeilToInt(time);
            if(n!=seconds)
            {
                seconds=n;
                timer=(n/60).ToString("00")+":"+(n%60).ToString("00");
            }
            pulse=time<=10 ? Mathf.Sin(Mathf.PI*Mathf.Min(1,(n-time)*2.5f)) : 0;
            if(life==lives) return;
            for(int j=0;j<3;j++)
            {
                if(j>=life && j<lives) breaking[j]=.4f;
                else if(breaking[j]==0) kit.Tint(hearts[j],j<life ? Full : Empty);
            }
            lives=life;
        }
    }
}
