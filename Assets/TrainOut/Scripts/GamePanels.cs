using UnityEngine;
using Face=TrainOut.StationUI.Face;

namespace TrainOut
{
    public sealed partial class TrainGame
    {
        StationUI ui;
        float panelTime,hintTime,soundSlide,musicSlide,hapticSlide;
        const float LifeFlashDuration=.32f;
        float lifeFlash;
        readonly bool[] seenHint=new bool[Layouts.Count];
        bool home,confirm;
        bool Modal=>State==Mode.Paused || State==Mode.Won || State==Mode.Lost || State==Mode.Intro;
        enum Control { None, Sound, Music, Haptics, Primary, Secondary }
        Control pressed;
        int pointer;
        static readonly Rect Resume=new Rect(501,503,329,94), Restart=new Rect(517,618,298,73),
            Next=new Rect(938,552,343,84),
            Retry=new Rect(1381,545,344,89), Home=new Rect(1403,648,302,70);

        void ResetButtons()
        {
            pressed=Control.None;
            pointer=-1;
        }

        void ClearPanel()
        {
            ClearIntro();
            if(portrait) portrait.targetTexture=null;
            portrait=null;
            resultTrack=approach=null;
            model=null;
            System.Array.Clear(steam,0,steam.Length);
            ui=null;
            ResetButtons();
            home=confirm=false;
            if(hintTime>=1.5f) seenHint[level]=true;
            panelTime=hintTime=lifeFlash=0;
        }

        void Activate(Control button)
        {
            if(button==Control.None) return;
            if(button==Control.Music)
            {
                sound.ToggleMusic();
                return;
            }
            if(button==Control.Sound || button==Control.Haptics)
            {
                sound.Toggle(button==Control.Sound);
                return;
            }
            if(State!=Mode.Paused || button!=Control.Primary) sound.Play(Cue.Button);
            bool primary=button==Control.Primary;
            if(State==Mode.Intro)
            {
                ClearIntro();
                State=Mode.Ready;
            }
            else if(confirm)
            {
                if(primary) RestartCampaign();
                else confirm=false;
            }
            else if(home)
            {
                if(primary) Load(level);
                else confirm=true;
            }
            else if(State==Mode.Paused && primary) Pause();
            else if(State==Mode.Won && primary)
            {
                if(level+1<Layouts.Count) Load(level+1);
                else confirm=true;
            }
            else if(State==Mode.Lost && !primary) home=true;
            else Load(level);
            sound.Feel(Haptic.Light);
            panelTime=0;
        }

        Rect Target(Control button)
        {
            if(State==Mode.Intro)
                return button==Control.Primary ? new Rect(-165,138,330,94) : Rect.zero;
            if(State==Mode.Won && !confirm)
                return button==Control.Primary ? new Rect(-177,123,354,92) : Rect.zero;

            bool pause=State==Mode.Paused;
            switch(button)
            {
                case Control.Sound: return new Rect(-166,-184,332,69);
                case Control.Music: return new Rect(-166,-115,332,69);
                case Control.Haptics: return new Rect(-166,-46,332,69);
                case Control.Primary: return new Rect(-177,pause ? 35 : 78,354,100);
                default: return new Rect(-158,pause ? 147 : 179,316,80);
            }
        }
        Control Hit(Vector2 screen)
        {
            if(ui==null || panelTime<.15f) return Control.None;
            var point=ui.Local(screen);
            for(var i=State==Mode.Paused ? Control.Sound : Control.Primary;i<=Control.Secondary;i++)
                if(Target(i).Contains(point)) return i;
            return Control.None;
        }
        void PanelPointer(Vector2 point,int id,bool down,bool up)
        {
            if(down && pressed==Control.None)
            {
                pressed=Hit(point);
                pointer=id;
            }
            if(!up || pointer!=id) return;
            var button=pressed;
            ResetButtons();
            if(button!=Control.None && button==Hit(point)) Activate(button);
        }
        void PanelInput()
        {
            if(Input.touchCount==0)
            {
                if(pointer>=0) ResetButtons();
                PanelPointer(Input.mousePosition,-1,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));
                return;
            }
            for(int i=0;i<Input.touchCount && Modal;i++)
            {
                var t=Input.GetTouch(i);
                if(t.phase==TouchPhase.Canceled && t.fingerId==pointer) ResetButtons();
                else PanelPointer(t.position,t.fingerId,t.phase==TouchPhase.Began,t.phase==TouchPhase.Ended);
            }
        }

