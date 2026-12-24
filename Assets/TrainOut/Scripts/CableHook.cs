using UnityEngine;

namespace TrainOut
{
    // The hook redirects a single lead. Keep its two rest paths separate from
    // the free cable solver so the winch can take up slack on release.
    public sealed class CableHook
    {
        public readonly Piece Carrier,Owner,Crossing;
        Vector2 Seat=>Carrier.Home+new Vector2(12,99);
        readonly Vector2[] held,loose,current;
        float fall,air;
        public bool Released=>Carrier.Gone || fall>=1;
        internal Vector2[] Wire=>Carrier.Gone ? loose : current;

        internal CableHook(Piece carrier,Piece owner,Piece crossing)
        {
            Carrier=carrier;
            Carrier.BottomJack=true;
            Owner=owner;
            Crossing=crossing;
            held=new Vector2[owner.Wire.Length];
            loose=new Vector2[held.Length];
            // The two spans meet tangentially at the saddle. Both routes
            // leave the rear socket downwards and return to the top of the pad.
            Vector2 a=owner.Home+Vector2.up*42, b=owner.Outlet;
            Vector2 mid=(a+b)*.5f+Vector2.up*14;
            for(int i=0;i<held.Length;i++)
            {
                float t=i*2f/(held.Length-1);
                held[i]=t<1 ? Curve(a,a+new Vector2(16,150),Seat-Vector2.right*92,Seat,t)
                    : Curve(Seat,Seat+Vector2.right*96,b-Vector2.up*68,b,t-1);
                loose[i]=t<1 ? Curve(a,a+Vector2.up*54,mid-new Vector2(85,18),mid,t)
                    : Curve(mid,mid+new Vector2(85,18),b-Vector2.up*78,b,t-1);
            }
            current=(Vector2[])held.Clone();
        }

        static Vector2 Curve(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float t)
        {
            float u=1-t;
            return a*(u*u*u)+b*(3*u*u*t)+c*(3*u*t*t)+d*(t*t*t);
        }

        internal bool Interacts(Piece next,Piece active)
        {
            if(Owner.Gone || (next!=Owner && next!=Crossing && next!=Carrier)) return false;
            // Once the hook is clear it can finish entering its tunnel independently.
            if(active==Carrier) return !Settled;
            return active==Owner || active==Crossing;
        }

        internal bool Settled {get;private set;}
        // The lip briefly carries the loop. The released cable then sweeps
        // over the centre portal, dips below its resting line and settles.
        internal void Advance(float elapsed,float travel)
        {
            float slip=Mathf.SmoothStep(0,1,(elapsed-.015f)/.064f);
            fall=Mathf.SmoothStep(0,1,(elapsed-.067f)/.213f);
            float slide=(Mathf.Min(travel,41)+slip*24)*(1-fall);
            float settle=Mathf.Clamp01((elapsed-.28f)/.27f);
            Settled=settle>=1;
            float bounce=Settled ? 0 : 24*Mathf.Sin(settle*3*Mathf.PI)*(1-settle)*(1-settle);
            air=116*Mathf.Sin(Mathf.PI*fall);
            // The probe and the mesh read the same moving cable, even between poses.
            for(int j=1;j<current.Length-1;j++)
            {
                float w=Mathf.Sin(Mathf.PI*j/(current.Length-1));
                current[j]=Vector2.Lerp(held[j],loose[j],fall)+new Vector2(slide,bounce)*w*w;
            }
        }

        // The renderer has two rings per puzzle sample. Anchor the end rings
        // on the moving meshes even during button presses and recoil.
        internal float Guide(Piece p,Vector2[] path,CableTow tow,CableImpact impact)
        {
            int last=path.Length-1;
            Vector2 a=path[0],b=path[last];
            if(p==Carrier || p==Crossing)
            {
                // Keep the yellow lead above its rail so it cannot read as
                // another strand passing through the hook.
                float blend=Mathf.SmoothStep(0,1,(tow?.ExitProgress??0)/.32f);
                for(int i=1;i<last && blend<1;i++)
                {
                    float t=i/(float)last;
                    var line=p==Carrier
                        ? Curve(a,a+new Vector2(-58-90*blend,-74),b+new Vector2(2,100),b,t)
                        : Curve(a,a+Vector2.up*85,b-Vector2.up*75,b,t);
                    path[i]=Vector2.Lerp(line,path[i],blend);
                }
                return 0;
            }
            if(p!=Owner) return 0;
            float depart=Mathf.SmoothStep(0,1,(tow?.Distance??0)/Mathf.Min(106,p.Run));
            if(depart>=1) return 0;
            float drop=Carrier.Gone ? 1 : fall;
            var wire=Wire;
            Vector2 Sample(int j)=>wire[j]+(impact?.Displacement(j)??Vector2.zero);
            var first=a-held[0];
            var end=b-held[held.Length-1];
            for(int i=1;i<last;i++)
            {
                int k=i/2;
                float t=i/(float)last;
                var v=i%2==0 ? Sample(k) : (Sample(k)+Sample(k+1))*.5f;
                v+=first*Mathf.SmoothStep(1,0,t*4)+end*Mathf.SmoothStep(1,0,(1-t)*4);
                path[i]=Vector2.Lerp(v,path[i],depart);
            }
            float lift=(1-drop)*62+air;
            return lift*(1-depart)+(!Released ? 110*Mathf.Sin(depart*Mathf.PI) : 0);
        }
    }

