using System.Collections.Generic;
using UnityEngine;

namespace TrainOut
{
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed partial class TrainGame : MonoBehaviour
    {
        public TextAsset models;
        public Shader finish,contact;
        [Range(0,Layouts.Count-1)] public int initialLevel;
        Transform world;
        Camera lens;
        ToyKit kit;
        Playfield field;
        Dashboard hud;
        ToySound sound;
        void Start()
        {
            if(Application.isPlaying)
            {
                Application.targetFrameRate=60;
                Input.multiTouchEnabled=true;
                QualitySettings.antiAliasing=4;
            }
        }
        public Puzzle Board { get; private set; }
        const string ResumeKey="TrainOut.ResumeLevel.v1";
        bool saveProgress;
        int level;
        Vector2 frameCentre,focus,dragStart;
        float magnification=1;
        readonly Dictionary<int,Vector2> fingers=new Dictionary<int,Vector2>();
        bool navigating;
        readonly Dictionary<Piece,float> blockedPairs=new Dictionary<Piece,float>();
        public int Lives {get;private set;}
        float remaining;
        public enum Mode { Ready, Running, Paused, Won, Lost }
        public Mode State {get;private set;}
        sealed class Motion
        {
            public readonly Piece Train;
            public readonly Move Plan;
            public bool HitBarrier;
            public readonly CableImpact Impact;
            public readonly CableTow Tow;
            public float Elapsed;
            public readonly float EndTime;
            public Motion(Piece train,Move plan,bool docking=false,float startDistance=0)
            {
                Train=train;
                Plan=plan;
                if(plan.WireIndex>=0)
                    Impact=new CableImpact(train,plan,1.48f*plan.Distance/CableTow.TravelSeconds(plan.Distance));
                Tow=new CableTow(train,plan,Impact,startDistance,docking);
                if(docking)
                {
                    EndTime=Tow.TravelTime+RailFerry.LockTime;
                    return;
                }
                EndTime=Tow.TravelTime+Tow.Duration;
                if(plan.Clear && train.Partner==null) EndTime+=CableGuide.RunInTime;
            }

            public bool CanFollow(Move next)
            {
                if(!Plan.Clear || !next.Clear) return false;
                // The follower must still be a train length short of the exit
                // when the leader finishes reeling in its plug.
                float left=EndTime-Elapsed;
                float progress=CableTow.ClearProgress(left/CableTow.TravelSeconds(next.Distance));
                return next.Distance*(1-progress)>=105;
            }
        }

        readonly List<Motion> active=new List<Motion>();
        readonly List<Piece> waiting=new List<Piece>();
        public int MovingCount=>active.Count;
        public bool Busy=>active.Count>0 || waiting.Count>0 || field?.OpeningGarage==true ||
                          field?.OpeningLayer==true || field?.TurningKey==true || field?.RollingRails==true;
        public float CableDeflection
        {
            get
            {
                float peak=0;
                foreach(var m in active) peak=Mathf.Max(peak,m.Impact?.Deflection ?? 0);
                return peak;
            }
        }
        public Vector2 PositionOf(Piece train)
        {
            foreach(var m in active)
                if(m.Train==train) return train.Position(m.Tow.Distance);
            if(train.Gone) return train.Track.Exit;
            return Board.Ferry?.Carrier==train && Board.Ferry.Docked ? Board.Ferry.Centre : train.Home;
        }
        public float TotalSeconds=>Board.Seconds;
        // One animation clock keeps the train, both cable ends and the tunnel in sync.
        public const float AnimationSpeed=.85f;
        void OnEnable()
        {
            if(!models || !finish || !contact) return;
            // ExecuteAlways also runs during scene previews and editor checks.
            saveProgress=Application.IsPlaying(gameObject);
#if UNITY_EDITOR
            if(initialLevel!=0) saveProgress=false;
#endif
            if(Application.IsPlaying(gameObject)) sound=new ToySound(transform);
            Load(saveProgress ? PlayerPrefs.GetInt(ResumeKey,0) : initialLevel);
        }

        void SaveLevel(int index)
        {
            if(!saveProgress) return;
            index=Mathf.Clamp(index,0,Layouts.Count-1);
            if(PlayerPrefs.GetInt(ResumeKey,-1)==index) return;
            PlayerPrefs.SetInt(ResumeKey,index);
            PlayerPrefs.Save();
        }

        void RestartCampaign()
        {
            SaveLevel(0);
            Load(0);
        }
        void OnDisable()
        {
            Clean();
            sound?.Dispose();
            sound=null;
        }
        void Clean()
        {
            if(world) world.gameObject.SetActive(false);
            if(world) ToyKit.Release(world.gameObject);
            ClearPanel();
            kit?.Dispose();
            kit=null;
            hud=null;
        }
        public void Load(int number)
        {
            Clean();
            magnification=1;
            fingers.Clear();
            navigating=false;
            level=Mathf.Clamp(number,0,Layouts.Count-1);
            focus=Vector2.zero;
            Board=Layouts.Get(level);
            lens=GetComponent<Camera>();
            lens.orthographic=true;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Color.white;
            lens.allowHDR=false;
            lens.transform.rotation=Quaternion.Euler(Playfield.Angle,0,0);
            lens.transform.position=-lens.transform.forward*36;
            lens.farClipPlane=85;
            world=new GameObject("Train Out • "+(level+1)){hideFlags=HideFlags.DontSave}.transform;
            kit=new ToyKit(world,models,finish,contact);
            field=new Playfield(Board,kit);
            Lives=3;
            remaining=TotalSeconds;
            active.Clear();
            waiting.Clear();
            blockedPairs.Clear();
            ClearSuggestion();
            State=Mode.Ready;
            field.MeasureBoard(world);
            hud=new Dashboard(kit,lens,level+1);
            hud.Show(remaining,Lives);
            Fit();
            sound?.Reset();
            kit.Sound=sound;
        }
        public Vector2 PauseButton=>hud.PauseScreen;
        public void Fit()
        {
            var area=hud.PlayArea();
            var boardBounds=field.BoardBounds;
            float height=Mathf.Max(boardBounds.height/area.height,
                boardBounds.width/(area.width*lens.aspect));
            // Playfield coordinates are in hundredths of a unit, with Y down.
            frameCentre=boardBounds.center-new Vector2(582,675.5f)
                +height*new Vector2((.5f-area.center.x)*lens.aspect,area.center.y-.5f);
            lens.orthographicSize=height*.005f/magnification;
            var centre=frameCentre+focus;
            var axis=lens.transform;
            axis.position=-axis.forward*36+(axis.right*centre.x-axis.up*centre.y)*.01f;
            hud.Fit();
        }

        // Keep the point underneath the cursor or pinch centre stationary.
        public void Navigate(Vector2 previous,Vector2 current,float ratio)
        {
            if(level+1<Layouts.ZoomLevel || State!=Mode.Ready && State!=Mode.Running) return;
            hintTime=10;
            float next=Mathf.Clamp(magnification*ratio,1,3.5f);
            var centre=lens.pixelRect.center;
            float units=200*lens.orthographicSize/lens.pixelHeight;
            var delta=(previous-centre)-(current-centre)*(magnification/next);
            focus+=new Vector2(delta.x,-delta.y)*units;
            float margin=lens.orthographicSize*100*magnification*(1-1/next);
            focus.x=Mathf.Clamp(focus.x,-margin*lens.aspect,margin*lens.aspect);
            focus.y=Mathf.Clamp(focus.y,-margin,margin);
            magnification=next;
            Fit();
        }

        // Use the same finger-sized targets on sparse and dense boards.
        // Limit scaling on tablets and short editor windows.
        float TouchScale=>Mathf.Min(lens.pixelWidth/390f,lens.pixelHeight/720f);
        void TouchInput()
        {
            float scale=TouchScale;
            float drag=6*scale, tap=10*scale;
            for(int i=0;i<Input.touchCount;i++)
            {
                var t=Input.GetTouch(i);
                if(t.phase!=TouchPhase.Began) continue;
                if(level+1<Layouts.ZoomLevel) Tap(t.position);
                else fingers[t.fingerId]=t.position;
            }
            if(level+1<Layouts.ZoomLevel) return;
            // Only a real drag starts navigation. Two quick taps still
            // dispatch two trains, even when the fingers overlap in time.
            if(Input.touchCount>=2)
            {
                var a=Input.GetTouch(0);
                var b=Input.GetTouch(1);
                if(fingers.TryGetValue(a.fingerId,out var x) && fingers.TryGetValue(b.fingerId,out var y))
                {
                    navigating|=(a.position-x).sqrMagnitude>drag*drag || (b.position-y).sqrMagnitude>drag*drag;
                    if(navigating)
                    {
                        var u=a.position-a.deltaPosition;
                        var v=b.position-b.deltaPosition;
                        Navigate((u+v)*.5f,(a.position+b.position)*.5f,
                            Vector2.Distance(a.position,b.position)/Mathf.Max(1,Vector2.Distance(u,v)));
                    }
                }
            }
            for(int i=0;i<Input.touchCount;i++)
            {
                var t=Input.GetTouch(i);
                if(t.phase!=TouchPhase.Ended && t.phase!=TouchPhase.Canceled) continue;
                if(!navigating && t.phase==TouchPhase.Ended && fingers.TryGetValue(t.fingerId,out var start) &&
                   (t.position-start).sqrMagnitude<=tap*tap) Tap(start);
                fingers.Remove(t.fingerId);
            }
            if(fingers.Count==0) navigating=false;
        }
        void Update()
        {
            if (kit==null) return;
            Fit();
            if(!Application.isPlaying) return;
#if UNITY_EDITOR
            // Stage inspection must not advance the player's saved game.
            int jump=Input.GetKeyDown(KeyCode.RightArrow) ? 1 : Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : 0;
            if(jump!=0)
            {
                saveProgress=false;
                Load((level+jump+Layouts.Count)%Layouts.Count);
                return;
            }
#endif
            if(Input.GetKeyDown(KeyCode.Escape)) Pause();
            if(Input.GetKeyDown(KeyCode.R)) { Load(level); return; }
            if(Modal) PanelInput();
            else if(Input.touchCount>0) TouchInput();
            else
            {
                Vector2 mouse=Input.mousePosition;
                float wheel=Input.mouseScrollDelta.y;
                if(wheel!=0) Navigate(mouse,mouse,Mathf.Exp(.15f*wheel));
                if(Input.GetMouseButtonDown(1)) dragStart=mouse;
                if(Input.GetMouseButton(1)) { Navigate(dragStart,mouse,1); dragStart=mouse; }
                if(Input.GetMouseButtonDown(0)) Tap(mouse);
            }
            Step(Time.deltaTime);
        }
        public void Pause()
        {
            if(State==Mode.Paused) State=!Busy && remaining==TotalSeconds ? Mode.Ready : Mode.Running;
            else if(State==Mode.Ready || State==Mode.Running) State=Mode.Paused;
            else return;
            fingers.Clear();
            navigating=false;
            ResetButtons();
            panelTime=0;
            sound?.Pause(State==Mode.Paused);
        }
        public Vector2 HintButton=>hud.HintScreen;
        public Piece SuggestedTrain {get;private set;}
        bool hintPending;
        float hintRemaining;
        const float HintDuration=2.6f;

        void ClearSuggestion()
        {
            SuggestedTrain=null;
            hintPending=false;
            hintRemaining=0;
        }

        Vector2 HintTarget(Piece train)=>Board.Ferry?.Carrier==train ? train.Home+RailFerry.EngineOffset : train.Home;

        void SuggestMove()
        {
            // Probe the settled board, including both ends of linked trains.
            // Keep the current zoom if there is a safe, visible target.
            hintPending=false;
            var area=hud.PlayArea();
            Piece fallback=null;
            foreach(var p in Board.Pieces)
            {
                if(p.Gone || p.Follower || !Board.Probe(p).Clear) continue;
                if(fallback==null) fallback=p;
                if(!area.Contains((Vector2)lens.WorldToViewportPoint(Playfield.At(HintTarget(p))))) continue;
                SuggestedTrain=p;
                break;
            }
            if(SuggestedTrain==null && fallback!=null)
            {
                magnification=1;
                focus=Vector2.zero;
                Fit();
                SuggestedTrain=fallback;
            }
            hintRemaining=HintDuration;
        }

        public void Tap(Vector2 screen)
        {
            if(State!=Mode.Ready && State!=Mode.Running) return;
            if(hud.HintHit(screen))
            {
                if(Lives<=0 || remaining<=0 || Board.Won) return;
                sound?.Play(Cue.Button);
                seenHint[level]=true;
                ClearSuggestion();
                if(Busy) hintPending=true;
                else SuggestMove();
                return;
            }
            var target=PickTarget(screen,out bool gear);
            if(gear) Pause();
            else if(target!=null) Launch(target);
        }

        // Resolve a tap without changing state, so editor checks can also
        // sample the edges and overlaps of every target on the current board.
        public Piece PickTarget(Vector2 screen,out bool gear)
        {
            gear=false;
            if(!lens.pixelRect.Contains(screen) || hud.HintHit(screen)) return null;
            var axis=lens.transform;
            var offset=lens.ScreenPointToRay(screen).origin-axis.position;
            var point=new Vector2(582+Vector3.Dot(offset,axis.right)*100,
                                  675.5f-Vector3.Dot(offset,axis.up)*100);
            gear=Vector2.Distance(point,hud.Gear)<54*hud.Scale;
            if(gear) return null;
            bool nearHeader=point.y<hud.Gear.y+42*hud.Scale;
            point+=frameCentre+focus;
            float halfHeight=lens.orthographicSize*100;
            float radius=22*TouchScale*(2*halfHeight/lens.pixelHeight);
            var half=new Vector2(halfHeight*lens.aspect,halfHeight);
            var centre=new Vector2(582,675.5f)+frameCentre+focus;
            Piece best=null;
            bool direct=false;
            float distance=float.PositiveInfinity;
            void Consider(Piece piece,Vector2 target,bool pad)
            {
                var delta=point-target;
                float d=delta.sqrMagnitude;
                bool hit=pad ? Mathf.Abs(delta.x)<=48 && Mathf.Abs(delta.y)<=28 : d<=71*71*piece.Track.Gauge*piece.Track.Gauge;
                // A near miss must never steal a direct hit or pick an
                // offscreen target when the player has zoomed in.
                if(!hit)
                {
                    if(direct || d>radius*radius || piece.Departing || nearHeader) return;
                    var relative=target-centre;
                    if(Mathf.Abs(relative.x)>half.x || Mathf.Abs(relative.y)>half.y) return;
                }
                if(hit==direct && d>=distance) return;
                best=piece;
                direct=hit;
                distance=d;
            }
            foreach(var item in Board.Pieces)
            {
                if(item.Gone || Board.Hidden(item.Track) || field.CoveredAt(item.Track,item.Home)) continue;
                var position=PositionOf(item);
                Consider(item,position,false);
                if(Board.Ferry?.Carrier==item)
                {
                    Consider(item,position+RailFerry.EngineOffset,false);
                    Consider(item,position+Vector2.right*Mathf.Clamp(point.x-position.x,-78,78),false);
                }
                if(item.Departing || item.Partner!=null) continue;
                var pad=Playfield.PadCentre(item);
                if(!field.CoveredAt(item.Track,pad)) Consider(item,pad,true);
            }
            if(!direct && !nearHeader && level+1>=Layouts.LinkedLevel)
            {
                float cableRadius=Mathf.Max(35.5f,radius*.5f);
                distance=Mathf.Min(distance,cableRadius*cableRadius);
                foreach(var p in Board.Pieces)
                {
                    if(p.Partner==null || p.Follower || p.Gone || p.Departing ||
                       Board.Hidden(p.Track) || field.CoveredAt(p.Track,p.Home)) continue;
                    var path=field.Trains[p].Cord.Path;
                    for(int i=1;i<path.Length;i++)
                    {
                        var from=path[i-1];
                        var span=path[i]-from;
                        float t=Mathf.Clamp01(Vector2.Dot(point-from,span)/Mathf.Max(.001f,span.sqrMagnitude));
                        float d=(point-from-span*t).sqrMagnitude;
                        if(d<distance) { best=p; distance=d; }
                    }
                }
            }
            return best;
        }
        public void Launch(Piece train)
        {
            if(train.Gone || remaining<=0 || Lives<=0 || State!=Mode.Ready && State!=Mode.Running) return;
            if(train.Follower) train=train.Partner;
            if(Board.Ferry?.Carrier==train && Board.Ferry.Docked) return;
            if(field.CoveredAt(train.Track,train.Home)) return;
            if(waiting.Contains(train)) return;
            if(blockedPairs.TryGetValue(train,out var retry) && remaining>retry) return;
            foreach(var m in active) if(m.Train==train) return;
            ClearSuggestion();
            if(Board.Locked(train))
            {
                if(!Board.Hidden(train.Track))
                {
                    sound?.Play(Cue.Blocked);
                    field.Pulse(Board.Held(train)?train:train.Partner);
                }
                return;
            }
            sound?.Play(Cue.Click,train.Paint);
            waiting.Add(train);
            State=Mode.Running;
            Dispatch();
        }

        bool CanStart(Piece train,Move plan)
        {
            // A tap after the key train exits can wait for the shackle to clear.
            if(field.Unlocking(train.Track)) return false;
            // Queue the second tap until both catches have seated or a recoil has ended.
            if(Board.Ferry!=null && active.Count>0) return false;
            foreach(var m in active)
            {
                // Only one animation can drive a given chassis or cable.
                if(m.Plan.Obstacle==train || m.Train==plan.Obstacle ||
                   plan.Obstacle!=null && m.Plan.Obstacle==plan.Obstacle) return false;
                if(m.Train.Track==train.Track && (m.Train.Partner!=null || train.Partner!=null || !m.CanFollow(plan))) return false;
            }
            return true;
        }

        void Dispatch()
        {
            for(int i=0;i<waiting.Count;)
            {
                var train=waiting[i];
                // The blocking cable may have gone since the tap.
                var plan=Board.Probe(train);
                int ahead=plan.Obstacle==null ? -1 : waiting.IndexOf(plan.Obstacle);
                if((ahead>=0 && ahead<i) || !CanStart(train,plan)) { i++; continue; }
                var mate=train.Partner;
                if(mate!=null && !CanStart(mate,plan)) { i++; continue; }
                waiting.RemoveAt(i);
                if(mate!=null)
                {
                    if(plan.Obstacle!=null)
                    {
                        blockedPairs[train]=remaining-.22f;
                        field.Pulse(plan.Obstacle);
                        if(plan.WireIndex>=0) field.MarkBlock(train,plan,null,0,lens);
                        sound?.Play(plan.WireIndex>=0 ? Cue.Cable : Cue.Bump);
                        LoseLife();
                        hud.Show(remaining,Lives);
                        if(Lives==0)
                        {
                            waiting.Clear();
                            if(active.Count==0) Result(false);
                            break;
                        }
                        continue;
                    }
                    sound?.Play(Cue.Link);
                    mate.Departing=plan.Clear;
                }
                train.Departing=plan.Clear;
                active.Add(new Motion(train,plan,Board.Ferry?.Carrier==train));
                // Step iterates backwards. Pose the follower before drawing
                // the single cable from the two current rear sockets.
                if(mate!=null)
                {
                    float travel=plan.Clear ? mate.Run : mate.Run*(plan.Distance/train.Run);
                    active.Add(new Motion(mate,new Move(travel,barrier:plan.Barrier)));
                }
            }
        }

        void LoseLife()
        {
            if(Lives==0) return;
            Lives--;
            if(Lives>0) sound?.Play(Cue.Heart);
            lifeFlash=LifeFlashDuration;
        }

        void Result(bool won)
        {
            ClearSuggestion();
            State=won ? Mode.Won : Mode.Lost;
            sound?.Play(won ? Cue.Win : Cue.Lose);
            if(sound!=null) StartPanel(won);
        }

        public void Step(float dt)
        {
            sound?.Tick(dt);
            if(State==Mode.Paused) panelTime+=dt*AnimationSpeed;
            else StepBoard(dt);
            if(sound!=null) DrawUI(dt);
        }

        void StepBoard(float dt)
        {
            float animationDt=dt*AnimationSpeed;
            field.TickMarks(animationDt,lens);
            // Input, sound playback and the level timer keep their real-time cadence.
            hud.Tick(animationDt);
            if(State==Mode.Ready) hintTime+=animationDt;
            if(SuggestedTrain!=null && (hintRemaining-=dt)<=0) ClearSuggestion();
            if(sound!=null && (State==Mode.Won || State==Mode.Lost)) AnimatePanel(animationDt);
            if(State==Mode.Ready || State==Mode.Running) field.UpdateFeedback(animationDt);
            if(State!=Mode.Running) return;
            if(!Board.Won)
            {
                int previous=Mathf.CeilToInt(remaining);
                remaining=Mathf.Max(0,remaining-dt);
                int seconds=Mathf.CeilToInt(remaining);
                if(seconds<previous && seconds>0 && seconds<=5 && Lives>0) sound?.Play(Cue.Tick);
            }
            for(int i=active.Count-1;i>=0;i--)
            {
                var motion=active[i];
                var barrier=motion.Plan.Barrier;
                // A key already in flight owns this lock. Stop short of contact
                // until the shackle lifts, then continue without charging a life.
                if(barrier!=null && !motion.HitBarrier && field.Unlocking(barrier) &&
                    motion.Elapsed+animationDt>=motion.Tow.TravelTime) continue;
                if(barrier!=null && !motion.HitBarrier && !Board.BarrierClosed(barrier) && !field.Unlocking(barrier))
                {
                    float distance=motion.Tow.Distance;
                    var train=motion.Train;
                    var next=Board.Probe(train);
                    train.Departing=next.Clear;
                    motion=active[i]=new Motion(train,next);
                    motion.Elapsed=motion.Tow.TimeAtDistance(distance);
                }
                float step=animationDt;
                if(Board.Ferry?.Crossing==motion.Train && motion.Plan.Clear)
                {
                    // Slow down over the joint so the two layers read as a bridge.
                    float offset=Mathf.Abs(motion.Train.Position(motion.Tow.Distance).x-Board.Ferry.Centre.x);
                    step*=Mathf.SmoothStep(.42f,1,Mathf.InverseLerp(38,RailFerry.HalfGap+42,offset));
                }
                motion.Elapsed+=step;
                Animate(motion);
                if(motion.Elapsed<motion.EndTime) continue;
                Finish(motion);
                active.RemoveAt(i);
            }
            hud.Show(remaining,Lives);
            if(Lives==0 || remaining<=0) waiting.Clear();
            else Dispatch();
            if(Busy) return;
            var ferry=Board.Ferry;
            if(ferry!=null && ferry.Crossing.Gone && !ferry.Carrier.Gone)
            {
                // The red controller and rolling track are clear of the flatcar.
                var carrier=ferry.Carrier;
                carrier.Departing=true;
                active.Add(new Motion(carrier,new Move(carrier.Run),startDistance:ferry.Travel));
                return;
            }
            if(Board.Won) Result(true);
            else if(Lives==0 || remaining<=0) Result(false);
            else if(hintPending) SuggestMove();
        }

        void Animate(Motion motion)
        {
            var moving=motion.Train;
            var plan=motion.Plan;
            var tow=motion.Tow;
            var impact=motion.Impact;
            var v=field.Trains[moving];
            tow.AdvanceTo(motion.Elapsed);
            float after=Mathf.Max(0,motion.Elapsed-tow.TravelTime);
            float lift=0;
            if(impact!=null)
            {
                if(after>0)
                {
                    var obstacle=field.Trains[plan.Obstacle];
                    obstacle.Cord.Render(impact:impact);
                    float strain=Mathf.Clamp01(impact.Deflection/62f);
                    kit.Tint(obstacle.Cord.Renderer,obstacle.Color,strain*.20f);
                    field.Tint(moving,strain*.30f);
                }
            }
            else if(!plan.Clear)
            {
                float kick=Mathf.Sin(Mathf.Clamp01(after/.19f)*Mathf.PI);
                lift=kick*.045f;
                if(plan.Barrier!=null)
                {
                    if(!motion.HitBarrier && motion.Elapsed>=tow.TravelTime)
                    {
                        motion.HitBarrier=true;
                        if(!moving.Follower)
                        {
                            field.HitBarrier(moving,plan.Barrier,lens);
                            LoseLife();
                        }
                    }
                    field.Tint(moving,kick*.4f);
                }
                else if(after>0)
                {
                    var obstacle=field.Trains[plan.Obstacle];
                    field.Tint(plan.Obstacle,kick*.28f);
                    field.Tint(moving,kick*.4f);
                    var dir=moving.Track.Direction(moving.Start);
                    obstacle.Chassis.position=obstacle.Home+Playfield.At(dir*(kick*6))-Playfield.At(Vector2.zero);
                    field.Roll(plan.Obstacle,Vector2.Dot(dir,plan.Obstacle.Track.Direction(plan.Obstacle.Start))*kick*6);
                    obstacle.Cord.Render();
                }
            }
            float runOut=plan.Clear && !tow.Docking ? tow.RunOut(after) : 0;
            var position=plan.Clear ? field.EnterTunnel(moving,tow.Distance,runOut)
                                    : moving.Position(tow.Distance);
            v.Chassis.position=v.Home+Playfield.At(position)-Playfield.At(moving.Home)+Vector3.up*lift;
            // Absolute travel reverses the crank on recoil and freezes on pause.
            field.Drive(moving,tow,motion.Elapsed,runOut);
            if(tow.Docking)
            {
                field.Latch(after,tow.StepSeconds);
                v.Cord.Render(tow);
                return;
            }
            if(moving.Follower) return;
            if(plan.Clear) v.Cord.Render(tow,after:after);
            else v.Cord.Render(tow);
            if(impact!=null && after>0 && (after<=CableImpact.PressTime+CableImpact.Hold ||
                (after<=tow.StepSeconds && after<Playfield.MarkDuration)))
                field.MarkBlock(moving,plan,impact,after,lens);
        }

        void Finish(Motion motion)
        {
            var moving=motion.Train;
            var plan=motion.Plan;
            moving.Departing=false;
            if(motion.Tow.Docking)
            {
                Board.Ferry.Dock();
                return;
            }
            if(plan.Clear)
            {
                moving.Gone=true;
                if(!moving.Follower) sound?.Play(Cue.Exit);
                // The player can close the app during the last rail roll,
                // before the victory panel or its Next button is visible.
                if(Board.Won) SaveLevel(level+1);
                if(Board.Empty(moving.Track)) field.StartRoll(moving.Track);
                field.Sync();
            }
            else
            {
                field.Trains[moving].Cord.Render();
                field.Tint(moving,0);
                if(plan.Barrier!=null) return;
                var obstacle=field.Trains[plan.Obstacle];
                obstacle.Chassis.position=obstacle.Home;
                field.Roll(plan.Obstacle,0);
                obstacle.Cord.Render();
                LoseLife();
                field.Tint(plan.Obstacle,0);
            }
        }
    }
}
