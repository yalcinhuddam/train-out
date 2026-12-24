using UnityEngine;
using Face=TrainOut.StationUI.Face;

namespace TrainOut
{
    public sealed partial class TrainGame
    {
        // Only the introductory board teaches each rule. Save by mechanic so
        // retries, campaign resets and future level reordering keep that history.
        readonly struct IntroCard
        {
            public readonly string Id,Key,Title,Action,Result,First,Second,Sheet;
            public readonly Vector2 Tap;

            public IntroCard(string id,float tapX,float tapY,string title,string action,string result,string first,string second)
            {
                Id=id;
                Sheet=id=="layers" ? "TrainOut/HiddenTracks" : "TrainOut/Lessons/"+id;
                // Coordinates in percent of the approved double-width illustration.
                Tap=new Vector2(tapX,tapY);
                Key="TrainOut.Intro.v1."+id;
                Title=title;
                First=first;
                Second=second;
                Action=action;
                Result=result;
            }
        }

        IntroCard intro;
        bool introPending;

        IntroCard Introduction()
        {
            switch(level+1)
            {
                case 7:
                    return new IntroCard("ice",14,33,"Frozen Trains","Send a train","Ice breaks",
                        "Each exit lowers the number.","At zero, the ice breaks.");
                case 12:
                    return new IntroCard("rock",14,34,"Rocks","Send a train","Path clear",
                        "Clear other trains first.","Hitting the rock costs a life!");
                case Layouts.HintLevel:
                    return new IntroCard("hint",29,28,"Hints","Tap HINT","Safe move",
                        "Look for the pulsing ring.","It marks a safe move.");
                case 20:
                    return new IntroCard("garage",14,27,"Garage Doors","Send a train","Door opens",
                        "Each exit lowers the number.","At zero, the door opens.");
                case Layouts.ZoomLevel:
                    return new IntroCard("zoom",0,0,"Zoom In","Spread fingers","Drag to pan",
                        "Spread two fingers to zoom in.","Drag to look around.");
                case 30:
                    return new IntroCard("key",14,77,"Keys and Locks","Get the key","Unlocked",
                        "Drive over the key to open","the matching lock.");
                case 40:
                    return new IntroCard("ferry",27,61,"Rail Ferry","Tap train","Cross over",
                        "The wagon fills the gap.","Send the other train across.");
                case 45:
                    return new IntroCard("layers",15,33,"Hidden Tracks","Clear the top","Track revealed",
                        "Send both trains out to reveal","the hidden track underneath.");
                case Layouts.HookLevel:
                    return new IntroCard("hook",27,76,"Cable Hook","Bottom first","Then the top",
                        "Send the lower train first.","The upper train drops the cable.");
                case Layouts.LinkedLevel:
                    return new IntroCard("linked",19,37,"Linked Trains","Tap either","Both move",
                        "One tap moves both trains.","Check both paths first!");
                case Layouts.RewindLevel:
                    return new IntroCard("rewind",19.5f,76,"Rewind","Tap rewind","Path clear",
                        "Pull the train back to reel in","its cable and clear the path.");
                case Layouts.PortalLevel:
                    return new IntroCard("portal",15,36,"Portals","Enter here","Exit here",
                        "Portals come in pairs.","Check both tracks first!");
                case Layouts.WideLevel:
                    return new IntroCard("wide",15,32,"Wide Trains","Clear the cable","Room to pass",
                        "Send the smaller train first.","Wide trains need extra room.");
                case Layouts.PedalLevel:
                    return new IntroCard("pedal",14,68,"Track Pedals","Roll over it","Train starts",
                        "Drive over the pedal to start","the train on the other track.");
                default: return default;
            }
        }

        void BeginIntro()
        {
            intro=Introduction();
            if(intro.Key==null) return;
            if(PlayerPrefs.HasKey(intro.Key))
            {
                seenHint[level]=true;
                return;
            }
            introPending=true;
            State=Mode.Intro;
        }

        void RememberIntro()
        {
            // Record the first displayed frame, even if the app closes before OK.
            if(!introPending) return;
            introPending=false;
            PlayerPrefs.SetInt(intro.Key,1);
            PlayerPrefs.Save();
        }

        void ClearIntro()
        {
            ui?.ReleaseLesson();
            introPending=false;
            intro=default;
        }

        void DrawIntro()
        {
            Sign(default,intro.Title);
            float phase=Mathf.Repeat(panelTime/(1.55f*AnimationSpeed),1);
            for(int i=0;i<2;i++)
            {
                bool after=i==1;
                ui.Origin=new Vector2(after ? 90 : -90,-39);
                Color tint=after ? GoGreen : SkyBlue;
                ui.Quad(0,-20,170,229,new Color32(207,190,166,255),19);
                ui.Quad(0,-22,170,229,tint,19,Face.Gloss);
                ui.Quad(0,-3,166,187,Color.white,16);
                ui.Text(after ? intro.Result : intro.Action,0,-116,21,148,Color.white);
                DrawLesson(after,phase);
            }
            ui.Origin=Vector2.zero;
            ui.Quad(0,-37,36,36,Color.white,18);
            ui.Quad(0,-37,31,31,StationUI.Ink,16,StationUI.Face.Gloss);
            Stroke(-3,-43,4,-37,4,Color.white);
            Stroke(4,-37,-3,-31,4,Color.white);
            ui.Text(intro.First,0,79,23,337,StationUI.Ink);
            ui.Text(intro.Second,0,110,23,337,StationUI.Ink);
            Button(Control.Primary,Resume,"Got it!");
        }
    }
}