    public sealed partial class Playfield
    {
        internal CableHook Hook=>board.Hook;
        // Reuse the standard single-button pad, moving only its painted sleeve
        // to the lower edge so the top rail's lead exits toward the engine.
        Mesh BottomJackPad()
        {
            var pad=kit.Own(Object.Instantiate(kit["Gamepad"]));
            var points=pad.vertices;
            var colors=pad.colors32;
            var profile=pad.uv2;
            for(int i=0;i<points.Length;i++)
                if(colors[i].a>0 && profile[i].y==0) points[i].z-=.54f;
            pad.vertices=points;
            pad.RecalculateBounds();
            return pad;
        }

        Transform hookPivot;
        void MakeHook(CableHook hook)
        {
            var train=Trains[hook.Carrier];
            hookPivot=kit.Node("Cable hook",train.Chassis);
            hookPivot.position=At(hook.Carrier.Home+Vector2.up*42,69);
            hookPivot.rotation=BoardPlane;
            var metal=new ToyMould();
            var arc=new Vector2[22];
            arc[0]=Vector2.zero;
            for(int i=0;i<=20;i++)
            {
                float angle=i*Mathf.PI/20;
                arc[i+1]=new Vector2(.17f*(1-Mathf.Cos(angle)),-.54f-.17f*Mathf.Sin(angle));
            }
            metal.Tube(arc,.08f,Steel);
            metal.Panel(0,0,.26f,.19f,.115f,.09f,.06f,Gold,true);
            var hookMesh=metal.Build(kit,"Polished hook");
            var normals=hookMesh.normals;
            var paint=hookMesh.colors32;
            for(int i=0;i<paint.Length;i++)
            {
                if(!paint[i].Equals(Steel)) continue;
                var n=normals[i];
                float edge=Mathf.Clamp01(n.y);
                float glint=Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n,new Vector3(-.41f,.87f,.27f))),14);
                paint[i]=Color.Lerp(Color.Lerp(Rim,Steel,edge*edge),Color.white,glint);
            }
            hookMesh.colors32=paint;
            kit.Draw(hookPivot,hookMesh);
            var tip=kit.Draw(hookPivot,RockKit.Round(kit,"Safety bead",2,0,0));
            tip.transform.localPosition=new Vector3(.34f,.28f,-.46f);
            tip.transform.localScale=Vector3.one*.122f;
            kit.Tint(tip,Gold);
            var shade=new Shadows();
            shade.Patch(.045f,-.35f,.30f,.80f,.31f,.61f,-.12f);
            shade.Patch(.22f,-.68f,.62f,.36f,.35f,.46f,-.12f);
            shade.Build(kit,hookPivot);
        }

        internal void MoveHook(float elapsed,float travel,Camera lens)
        {
            // Fold the hook back against the cab before it reaches the jamb.
            float fold=Mathf.SmoothStep(0,1,(travel-Hook.Carrier.Run+70)/76);
            hookPivot.localRotation=BoardPlane*Quaternion.Euler(0,78*fold,0);
            hookPivot.localScale=new Vector3(1,1,1-.56f*fold);
            if(fold>=1) hookPivot.gameObject.SetActive(false);
            if(Hook.Owner.Gone || Hook.Owner.Departing || Hook.Settled) return;
            bool wasReleased=Hook.Released;
            Hook.Advance(elapsed,travel);
            Trains[Hook.Owner].Cord.Render();
            if(!wasReleased && Hook.Released) kit.Sound?.Feel(Haptic.Medium);
            if(!wasReleased && Hook.Released && !Hook.Crossing.Gone)
            {
                var hit=board.Probe(Hook.Crossing);
                if(hit.Obstacle==Hook.Owner)
                {
                    OnCord(Trains[Hook.Owner].Cord.Path,hit.WirePoint,out var point);
                    ShowMark(Hook.Crossing,false,point,.02f,lens,.65f);
                }
            }
        }
    }
}
