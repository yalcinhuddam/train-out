using System.Collections.Generic;
using UnityEngine;

namespace TrainOut
{
    public sealed partial class Playfield
    {
        internal RewindController Rewind=>board.Rewind;
        Transform cap,drum,arrows,rewindSymbol,playSymbol,spinMarks;
        Transform[] turns;
        float signalTime;

        // Retain the cream pad and D-pad. The raised switch replaces the
        // standard key and the drum replaces the coloured cable sleeve.
        Mesh WinchHousing()
        {
            var pad=kit.Own(Object.Instantiate(kit["Gamepad"]));
            var colors=pad.colors32;
            var indices=pad.triangles;
            var keep=new List<int>(indices.Length);
            for(int i=0;i<indices.Length;i+=3)
            {
                if(colors[indices[i]].a!=0) continue;
                keep.Add(indices[i]);
                keep.Add(indices[i+1]);
                keep.Add(indices[i+2]);
            }
            pad.SetTriangles(keep,0);
            return pad;
        }

        Transform Symbol(bool reverse)
        {
            var mesh=kit.NewMesh(reverse ? "Rewind" : "Forward");
            var vertices=new List<Vector3>();
            var indices=new List<int>();
            var colors=new List<Color32>();
            void Triangle(float x,float width)
            {
                int start=vertices.Count;
                vertices.Add(new Vector3(x-width,.316f,0));
                vertices.Add(new Vector3(x+width,.316f,.074f));
                vertices.Add(new Vector3(x+width,.316f,-.074f));
                for(int i=0;i<3;i++)
                {
                    indices.Add(start+i);
                    colors.Add(new Color32(255,255,255,0));
                }
            }
            if(reverse) { Triangle(-.059f,.05f); Triangle(.058f,.05f); }
            else Triangle(0,.065f);
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            var part=kit.Draw(cap,mesh).transform;
            if(!reverse) part.localRotation=Quaternion.Euler(0,180,0);
            part.gameObject.SetActive(reverse);
            return part;
        }

