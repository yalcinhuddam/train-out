using System.Collections.Generic;
using UnityEngine;

namespace TrainOut
{
    public sealed partial class Playfield
    {
        static readonly Color32[] Palette =
        {
            new Color32(0,190,242,255), new Color32(255,203,2,255),
            new Color32(156,76,250,255), new Color32(255,20,13,255),
            new Color32(255,73,148,255), new Color32(255,132,7,255),
            new Color32(147,220,12,255), new Color32(9,125,239,255),
            new Color32(0,184,113,255), new Color32(168,86,51,255)
        };
        public const float Angle=52;
        static readonly float sin=Mathf.Sin(Angle*Mathf.Deg2Rad), cos=Mathf.Cos(Angle*Mathf.Deg2Rad);
        public static Vector3 At(Vector2 xy,float height=0)
            => new Vector3(xy.x-582,height,(675.5f-xy.y-height*cos)/sin)*.01f;

        internal static Vector2 Project(Vector3 position)
            => new Vector2(582+100*position.x,675.5f-100*(sin*position.z+cos*position.y));

        public class View
        {
            public Transform Group,Chassis,Pad,PadShadow;
            public MeshRenderer Paint,Controller,Shadow,ControllerShadow;
            public Lead Cord;
            internal bool Arrived;
            internal float PadHeading,PadTime;
            internal bool BottomJack;
            public Vector3 Home,Rest;
            // Local coordinates in the Blender cab and cord sleeve meshes.
            public static readonly Vector3 RearSocket=new Vector3(-.526f,.32f,0);
            internal Transform Hitch,ReelJack;
            internal float WheelOffset;
            internal Quaternion Suspension=Quaternion.identity;
            public Vector3 Rear => Hitch ? Hitch.position : Paint.transform.TransformPoint(RearSocket);
            public Vector3 Jack => ReelJack ? ReelJack.position : Controller.transform.TransformPoint(0,.01f,BottomJack ? -.34f : .30f);
            public Color Color;
        }
        sealed class Portal
        {
            public Transform Root;
            public Vector2 Centre;
            public float Offset,RailLength,Shake;
            public Vector3 Rest;
            public bool Rolling;
            public Vector4 Plane;
        }
        readonly Dictionary<Track,Portal> portals=new Dictionary<Track,Portal>();
        readonly ToyKit kit;
        public readonly Dictionary<Piece,View> Trains=new Dictionary<Piece,View>();
        public readonly Dictionary<Track,Transform> Paths=new Dictionary<Track,Transform>();
        public Playfield(Puzzle puzzle,ToyKit kit)
        {
            this.kit=kit;
            board=puzzle;
            foreach (var track in puzzle.Tracks)
            {
                MakeTunnel(track);
                // Stop the visible rails inside the shell, including shared exits.
                float offset=portals[track].Offset;
                float inset=SidePortal(track.Direction(track.Length)) ? 7 : board.Ferry?.Carrier.Track==track ? -21 : -9;
                var length=track.Length+offset+(offset<0 ? Mathf.Clamp(-offset,inset,36) : Mathf.Max(-track.Length*.25f,inset));
                portals[track].RailLength=length;
                MakeTrack(track,length);
            }
            for(int i=0;i<puzzle.Pieces.Count;i++) MakeTrain(puzzle.Pieces[i],i);
            foreach(var trigger in board.Pedals) MakePedal(trigger);
            if(board.Rewind!=null) MakeRewind(board.Rewind);
            if(board.Hook!=null) MakeHook(board.Hook);
            // Both carriages must be posed before building a shared cable.
            foreach(var p in puzzle.Pieces)
            {
                var v=Trains[p];
                if(p.Follower) v.Cord=Trains[p.Partner].Cord;
                else
                {
                    float height=p.Paint==Paint.Lime ? 44 : p.Paint==Paint.Violet ? 39 : 30;
                    var guide=new CableGuide(p,portals[p.Track].Centre,
                        p.Partner!=null ? portals[p.Partner.Track].Centre : default,board.Ferry);
                    // The red lead must pass above both raised rails and the four catches.
                    if(p==board.Ferry?.Crossing) height=113;
                    if(p==board.Ferry?.Carrier) height=75;
                    else if(board.Ferry!=null && p!=board.Ferry.Crossing) height=135;
                    v.Cord=new Lead(kit,kit.Node("Lead",v.Group),this,p,height,guide);
                }
                Tint(p,0);
            }
            if(board.Passage!=null) MakePortals(board.Passage);
            MakeBadges();
            Sync();
        }
        internal Rect BoardBounds {get;private set;}
        // Measure once before the HUD is created. Include the pieces hidden by
        // doors and trays so the shot stays still when the lower layer opens.
        internal void MeasureBoard(Transform root)
        {
            var min=Vector2.positiveInfinity;
            var max=Vector2.negativeInfinity;
            void Include(Vector2 point)
            {
                min=Vector2.Min(min,point);
                max=Vector2.Max(max,point);
            }
            foreach(var tray in layers.Values)
            {
                Include(tray.VisibleArea.min);
                Include(tray.VisibleArea.max);
            }
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(renderer.sharedMaterial==kit.Soft) continue;
                bool surface=false;
                foreach(var tray in layers.Values)
                    if(tray.IsSurface(renderer)) { surface=true; break; }
                if(surface) continue;
                var bounds=renderer.localBounds;
                var matrix=renderer.localToWorldMatrix;
                for(int i=0;i<8;i++)
                {
                    var sign=new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
                    var corner=bounds.center+Vector3.Scale(sign,bounds.extents);
                    Include(Project(matrix.MultiplyPoint3x4(corner)));
                }
            }
            BoardBounds=Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        static Quaternion Heading(Vector2 dir) =>
            Quaternion.Euler(0,Mathf.Atan2(dir.y/Mathf.Sin(Angle*Mathf.Deg2Rad),dir.x)*Mathf.Rad2Deg,0);
        // Both the rolling stock and the bore use the same elevation. Undo
        // camera foreshortening after the tilt so diagonals stay on the rails.
        static float Tilt(Track track)=>track.Vertical ? 5.5f : 24;
        static Quaternion RailPose(Track track,Vector2 dir)
        {
            float tilt=Tilt(track);
            float projection=Mathf.Sin((Angle-tilt)*Mathf.Deg2Rad);
            float yaw=Mathf.Atan2(dir.y/projection,dir.x)*Mathf.Rad2Deg;
            return Quaternion.Euler(tilt,0,0)*Quaternion.Euler(0,yaw,0);
        }

