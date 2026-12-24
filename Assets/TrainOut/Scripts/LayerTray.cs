using UnityEngine;

namespace TrainOut
{
    // The mint tray stays under the puzzle. Only the blue surface retracts.
    sealed class LayerTray
    {
        const float Settle=.06f, Duration=.80f;
        readonly MeshRenderer deck,baseTray;
        internal readonly Rect VisibleArea;
        internal bool IsSurface(MeshRenderer r)=>r==deck || r==baseTray;
        readonly Transform lower;
        readonly Vector2 centre;
        float elapsed;
        bool released;
        public bool Opening=>released && elapsed<Settle+Duration;

        public LayerTray(ToyKit kit,Rect area,Transform lower)
        {
            this.lower=lower;
            centre=area.center;
            float rim=Mathf.Min(area.width,area.height)*.0165f;
            Vector2 half=area.size*(.5f/rim);
            var mesh=kit.NewMesh("Layer tray");
            float x=half.x+6, y=half.y+8;
            var uv=new[]{new Vector2(-x,-y),new Vector2(x,-y),new Vector2(-x,y),new Vector2(x,y)};
            var vertices=new Vector3[4];
            for(int i=0;i<4;i++)
                vertices[i]=Playfield.At(centre+new Vector2(uv[i].x,-uv[i].y)*rim)-Playfield.At(centre);
            mesh.vertices=vertices;
            mesh.uv=uv;
            mesh.triangles=new[]{0,2,1,1,2,3};

            var shader=Resources.Load<Shader>("TrainOut/LayerTray");
            MeshRenderer Surface(bool upper)
            {
                var renderer=kit.Draw(null,mesh);
                renderer.name=upper?"Blue layer deck":"Mint layer tray";
                var material=kit.Own(new Material(shader));
                material.SetVector("_HalfSize",new Vector4(half.x,half.y+(upper?0:.35f),0,0));
                material.SetFloat("_Upper",upper?1:0);
                material.renderQueue=upper?2900:2890;
                renderer.sharedMaterial=material;
                renderer.transform.position=upper?Playfield.At(centre,-48):
                    Playfield.At(centre+Vector2.up*(.65f*rim),-500);
                return renderer;
            }
            // The mesh includes a transparent border. Only reserve space for
            // the painted rim and skirt when fitting the camera.
            VisibleArea=Rect.MinMaxRect(area.xMin,area.yMin,area.xMax,area.yMax+2.8f*rim);
            baseTray=Surface(false);
            deck=Surface(true);
        }

        public void Sync(bool closed)
        {
            if(closed || released) return;
            released=true;
            // Recess only the newly visible puzzle along the viewing axis.
            // Unrelated leads over the rim (level 57) stay in front of the lid.
            lower.localPosition=Playfield.At(centre,-400)-Playfield.At(centre);
            deck.sharedMaterial.renderQueue=3020;
        }

        public void Animate(float dt)
        {
            if(!Opening) return;
            elapsed+=dt;
            float slide=Mathf.SmoothStep(0,1,(elapsed-Settle)/Duration);
            deck.sharedMaterial.SetFloat("_Slide",slide);
            if(Opening) return;
            deck.gameObject.SetActive(false);
            lower.localPosition=Vector3.zero;
        }
    }

    public sealed partial class Playfield
    {
        LayerTray MakeTray(Shutter panel)
        {
            var lower=kit.Node("Lower puzzle");
            Rect area=panel.Area;
            void Include(Vector2 point,float margin)
            {
                area.min=Vector2.Min(area.min,point-Vector2.one*margin);
                area.max=Vector2.Max(area.max,point+Vector2.one*margin);
            }
            foreach(var t in board.Tracks)
            {
                if(t.Cover!=panel) continue;
                Paths[t].SetParent(lower,false);
                portals[t].Root.SetParent(lower,false);
                if(rocks.TryGetValue(t,out var rock)) rock.Node.SetParent(lower,false);
            }
            foreach(var p in board.Pieces)
            {
                if(p.Track.Cover!=panel && !panel.Top.Contains(p)) continue;
                if(p.Track.Cover==panel)
                {
                    Trains[p].Group.SetParent(lower,false);
                    if(ice.TryGetValue(p,out var block)) block.Node.SetParent(lower,false);
                }
                Include(p.Home,125);
                Include(portals[p.Track].Centre,135);
                foreach(var point in p.Track.Points) Include(point,80);
                if(p.Follower) continue;
                if(p.Partner==null) Include(PadCentre(p),98);
                foreach(var point in p.RestWire) Include(point,62);
            }
            return new LayerTray(kit,area,lower);
        }
    }
}
