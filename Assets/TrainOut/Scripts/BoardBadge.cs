using System.Collections.Generic;
using UnityEngine;

namespace TrainOut
{
    public static class BoardBadge
    {
        public static void DrawNumber(ToyKit kit,Transform plate,int number)
        {
            for(int i=0;i<(number<10?1:2);i++)
            {
                int d=number<10?number:i==0?number/10:number%10;
                var mesh=kit["Digit"+d];
                float x=number<10?0:(i==0?-.15f:.15f);
                for(int layer=0;layer<2;layer++)
                {
                    var renderer=kit.Draw(plate,mesh);
                    kit.Tint(renderer,layer==0?new Color32(7,85,151,255):Color.white);
                    renderer.transform.localPosition=new Vector3(x,.05f*(layer+1),layer==0?-.026f:0);
                    renderer.transform.localScale=Vector3.one*(number<10?1.35f:1.12f);
                }
            }
        }
    }

    public sealed partial class Playfield
    {
        readonly Puzzle board;
        readonly Dictionary<int,KeyGate> keys=new Dictionary<int,KeyGate>();
        readonly Dictionary<Track,RockGate> rocks=new Dictionary<Track,RockGate>();
        readonly Dictionary<Piece,IceBlock> ice=new Dictionary<Piece,IceBlock>();
        readonly Dictionary<Shutter,LayerTray> layers=new Dictionary<Shutter,LayerTray>();
        public bool OpeningLayer {get;private set;}
        readonly Dictionary<Shutter,GarageDoor> doors=new Dictionary<Shutter,GarageDoor>();
        public bool OpeningGarage {get;private set;}
        public bool TurningKey {get;private set;}
        public bool Unlocking(Track track)=>track.Lock!=0 && keys[track.Lock].Unlocking;
        bool Revealing(Track track)=>track.Cover!=null && layers.TryGetValue(track.Cover,out var tray) && tray.Opening;
        bool Covered(Track track)=>board.Hidden(track) || Revealing(track) ||
            track.Cover!=null && doors.TryGetValue(track.Cover,out var door) && door.Opening;
        public bool CoveredAt(Track track,Vector2 point) => Revealing(track) ||
            track.Cover!=null && doors.TryGetValue(track.Cover,out var door) && door.Covers(point);
        Transform feedback;
        float feedbackTime;

        void MakeBadges()
        {
            IceKit frozen=null;
            foreach(var p in board.Pieces)
            {
                if(p.Ice==0) continue;
                frozen??=new IceKit(kit);
                float width=1.38f;
                foreach(var q in board.Pieces)
                {
                    if(q==p || p.Track.Cover?.Top?.Contains(q)==true ||
                       q.Track.Cover?.Top?.Contains(p)==true) continue;
                    var delta=q.Home-p.Home;
                    float gap=Mathf.Max(Mathf.Abs(delta.x),Mathf.Abs(delta.y))*.01f;
                    width=Mathf.Min(width,Mathf.Max(1.29f,gap-.04f));
                }
                ice.Add(p,new IceBlock(kit,frozen,p,Trains[p],width));
            }
            RockKit stone=null;
            foreach(var t in board.Tracks)
            {
                if(t.Gate>0)
                {
                    stone??=new RockKit(kit);
                    rocks.Add(t,new RockGate(kit,stone,t.BarrierCentre,BoardPlane));
                }
                if(t.Key==0) continue;
                var target=board.Tracks.Find(other=>other.Lock==t.Key);
                Vector2 Centre(Track track)
                {
                    var direction=track.Direction(track.Length);
                    var mouth=portals[track].Centre;
                    float offset=Mathf.Lerp(51,-16,Mathf.Max(0,direction.y));
                    foreach(var p in board.Pieces)
                        if(p.Track==track) offset=Mathf.Min(offset,Mathf.Max(0,Vector2.Distance(mouth,p.Home)-128));
                    return mouth-direction*offset;
                }
                keys.Add(t.Key,new KeyGate(kit,t,target,Centre(t)-Vector2.up*4,target.BarrierCentre+Vector2.up*20,BoardPlane));
            }
            foreach(var panel in board.Shutters)
            {
                var area=panel.Area;
                if(panel.Top==null)
                {
                    doors.Add(panel,new GarageDoor(kit,area,BoardPlane,board));
                    continue;
                }
                layers.Add(panel,MakeTray(panel));
            }
        }