        public void Roll(Piece p,float distance)=>Roll(p,distance,Quaternion.identity);

        void Roll(Piece p,float distance,Quaternion rock)
        {
            // Undo the same foreshortening as RailPose. Sum from the start
            // so repeated taps, recoil and pause never accumulate phase error.
            var track=p.Track;
            var train=Trains[p].Paint;
            Trains[p].Suspension=rock;
            float projection=Mathf.Sin((Angle-Tilt(track))*Mathf.Deg2Rad);
            float run=0;
            for(int i=1;i<track.Arc.Length;i++)
            {
                float begin=Mathf.Max(p.Start,track.Arc[i-1]);
                float end=Mathf.Min(track.Arc[i],p.Start+distance);
                if(end<=begin) continue;
                var delta=track.Points[i]-track.Points[i-1];
                delta.y/=projection;
                run+=delta.magnitude*(end-begin)/(track.Arc[i]-track.Arc[i-1]);
            }
            if(distance<0 || distance>p.Run)
            {
                var tangent=track.Direction(distance<0 ? p.Start : track.Length);
                tangent.y/=projection;
                run+=tangent.magnitude*(distance<0 ? distance : distance-p.Run);
            }
            kit.Roll(train,(run+Trains[p].WheelOffset)/train.transform.localScale.x,rock);
        }
        public void Face(Piece p,float distance)
        {
            var v=Trains[p];
            v.Paint.transform.rotation=RailPose(p.Track,p.Track.Direction(p.Start+distance));
        }
        void MakeBends(Track track,Transform root,float length)
        {
            var pieces=new List<CombineInstance>();
            root.position=At(track.Exit)+Vector3.back*.2f;
            int count=Mathf.CeilToInt(length/34);
            Vector2 Position(float s)=>s<=track.Length ? track.At(s) :
                track.Exit+track.Direction(track.Length)*(s-track.Length);
            Vector3 Local(float s)=>At(Position(s))-At(track.Exit);
            void Part(string id,Vector3 pos,Quaternion rotation,Vector3 size)
                =>pieces.Add(new CombineInstance{mesh=kit[id],transform=Matrix4x4.TRS(pos,rotation,size)});
            var shade=new Shadows();
            for(int i=0;i<count;i++)
            {
                float s=length*i/count;
                Vector3 a=Local(s);
                var rot=Heading(track.Direction(Mathf.Min(s,track.Length)));
                Part("Sleeper",a,rot,Vector3.one);
                shade.Patch(a.x+.045f,a.z-.09f,.80f,.80f,.29f);
                float next=length*(i+1)/count;
                var turn=Heading(track.Direction(Mathf.Min(next,track.Length)));
                for(int side=-1;side<=1;side+=2)
                {
                    var offset=Vector3.forward*(.19f*side);
                    var u=a+rot*offset;
                    var v=Local(next)+turn*offset;
                    var d=v-u;
                    Part("Rail",(u+v)*.5f,Quaternion.Euler(0,Mathf.Atan2(-d.z,d.x)*Mathf.Rad2Deg,0),
                        new Vector3(d.magnitude+.018f,1,1));
                }
            }
            kit.Draw(root,kit.Combine("Curved rail",pieces));
            shade.Build(kit,root);
        }
        void MakeTrack(Track track,float length)
        {
            var root=kit.Node("Rail "+(Paths.Count+1));
            Paths[track]=root;
            if(board.Ferry?.Crossing.Track==track){ MakeBanks(root,track,length); return; }
            if(!track.Straight){ MakeBends(track,root,length); return; }
            var start=At(track.Start);
            var end=At(track.Start+track.Direction(0)*length);
            float len=Vector3.Distance(start,end);
            var ties=new List<CombineInstance>();
            var shadow=new Shadows();
            root.position=start + new Vector3(0,0,-(track.Vertical ? .17f : .22f));
            root.rotation=Heading(track.Direction(0));
            // Keep the shadow cast direction in world space on all four track headings.
            float halfWidth=track.Vertical ? .165f : .19f;
            var cast=Quaternion.Inverse(root.rotation)*new Vector3(.023f,0,-.077f);
            int intervals=Mathf.Max(3,Mathf.RoundToInt((len-.2f)/.38f));
            void Part(string name,Vector3 pos,Vector3 scale)
            {
                ties.Add(new CombineInstance{mesh=kit[name],transform=Matrix4x4.TRS(pos,Quaternion.identity,scale)});
            }
            for(int i=0;i<=intervals;i++)
            {
                float x=.235f+(len-.455f)*i/intervals;
                Part("Sleeper",new Vector3(x,0,0),Vector3.one);
                shadow.Patch(x+cast.x,cast.z,.405f,.92f,.34f,.44f);
                shadow.Patch(x,0,.30f,.76f,.49f,.66f);
            }
            foreach(int side in new[]{1,-1})
            {
                Part("Rail",new Vector3(len*.5f,0,side*halfWidth),new Vector3(len,1,1));
                shadow.Patch(len*.5f+cast.x,side*halfWidth+cast.z,len+.19f,.26f,.41f,.91f);
            }
            kit.Draw(root,kit.Combine("Sleepers and rails",ties));
            shadow.Build(kit,root);
        }
        static readonly Quaternion BoardPlane=Quaternion.Euler(Angle-90,0,0);
        TunnelShell tunnels;
        static bool SidePortal(Vector2 dir)=>Mathf.Abs(dir.y)<.24f;
        // Keep the opening clear of the first waiting engine and separate
        // opposite domes where the track ends are close together.
        internal static float BaseTunnelOffset(Puzzle board,Track track,Vector2 dir)
        {
            float offset=0;
            if(SidePortal(dir))
            {
                const float spacing=2*TunnelShell.BackLength+20;
                foreach(var other in board.Tracks)
                {
                    if(other==track) continue;
                    Vector2 delta=other.Exit-track.Exit;
                    float along=Vector2.Dot(delta,dir);
                    if(along>=0 && along<spacing && (delta-dir*along).sqrMagnitude<80*80 &&
                        Vector2.Dot(dir,other.Direction(other.Length))<-.9f)
                        offset=Mathf.Min(offset,(along-spacing)*.5f);
                }
            }
            else if(board.Tracks.Exists(t=>t!=track && t.Exit==track.Exit)) offset=-90;
            foreach(var p in board.Pieces)
            {
                if(track.Cover?.Top?.Contains(p)==true || p.Track.Cover?.Top?.Exists(q=>q.Track==track)==true) continue;
                Vector2 delta=track.Exit-p.Home;
                float along=Vector2.Dot(delta,dir);
                if(along>0 && (delta-dir*along).sqrMagnitude<70*70)
                    offset=Mathf.Max(offset,124*track.Gauge-along);
            }
            return offset;
        }
        float TunnelOffset(Track track,Vector2 dir)
        {
            float offset=BaseTunnelOffset(board,track,dir);
            // On short gated rails extend the visible exit, not the puzzle
            // path or the cable's reach. Leave both the arch and barrier visible.
            if(track.Gate>0 || track.Lock!=0)
            {
                float clearance=(track.Lock!=0?78:90)+45*Mathf.Max(0,dir.y);
                // A negative offset already separates opposing tunnel backs.
                if(track.Lock==0 || offset>=0)
                    offset=Mathf.Max(offset,track.BarrierAt+clearance-track.Length);
            }
            return offset;
        }
        void MakeTunnel(Track track)
        {
            Vector2 dir=track.Direction(track.Length);
            bool sideView=SidePortal(dir);
            float offset=TunnelOffset(track,dir);
            var root=kit.Node("Exit");
            var centre=track.Exit+dir*offset;
            // Project onto the rail in camera space. Height above the board must
            // not change where a wheel or the cab crosses the same arch.
            Vector3 axis=BoardPlane*new Vector3(dir.x,0,-dir.y);
            var plane=new Vector4(axis.x,axis.y,axis.z,-Vector3.Dot(axis,At(centre)));
            portals.Add(track,new Portal{Root=root,Centre=centre,Offset=offset,Plane=plane});
            root.rotation=BoardPlane*Quaternion.Euler(0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg,0);
            root.localScale=Vector3.one*track.Gauge;
            if((Hook!=null || board.Rewind!=null) && track.Vertical) root.localScale*=.84f;
            root.position=At(centre,62);
            portals[track].Rest=root.position;
            tunnels??=new TunnelShell(kit);
            tunnels.Draw(kit,root,dir,sideView,board.Ferry?.Carrier.Track==track,
                board.Ferry?.Crossing.Track==track ? RailFerry.DeckRise : 0);
        }

