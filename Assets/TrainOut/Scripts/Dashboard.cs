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
        const float HintX=92, HintY=60;
        public Vector2 ThemeScreen {get;private set;}
        public bool ThemeHit(Vector2 screen)=>(screen-ThemeScreen).sqrMagnitude<=625*tray.Scale*tray.Scale;
        bool night;
        static readonly Color Navy=new Color32(12,28,62,255), Cream=new Color32(255,240,215,255),
            Rim=new Color32(126,171,219,255), Gold=new Color32(255,185,10,255);
        public void SetNight(bool value)
        {
            if(night==value) return;
            night=value;
            floor.GetComponent<MeshRenderer>().sharedMaterial.SetFloat("_Night",night ? 1 : 0);
            drawnY=float.NaN;
        }
        public bool HintHit(Vector2 screen)
        {
            if(!HasHint) return false;
            var distance=(screen-HintScreen)/tray.Scale;
            return Mathf.Abs(distance.x)<=60 && Mathf.Abs(distance.y)<=23;
        }
        readonly bool transfer,hook;
        float clock, pulse, headerY;
        string timer;
        float drawnY=float.NaN,drawnPulse;
        int drawnSeconds;
        public Vector2 PauseScreen {get;private set;}
        readonly ToyKit kit;
        readonly Camera lens;
        int seconds=-1, lives=-1;
        readonly float[] breaking=new float[3];
        static readonly Color32 Full=new Color32(251,34,30,255), Empty=new Color32(215,222,231,255);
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

        public Dashboard(ToyKit kit,Camera lens,int level,bool transfer=false)
        {
            this.kit=kit;
            this.lens=lens;
            this.transfer=transfer;
            hook=level==Layouts.HookLevel;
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
                hearts[j].transform.localPosition=new Vector3((56+j*36)/50f,0,0);
            }
        }

        public Rect PlayArea()
        {
            Rect safe=StationUI.Safe(lens);
            float unit=StationUI.Units(safe);
            headerY=36+29*Mathf.Clamp01((safe.height/safe.width-1.25f)/.75f);
            var view=lens.pixelRect;
            // Respect an existing notch. On tall edge-to-edge displays give
            // the raised dashboard the same breathing room above the tray.
            headerY+=Mathf.Max(0,30-(view.yMax-safe.yMax)/unit)*Mathf.InverseLerp(1.5f,2,safe.height/safe.width);
            float top=(safe.yMax-view.yMin-(headerY+(transfer ? 102 : 87))*unit)/view.height;
            float bottom=Mathf.Max(.04f,(safe.yMin-view.yMin)/view.height+.012f);
            // Only the left-hand controller shares the hint row on the hook board.
            if(hook)
            {
                top+=22*unit/view.height;
                bottom+=18*unit/view.height;
            }
            float margin=transfer ? .008f : .035f;
            return Rect.MinMaxRect((safe.xMin-view.xMin)/view.width+margin,bottom,
                (safe.xMax-view.xMin)/view.width-margin,top);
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
            ThemeScreen=PauseScreen-Vector2.up*(HintY*tray.Scale);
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
            tray.Quad(1,y+2,417,62,night ? Navy : new Color32(189,159,137,255),29);
            tray.Quad(1,y,417,61,night ? Rim : Color.white,29);
            tray.Quad(1,y+1,414,57,night ? Navy : new Color32(254,244,236,255),28,StationUI.Face.Gloss);
            tray.Art(-196,y,12,12,new Rect(20,59,12,12),6);
            tray.Shadow(-121,y+3,118,37,3);
            // Reuse the blue part of the badge behind the number.
            tray.Art(-121,y,125,40,new Rect(39,45,125,40),16);
            bool triple=number.Length>=3;
            float gap=triple ? 42 : number.Length==1 ? 19 : 28;
            tray.Art(-73.5f-gap*.5f,y,gap,39,new Rect(129,45,2,39));
            if(triple) tray.Art(-144,y,62,30,new Rect(53,50,76,30));
            else if(number.Length==2) tray.Art(-138,y,72,30,new Rect(53,50,76,30));
            float labelX=triple ? -94 : -84;
            tray.Text(number,labelX,y+1,24,triple?39:26,StationUI.Ink);
            tray.Text(number,labelX,y-1,24,triple?39:26,Color.white);
            tray.Text(timer,-12,y+1,29+pulse*3,86,night ? Color.black : Color.white);
            tray.Text(timer,-12,y,29+pulse*3,86,seconds<=10 ? Full : night ? Cream : StationUI.Ink);
            if(night)
            {
                Dial(y);
                tray.Quad(176,y,6,19,Cream,3,StationUI.Face.Gloss);
                tray.Quad(186,y,6,19,Cream,3,StationUI.Face.Gloss);
            }
            else
            {
                tray.Shadow(181,y+3,42,41,3);
                tray.Art(181,y,45,45,new Rect(381,42,45,45),22);
            }
            DrawTheme(y+HintY);
            if(HasHint) DrawTools(y+HintY);
            tray.End();
        }

        void Dial(float y)
        {
            tray.Shadow(181,y+3,45,45,4);
            tray.Quad(181,y+1,46,46,Navy,23);
            tray.Quad(181,y,45,45,Rim,22.5f,StationUI.Face.Gloss);
            tray.Quad(181,y,42,42,Navy,21,StationUI.Face.Gloss);
        }
        void DrawTheme(float y)
        {
            Dial(y);
            if(night)
            {
                for(int i=0;i<8;i++)
                {
                    float a=i*Mathf.PI/4;
                    tray.Quad(181+14*Mathf.Cos(a),y+14*Mathf.Sin(a),6,3,Gold,1.5f,StationUI.Face.Gloss,a);
                }
                tray.Quad(181,y+1,18,18,new Color32(183,85,9,255),9);
                tray.Quad(181,y,18,18,Gold,9,StationUI.Face.Gloss);
            }
            else
            {
                tray.Quad(180,y,24,24,Cream,12,StationUI.Face.Moon);
                tray.Quad(190,y-7,4,4,Gold,2);
                tray.Quad(186,y-2,2,2,Cream,1);
            }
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
            DrawHintButton(tray,HintX,y);
        }
        internal static void DrawHintButton(StationUI tray,float x,float y)
        {
            tray.Shadow(x,y+4,112,38,5);
            tray.Quad(x,y+2,117,40,new Color32(196,109,15,255),20);
            tray.Quad(x,y,117,40,new Color32(255,168,25,255),20);
            tray.Quad(x,y,115,38,new Color32(255,200,31,255),19,StationUI.Face.Gloss);
            float bulb=x-33;
            tray.Quad(bulb,y+10,8,5,StationUI.Ink,2);
            tray.Quad(bulb,y+4,10,7,Color.white,2);
            tray.Quad(bulb,y-4,18,18,Color.white,9);
            tray.Text("HINT",x+12,y,23,66,StationUI.Ink);
        }
        public void Tick(float dt)
        {
            clock+=dt;
            for(int j=0;j<3;j++)
            {
                float beat=Mathf.Repeat(clock-.09f*j,3.2f);
                float pop=j<lives && beat<.38f ? .105f*Mathf.Sin(beat*Mathf.PI/.38f) : 0;
                hearts[j].transform.localScale=Vector3.one*(1.145f+pop);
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