        void DrawLifeFlash(float dt)
        {
            if(lifeFlash<=0) return;
            // Use the full viewport so the glow reaches beyond the safe area.
            var view=lens.pixelRect;
            var center=ui.Local(view.center);
            float opacity=.56f*Mathf.SmoothStep(0,1,lifeFlash/LifeFlashDuration);
            ui.Quad(center.x,center.y,view.width/ui.Scale,view.height/ui.Scale,
                new Color(1,.08f,.12f,opacity),0,Face.LifeFlash);
            lifeFlash=Mathf.Max(0,lifeFlash-dt);
        }

        void DrawUI(float dt)
        {
            if(ui==null)
            {
                ui=new StationUI(kit,4000);
                soundSlide=sound.Audible ? 1 : 0;
                hapticSlide=sound.Haptics ? 1 : 0;
                musicSlide=sound.Music ? 1 : 0;
            }
            ui.Begin(lens);
            if(Modal)
            {
                float fill=(lens.pixelWidth+lens.pixelHeight)*2/ui.Scale;
                ui.Quad(0,0,fill,fill,new Color(.09f,.31f,.56f,.43f*Mathf.Clamp01(.25f+panelTime*10)));
            }
            DrawLifeFlash(dt);
            if(Modal)
            {
                float t=Mathf.Clamp01(panelTime/.4f);
                float spring=Mathf.Exp(-5*t)*Mathf.Cos(9*t)*(1-t);
                ui.Zoom=1-.26f*spring;
                ui.Offset=22+68*spring;
                Plate();
                if(State==Mode.Intro) DrawIntro();
                else if(confirm || home) Campaign();
                else if(State==Mode.Paused) Settings(dt);
                else if(State==Mode.Won) Victory();
                else Failure();
            }
            else if(SuggestedTrain!=null) DrawSuggestion();
            else if(State==Mode.Ready) Hint();
            ui.End();
            if(State==Mode.Intro) RememberIntro();
        }

        void Plate()
        {
            ui.Shadow(0,39,367,505,28);
            ui.Quad(0,26,394,532,new Color32(13,60,108,255),46);
            ui.Quad(0,23,392,533,new Color32(12,127,191,255),45,Face.Gloss);
            ui.Quad(0,19,384,521,new Color32(146,119,94,255),42);
            ui.Quad(0,16,383,521,Color.white,42);
            ui.Quad(0,17,379,514,new Color32(252,246,236,255),40);
            for(int x=-171;x<=171;x+=342)
            {
                ui.Art(x,-207,16,17,new Rect(487,252,17,17),8);
                ui.Art(x,248,16,17,new Rect(487,252,17,17),8);
            }
        }
        void Sign(Rect art,string label=null)
        {
            ui.Shadow(0,-229,label==null ? art.width-45 : 254,74,9);
            if(label==null) ui.Art(0,-235,art.width,art.height,art,0,Face.Sign);
            else
            {
                bool timeout=State==Mode.Lost && !home;
                ui.Quad(0,-233,299,83,timeout ? new Color32(118,37,27,255) : StationUI.Ink,29);
                ui.Quad(0,-237,296,82,timeout ? new Color32(255,136,119,255) : new Color32(50,183,247,255),28);
                ui.Quad(0,-237,289,75,timeout ? new Color32(226,49,40,255) : new Color32(5,122,203,255),25,Face.Gloss);
                ui.Text(label,0,-234,39,226,StationUI.Ink);
                ui.Text(label,0,-237,39,226,Color.white);
                for(int s=-1;s<=1;s+=2) ui.Art(s*130,-234,16,17,new Rect(487,252,17,17),8);
            }
        }
        void Button(Control id,Rect art,string label=null)
        {
            float y=Target(id).center.y;
            bool down=pressed==id;
            float w=art.width*(down ? .96f : 1),h=art.height*(down ? .94f : 1);
            ui.Shadow(0,y+6,w-16,h-9,down ? 3 : 7);
            if(down) y+=4;
            if(label==null) ui.Art(0,y,w,h,art,h*.435f);
            else
            {
                bool primary=id==Control.Primary;
                ui.Quad(0,y,w,h,primary ? StationUI.Ink : new Color32(75,139,195,255),h*.44f);
                ui.Quad(0,y-3,w-3,h-7,primary ? new Color32(0,156,230,255) : new Color32(181,227,255,255),h*.43f,Face.Gloss);
                ui.Text(label,0,y-3,36,w-40,primary ? Color.white : StationUI.Ink);
            }
        }
        void Campaign()
        {
            Sign(default,confirm ? "Start Over?" : "Train Out");
            ui.Text("Level "+(level+1),0,-110,43,310,StationUI.Ink);
            ui.Text(confirm ? "Reset progress to Level 1?" : "Ready to try again?",0,-34,26,333,StationUI.Ink);
            Button(Control.Primary,Resume,confirm ? "Start Over" : "Continue");
            Button(Control.Secondary,Restart,confirm ? "Cancel" : "Start Over");
        }