        public Vector2 EnterTunnel(Piece p,float travel,float runOut)
        {
            var portal=portals[p.Track];
            var train=Trains[p];
            float left=p.Run-travel+portal.Offset-runOut;
            if(p.Track.Key!=0 && left<102)
            {
                var pair=keys[p.Track.Key];
                pair.Collect(Covered(pair.Target));
                TurningKey|=pair.Busy;
            }
            // Enable only on the last approach: a winding track may cross
            // the same plane several times before it reaches the tunnel.
            if(left<165+(train.Hitch ? RailFerry.Spacing : 0) && train.Paint.sharedMaterial!=kit.Entering)
            {
                kit.Enter(train.Paint,portal.Plane,false);
                kit.Enter(train.Shadow,portal.Plane,true);
                if(train.Hitch)
                {
                    kit.Enter(flatcar,portal.Plane,false);
                    kit.Enter(flatcarShadow,portal.Plane,true);
                }
            }
            if(left < -105*p.Track.Gauge && train.Chassis.gameObject.activeSelf)
                train.Chassis.gameObject.SetActive(false);
            return runOut<=0 ? p.Position(travel) : p.Track.Exit+p.Track.Direction(p.Track.Length)*runOut;
        }

        public static Vector2 PadCentre(Piece p)=>p.Outlet+Vector2.up*(p.HasReel ? 88 : p.BottomJack ? -32 : 22);

