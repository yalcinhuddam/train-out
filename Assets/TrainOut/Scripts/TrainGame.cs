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
        const string NightKey="TrainOut.NightMode.v1";
        public bool NightMode {get;private set;}
        public Vector2 ThemeButton=>hud.ThemeScreen;
        bool saveProgress;
        int level;
        Vector2 frameCentre,focus,previousMouse;
        Vector2? mousePress;
        float magnification=1;
        readonly Dictionary<int,Vector2> fingers=new Dictionary<int,Vector2>();
        bool navigating;
        readonly Dictionary<Piece,float> blockedPairs=new Dictionary<Piece,float>();
        readonly HashSet<Piece> penalizedTrains=new HashSet<Piece>();
        public int Lives {get;private set;}
        float remaining;
        public enum Mode { Ready, Running, Paused, Won, Lost, Intro }
        public Mode State {get;private set;}
        sealed class Motion
        {
            public readonly Piece Train;
            public readonly Move Plan;
            public bool HitObstacle;
            public readonly bool PedalReturn;
            public readonly CableImpact Impact;
            public readonly CableTow Tow;
            public float Elapsed;
            public readonly float EndTime;
            public Motion(Piece train,Move plan,bool docking=false,float startDistance=0,float pace=1)
            {
                Train=train;
                Plan=plan;
                PedalReturn=train.Circuit?.Driver==train && train.Circuit.TriggersReturn(plan);
                if(plan.WireIndex>=0)
                    Impact=new CableImpact(train,plan,1.48f*plan.Distance/CableTow.TravelSeconds(plan.Distance));
                Tow=new CableTow(train,plan,Impact,startDistance,docking,pace);
                if(docking)
                {
                    EndTime=Tow.TravelTime+RailFerry.LockTime;
                    return;
                }
                EndTime=Tow.TravelTime+Tow.Duration;
                if(plan.Clear && train.Passage!=null) EndTime+=PortalRoute.FollowTime-Tow.Duration;
                else if(plan.Clear && train.Partner==null) EndTime+=CableGuide.RunInTime+(train.HasReel ? .125f : 0);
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
        public int MovingCount=>active.Count+(Board?.Rewind?.Moving==true ? 1 : 0);
        public bool Busy=>MovingCount>0 || waiting.Count>0 || field?.OpeningGarage==true ||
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
                if(m.Train==train) return train.Passage?.Position(m.Tow.Distance)??train.Position(m.Tow.Distance);
            if(train.Gone) return train.Passage?.Destination.Exit??train.Track.Exit;
            if(Board.Rewind?.Engine==train) return Board.Rewind.Position;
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
            NightMode=PlayerPrefs.GetInt(NightKey,0)!=0;
            int start=initialLevel;
#if UNITY_EDITOR
            int preview=EditorTestLevel;
            if(preview>0) start=preview-1;
            if(preview>0 || initialLevel!=0) saveProgress=false;
#endif
            if(Application.IsPlaying(gameObject)) sound=new ToySound(transform);
            Load(saveProgress ? PlayerPrefs.GetInt(ResumeKey,0) : start);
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
            LoadBoard(number,Layouts.Get(Mathf.Clamp(number,0,Layouts.Count-1)));
        }
#if UNITY_EDITOR
        // The picker uses the same 1-based numbers as the HUD. Zero means normal startup.
        const string TestLevelKey="TrainOut.Editor.TestLevel";
        public static int EditorTestLevel
        {
            get=>UnityEditor.SessionState.GetInt(TestLevelKey,0);
            set=>UnityEditor.SessionState.SetInt(TestLevelKey,Mathf.Clamp(value,0,Layouts.Count));
        }
        public int EditorLevel=>level+1;
        public void TestLevel(int number)
        {
            if(number<1 || number>Layouts.Count) return;
            saveProgress=false;
            EditorTestLevel=number;
            seenHint[number-1]=false;
            Load(number-1);
        }

        public void LoadFixture(int index,Puzzle puzzle)=>LoadBoard(index,puzzle);
#endif
        void LoadBoard(int number,Puzzle puzzle)
        {
            Clean();
            magnification=1;
            CancelNavigation();
            level=Mathf.Clamp(number,0,Layouts.Count-1);
            focus=Vector2.zero;
            Board=puzzle;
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
            penalizedTrains.Clear();
            ClearSuggestion();
            State=Mode.Ready;
            field.MeasureBoard(world);
            hud=new Dashboard(kit,lens,level+1,Board.Ferry!=null);
            hud.Show(remaining,Lives);
            hud.SetNight(NightMode);
            Fit();
            if(Board.Rewind!=null) field.TickRewind(0,lens,true);
            field.SetHeadlights(NightMode);
            sound?.Reset();
            kit.Sound=sound;
            if(Application.IsPlaying(gameObject)) BeginIntro();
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
#if !UNITY_EDITOR
            if(level+1<Layouts.ZoomLevel) return;
#endif
            if(Modal) return;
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

#if UNITY_EDITOR
        // Reuse the game camera and its HUD compensation, including in edit mode.
        public void PreviewZoom(float scale)
        {
            if(kit==null || Modal) return;
            var centre=lens.pixelRect.center;
            Navigate(centre,centre,scale/magnification);
        }

        void ZoomShortcuts()
        {
            if(Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))
            {
                PreviewZoom(1);
                return;
            }
            bool closer=Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.Plus) || Input.GetKeyDown(KeyCode.KeypadPlus);
            bool farther=Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus);
            if(closer==farther) return;
            Vector2 anchor=Input.mousePosition;
            if(!lens.pixelRect.Contains(anchor)) anchor=lens.pixelRect.center;
            Navigate(anchor,anchor,closer ? 1.25f : .8f);
        }
