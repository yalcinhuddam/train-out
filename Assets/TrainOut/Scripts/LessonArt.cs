using UnityEngine;
using Face=TrainOut.StationUI.Face;

namespace TrainOut
{
    public sealed partial class TrainGame
    {
        static readonly Color GoGreen=new Color32(0,181,99,255), SkyBlue=new Color32(0,139,242,255);
        const float LessonWidth=160, LessonHeight=178, LessonY=-3;

        void Stroke(float x,float y,float x2,float y2,float width,Color color)
        {
            float dx=x2-x,dy=y2-y;
            ui.Quad((x+x2)*.5f,(y+y2)*.5f,Mathf.Sqrt(dx*dx+dy*dy)+width,width,color,
                width*.5f,Face.Gloss,Mathf.Atan2(dy,dx));
        }

        void DrawLesson(bool after,float phase)
        {
            ui.LessonImage(intro.Sheet,0,LessonY,LessonWidth,LessonHeight,
                new Rect(after ? .5f : 0,0,.5f,1));
            if(intro.Id=="zoom")
            {
                ZoomGesture(after,phase);
                return;
            }
            if(after) return;

            Vector2 target=intro.Tap;
            bool layers=intro.Id=="layers";
            bool second=layers && phase>=.5f;
            if(second) target=new Vector2(37,60);
            if(layers) phase=Mathf.Repeat(phase*2,1);
            float x=(target.x*.02f-.5f)*LessonWidth;
            float y=LessonY+(target.y*.01f-.5f)*LessonHeight;
            float press=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.32f,phase))
                *(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.68f,phase)));
            float lift=(1-press)*2.7f;
            float opacity=layers ? Mathf.SmoothStep(0,1,Mathf.Min(phase,1-phase)*9) : 1;
            Glove(x+(second ? -lift : lift),y+lift,Mathf.Lerp(35.6f,30.9f,press),second,opacity);
        }

        void ZoomGesture(bool after,float phase)
        {
            // Follow the two touch dots, then demonstrate a single-finger pan.
            float t=after ? phase*2-1 : phase*2;
            if(t<=0 || t>=1) return;
            float opacity=Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*7);
            float move=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.88f,t));
            if(after)
                Glove(Mathf.Lerp(-31,31,move),8,33,false,opacity);
            else
            {
                Glove(-29-18*move,32+16*move,27,false,opacity);
                Glove(37+18*move,-40-16*move,27,true,opacity);
            }
        }

        // Anchor the fingertip, not the centre, to keep it on target as it presses.
        void Glove(float x,float y,float size,bool mirror,float opacity=1)
        {
            float width=mirror ? -size : size;
            x+=.38f*width;
            y+=.4f*size;
            ui.Quad(x,y+2,width,size,new Color(.04f,.09f,.21f,.19f*opacity),0,Face.Hand);
            ui.Quad(x,y,width,size,new Color(1,1,1,opacity),0,Face.Hand);
        }
    }
}