        void MakeTrain(Piece p,int index)
        {
            var v=Trains[p]=new View{Color=Palette[(int)p.Paint]};
            v.Group=kit.Node((index+1)+" "+p.Paint);
            v.Chassis=kit.Node("Carriage",v.Group);
            bool vertical=p.Track.Vertical;
            v.Paint=kit.Draw(v.Chassis,kit["Engine"]);
            if(vertical) kit.SetEndStack(v.Paint);
            v.Home=At(p.Home)+new Vector3(0,.17f,vertical?-.365f:-.53f);
            v.Chassis.position=v.Home;
            v.Paint.transform.rotation=RailPose(p.Track,p.Track.Direction(p.Start));
            v.Paint.transform.localPosition=vertical ? new Vector3(0,.2f,-.27f) : new Vector3(0,.18f,-.19f);
            v.Rest=v.Paint.transform.localPosition;
            v.Paint.transform.localScale=Vector3.one*((vertical ? .90f : 1f)*p.Track.Gauge);
            var s=new Shadows();
            // A soft cast shadow and two tighter contacts, all travelling with the model.
            s.Patch(.08f,-.10f,vertical?1.27f:1.6f,vertical?1.82f:1.04f,.235f,.45f);
            s.Patch(.054f,.03f,vertical?.96f:1.32f,vertical?1.43f:.92f,.39f,.55f);
            if(!vertical)
                foreach(int side in new[]{-1,1})
                    s.Patch(side*.22f,-.095f,.64f,.51f,.63f,.17f,.235f);
            else s.Patch(.02f,-.18f,.89f,1.38f,.50f,.52f,.21f);
            v.Shadow=s.Build(kit,v.Chassis);
            v.Shadow.transform.localScale*=p.Track.Gauge;
            v.Shadow.transform.localPosition=Vector3.down*.167f;
            if(board.Ferry?.Carrier==p) MakeFlatcar(v,p);
            if(board.Ferry?.Crossing==p)
            {
                v.Paint.transform.localScale=new Vector3(1.045f,1.01f,1.045f);
                v.Home+=BoardPlane*new Vector3(0,.76f,.359f);
                v.Chassis.position=v.Home;
            }
            if(p.HasController)
            {
                v.Pad=kit.Node("Controller lead",v.Group);
                v.BottomJack=p.BottomJack;
                v.Controller=kit.Draw(v.Pad,p.HasReel ? WinchHousing() : p.BottomJack ? BottomJackPad() : kit["Gamepad"]);
                v.Controller.transform.localPosition=Vector3.forward*(p.BottomJack ? .27f : -.23f);
                v.PadShadow=kit.Node("Controller contact",v.Group);
                var shade=new Shadows();
                shade.Patch(.026f,-.088f,1.28f,.84f,.39f,.36f);
                shade.Patch(.015f,-.04f,1.05f,.61f,.42f,.50f);
                foreach(int sign in new[]{-1,1}) shade.Patch(.24f*sign,-.135f,.62f,.40f,.50f,.24f);
                v.ControllerShadow=shade.Build(kit,v.PadShadow);
                if(board.Ferry!=null || board.Hook!=null || board.Rewind!=null || p.Passage!=null || board.Pedal!=null) v.Pad.localScale=Vector3.one*1.30f;
                if(p.HasReel) MakeWinch(v);
                PosePad(v,p.Outlet,0,0);
            }
        }