        void Settings(float dt)
        {
            Sign(new Rect(517,187,298,91));
            float top=Target(Control.Sound).center.y;
            float middle=Target(Control.Music).center.y;
            float bottom=Target(Control.Haptics).center.y;
            ui.Art(-67,top,206,53,new Rect(509,306,206,53),0,Face.Ink);
            ui.Art(-65,bottom,210,57,new Rect(506,388,210,57),0,Face.Ink);
            // A pair of enamel eighth notes in the same blue as the speaker.
            Color blue=new Color32(0,120,189,255);
            for(int i=0;i<2;i++)
            {
                float x=-152+i*23,y=middle+4-i*5;
                ui.Quad(x+7,y-5,6,30,blue,3,Face.Gloss);
                ui.Quad(x,y+10,20,15,blue,7,Face.Gloss,-.32f);
            }
            ui.Quad(-133.5f,middle-15,29,9,blue,2,Face.Gloss,-.21f);
            ui.Text("Music",-38,middle+1,31,100,StationUI.Ink);
            ui.Text("Music",-37,middle+1,31,100,StationUI.Ink);
            void Toggle(float y,bool value,ref float slide)
            {
                ui.Quad(0,y+34,301,2,new Color32(223,209,192,255),1);
                slide=Mathf.MoveTowards(slide,value ? 1 : 0,dt*6.5f);
                ui.Shadow(118,y+3,77,41,4);
                var tint=Color.Lerp(new Color32(134,157,177,255),new Color32(98,202,0,255),slide);
                ui.Quad(118,y,83,48,tint*.78f+new Color(0,0,0,.22f),24);
                ui.Quad(118,y-1,80,44,tint,22,Face.Gloss);
                float x=99+38*Mathf.SmoothStep(0,1,slide);
                ui.Shadow(x,y+2,34,34,3);
                ui.Art(x,y-1,37,37,new Rect(783,313,37,37),18.5f);
            }
            Toggle(top,sound.Audible,ref soundSlide);
            Toggle(middle,sound.Music,ref musicSlide);
            Toggle(bottom,sound.Haptics,ref hapticSlide);
            Button(Control.Primary,Resume);
            Button(Control.Secondary,Restart);
        }