#endif

        // Use the same finger-sized targets on sparse and dense boards.
        // Limit scaling on tablets and short editor windows.
        float TouchScale=>Mathf.Min(lens.pixelWidth/390f,lens.pixelHeight/720f);
        void CancelNavigation()
        {
            fingers.Clear();
            mousePress=null;
            navigating=false;
        }

        void OnApplicationFocus(bool focused)
        {
            if(!focused) CancelNavigation();
        }

        // Once a pan starts, lifting over a train (even the original one)
        // must not count as a tap. A remaining finger can continue a pinch.
        void PanPointer(Vector2 start,Vector2 previous,Vector2 current)
        {
            if(magnification<=1) return;
            if(!navigating)
            {
                float threshold=6*TouchScale;
                if((current-start).sqrMagnitude<=threshold*threshold) return;
                navigating=true;
                previous=start;
            }
            if(previous!=current) Navigate(previous,current,1);
        }

        void MouseInput()
        {
            Vector2 mouse=Input.mousePosition;
            float wheel=Input.mouseScrollDelta.y;
            bool right=Input.GetMouseButton(1);
            bool down=Input.GetMouseButtonDown(0),up=Input.GetMouseButtonUp(0);
            if(wheel!=0) Navigate(mouse,mouse,Mathf.Exp(.15f*wheel));
            if(right || wheel!=0)
            {
                CancelNavigation();
                if(right && !Input.GetMouseButtonDown(1)) Navigate(previousMouse,mouse,1);
            }
            else if(down || up || Input.GetMouseButton(0)) PrimaryMouse(mouse,down,up);
            else if(mousePress.HasValue || fingers.Count!=0) CancelNavigation();
            previousMouse=mouse;
        }

        void PrimaryMouse(Vector2 mouse,bool down,bool up)
        {
            if(down)
            {
                if(magnification<=1) { Tap(mouse); return; }
                mousePress=mouse;
            }
            if(!mousePress.HasValue) return;
            var start=mousePress.Value;
            PanPointer(start,previousMouse,mouse);
            if(!up) return;
            mousePress=null;
            if(!navigating) Tap(start);
            navigating=false;
        }

        void TouchInput()
        {
            if(mousePress.HasValue) CancelNavigation();
            float scale=TouchScale;
            float drag=6*scale, tap=10*scale;
            bool allowNavigation=level+1>=Layouts.ZoomLevel || magnification>1;
            for(int i=0;i<Input.touchCount;i++)
            {
                var t=Input.GetTouch(i);
                if(t.phase!=TouchPhase.Began) continue;
                if(!allowNavigation) Tap(t.position);
                else fingers[t.fingerId]=t.position;
            }
            if(!allowNavigation) return;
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
            else
            {
                var t=Input.GetTouch(0);
                if(t.phase!=TouchPhase.Canceled && fingers.TryGetValue(t.fingerId,out var start))
                    PanPointer(start,t.position-t.deltaPosition,t.position);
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
                TestLevel((level+jump+Layouts.Count)%Layouts.Count+1);
                return;
            }
            if(!Modal) ZoomShortcuts();
#endif
            if(Input.GetKeyDown(KeyCode.Escape)) Pause();
            if(State!=Mode.Intro && Input.GetKeyDown(KeyCode.R)) { Load(level); return; }
            if(Modal) PanelInput();
            else if(Input.touchCount>0) TouchInput();
            else MouseInput();
            Step(Time.deltaTime);
        }
        public void Pause()
        {
            if(State==Mode.Paused) State=!Busy && remaining==TotalSeconds ? Mode.Ready : Mode.Running;
            else if(State==Mode.Ready || State==Mode.Running) State=Mode.Paused;
            else return;
            CancelNavigation();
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

        Vector2 HintTarget(Piece train)=>Board.Rewind?.NeedsRewind==true && Board.Rewind.Engine==train
            ? Board.Rewind.Button : Board.Ferry?.Carrier==train ? train.Home+RailFerry.EngineOffset : train.Home;

        void SuggestMove()
        {
            // Probe the settled board, including both ends of linked trains.
            // Keep the current zoom if there is a safe, visible target.
            hintPending=false;
            var area=hud.PlayArea();
            Piece fallback=null;
            foreach(var p in Board.Pieces)
            {
                bool reverse=Board.Rewind?.NeedsRewind==true && p==Board.Rewind.Engine && !Board.Hidden(p.Track);
                if(p.Gone || p.Follower || (!reverse && !Board.SafeMove(p))) continue;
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
            if(SuggestedTrain!=null) sound?.Feel(Haptic.Light);
        }

        public void Tap(Vector2 screen)
        {
            if(State!=Mode.Ready && State!=Mode.Running) return;
            if(hud.ThemeHit(screen))
            {
                NightMode=!NightMode;
                sound?.Feel(Haptic.Light);
                hud.SetNight(NightMode);
                field.SetHeadlights(NightMode);
                hud.Fit();
                sound?.Play(Cue.Button);
                if(Application.IsPlaying(gameObject))
                {
                    PlayerPrefs.SetInt(NightKey,NightMode ? 1 : 0);
                    PlayerPrefs.Save();
                }
                return;
            }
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
            var target=PickTarget(screen,out bool gear,out bool pad);
            if(gear) Pause();
            else if(pad && target!=null && target.HasReel && !Board.Rewind.Crossing.Gone)
            {
                if(Busy || Board.Hidden(target.Track) || !Board.Rewind.NeedsRewind || Lives==0 || remaining<=0) return;
                ClearSuggestion();
                sound?.Play(Cue.Button);
                Board.Rewind.Begin();
                sound?.Feel(Haptic.Light);
                State=Mode.Running;
            }
            else if(target!=null) Launch(target,pad);
        }

        // Resolve a tap without changing state, so editor checks can also
        // sample the edges and overlaps of every target on the current board.
        public Piece PickTarget(Vector2 screen,out bool gear)=>PickTarget(screen,out gear,out _);
        Piece PickTarget(Vector2 screen,out bool gear,out bool padHit)
        {
            padHit=false;
            gear=false;
            if(State==Mode.Intro) return null;
            if(!lens.pixelRect.Contains(screen) || hud.ThemeHit(screen) || hud.HintHit(screen)) return null;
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
            bool direct=false,controller=false;
            float distance=float.PositiveInfinity;
            void Consider(Piece piece,Vector2 target,bool pad)
            {
                var delta=point-target;
                float d=delta.sqrMagnitude;
                bool hit=pad ? Mathf.Abs(delta.x)<=(piece.HasReel ? 99 : 48) && Mathf.Abs(delta.y)<=(piece.HasReel ? 65 : 28)
                             : d<=71*71*piece.Track.Gauge*piece.Track.Gauge;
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
                controller=pad;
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
                if(item.Departing || !item.HasController) continue;
                var pad=Playfield.PadCentre(item);
                if(!field.CoveredAt(item.Track,pad)) Consider(item,pad,true);
            }
            padHit=controller;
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
        public void Launch(Piece train)=>Launch(train,false);

        void Launch(Piece train,bool pad)
        {
            if(train.Gone || remaining<=0 || Lives<=0 || State!=Mode.Ready && State!=Mode.Running) return;
            if(train.Follower) train=train.Partner;
            if(train.Automatic)
            {
                if(!Busy) field.PointToPedal(train.Circuit);
                return;
            }
            if(train.Circuit!=null && train.Circuit.Powered && !train.Circuit.Receiver.Gone) return;
            if(Board.Ferry?.Carrier==train && Board.Ferry.Docked) return;
            if(train.HasReel && Board.Rewind.Moving) return;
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
                    sound?.Feel(Haptic.Light);
                    field.Pulse(Board.Held(train)?train:train.Partner);
                }
                return;
            }
            sound?.Play(Cue.Click,train.Paint);
            sound?.Feel(train.Partner!=null || train.Track.Gauge>1 ? Haptic.Medium :
                        pad ? Haptic.Light : Haptic.Soft);
            waiting.Add(train);
            State=Mode.Running;
            Dispatch();
        }

        bool CanStart(Piece train,Move plan)
        {
            // A tap after the key train exits can wait for the shackle to clear.
            if(field.Unlocking(train.Track) || (train.Passage!=null && field.Unlocking(train.Passage.Destination))) return false;
            // Queue the second tap until both catches have seated or a recoil has ended.
            if(!train.Automatic && (Board.Ferry!=null || Board.Passage!=null) && active.Count>0) return false;
            if(Board.Rewind!=null && (Board.Rewind.Moving || active.Count>0)) return false;
            // Queue taps that would change a cable underneath an in-flight move.
            if(Board.Hook!=null)
                foreach(var m in active)
                    if(Board.Hook.Interacts(train,m.Train)) return false;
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
                        LoseLife(train,Haptic.Heavy);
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
                if(train.Automatic) sound?.Feel(Haptic.Light);
                // Leave time for the player to follow the light before the red engine exits.
                float pace=train.Circuit==null ? 1 : train.Automatic ? (train.Passage==null ? 1.6f : 1) : 2.35f;
                active.Add(new Motion(train,plan,Board.Ferry?.Carrier==train,pace:pace));
                // Step iterates backwards. Pose the follower before drawing
                // the single cable from the two current rear sockets.
                if(mate!=null)
                {
                    float travel=plan.Clear ? mate.Run : mate.Run*(plan.Distance/train.Run);
                    active.Add(new Motion(mate,new Move(travel,barrier:plan.Barrier)));
                }
            }
        }

        void LoseLife(Piece train,Haptic feedback=Haptic.Life)
        {
            // Launch routes both ends of a linked pair through the same leader.
            // Keep the collision feedback on retries, but charge only once per attempt.
            if(Lives==0) return;
            if(!penalizedTrains.Add(train))
            {
                // A normal recoil already gave its light tap at contact.
                if(feedback!=Haptic.Life) sound?.Feel(Haptic.Light);
                return;
            }
            sound?.Feel(feedback);
            Lives--;
            if(Lives>0) sound?.Play(Cue.Heart);
            lifeFlash=LifeFlashDuration;
        }

        void Result(bool won)
        {
            ClearSuggestion();
            State=won ? Mode.Won : Mode.Lost;
            sound?.Play(won ? Cue.Win : Cue.Lose);
            sound?.Feel(won ? Haptic.Win : Haptic.Fail);
            if(sound!=null) StartPanel(won);
        }

        public void Step(float dt)
        {
            sound?.Tick(dt);
            if(State==Mode.Paused || State==Mode.Intro) panelTime+=dt*AnimationSpeed;
            else
            {
                // Include the last motion frame, then reuse the stationary light mesh.
                bool moving=NightMode && Busy;
                StepBoard(dt);
                if(NightMode && (moving || Busy)) field.UpdateHeadlights();
            }
            if(sound!=null) DrawUI(dt);
            sound?.FlushHaptics(dt);
        }

        void StepBoard(float dt)
        {
            float animationDt=dt*AnimationSpeed;
            field.TickSparks(animationDt);
            field.TickMarks(animationDt,lens);
            // Input, sound playback and the level timer keep their real-time cadence.
            hud.Tick(animationDt);
            if(State==Mode.Ready) hintTime+=animationDt;
            if(SuggestedTrain!=null && (hintRemaining-=dt)<=0) ClearSuggestion();
            if(sound!=null && (State==Mode.Won || State==Mode.Lost)) AnimatePanel(animationDt);
            if(State==Mode.Ready || State==Mode.Running) field.UpdateFeedback(animationDt);
            if(Board.Rewind!=null && (State==Mode.Ready || State==Mode.Running))
                field.TickRewind(animationDt,lens,active.Count==0);
            if(Board.Pedal!=null && State==Mode.Ready) field.TickPedal(animationDt);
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
                if(barrier!=null && !motion.HitObstacle && field.Unlocking(barrier) &&
                    motion.Elapsed+animationDt>=motion.Tow.TravelTime) continue;
                if(barrier!=null && !motion.HitObstacle && !Board.BarrierClosed(barrier) && !field.Unlocking(barrier))
                {
                    float distance=motion.Tow.Distance;
                    var train=motion.Train;
                    var next=Board.Probe(train);
                    train.Departing=next.Clear;
                    motion=active[i]=new Motion(train,next);
                    motion.Elapsed=motion.Tow.TimeAtDistance(distance);
                }
                motion.Elapsed+=animationDt;
                Animate(motion);
                if(motion.Elapsed<motion.EndTime) continue;
                Finish(motion);
                active.RemoveAt(i);
            }
            if(Board.Pedal!=null) field.TickPedal(animationDt);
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
            if(!plan.Clear && !motion.HitObstacle && motion.Elapsed>=tow.TravelTime)
            {
                motion.HitObstacle=true;
                if(!moving.Follower && plan.Barrier!=null)
                {
                    field.HitBarrier(moving,plan.Barrier,lens,motion.PedalReturn);
                    if(!motion.PedalReturn)
                        LoseLife(moving,plan.Barrier.Lock!=0 ? Haptic.LockHit : Haptic.Heavy);
                }
                else if(!moving.Follower)
                {
                    // The heart is charged later, when the train finishes recoiling.
                    sound?.Feel(penalizedTrains.Contains(moving) ? Haptic.Light :
                                impact!=null ? Haptic.Medium : Haptic.Heavy);
                }
            }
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
                    if(!motion.PedalReturn) field.Tint(moving,kick*.4f);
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
            if(moving.Passage!=null)
            {
                field.Traverse(moving.Passage,tow,motion.Elapsed,after,runOut,lift);
                if(impact!=null && after>0 && after<=CableImpact.PressTime+CableImpact.Hold)
                    field.MarkBlock(moving,plan,impact,after,lens);
                return;
            }
            var position=plan.Clear ? field.EnterTunnel(moving,tow.Distance,runOut)
                                    : moving.Position(tow.Distance);
            v.Chassis.position=v.Home+Playfield.At(position)-Playfield.At(moving.Home)+Vector3.up*lift;
            // Absolute travel reverses the crank on recoil and freezes on pause.
            field.Drive(moving,tow,motion.Elapsed,runOut);
            if(moving.Circuit?.Driver==moving && (plan.Clear || motion.PedalReturn) && moving.Circuit.Advance(tow))
                waiting.Add(moving.Circuit.Receiver);
            if(moving.HasReel && Board.Rewind.Parked) field.PayOut(tow.Distance);
            if(Board.Hook?.Carrier==moving && plan.Clear)
                field.MoveHook(motion.Elapsed,tow.Distance+runOut,lens);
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
                if(moving.Automatic && moving.Circuit.Driver.Gone && Board.Empty(moving.Circuit.Driver.Track))
                    field.StartRoll(moving.Circuit.Driver.Track);
                if(Board.Empty(moving.Track)) field.StartRoll(moving.Track);
                else if(moving.Passage!=null && Board.Empty(moving.Passage.Destination))
                    field.StartRoll(moving.Passage.Destination);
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
                LoseLife(moving);
                field.Tint(plan.Obstacle,0);
            }
        }
    }
}