        static void PosePad(View v,Vector2 point,float pop,float twist,float pivot=0,float bank=0)
        {
            v.Pad.position=At(point,66+50*pop);
            v.Pad.rotation=BoardPlane*Quaternion.Euler(0,twist,0)*Quaternion.Euler(0,0,bank)*Quaternion.Euler(18+pop*12,0,0);
            // Once released the end of the sleeve becomes the steering pivot.
            v.Pad.position+=(v.Pad.position-v.Jack)*pivot;
            v.PadShadow.rotation=BoardPlane*Quaternion.Euler(0,twist,0);
            v.PadShadow.position=v.Controller.transform.position+BoardPlane*new Vector3(0,-.24f,-.24f*pop);
            v.PadShadow.localScale=Vector3.Scale(v.Pad.localScale,new Vector3(1-bank/154,1,1))*(1-.65f*pop);
        }

        internal void AimPad(Piece p,float progress,float pop,float after,Vector2[] route)
        {
            var v=Trains[p];
            int last=route.Length-1;
            var tip=route[last];
            var pull=route[last-1]-tip;
            // Only engage the entry plane on the final approach. A controller
            // can start on the far side and travel around the brickwork first.
            float left=v.Cord.PadDistance;
            if(left<110)
            {
                var portal=portals[p.Track];
                if(v.Controller.sharedMaterial!=kit.Entering)
                {
                    foreach(var part in v.Pad.GetComponentsInChildren<MeshRenderer>(true))
                        kit.Enter(part,portal.Plane,false);
                    kit.Enter(v.ControllerShadow,portal.Plane,true);
                }
                var axis=p.Track.Direction(p.Track.Length);
                if(left<0) tip-=axis*left;
                pull=Vector2.Lerp(pull.normalized,axis,Mathf.SmoothStep(0,1,(38-left)/38));
            }
            if(pull.sqrMagnitude>.0001f)
            {
                // The socket faces local +Z (up on the board). Follow the
                // shortest turn, including when the cable crosses +/-180°.
                if(v.BottomJack) pull=-pull;
                float angle=Mathf.Atan2(pull.x,-pull.y)*Mathf.Rad2Deg;
                // For a nearly reversed pull, unwind the existing loop instead
                // of rotating through it. Choose once before the pad lifts.
                if(progress==0 || v.PadTime==0)
                {
                    v.PadHeading=angle;
                    if(Mathf.Abs(angle)>125 && angle*v.Cord.ControllerSide<0)
                        v.PadHeading+=360*v.Cord.ControllerSide;
                }
                float delta=Mathf.DeltaAngle(v.PadHeading,angle);
                // Let the body trail the socket slightly through fast turns.
                float lag=delta*Mathf.Exp(-90*(after-v.PadTime));
                v.PadHeading+=delta-Mathf.Clamp(lag,-12,12);
            }
            v.PadTime=after;
            float turn=Mathf.SmoothStep(0,1,progress/.27f);
            // The broad rewind pad rolls onto its edge around the cable axis
            // to clear the side arch without scaling the housing or its key.
            float bank=p.HasReel ? 82*Mathf.SmoothStep(0,1,(245-left)/205) : 0;
            PosePad(v,tip,pop*Mathf.SmoothStep(0,1,left/105),v.PadHeading*turn,turn,bank);
            if(board.Ferry?.Crossing==p)
            {
                // Move the housing along the viewing ray, leaving its pivot
                // and the cable's projected contact exactly on the path.
                var rise=BoardPlane*Vector3.up*(.73f*turn);
                v.Pad.position+=rise;
                v.PadShadow.position+=rise;
            }
        }

        public void Tint(Piece p,float flash)
        {
            var v=Trains[p];
            kit.Tint(v.Paint,v.Color,flash);
            if(v.Controller) kit.Tint(v.Controller,v.Color,flash);
            kit.Tint(v.Cord.Renderer,v.Color,flash);
        }
    }
}