        void Victory()
        {
            ui.Quad(0,-68,388,388,new Color(1,.82f,.13f,.63f),0,Face.Sun,panelTime*.31f);
            // Keep the paper behind the title, locomotive and next-level button.
            const int opening=220,perWhistle=60;
            Confetti(arrivalTime,opening,0);
            for(int burst=0;burst<2;burst++)
                Confetti(arrivalTime-FirstPuff-burst*PuffGap,perWhistle,opening+burst*perWhistle);
            Sign(new Rect(948,185,322,90));
            ui.Shadow(0,31,219,33,18);
            for(int side=-1;side<=1;side+=2)
            {
                float k=1+.19f*Mathf.Sin(panelTime*5+side);
                ui.Art(side*134,-92-side*26,36*k,40*k,new Rect(957,380,36,41),0,Face.Star);
            }
            ui.Portrait(portrait.targetTexture,-56,380);
            Button(Control.Primary,Next,level+1==Layouts.Count ? "Play Again" : null);
        }
        void Failure()
        {
            Sign(new Rect(1389,186,327,91),Lives==0 ? null : "Time's Up!");
            float f=Mathf.SmoothStep(0,1,Mathf.Clamp01((panelTime-.14f)*3));
            float swing=Mathf.Sin(f*Mathf.PI);
            for(int side=-1;side<=1;side+=2)
            {
                var src=side<0 ? new Rect(1482,291,69,92) : new Rect(1551,291,64,92);
                ui.Art(side*(28+7*f+8*swing),-133+4*f-9*swing,src.width,src.height,src,0,Face.Red,side*swing*.17f);
                if(f>0) ui.Art(side*(93+6*f),-120,35*f,61*f,new Rect(side<0 ? 1432 : 1624,317,35,61),0,Face.Red);
            }
            ui.Shadow(0,38,205,23,12);
            ui.Portrait(portrait.targetTexture,-16,286);
            Button(Control.Primary,Retry);
            Button(Control.Secondary,Home);
        }

        static readonly Color[] Paper={new Color32(0,190,255,255),new Color32(255,192,0,255),
            new Color32(251,57,76,255),new Color32(111,214,0,255),new Color32(19,198,142,255)};
        void Confetti(float elapsed,int count,int start)
        {
            if(elapsed<0 || elapsed>=PaperLife) return;
            for(int i=start;i<start+count;i++)
            {
                float t=elapsed-(i*53%103)*(start==0 ? .0024f : .001f);
                if(t<0) continue;
                int side=i%2==0 ? 1 : -1;
                float x=side*(188-i*47%35-t*(i*79%329-21)+13*Mathf.Sin(9*t+i));
                float y=(start==0 ? -88 : 50)+i*67%89-(506+i*101%397)*t+440*t*t;
                if(y < -ui.Height*.5f-100 || y>ui.Height*.5f+36) continue;

                float angle=t*(5+i%13)+i;
                int strips=i%17==0 ? 13 : 1;
                var color=Paper[i%Paper.Length];
                color.a=Mathf.Clamp01(t*15)*Mathf.Clamp01((PaperLife-elapsed)*4);
                for(int j=0;j<strips;j++)
                {
                    float bend=j*.44f+angle*.5f;
                    ui.Quad(x+6*Mathf.Sin(bend),y+j*3.2f,3+6*Mathf.Abs(Mathf.Cos(bend)),strips>1 ? 7 : 9+i%7,
                        color,2,Face.Gloss,strips>1 ? -.68f*Mathf.Cos(bend) : angle);
                }
            }
        }

        void DrawSuggestion()
        {
            var centre=ui.Local(lens.WorldToScreenPoint(Playfield.At(HintTarget(SuggestedTrain))));
            float radius=Mathf.Clamp(.78f*lens.pixelHeight/(2*lens.orthographicSize*ui.Scale),17,66);
            float pulse=.5f+.5f*Mathf.Cos((HintDuration-hintRemaining)*8);
            float size=2*radius+6*pulse;
            ui.Alpha=Mathf.Clamp01(hintRemaining*4);
            ui.Quad(centre.x,centre.y,size+3,size+3,StationUI.Ink,5,Face.Ring);
            ui.Quad(centre.x,centre.y,size,size,new Color32(255,211,55,255),3.5f,Face.Ring);
        }