        public void Sync()
        {
            int count=board.Cleared;
            foreach(var p in board.Pieces)
            {
                bool visible=!p.Gone && !board.Hidden(p.Track);
                Trains[p].Group.gameObject.SetActive(visible);
                if(!ice.TryGetValue(p,out var badge)) continue;
                badge.Sync(visible,board.Frozen(p));
            }
            foreach(var t in board.Tracks)
            {
                bool visible=!board.Hidden(t) && (t==queuedRail || !board.Empty(t));
                Paths[t].gameObject.SetActive(visible);
                portals[t].Root.gameObject.SetActive(visible || portals[t].Rolling);
                if(rocks.TryGetValue(t,out var rock)) rock.Sync(visible,t.Gate-count);
            }
            foreach(var pair in keys.Values) pair.Sync(board);
            foreach(var entry in layers)
            {
                bool wasOpening=entry.Value.Opening;
                entry.Value.Sync(entry.Key.Closed(count));
                if(!wasOpening && entry.Value.Opening) kit.Sound?.Play(Cue.Layer);
                OpeningLayer|=entry.Value.Opening;
            }
            foreach(var entry in doors)
            {
                entry.Value.Sync(entry.Key.Cost-count);
                OpeningGarage|=entry.Value.Opening;
            }
        }

        internal void HitBarrier(Piece train,Track track,Camera lens,bool productive=false)
        {
            if(track.Lock!=0) keys[track.Lock].Impact();
            else if(board.Ferry?.Crossing.Track==track)
            {
                ShowMark(train,false,track.BarrierCentre,0,lens);
                return;
            }
            else rocks[track].Impact();
            if(productive) return;
            var point=Vector2.Lerp(track.At(track.BarrierStop),track.BarrierCentre,.5f);
            ShowMark(train,false,point,0,lens);
        }

        Lead feedbackLead;
        public void Pulse(Piece p)
        {
            if(board.Frozen(p)>0)
            {
                ice[p].Shake();
                return;
            }
            if(feedback)
            {
                feedback.localScale=Vector3.one;
                feedbackLead?.Render();
            }
            feedback=Trains[p].Chassis;
            feedbackLead=Trains[p].Cord;
            feedbackTime=.22f;
        }
        public void UpdateFeedback(float dt)
        {
            UpdateDetails(dt);
            UpdateRolls(dt);
            foreach(var block in ice.Values) block.Animate(dt);
            foreach(var rock in rocks.Values) rock.Animate(dt);
            OpeningLayer=false;
            foreach(var tray in layers.Values)
            {
                bool opening=tray.Opening;
                tray.Animate(dt);
                if(opening && !tray.Opening) kit.Sound?.Feel(Haptic.Layers);
                OpeningLayer|=tray.Opening;
            }
            OpeningGarage=false;
            foreach(var door in doors.Values)
            {
                door.Animate(dt);
                OpeningGarage|=door.Opening;
            }
            TurningKey=false;
            foreach(var pair in keys.Values)
            {
                bool locked=pair.Latched;
                pair.Animate(dt,Covered(pair.Target),kit.Sound);
                if(locked && !pair.Latched) kit.Sound?.Play(Cue.Key);
                TurningKey|=pair.Busy;
            }
            if(feedbackTime<=0) return;
            feedbackTime=Mathf.Max(0,feedbackTime-dt);
            feedback.localScale=Vector3.one*(1+.18f*Mathf.Sin(Mathf.PI*feedbackTime/.22f));
            feedbackLead?.Render();
        }
    }
}