        void MakeWinch(View v)
        {
            v.Pad.localScale=Vector3.one*2;
            v.Controller.transform.localPosition=Vector3.back*.428f;
            var socket=kit.Node("Recess",v.Controller.transform);
            // Keep the whole footprint on the flat face of the right grip.
            // The cap and its sliding wall form one continuous red moulding.
            socket.localPosition=new Vector3(.196f,0,-.047f);
            // The rim stays seated in the shell while the key travels inside it.
            var rim=new ToyMould();
            rim.Panel(0,0,.398f,.398f,.142f,.199f,.018f,new Color32(128,33,21,0),wall:.038f);
            kit.Draw(socket,rim.Build(kit,"Switch rim"));

            var key=new ToyMould();
            key.Panel(0,0,.35f,.35f,.315f,.175f,.041f,new Color32(255,23,13,0),true,wall:.18f);
            cap=kit.Draw(socket,key.Build(kit,"Spring button")).transform;
            rewindSymbol=Symbol(true);
            playSymbol=Symbol(false);

            var ring=new Vector2[48];
            for(int i=0;i<ring.Length;i++)
            {
                float a=i*2*Mathf.PI/ring.Length;
                ring[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            }
            Mesh Band(float radius,float thickness,Color32 color)
            {
                var mould=new ToyMould();
                var loop=new Vector2[ring.Length];
                for(int i=0;i<ring.Length;i++) loop[i]=ring[i]*radius;
                mould.Tube(loop,thickness,color,true);
                return mould.Build(kit,"Drum band");
            }
            drum=kit.Node("Winding barrel",v.Pad);
            drum.localPosition=new Vector3(0,.063f,-.094f);
            v.ReelJack=kit.Node("Cable feed",v.Pad);
            v.ReelJack.localPosition=drum.localPosition+new Vector3(0,.072f,.053f);
            var cradle=new ToyMould();
            cradle.Panel(0,-.182f,.42f,.192f,.051f,.065f,.044f,new Color32(210,187,164,0),true);
            kit.Draw(v.Pad,cradle.Build(kit,"Reel cradle"));
            var axle=new ToyMould();
            axle.Tube(new[]{Vector2.left*.122f,Vector2.right*.122f},.074f,new Color32(182,11,6,0));
            kit.Draw(drum,axle.Build(kit,"Spindle"));
            var flange=new ToyMould();
            flange.Panel(0,0,.247f,.247f,.08f,.123f,.035f,Steel,true);
            var end=flange.Build(kit,"Polished flange");
            var edging=Band(.088f,.035f,new Color32(155,154,160,0));
            foreach(int side in new[]{-1,1})
            {
                var hub=kit.Node("End cap",drum);
                hub.localPosition=Vector3.right*(side*.128f);
                hub.localRotation=Quaternion.Euler(0,0,-90*side);
                kit.Draw(hub,end);
                var stripe=new ToyMould();
                stripe.Tube(new[]{new Vector2(-.114f,.033f),new Vector2(-.114f,.061f)},.014f,new Color32(244,244,247,0));
                kit.Draw(hub,stripe.Build(kit,"Drum index")).transform.localRotation=Quaternion.Euler(90,0,0);
                kit.Draw(hub,edging).transform.localPosition=Vector3.up*.025f;
            }
            var loop=Band(.082f,.023f,new Color32(248,16,6,0));
            turns=new Transform[6];
            for(int i=0;i<turns.Length;i++)
            {
                var turn=turns[i]=kit.Draw(drum,loop).transform;
                turn.localRotation=Quaternion.Euler(0,0,86);
                turn.localPosition=Vector3.right*((i-2.5f)*.042f);
            }
            // Short white strokes follow the spool while it is under tension.
            var flicks=new ToyMould();
            foreach(int side in new[]{-1,1})
            for(int i=0;i<2;i++)
            {
                var arc=new Vector2[9];
                for(int k=0;k<arc.Length;k++)
                {
                    float a=.25f+k*.125f;
                    float radius=.085f+i*.056f;
                    arc[k]=new Vector2(side*(.178f+radius*Mathf.Cos(a)),.048f+radius*Mathf.Sin(a));
                }
                flicks.Tube(arc,.015f,new Color32(255,255,255,0));
            }
            spinMarks=kit.Draw(v.Pad,flicks.Build(kit,"Reel motion")).transform;
            spinMarks.localPosition=drum.localPosition;
            spinMarks.gameObject.SetActive(false);
            SetDrum(0);
        }

        void SetDrum(float progress)
        {
            drum.localRotation=Quaternion.Euler(720*progress,0,0);
            for(int i=0;i<turns.Length;i++)
            {
                float size=Mathf.SmoothStep(0,1,4+progress*2-i);
                turns[i].localScale=new Vector3(.63f+.37f*size,Mathf.Max(.01f,size),.63f+.37f*size);
            }
        }

        internal void PayOut(float distance)
        {
            // Forward travel undoes the two new turns, including a failed
            // attempt that rolls right back to the bay.
            float amount=1-Mathf.SmoothStep(0,1,distance/(Rewind.Origin.x-Rewind.Bay.x));
            SetDrum(amount);
            Trains[Rewind.Engine].ReelJack.localPosition=drum.localPosition+new Vector3(.084f*amount,.072f,.053f);
        }

        void MakeRewind(RewindController r)
        {
            var bay=kit.Node("Parking bay",Paths[r.Engine.Track]);
            bay.position=At(r.Bay+Vector2.up*9,-18);
            bay.rotation=BoardPlane;
            var deck=new ToyMould();
            deck.Panel(0,-.05f,2.02f,1.43f,.05f,.31f,.08f,new Color32(175,142,113,0));
            deck.Panel(0,0,2.02f,1.43f,.12f,.31f,.076f,new Color32(238,216,203,0),true);
            var stripes=new ToyMould();
            foreach(int side in new[]{-1,1})
            {
                float x=side*.877f;
                deck.Panel(x,0,.203f,1.04f,.225f,.10f,.041f,new Color32(57,52,49,0));
                for(int j=-1;j<=1;j++)
                {
                    float z=j*.284f;
                    stripes.Tube(new[]{new Vector2(x-.048f,z-.05f),new Vector2(x+.048f,z+.05f)},
                        .058f,new Color32(255,206,0,0));
                }
                deck.Panel(0,.551f*side,1.53f,.22f,.20f,.11f,.06f,new Color32(250,226,208,0));
                foreach(int s in new[]{-1,1})
                    deck.Panel(.63f*s,.56f*side,.14f,.14f,.26f,.07f,.061f,Gold,true);
            }
            kit.Draw(bay,deck.Build(kit,"Bay floor"));
            kit.Draw(bay,stripes.Build(kit,"Caution stripes")).transform.localPosition=Vector3.up*.234f;
            var shade=new Shadows();
            shade.Patch(.035f,-.13f,2.42f,1.89f,.47f,.56f);
            shade.Build(kit,bay);
            var plate=new ToyMould();
            plate.Panel(0,0,.50f,.50f,.064f,.05f,.045f,Rim);
            plate.Panel(0,0,.44f,.44f,.09f,.043f,.034f,Steel,true);
            plate.Panel(0,0,.36f,.36f,.103f,.025f,.014f,Rim);
            plate.Panel(0,0,.32f,.32f,.128f,.021f,.02f,Steel);
            var junction=kit.Draw(Paths[r.Crossing.Track],plate.Build(kit,"Crossover")).transform;
            junction.position=At(new Vector2(r.Crossing.Home.x,r.Origin.y+6),22);
            junction.rotation=BoardPlane*Quaternion.Euler(0,45,0);
            arrows=kit.Node("Track open",Paths[r.Crossing.Track]);
            arrows.rotation=BoardPlane;
            for(int i=0;i<2;i++)
            {
                var chevrons=new ToyMould();
                foreach(float z in new[]{0,.317f})
                    chevrons.Tube(new[]{new Vector2(-.18f,z),new Vector2(0,z+.166f),new Vector2(.18f,z)},
                        i==0?.088f:.048f,i==0?new Color32(4,202,54,0):new Color32(210,255,213,0));
                kit.Draw(arrows,chevrons.Build(kit,"Go")).transform.localPosition=Vector3.up*(i*.07f);
            }
            arrows.position=At(r.Crossing.Home-Vector2.up*94,55);
            arrows.gameObject.SetActive(false);
        }

        internal void TickRewind(float dt,Camera lens,bool idle)
        {
            var r=Rewind;
            var v=Trains[r.Engine];
            if(r.Moving)
            {
                float previous=r.Position.x-r.Origin.x;
                float start=r.Progress;
                r.Advance(dt);
                bool Crossed(float mark)=>start<mark && r.Progress>=mark;
                if(Crossed(.15f) || Crossed(.50f) || Crossed(.85f)) kit.Sound?.Feel(Haptic.Light);
                float distance=r.Position.x-r.Origin.x;
                v.Chassis.position=v.Home+Vector3.right*(distance*.01f);
                Roll(r.Engine,distance,BodyRock(r.Progress,Mathf.Sin(r.Progress*Mathf.PI)));
                WheelSparks(v,previous,distance,dt);
                SetDrum(r.Progress);
                spinMarks.gameObject.SetActive(r.Progress>.015f && r.Moving);
                spinMarks.localScale=Vector3.one*(1+.085f*Mathf.Sin(r.Progress*25));
                cap.localPosition=Vector3.down*(.101f*r.Press);
                v.ReelJack.localPosition=drum.localPosition+new Vector3(r.Feed,.072f,.053f);
                if(r.Parked)
                {
                    v.WheelOffset=distance;
                    v.Home=v.Chassis.position;
                }
                v.Cord.Render();
            }
            if(r.NeedsRewind && idle && !board.Hidden(r.Engine.Track))
            {
                var path=v.Cord.Path;
                for(int i=1;i<path.Length;i++)
                {
                    float x=r.Crossing.Home.x;
                    if(path[i].x>x || path[i-1].x<x) continue;
                    var point=Vector2.Lerp(path[i-1],path[i],Mathf.InverseLerp(path[i-1].x,path[i].x,x));
                    ShowMark(r.Crossing,false,point,.13f,lens,.69f);
                    break;
                }
            }
            bool go=r.Parked && !r.Crossing.Gone && idle && board.Probe(r.Crossing).Clear;
            arrows.gameObject.SetActive(go);
            if(go)
            {
                signalTime+=dt;
                arrows.position=At(r.Crossing.Home-Vector2.up*(94+6*Mathf.Sin(signalTime*8)),55);
            }
            if(r.Crossing.Gone && rewindSymbol.gameObject.activeSelf)
            {
                rewindSymbol.gameObject.SetActive(false);
                playSymbol.gameObject.SetActive(true);
            }
        }
    }
}