        void TapCue(Vector2 target,float phase,float size=83,float tilt=0)
        {
            // Keep the fingertip anchored during contact, even when the
            // sprite is mirrored toward the middle of the safe area.
            float side=target.x>0 && level+1!=40 ? -1 : 1;
            float down=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.34f,phase));
            float up=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.43f,.73f,phase));
            float lift=1-down+up;
            float bob=lift*Mathf.Sin(phase*2*Mathf.PI);
            float angle=side*(tilt+.08f*lift);
            float span=size*(.89f+.11f*lift+.02f*bob);
            float travel=.78f+tilt;
            var tip=target+new Vector2(side*Mathf.Cos(travel),Mathf.Sin(travel))*(7+lift*16+2*bob);
            float dx=side*.42f*span,dy=.449f*span;
            float x=tip.x+Mathf.Cos(angle)*dx-Mathf.Sin(angle)*dy;
            float y=tip.y+Mathf.Sin(angle)*dx+Mathf.Cos(angle)*dy;

            // The impact and the first frame of the expanding ripple coincide.
            float t=Mathf.InverseLerp(.34f,.78f,phase);
            if(t>0 && t<1)
            {
                float diameter=23+69*(1-(1-t)*(1-t));
                ui.Quad(tip.x,tip.y,diameter,diameter,new Color(.04f,.65f,1,1-t),3,Face.Ring);
                for(int i=-1;i<=1;i++)
                {
                    float a=-Mathf.PI*.75f+i*.72f;
                    var ray=new Vector2(side*Mathf.Cos(a),Mathf.Sin(a));
                    var pos=tip+ray*(16+14*t);
                    ui.Quad(pos.x,pos.y,11,4,new Color(1,.66f,.02f,1-t*t),2,Face.Gloss,side*a);
                }
            }
            ui.Quad(x,y+3+4*lift,side*span,span,new Color(.05f,.10f,.25f,.17f),0,Face.Hand,angle);
            ui.Quad(x,y,side*span,span,Color.white,0,Face.Hand,angle);
        }

        void Hint()
        {
            if(seenHint[level] || hintTime<.72f || hintTime>5.4f) return;
            var pieces=Board.Pieces;
            string text;
            Vector2 point;
            switch(level+1)
            {
                case 1: text="Tap a train to go!"; point=pieces[0].Home; break;
                case 2: text="Send the closest train first!"; point=pieces[2].Home; break;
                case 3: text="Clear the blocking cable!"; point=pieces[2].Home; break;
                case 6: text="Send multiple trains at once!"; point=pieces[2].Home; break;
                case 7: text="Send trains to crack the ice!"; point=pieces.Find(p=>p.Ice>0).Home; break;
                case 9: text="Follow the bend to the tunnel!"; point=pieces[0].Track.Exit; break;
                case 12: text="Rocks break at zero!"; point=Board.Tracks.Find(t=>t.Gate>0).BarrierCentre; break;
                case Layouts.HintLevel: text="Tap Hint for a safe move!"; point=default; break;
                case 20: text="Garage doors open at zero!"; point=Board.Shutters[0].Area.center; break;
                case 30: text="Match the key to the lock!"; point=Board.Tracks.Find(t=>t.Key!=0).Exit; break;
                case Layouts.ZoomLevel: text="Pinch to zoom!"; point=field.BoardBounds.center; break;
                case Layouts.RewindLevel: text="Tap rewind to pull the train back!"; point=Board.Rewind.Button; break;
                case Layouts.HookLevel: text="Send the lower train first!"; point=Board.Hook.Crossing.Home; break;
                case 45: text="Clear the top layer first!"; point=Board.Shutters.Find(s=>s.Top!=null).Area.center; break;
                case 40: text="Tap the train with the wagon!"; point=HintTarget(Board.Ferry.Carrier); break;
                case 92: text="Roll over the pedal to break the rock!"; point=Board.Pedal.Driver.Home; break;
                case 93: text="Roll over the pedal to get the key!"; point=Board.Pedal.Driver.Home; break;
                case 99: text="Trigger both pedals!"; point=Board.Pedal.Driver.Home; break;
                case Layouts.PedalLevel: text="Drive over the pedal!"; point=Board.Pedal.Driver.Home; break;
                case Layouts.PortalLevel: text="Enter one portal, exit the other!"; point=Board.Passage.Engine.Home; break;
                case Layouts.WideLevel: text="Big trains need more room!"; point=pieces.Find(p=>p.Track.Gauge>1).Home; break;
                case Layouts.LinkedLevel: text="Linked trains move together!"; point=pieces.Find(p=>p.Partner!=null).Home; break;
                default: return;
            }
            ui.Alpha=Mathf.Min(Mathf.Clamp01((hintTime-.72f)*6),Mathf.Clamp01((5.4f-hintTime)*3));
            var centre=level+1==Layouts.HintLevel ? ui.Local(hud.HintScreen)
                : ui.Local(lens.WorldToScreenPoint(Playfield.At(point)));
            float phase=Mathf.Repeat(hintTime-.72f,1.15f)/1.15f;
            void Ring(Vector2 target,float radius)
            {
                ui.Quad(target.x,target.y,radius*2,radius*2,new Color(.055f,.78f,.99f,.68f*(1-phase)),2.6f,Face.Ring);
            }
            if(level+1==Layouts.ZoomLevel)
            {
                var spread=new Vector2(1,-.7f)*(18+phase*43);
                Ring(centre+spread,16);
                Ring(centre-spread,16);
            }
            else if(level+1 is 7 or 9 or 12 or 20 or 30 or 45 or Layouts.WideLevel)
            {
                // These highlights explain a feature, not a tappable target.
                Ring(centre,38+phase*26);
                Ring(centre,49+phase*26);
            }
            else if(level+1==6)
            {
                TapCue(centre,phase,70);
                TapCue(ui.Local(lens.WorldToScreenPoint(Playfield.At(pieces[5].Home))),phase,70);
            }
            else if(level+1==99)
            {
                TapCue(centre,phase,72);
                TapCue(ui.Local(lens.WorldToScreenPoint(Playfield.At(Board.Pedals[1].Driver.Home))),
                    Mathf.Repeat(phase+.5f,1),72);
            }
            // Keep the cuff clear of the flatcar, hook controller and rewind track.
            else if(level+1 is 40 or Layouts.HookLevel) TapCue(centre,phase,81,-.53f);
            else if(level+1 is Layouts.HintLevel or Layouts.RewindLevel) TapCue(centre,phase,78,.48f);
            else TapCue(centre,phase);
            float y=ui.Height*.5f-Mathf.Clamp(ui.Height*.17f,66,149)+3*Mathf.Sin(phase*Mathf.PI*2);
            float bottom=ui.Local(lens.WorldToScreenPoint(Playfield.At(field.BoardBounds.max))).y;
            float room=ui.Height*.5f-bottom;
            if(level==0 && room>=115)
            {
                y=Mathf.Max(bottom+64,y);
                ui.Shadow(0,y+6,379,77,9);
                ui.Art(0,y,404,89,new Rect(19,694,404,89),44);
                ui.Art(-132,y-51,56,20,new Rect(61,678,56,20),0,Face.Red);
            }
            else
            {
                // On tall boards, keep the tip in the free strip below the last track.
                if(room<68)
                {
                    float height=Mathf.Clamp(room-4,21,48);
                    y=ui.Height*.5f-height*.5f-2;
                    ui.Quad(0,y,372,height,new Color32(194,232,255,255),height*.5f,Face.Gloss);
                    ui.Text(text,0,y,Mathf.Min(24,height*.76f),348,StationUI.Ink);
                    return;
                }
                y=Mathf.Max(bottom+34,y);
                ui.Shadow(0,y+3,371,46,6);
                ui.Quad(0,y,394,55,new Color32(76,148,202,255),27);
                ui.Quad(0,y-2,392,50,new Color32(194,232,255,255),25,Face.Gloss);
                ui.Text(text,0,y-2,25,354,StationUI.Ink);
            }
        }
    }
}
