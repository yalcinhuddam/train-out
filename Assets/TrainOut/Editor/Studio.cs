using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace TrainOut.EditorTools
{
    public static class Studio
    {
        public const string PathToScene="Assets/TrainOut/Scenes/TrainOut.unity";

        [MenuItem("Train Out/Zoom/Reset (1x)")] static void ZoomReset()=>Zoom(1);
        [MenuItem("Train Out/Zoom/1.5x")] static void ZoomNear()=>Zoom(1.5f);
        [MenuItem("Train Out/Zoom/2x")] static void ZoomDouble()=>Zoom(2);
        [MenuItem("Train Out/Zoom/3.5x")] static void ZoomMax()=>Zoom(3.5f);

        static void Zoom(float scale)
        {
            var game=UnityEngine.Object.FindAnyObjectByType<TrainGame>();
            if(!game) return;
            game.PreviewZoom(scale);
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }

        // Sample authored poses at the same animation times across playback speeds.
        static void StepAnimation(TrainGame game,float seconds)=>game.Step(seconds/TrainGame.AnimationSpeed);
        [InitializeOnLoadMethod]
        static void StartHere()
        {
            if(Application.isBatchMode || SessionState.GetBool("TrainOut.Started",false)) return;
            SessionState.SetBool("TrainOut.Started",true);
            EditorApplication.delayCall+=()=>
            {
                Scene scene=SceneManager.GetActiveScene();
                if(!EditorApplication.isPlayingOrWillChangePlaymode && !scene.isDirty && scene.path=="" &&
                   scene.rootCount<=2 && SceneManager.sceneCount==1 && File.Exists(PathToScene))
                    EditorSceneManager.OpenScene(PathToScene);
            };
        }
        public static void Setup()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var obj=new GameObject("Main Camera");
            obj.tag="MainCamera";
            obj.AddComponent<Camera>();
            var game=obj.AddComponent<TrainGame>();
            game.models=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/TrainOut/Art/Toys.bytes");
            game.finish=Shader.Find("TrainOut/Satin");
            game.contact=Shader.Find("TrainOut/Contact");
            game.Load(0);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),PathToScene);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(PathToScene,true)};
            PlayerSettings.productName="Train Out";
            PlayerSettings.companyName="Train Out";
            PlayerSettings.defaultScreenWidth=690;
            PlayerSettings.defaultScreenHeight=800;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
            AssetDatabase.SaveAssets();
            Check();
        }
        public static void IcePreview()
        {
            Directory.CreateDirectory("Validation");
            EditorSceneManager.OpenScene(PathToScene);
            var game=UnityEngine.Object.FindAnyObjectByType<TrainGame>();
            var cam=game.GetComponent<Camera>();
            game.Load(Layouts.IndexOf(6));
            Photo(cam,"Level"+(Layouts.IndexOf(6)+1));
            var target=game.Board.Pieces[5];
            var displayed=UnityEngine.Object.FindObjectsByType<MeshRenderer>();
            var props=new MaterialPropertyBlock();
            MeshRenderer counter=null;
            foreach(var renderer in displayed)
            {
                if(renderer.name!="Frosted ice") continue;
                renderer.GetPropertyBlock(props);
                if(props.GetFloat("_Count")==5) counter=renderer;
            }
            if(!counter || !counter.sharedMaterial.shader.isSupported || !counter.sharedMaterial.mainTexture ||
               !counter.sharedMaterial.GetTexture("_Digits"))
                throw new InvalidOperationException("Missing ice artwork or shader");
            var face=counter.transform;
            var rest=face.localPosition;
            game.Launch(target);
            StepAnimation(game,.04f);
            var first=face.localPosition;
            game.Pause(); game.Step(1); game.Pause();
            if(first.x<=rest.x || face.localPosition!=first) throw new InvalidOperationException("Ice shake or pause");
            StepAnimation(game,.07f);
            if(face.localPosition.x>=rest.x) throw new InvalidOperationException("Ice shake reversal");
            StepAnimation(game,.30f);
            if(face.localPosition!=rest || face.localRotation!=Quaternion.identity || game.Busy ||
                game.Lives!=3 || game.Board.Frozen(target)!=5 || game.PositionOf(target)!=target.Home)
                throw new InvalidOperationException("Ice shake changed puzzle or did not settle");
            void Detail(string suffix)
            {
                Photo(cam,"Ice"+suffix,720,620,target.Home);
            }
            foreach(int i in new[]{1,3,0,2,4})
            {
                game.Launch(game.Board.Pieces[i]);
                // Ice breaks at the exit, while the empty rail is still rolling.
                for(int step=0;step<360 && !game.Board.Pieces[i].Gone;step++) game.Step(1/120f);
                if(!game.Board.Pieces[i].Gone || game.Lives!=3) throw new InvalidOperationException("Ice sequence");
                int remaining=game.Board.Frozen(target);
                counter.GetPropertyBlock(props);
                if(counter.gameObject.activeInHierarchy!=(remaining>0) ||
                   remaining>0 && props.GetFloat("_Count")!=remaining)
                    throw new InvalidOperationException("Ice counter differs from puzzle");
                if(remaining==0)
                {
                    if(!GameObject.Find("Crystal")) throw new InvalidOperationException("Missing ice pieces");
                    game.Step(.115f);
                    Detail("Break");
                }
                game.Step(.4f);
                if(remaining<=3) Detail(remaining.ToString());
            }
            if(GameObject.Find("Crystal")) throw new InvalidOperationException("Ice pieces not cleared");
            game.Launch(target);
            for(int step=0;step<360 && game.Busy;step++) game.Step(1/120f);
            if(!game.Board.Won || game.Lives!=3) throw new InvalidOperationException("Thawed train");
            Debug.Log("Validation passed • ice shell, countdown, breakup, cleanup and train exit");
            game.Load(Layouts.IndexOf(26));
            Photo(cam,"Level"+(Layouts.IndexOf(26)+1));
            game.Load(Layouts.IndexOf(32));
            Photo(cam,"Level"+(Layouts.IndexOf(32)+1));
            game.Load(0);
        }

        public static void CheckRock(TrainGame game)
        {
            game.Load(Layouts.IndexOf(10));
            var test=game.Board.Pieces.Find(p=>p.Track.Gate==4);
            var move=game.Board.Probe(test);
            if(move.Barrier!=test.Track || move.Distance<=0) throw new InvalidOperationException("Missing rock contact");
            game.Launch(test);
            float peak=0;
            for(int frame=0;frame<480 && game.Busy;frame++)
            {
                game.Step(1/120f);
                peak=Mathf.Max(peak,Vector2.Distance(test.Home,game.PositionOf(test)));
            }
            if(game.Busy || test.Gone || game.Lives!=2 || game.Board.Cleared!=0 ||
                Mathf.Abs(peak-move.Distance)>.1f || game.PositionOf(test)!=test.Home)
                throw new InvalidOperationException("Rock collision, single life cost and recoil");
            CheckBarrierRetry(game,test);
            game.Load(Layouts.IndexOf(10));
            var pieces=game.Board.Pieces;
            var red=pieces.Find(p=>p.Track.Gate==4);
            var stone=GameObject.Find("Boulder").GetComponent<MeshRenderer>();
            var counter=stone.transform.parent.Find("Countdown").GetComponentInChildren<MeshFilter>();
            void Clear(Piece p)
            {
                game.Launch(p);
                // Observe the burst on the frame the fourth train leaves.
                for(int frame=0;frame<480 && !p.Gone;frame++) game.Step(1/120f);
                if(!p.Gone || game.Lives!=3) throw new InvalidOperationException("Rock gate exit");
            }
            for(int i=0;i<4;i++)
            {
                if(!stone.gameObject.activeInHierarchy || !stone.sharedMaterial.shader.isSupported ||
                    stone.sharedMaterial.GetFloat("_Damage")!=i || counter.sharedMesh.name!="Digit"+(4-i))
                    throw new InvalidOperationException("Wrong rock stage "+i);
                if(game.Board.Probe(red).Barrier!=red.Track) throw new InvalidOperationException("Premature gate opening");
                Clear(pieces[i]);
            }
            var fragment=GameObject.Find("Rock fragment");
            if(stone.gameObject.activeInHierarchy || !fragment || !GameObject.Find("Dust puff"))
                throw new InvalidOperationException("Missing rock burst");
            var position=fragment.transform.position;
            game.Pause(); game.Step(1); game.Pause();
            if(!fragment || fragment.transform.position!=position)
                throw new InvalidOperationException("Rock burst continued during pause");
            game.Launch(red);
            game.Step(.12f);
            if(!game.Busy || fragment.transform.position==position)
                throw new InvalidOperationException("Train or debris stalled");
            for(int frame=0;frame<480 && game.Busy;frame++) game.Step(1/120f);
            game.Step(.6f);
            if(!game.Board.Won || game.Lives!=3 || GameObject.Find("Rock fragment") || GameObject.Find("Dust puff"))
                throw new InvalidOperationException("Rock gate completion or cleanup");
            Debug.Log("Validation passed • rock countdown, pause, breakup, immediate exit and cleanup");
        }

        public static void CheckGarage(TrainGame game)
        {
            game.Load(Layouts.IndexOf(15));
            var pieces=game.Board.Pieces;
            var door=GameObject.Find("Garage door");
            var digit=door.transform.Find("Garage countdown/Digit3").GetComponent<MeshFilter>();
            var handle=GameObject.Find("Pull handle").transform;
            float start=handle.position.y;
            foreach(int i in new[]{1,0,2})
            {
                int count=3-game.Board.Cleared;
                if(digit.sharedMesh.name!="Digit"+count || !game.Board.Hidden(pieces[4].Track))
                    throw new InvalidOperationException("Garage count "+count);
                game.Launch(pieces[i]);
                for(int n=0;n<600 && game.MovingCount>0;n++) game.Step(1/120f);
                if(!pieces[i].Gone) throw new InvalidOperationException("Garage trigger");
            }
            game.Step(.44f);
            if(!game.Busy || handle.position.y<=start || !handle.gameObject.activeInHierarchy)
                throw new InvalidOperationException("Garage door did not lift");
            game.Launch(pieces[4]);
            if(game.MovingCount!=0) throw new InvalidOperationException("Launch through garage door");
            var midway=handle.position;
            game.Pause(); game.Step(1); game.Pause();
            if(handle.position!=midway || !door.activeSelf)
                throw new InvalidOperationException("Garage moved during pause");
            game.Launch(pieces[3]);
            if(game.MovingCount!=1) throw new InvalidOperationException("Garage blocked unrelated train");
            for(int n=0;n<600 && game.Busy;n++) game.Step(1/120f);
            if(door.activeSelf || game.Board.Hidden(pieces[4].Track) || game.Busy || game.Lives!=3)
                throw new InvalidOperationException("Garage did not clear");
            Debug.Log("Validation passed • garage countdown, reveal, pause and independent input");
        }

        public static void CheckLayers(TrainGame game)
        {
            game.LoadFixture(Layouts.IndexOf(50),Layouts.Original(Layouts.IndexOf(50)));
            var board=game.Board;
            var panel=board.Shutters.Find(s=>s.Top!=null);
            var deck=GameObject.Find("Blue layer deck");
            var tray=GameObject.Find("Mint layer tray");
            var lower=GameObject.Find("Lower puzzle").transform;
            var lid=deck.GetComponent<MeshRenderer>().sharedMaterial;
            var buried=board.Pieces.Find(p=>p.Track.Cover==panel);
            game.Launch(buried);
            if(game.Busy || !board.Hidden(buried.Track) || lid.GetFloat("_Slide")!=0)
                throw new InvalidOperationException("Hidden lower layer");
            foreach(int i in new[]{2,5,1,4,0,3})
            {
                if(!panel.Closed(board.Cleared) || !deck.activeSelf)
                    throw new InvalidOperationException("Premature layer reveal");
                game.Launch(board.Pieces[i]);
                for(int n=0;n<600 && game.MovingCount>0;n++) game.Step(1/120f);
                if(!board.Pieces[i].Gone) throw new InvalidOperationException("Layer exit "+i);
            }
            StepAnimation(game,.46f);
            float slide=lid.GetFloat("_Slide");
            if(!game.Busy || Mathf.Abs(slide-.5f)>.01f || lower.localPosition.y>=0)
                throw new InvalidOperationException("Layer did not split at the centre");
            var next=board.Pieces.Find(p=>!p.Gone && board.Probe(p).Clear);
            game.Launch(next);
            if(game.MovingCount!=0) throw new InvalidOperationException("Launch through moving deck");
            game.Pause(); game.Step(1); game.Pause();
            if(slide!=lid.GetFloat("_Slide")) throw new InvalidOperationException("Layer moved during pause");
            StepAnimation(game,.5f);
            if(game.Busy || deck.activeSelf || !tray.activeSelf || lower.localPosition!=Vector3.zero)
                throw new InvalidOperationException("Layer did not settle");
            game.Launch(next);
            if(game.MovingCount!=1 || game.Lives!=3) throw new InvalidOperationException("Lower puzzle blocked");
            Debug.Log("Validation passed • layer visibility, split, pause and input");
        }

        static void CheckBarrierRetry(TrainGame game,Piece train)
        {
            game.Launch(train);
            if(!game.Busy) throw new InvalidOperationException("Barrier retry must animate");
            for(int n=0;n<480 && game.Busy;n++) game.Step(1/120f);
            if(game.Busy || train.Gone || game.PositionOf(train)!=train.Home || game.Lives!=2)
                throw new InvalidOperationException("Barrier retry must recoil without a second penalty");
        }

        public static void CheckKeys(TrainGame game)
        {
            game.Load(Layouts.IndexOf(20));
            var blue=game.Board.Pieces[0];
            var move=game.Board.Probe(blue);
            if(move.Barrier!=blue.Track || move.Distance<=0) throw new InvalidOperationException("Missing lock contact");
            game.Launch(blue);
            StepAnimation(game,CableTow.TravelSeconds(move.Distance)-.005f);
            if(game.Lives!=3 || game.MovingCount!=1) throw new InvalidOperationException("Early lock impact");
            StepAnimation(game,.015f);
            if(game.Lives!=2 || Vector2.Distance(game.PositionOf(blue),blue.Position(move.Distance))>.1f)
                throw new InvalidOperationException("Lock impact");
            for(int n=0;n<480 && game.Busy;n++) game.Step(1/120f);
            if(game.Busy || game.Lives!=2 || blue.Gone || game.PositionOf(blue)!=blue.Home ||
                !game.Board.NeedsKey(blue.Track)) throw new InvalidOperationException("Lock recoil or premature unlock");
            CheckBarrierRetry(game,blue);

            game.Load(Layouts.IndexOf(20));
            var pieces=game.Board.Pieces;
            var tip=GameObject.Find("Key 1").transform;
            var padlock=GameObject.Find("Padlock 1").transform;
            var hook=padlock.Find("Lock body/Shackle");
            var start=tip.position;
            game.Launch(pieces[2]);
            for(int n=0;n<240 && tip.position==start;n++) game.Step(1/120f);
            var airborne=tip.position;
            game.Pause(); game.Step(1); game.Pause();
            if(airborne==start || tip.position!=airborne) throw new InvalidOperationException("Key flight or pause");
            bool queued=false,inserted=false,turned=false,opened=false;
            Quaternion entry=Quaternion.identity;
            for(int n=0;n<600 && game.Busy;n++)
            {
                game.Step(1/120f);
                if(!padlock.gameObject.activeInHierarchy) continue;
                if(pieces[2].Gone && !queued)
                {
                    game.Launch(pieces[0]);
                    queued=true;
                }
                if(queued && game.MovingCount>0) throw new InvalidOperationException("Train crossed locked exit");
                var pivot=padlock.InverseTransformPoint(tip.position);
                if(pivot.y<.20f && Mathf.Abs(pivot.x)+Mathf.Abs(pivot.z)<.01f)
                {
                    if(!inserted) entry=tip.rotation;
                    inserted=true;
                    if(Quaternion.Angle(entry,tip.rotation)>80) turned=true;
                }
                if(turned && hook.localPosition.z>.61f) opened=true;
            }
            if(!opened || tip.gameObject.activeSelf || padlock.gameObject.activeSelf || !pieces[0].Gone || game.Lives!=3)
                throw new InvalidOperationException("Key insertion, turn, release or queued exit");

            game.Load(Layouts.IndexOf(21));
            pieces=game.Board.Pieces;
            game.Launch(pieces[2]); game.Launch(pieces[3]);
            if(game.MovingCount!=2) throw new InvalidOperationException("Concurrent key trains");
            for(int n=0;n<600 && game.Busy;n++) game.Step(1/120f);
            if(game.Busy || game.Lives!=3 || GameObject.Find("Padlock 1") || GameObject.Find("Padlock 2"))
                throw new InvalidOperationException("Two simultaneous key flights");
            Debug.Log("Validation passed • timed key insertion, pause, release, queue and two colours");
        }

        public static void CheckImpactMarks(TrainGame game)
        {
            var cam=game.GetComponent<Camera>();
            foreach(var sample in new[]{(level:3,index:0,count:1),(level:47,index:12,count:2),(level:60,index:3,count:2)})
            {
                int slot=Layouts.IndexOf(sample.level);
                game.LoadFixture(slot,Layouts.Original(slot));
                var train=game.Board.Pieces[sample.index];
                var move=game.Board.Probe(train);
                if(move.WireIndex<0) throw new InvalidOperationException("Expected a cable obstruction");
                var root=GameObject.Find("Train Out • "+(slot+1)).transform;
                var centre=cam.pixelRect.center;
                if(sample.level>3) game.Navigate(cam.WorldToScreenPoint(Playfield.At(move.WirePoint)),centre,2);
                game.Launch(train);
                StepAnimation(game,CableTow.TravelSeconds(move.Distance)-.005f);
                if(root.Find("Impact cross")) throw new InvalidOperationException("Early impact marker");
                for(int n=0;n<20;n++) StepAnimation(game,.008f);
                var markers=Array.FindAll(root.GetComponentsInChildren<MeshRenderer>(),
                    r=>r.enabled && r.name=="Impact cross");
                if(markers.Length!=sample.count) throw new InvalidOperationException("Impact marks on "+sample.level);
                var before=markers[0].transform.localScale;
                game.Pause();game.Step(1);game.Pause();
                if(!markers[0].enabled || markers[0].transform.localScale!=before)
                    throw new InvalidOperationException("Impact animation during pause");
                StepAnimation(game,.37f);
                if(Array.Exists(markers,r=>r.enabled) || game.Lives!=2)
                    throw new InvalidOperationException("Impact did not clear or charged twice");
            }
            Debug.Log("Validation passed • cable hit, two-cord snags, zoom, pause and marker cleanup");
        }

        public static void Check()
        {
            EditorSceneManager.OpenScene(PathToScene);
            CheckLoadedScene();
        }

        public static void CheckLoadedScene()
        {
            Directory.CreateDirectory("Validation");
            var game=UnityEngine.Object.FindAnyObjectByType<TrainGame>();
            var cam=game.GetComponent<Camera>();
            QualitySettings.antiAliasing=4;
            game.Load(0);
            Photo(cam,"Main");
            Compare.Make();
            Photo(cam,"Portrait",780,1688);
            var portrait=RenderTexture.GetTemporary(780,1688,24);
            cam.targetTexture=portrait;
            cam.aspect=780f/1688;
            game.Fit();
            Tap(game.Board.Pieces[1]);
            Finish();
            Require(game.Board.Pieces[1].Gone && game.Lives==3,"portrait tap");
            // In the full phone view a layout 39 controller is only about
            // 12 x 7 pixels. Probe empty space and both sides of overlaps.
            game.LoadFixture(Layouts.IndexOf(39),Layouts.Original(Layouts.IndexOf(39)));
            var targets=new List<(Piece piece,Vector2 screen)>();
            foreach(var p in game.Board.Pieces)
            {
                if(game.Board.Hidden(p.Track)) continue;
                targets.Add((p,cam.WorldToScreenPoint(Playfield.At(p.Home))));
                if(p.Partner==null)
                    targets.Add((p,cam.WorldToScreenPoint(Playfield.At(Playfield.PadCentre(p)))));
            }
            int overlaps=0,isolated=0;
            foreach(var target in targets)
            {
                foreach(var dir in new[]{Vector2.up,Vector2.down,Vector2.left,Vector2.right})
                {
                    var sample=target.screen+dir*32;
                    if(!cam.pixelRect.Contains(sample)) continue;
                    var nearest=target;
                    float distance=32;
                    foreach(var other in targets)
                    {
                        float d=Vector2.Distance(other.screen,sample);
                        if(d<distance) { nearest=other; distance=d; }
                    }
                    if(nearest.piece!=target.piece) overlaps++;
                    else isolated++;
                    Require(game.PickTarget(sample,out _)==nearest.piece,"nearest phone target at "+sample);
                }
            }
            Require(overlaps>0 && isolated>0,"phone target coverage");
            game.Tap(new Vector2(390,40));
            Require(game.State==TrainGame.Mode.Ready && !game.Busy,"empty space stays inert");
            cam.targetTexture=null;
            RenderTexture.ReleaseTemporary(portrait);
            game.Load(0);
            var surface=RenderTexture.GetTemporary(1164,1351,24);
            cam.targetTexture=surface;
            cam.aspect=1164f/1351;
            game.Fit();
            void Require(bool pass,string rule)
            {
                if(!pass) throw new InvalidOperationException("Validation failed • "+rule);
            }
            void Tap(Piece piece)
            {
                game.Tap(cam.WorldToScreenPoint(Playfield.At(piece.Home)));
                Require(game.Busy,"tap starts movement at "+piece.Home+" in "+cam.pixelRect+" mode "+game.State);
            }
            void Finish()
            {
                for(int n=0;n<1200/TrainGame.AnimationSpeed && game.Busy;n++) game.Step(1/120f);
                Require(game.MovingCount==0,"move completes");
                // Long winding runs can use the whole travel budget. Allow
                // the final coil and arch to finish on their own clock.
                for(int n=0;n<120/TrainGame.AnimationSpeed && game.Busy;n++) game.Step(1/120f);
                Require(!game.Busy,"exit effects complete");
            }
            game.Tap(game.PauseButton);
            Require(game.State==TrainGame.Mode.Paused,"pause via HUD");
            game.Pause();
            // No frame or animation wait between taps, as on a multi-touch screen.
            var pair=game.Board.Pieces;
            Tap(pair[0]); Tap(pair[1]); Tap(pair[0]);
            Require(game.MovingCount==2,"independent taps and duplicate suppression");
            game.Pause(); game.Step(1);
            Require(game.PositionOf(pair[0])==pair[0].Home && game.PositionOf(pair[1])==pair[1].Home,"pause both");
            game.Pause(); game.Step(.1f);
            Require(game.PositionOf(pair[0])!=pair[0].Home && game.PositionOf(pair[1])!=pair[1].Home,"both trains move");
            Finish();
            Require(game.State==TrainGame.Mode.Won && game.Lives==3,"parallel exits");

            // The first controller sits behind the bricks. Its cable must
            // turn around the outside and enter between the two rails.
            game.Load(0);
            var blue=game.Board.Pieces[0];
            Tap(blue);
            var lead=GameObject.Find("1 Sky").transform.Find("Lead/Flex").GetComponent<MeshFilter>();
            var mouth=cam.WorldToScreenPoint(Playfield.At(blue.Track.Exit+Vector2.up*8));
            var blueBody=GameObject.Find("1 Sky").transform.Find("Carriage/Engine");
            var bluePad=GameObject.Find("1 Sky").transform.Find("Controller lead/Gamepad");
            var driveBlock=new MaterialPropertyBlock();
            var engine=blueBody.GetComponent<MeshRenderer>();
            var channels=new List<Vector3>();
            blueBody.GetComponent<MeshFilter>().sharedMesh.GetUVs(1,channels);
            foreach(int surfaceId in new[]{1,8,9,10,11,12})
                Require(channels.Exists(v=>v.x==surfaceId && v.z<0),"suspended surface "+surfaceId);
            Require(channels.Exists(v=>v.x==1 && v.z==0),"fixed chassis");
            for(int part=1;part<=5;part++)
                Require(channels.Exists(v=>v.z==part),"missing drive part "+part);
            // A full revolution must close, including the two dead centres.
            float rest=Mathf.Sqrt(ToyKit.RodLength*ToyKit.RodLength-ToyKit.BoreRise*ToyKit.BoreRise);
            for(int i=0;i<=120;i++)
            {
                ToyKit.DrivePose(200*Mathf.PI*ToyKit.WheelRadius*i/120,out var wheel,out var rod);
                var end=new Vector2(wheel.z+rod.x*rest-rod.y*ToyKit.BoreRise,
                                    wheel.w+rod.y*rest+rod.x*ToyKit.BoreRise);
                Require(Vector2.Distance(end,new Vector2(rest+rod.z,ToyKit.BoreRise))<.00001f,"rigid rod meets piston");
                Require(Mathf.Abs(rod.x*rod.x+rod.y*rod.y-1)<.00001f,"constant rod length");
                if(i==120) Require(Mathf.Abs(rod.z)+Mathf.Abs(wheel.y)<.00001f,"wheel cycle closes");
            }
            Vector3 Ring(MeshFilter cable,bool first,int inset=0)
            {
                var vertices=cable.sharedMesh.vertices;
                var sum=Vector3.zero;
                int start=first ? inset*Lead.Sides : vertices.Length-(inset+1)*Lead.Sides;
                for(int i=0;i<Lead.Sides;i++) sum+=vertices[start+i];
                return cable.transform.TransformPoint(sum/Lead.Sides);
            }
            void CheckJack(MeshFilter cable,Transform controller)
            {
                Require(Vector3.Distance(Ring(cable,false),controller.TransformPoint(0,.01f,.30f))<.001f,
                    "lead meets controller sleeve");
            }
            var padSurface=bluePad.GetComponent<MeshRenderer>();
            float peakPress=0,minRoll=0,maxRoll=0;
            float time=CableTow.TravelSeconds(blue.Run)-.04f;
            for(int i=0;i<24;i++)
            {
                Require(Vector3.Distance(Ring(lead,true),blueBody.TransformPoint(Playfield.View.RearSocket))<.001f,
                    "lead follows rear of cab");
                CheckJack(lead,bluePad);
                StepAnimation(game,time/24);
                padSurface.GetPropertyBlock(driveBlock);
                peakPress=Mathf.Max(peakPress,driveBlock.GetFloat("_Button"));
                engine.GetPropertyBlock(driveBlock);
                var rock=driveBlock.GetVector("_BodyRock");
                Require(Mathf.Abs(rock.sqrMagnitude-1)<.0001f,"body rotation stays rigid");
                minRoll=Mathf.Min(minRoll,rock.x);
                maxRoll=Mathf.Max(maxRoll,rock.x);
                if(i==5)
                {
                    game.Pause();
                    game.Step(.37f);
                    engine.GetPropertyBlock(driveBlock);
                    Require(driveBlock.GetVector("_BodyRock")==rock,"pause holds body pose");
                    game.Pause();
                }
                ToyKit.DrivePose(Vector2.Distance(blue.Home,game.PositionOf(blue)),out var wheel,out var rod);
                Require(Vector4.Distance(driveBlock.GetVector("_Wheel"),wheel)<.0001f &&
                        Vector4.Distance(driveBlock.GetVector("_Piston"),rod)<.0001f,"wheel and piston follow rail travel");
            }
            padSurface.GetPropertyBlock(driveBlock);
            Require(minRoll<-.02f && maxRoll>.02f,$"cab rocks both ways ({minRoll}, {maxRoll})");
            Require(peakPress>.9f && Mathf.Abs(driveBlock.GetFloat("_Button"))<.001f,"controller press and release");
            lead.GetComponent<MeshRenderer>().GetPropertyBlock(driveBlock);
            float sweep=driveBlock.GetFloat("_Sweep");
            Require(sweep>0 && sweep<1,"highlight travels along taut cable");
            for(int frame=0;frame<36;frame++)
            {
                bool entered=false;
                foreach(var vertex in lead.sharedMesh.vertices)
                {
                    var point=cam.WorldToScreenPoint(lead.transform.TransformPoint(vertex))-mouth;
                    if(Mathf.Abs(point.x)>36 || Mathf.Abs(point.y)>35) continue;
                    Require(point.x>0 && Mathf.Abs(point.y)<9,"cable clear of tunnel walls");
                    entered=true;
                }
                // The first ring stays on the rear of the cab until the
                // socket crosses the entrance. The cable follows it in.
                var socket=blueBody.TransformPoint(Playfield.View.RearSocket);
                if(cam.WorldToScreenPoint(socket).x>mouth.x)
                    Require(Vector3.Distance(Ring(lead,true),socket)<.001f,"rear socket at arch");
                else Require(entered,"cable follows engine into tunnel");
                CheckJack(lead,bluePad);
                game.Step(1/120f);
            }
            for(int n=0;n<240 && !blue.Gone;n++) game.Step(1/120f);
            Require(blue.Gone && game.Busy && game.MovingCount==0,"rail rolls after collection");
            var rollMesh=GameObject.Find("Rolling rail").GetComponent<MeshFilter>().sharedMesh;
            var flat=rollMesh.bounds;
            StepAnimation(game,.22f);
            var curled=rollMesh.bounds;
            Require(curled.size.y>flat.size.y+.3f && curled.max.x<flat.max.x-1 &&
                    Mathf.Abs(curled.min.x-flat.min.x)<.05f,"rail curls from the free end");
            game.Pause(); game.Step(1);
            Require(game.Busy && rollMesh.bounds==curled,"roll pauses");
            game.Pause(); Finish();
            Require(!GameObject.Find("Rolling rail").GetComponent<MeshRenderer>().enabled,
                "coil clears the arch");
            Debug.Log("Validation passed • controller enters first, roll direction, pause and cleanup");

            game.Load(Layouts.IndexOf(6));
            var padTrain=game.Board.Pieces[1];
            var frozen=game.Board.Pieces[0];
            void PadTap(Piece p)=>game.Tap(cam.WorldToScreenPoint(Playfield.At(Playfield.PadCentre(p))));
            PadTap(frozen);
            Require(!game.Busy && game.Lives==3,"controller respects ice");
            PadTap(padTrain);
            Require(game.MovingCount==1,"controller starts engine");
            float travelTime=CableTow.TravelSeconds(padTrain.Run);
            StepAnimation(game,travelTime-.075f);
            var group=GameObject.Find("2 Sun");
            var carriage=group.transform.Find("Carriage");
            var body=carriage.GetComponentInChildren<MeshRenderer>();
            Require(carriage.gameObject.activeSelf && carriage.localScale==Vector3.one &&
                    body.sharedMaterial.IsKeywordEnabled("TRAIN_ENTRY"),"full-size engine at tunnel mouth");
            var approach=carriage.position;
            StepAnimation(game,.095f);
            Require(carriage.gameObject.activeSelf && carriage.localScale==Vector3.one &&
                    carriage.position.z<approach.z,"carriage rolls under the roof");
            var pad=group.transform.Find("Controller lead");
            Require(pad && pad.Find("Gamepad") && Vector3.Distance(pad.position,Playfield.At(padTrain.Outlet,66))<.001f,
                "controller held until taut");
            var padBody=pad.Find("Gamepad");
            Vector2 SocketDirection()=>((Vector2)(cam.WorldToScreenPoint(pad.position)-
                cam.WorldToScreenPoint(padBody.position))).normalized;
            Require(Vector2.Dot(SocketDirection(),Vector2.up)>.999f,"controller stays upright before release");
            StepAnimation(game,.15f);
            Require(carriage.position.z<Playfield.At(padTrain.Track.Exit).z-.7f,
                "train continues past the cable anchor");
            Require(Vector3.Distance(pad.position,Playfield.At(padTrain.Outlet,66))>.1f,"controller reels in");
            // The yellow controller turns from a leftward pull into the
            // downward tunnel. Check its socket against the visible cable.
            var flex=group.transform.Find("Lead/Flex").GetComponent<MeshFilter>();
            var initialPull=SocketDirection();
            for(int i=0;i<24;i++)
            {
                var vertices=flex.sharedMesh.vertices;
                CheckJack(flex,padBody);
                int ring=Lead.Sides;
                var tangent=Vector3.zero;
                for(int j=vertices.Length-ring;j<vertices.Length;j++)
                    tangent+=vertices[j-ring]-vertices[j];
                var pull=(Vector2)(cam.WorldToScreenPoint(pad.position+flex.transform.TransformVector(tangent))-
                    cam.WorldToScreenPoint(pad.position));
                Require(Vector2.Angle(SocketDirection(),pull)<15,"controller socket follows cable");
                StepAnimation(game,1/120f);
            }
            Require(Vector2.Angle(initialPull,SocketDirection())>45,"controller turns through bend");
            var controller=padBody.GetComponent<MeshRenderer>();
            var padVertices=padBody.GetComponent<MeshFilter>().sharedMesh.vertices;
            var block=new MaterialPropertyBlock();
            bool crossing=false,inside=false;
            for(int i=0;i<36 && group.activeSelf;i++)
            {
                Require(pad.localScale==Vector3.one && padBody.localScale==Vector3.one,"controller holds its size");
                if(controller.sharedMaterial.IsKeywordEnabled("TRAIN_ENTRY"))
                {
                    controller.GetPropertyBlock(block);
                    var plane=block.GetVector("_TunnelPlane");
                    float min=float.PositiveInfinity,max=float.NegativeInfinity;
                    foreach(var vertex in padVertices)
                    {
                        var world=padBody.TransformPoint(vertex);
                        float depth=Vector3.Dot(plane,world)+plane.w;
                        min=Mathf.Min(min,depth);
                        max=Mathf.Max(max,depth);
                    }
                    if(min<0 && max>0) crossing=true;
                    if(min>0) inside=true;
                }
                game.Step(1/120f);
            }
            Require(crossing && inside,"full-size controller passes through the tunnel plane");
            Finish();
            Require(padTrain.Gone && !group.activeSelf && !frozen.Gone,"controller collected");
            Debug.Log("Validation passed • controller lock, tap, tunnel entry, tension hold and retrieval");

            game.Load(1);
            var line=game.Board.Pieces;
            Tap(line[2]); Tap(line[1]); Tap(line[1]); Tap(line[0]);
            int peakCount=0;
            for(int n=0;n<600 && game.Busy;n++)
            {
                game.Step(1/120f);
                peakCount=Mathf.Max(peakCount,game.MovingCount);
                if(!game.Board.Empty(line[0].Track))
                    Require(!GameObject.Find("Rolling rail"),"shared track waits for the last train");
                for(int i=1;i<line.Count;i++)
                    if(!line[i].Gone)
                        Require(game.PositionOf(line[i]).x-game.PositionOf(line[i-1]).x>=104.9f,"safe spacing");
            }
            Require(peakCount>=2 && game.State==TrainGame.Mode.Won && game.Lives==3,"follow on shared track");

            game.Load(2);
            var chain=game.Board.Pieces;
            Tap(chain[2]); Tap(chain[1]); Tap(chain[0]); Finish();
            Require(game.State==TrainGame.Mode.Won && game.Lives==3,"wait for a departing cable");
            game.Load(2);
            chain=game.Board.Pieces;
            Tap(chain[0]); Tap(chain[2]); Tap(chain[0]);
            Require(game.MovingCount==2,"independent impact and exit");
            Finish();
            Require(game.Lives==2 && chain[2].Gone && !chain[0].Gone,"one collision charged once");
            game.Load(1);
            Tap(game.Board.Pieces[2]); Tap(game.Board.Pieces[1]);
            game.Load(2);
            Require(!game.Busy && game.Lives==3,"reset clears pending taps");
            Debug.Log("Validation passed • simultaneous taps, spacing, pause, cable queue, independent collision, reset");
            var all=game.Board.Pieces;
            var yellow=all[0];
            Move m=game.Board.Probe(yellow);
            Require(m.Obstacle==all[1] && m.WireIndex>=0,"red cable crosses yellow path");
            Require(game.Board.Probe(all[1]).WireIndex<0 && game.Board.Probe(all[1]).Obstacle==all[2],"same track");
            Tap(yellow);
            StepAnimation(game,CableTow.TravelSeconds(m.Distance));
            Require(Vector2.Distance(game.PositionOf(yellow),yellow.Position(m.Distance))<.01f,"first contact");
            // The end ring can stay pinned while the adjacent loop flips
            // across the controller. Check both during pressure and rebound.
            var redGroup=GameObject.Find("2 "+m.Obstacle.Paint).transform;
            var redLead=redGroup.Find("Lead/Flex").GetComponent<MeshFilter>();
            var redPad=redGroup.Find("Controller lead/Gamepad");
            Vector3 RedBend()=>Ring(redLead,false,12);
            var restingBend=RedBend();
            // Ring 67 is the part of the red lead crossing the yellow rail.
            float CrossingX()=>Ring(redLead,true,67).x;
            float restingX=CrossingX();
            void StepContact(float duration)
            {
                int samples=Mathf.CeilToInt(duration*120);
                for(int i=0;i<samples;i++)
                {
                    StepAnimation(game,duration/samples);
                    CheckJack(redLead,redPad);
                    Require(Vector3.Distance(RedBend(),restingBend)<.05f,"stable red controller bend");
                }
            }
            StepContact(.16f);
            float peak=game.CableDeflection;
            Require(peak>48 && peak<70 && Vector2.Distance(game.PositionOf(yellow),yellow.Position(m.Distance+peak))<3,"coupled pressure");
            Photo(cam,"Blocked");
            game.Pause();
            var before=game.PositionOf(yellow);
            game.Step(10);
            Require(game.PositionOf(yellow)==before && game.Busy && game.CableDeflection==peak,"pause");
            game.Pause();
            StepContact(.175f);
            float overshoot=CrossingX()-restingX;
            Require(game.CableDeflection<peak && game.PositionOf(yellow).x>before.x,"elastic release");
            StepContact(.11f);
            float rebound=restingX-CrossingX();
            Require(overshoot>.10f && rebound>.03f && rebound<overshoot*.65f,"damped red cable rebound");
            StepContact(.065f);
            Finish();
            Require(game.Lives==2 && !yellow.Gone && game.PositionOf(yellow)==yellow.Home && game.CableDeflection==0,"cord blocks and returns");
            Require(Vector3.Distance(RedBend(),restingBend)<.001f,"red bend settles");
            Require(Mathf.Abs(CrossingX()-restingX)<.001f,"red crossing settles");
            game.Tap(cam.WorldToScreenPoint(Playfield.At(Playfield.PadCentre(yellow))));
            Require(game.Busy,"controller retries the blocked train");
            Finish();
            Require(game.Lives==2 && !yellow.Gone && game.PositionOf(yellow)==yellow.Home,"same cable retry is free");
            CheckCableContacts();
            CheckTowing();
            CheckSway();
            CheckProgression();
            foreach(int i in new[]{2,1,0})
            {
                Tap(all[i]); Finish();
                Require(all[i].Gone && game.Lives==2,"unblock and retry "+i);
                if(i==1) Photo(cam,"Cleared");
            }
            game.Load(5);
            var blockedTrains=game.Board.Pieces.FindAll(p=>!game.Board.Locked(p) && !game.Board.Probe(p).Clear);
            Require(blockedTrains.Count>=3,"three distinct blocked trains");
            Tap(blockedTrains[0]); Finish();
            Tap(blockedTrains[1]); Finish();
            game.Pause(); game.Pause();
            Tap(blockedTrains[0]); Finish();
            Require(game.Lives==1 && game.State==TrainGame.Mode.Running,"retry after another train and pause");
            Tap(blockedTrains[2]); Finish();
            Require(game.Lives==0 && game.State==TrainGame.Mode.Lost,"out of lives");
            var hearts=GameObject.Find("Dashboard").GetComponentsInChildren<MeshRenderer>();
            bool Breaking()
            {
                foreach(var heart in hearts)
                {
                    heart.GetPropertyBlock(driveBlock);
                    if(driveBlock.GetFloat("_Break")>0) return true;
                }
                return false;
            }
            StepAnimation(game,.12f);
            Require(Breaking(),"last heart splits after game over");
            StepAnimation(game,.32f);
            Require(!Breaking(),"heart settles");
            game.Load(5);
            Tap(game.Board.Pieces.Find(p=>!game.Board.Locked(p) && !game.Board.Probe(p).Clear)); Finish();
            Require(game.Lives==2,"restart restores first collision penalty");
            game.Load(0);
            Tap(game.Board.Pieces[1]); Finish();
            game.Step(game.TotalSeconds+1);
            Require(game.State==TrainGame.Mode.Lost,"timeout");
            Debug.Log("Validation passed • wire, same rail, recoil, pause, clearing, lives and timeout");
            game.LoadFixture(Layouts.IndexOf(46),Layouts.Original(Layouts.IndexOf(46)));
            var small=game.Board.Pieces.Find(p=>game.Board.Probe(p).Clear);
            Vector2 screen=cam.WorldToScreenPoint(Playfield.At(small.Home));
            game.Navigate(screen,screen,2.5f);
            Require(Vector2.Distance(screen,cam.WorldToScreenPoint(Playfield.At(small.Home)))<1,"zoom anchor");
            game.Navigate(screen,screen+Vector2.right*35,1);
            game.Tap(game.PauseButton);
            Require(game.State==TrainGame.Mode.Paused,"pause after zoom and pan");
            game.Pause();
            Tap(small); Finish();
            Require(small.Gone && game.Lives==3,"zoomed tap");

            game.LoadFixture(Layouts.IndexOf(65),Layouts.Original(Layouts.IndexOf(65)));
            foreach(var train in game.Board.Pieces)
            {
                if(train.Follower) continue;
                Require(train.Partner!=null && train.Partner.Paint==train.Paint,"matching linked engines");
                var wire=train.Wire;
                Require(wire[wire.Length-1]==train.Partner.Wire[0],"shared lead attached at both ends");
                for(int i=1;i<wire.Length;i++)
                    Require(wire[i].y>=wire[i-1].y,"lead stays between paired rails");
            }
            var linked=game.Board.Pieces[0];
            game.Tap(cam.WorldToScreenPoint(Playfield.At(linked.Wire[24])));
            Require(game.MovingCount==2,"tap on shared cable");
            game.Step(.08f);
            game.Pause();
            var still=game.PositionOf(linked.Partner);
            game.Step(1);
            Require(still==game.PositionOf(linked.Partner),"paired pause");
            game.Pause(); Finish();
            Require(linked.Gone && linked.Partner.Gone,"paired exit");
            Tap(game.Board.Pieces[3]); Tap(game.Board.Pieces[4]);
            Require(game.MovingCount==4,"independent pairs can start together");
            Finish();
            Require(game.Board.Cleared==6 && game.Lives==3,"simultaneous paired exits");

            game.LoadFixture(Layouts.IndexOf(66),Layouts.Original(Layouts.IndexOf(66)));
            var blocked=game.Board.Pieces.Find(p=>p.Partner!=null && !game.Board.Probe(p).Clear);
            Require(blocked!=null,"expected blocked pair");
            game.Launch(blocked); game.Launch(blocked.Partner);
            Require(!game.Busy && game.Lives==2 && !blocked.Gone && !blocked.Partner.Gone,"one charge per blocked pair");
            game.Step(.5f);
            game.Launch(blocked.Partner);
            Require(game.Lives==2,"linked partner retry after cooldown is free");
            game.LoadFixture(Layouts.IndexOf(69),Layouts.Original(Layouts.IndexOf(69)));
            var held=game.Board.Pieces.Find(p=>p.Partner!=null && game.Board.NeedsKey(p.Partner.Track));
            Require(held!=null && !game.Board.Probe(held).Clear,"one locked end");
            game.Launch(held);
            Finish();
            Require(!held.Gone && !held.Partner.Gone && game.Lives==2,"paired obstruction");
            Debug.Log("Validation passed • zoom, pan, shared cable, paired exit, pause, obstruction and lock");

            game.Load(12);
            game.Tap(game.HintButton);
            Require(game.SuggestedTrain==null && !game.Busy,"hint locked through level 13");
            game.Load(13);
            game.Tap(game.HintButton);
            var suggestion=game.SuggestedTrain;
            Require(suggestion!=null && game.Board.Probe(suggestion).Clear &&
                game.State==TrainGame.Mode.Ready && !game.Busy && game.Lives==3,"safe free hint on 14");
            Tap(suggestion);
            game.Tap(game.HintButton);
            Require(game.SuggestedTrain==null,"wait for pending moves");
            Finish();
            Require(game.SuggestedTrain!=null && game.SuggestedTrain!=suggestion &&
                game.Board.Probe(game.SuggestedTrain).Clear,"recheck after motion");
            game.Step(3);
            Require(game.SuggestedTrain==null,"hint expires");

            CheckImpactMarks(game);
            CheckRock(game);
            CheckGarage(game);
            CheckKeys(game);
            CheckLayers(game);
            CheckWideEngine(game);
            CheckPortal(game);
            CheckPedal(game);
            CampaignChecks.Verify(game);
            CheckFerry(game);
            CheckHook(game);
            CheckRewind(game);
            for(int l=0;l<Layouts.Count;l++)
            {
                game.Load(l);
                Photo(cam,"Level"+(l+1));
                var b=game.Board;
                var originalAspect=cam.aspect;
                foreach(float aspect in new[]{780f/1688,9f/16,3f/4,originalAspect})
                {
                    cam.aspect=aspect;
                    game.Fit();
                    void InFrame(Vector2 point)
                    {
                        var v=cam.WorldToViewportPoint(Playfield.At(point));
                        Require(v.x>.01f && v.x<.99f && v.y>.01f && v.y<.92f,
                            $"offscreen target in level {l+1} at aspect {aspect}: {point}");
                    }
                    foreach(var piece in b.Pieces)
                    {
                        InFrame(piece.Home);
                        InFrame(piece.Track.Exit);
                        if(piece.HasController) InFrame(Playfield.PadCentre(piece));
                        if(b.Hidden(piece.Track)) continue;
                        Vector2 engineScreen=cam.WorldToScreenPoint(Playfield.At(piece.Home));
                        Require(game.PickTarget(engineScreen,out _)==piece,"engine selection "+(l+1));
                        if(!piece.HasController) continue;
                        Vector2 padScreen=cam.WorldToScreenPoint(Playfield.At(Playfield.PadCentre(piece)));
                        Require(game.PickTarget(padScreen,out _)==piece,"controller selection "+(l+1));
                    }
                }
                var startPosition=cam.transform.position;
                float startSize=cam.orthographicSize;
                foreach(var locked in b.Pieces)
                {
                    if(!b.Locked(locked)) continue;
                    if(b.Hidden(locked.Track))
                    {
                        game.Launch(locked);
                        Require(!game.Busy && game.Lives==3,"hidden train "+(l+1));
                        continue;
                    }
                    game.Tap(cam.WorldToScreenPoint(Playfield.At(locked.Home)));
                    Require(!game.Busy && game.Lives==3,"locked tap "+(l+1));
                }
                string solution="";
                while(!b.Won)
                {
                    if(b.Rewind?.NeedsRewind==true && !b.Hidden(b.Rewind.Engine.Track))
                    {
                        game.Tap(cam.WorldToScreenPoint(Playfield.At(b.Rewind.Button)));
                        Finish();
                        Require(b.Rewind.Parked,"rewind to bay");
                        solution+=" rewind";
                        continue;
                    }
                    var next=b.Pieces.Find(b.SafeMove);
                    bool returning=next!=null && next.Circuit?.Driver==next && next.Circuit.TriggersReturn(b.Probe(next));
                    Require(next!=null,"Stuck "+l+" after "+solution);
                    if(l+1>=Layouts.HintLevel)
                    {
                        game.Tap(game.HintButton);
                        var hinted=game.SuggestedTrain;
                        Require(hinted!=null && b.SafeMove(hinted),
                            $"unsafe hint on level {l+1} after {solution}");
                    }
                    solution+=" "+(b.Pieces.IndexOf(next)+1);
                    var opening=b.Shutters.FindAll(s=>s.Closed(b.Cleared));
                    if(next.Partner!=null)
                    {
                        Tap(next.Partner); Tap(next);
                        Require(game.MovingCount==2,"paired tap");
                        game.Step(.05f);
                        Require(game.PositionOf(next)!=next.Home && game.PositionOf(next.Partner)!=next.Partner.Home,"both ends move");
                    }
                    else
                    {
                        Tap(next);
                        // Check the bend relative to its moving socket on frames
                        // where the loop used to jump across the housing.
                        int index=b.Pieces.IndexOf(next);
                        if((l==1 && index==0) || (l==8 && index==3) || (Layouts.LayoutId(l)==18 && index==10))
                        {
                            var movingGroup=GameObject.Find((index+1)+" "+next.Paint).transform;
                            var cable=movingGroup.Find("Lead/Flex").GetComponent<MeshFilter>();
                            Vector3 Offset(bool rear)=>Ring(cable,rear,14)-Ring(cable,rear);
                            var rearBend=Offset(true);
                            var padBend=Offset(false);
                            for(int frame=1;frame<=40;frame++)
                            {
                                game.Step(1/120f);
                                var rearNow=Offset(true);
                                var padNow=Offset(false);
                                Require(Vector3.Distance(rearNow,rearBend)<.35f && Vector3.Distance(padNow,padBend)<.35f,
                                    $"cable bend jumps in level {l+1}, train {index+1}, frame {frame}");
                                rearBend=rearNow;
                                padBend=padNow;
                            }
                        }
                    }
                    Finish();
                    foreach(var cover in opening)
                        if(!cover.Closed(b.Cleared))
                            Photo(cam,"Level"+(l+1)+"-Open"+b.Cleared);
                    if(b.Ferry?.Carrier==next)
                    {
                        Require(b.Ferry.Docked && !next.Gone && game.PositionOf(next)==b.Ferry.Centre &&
                            !b.Probe(next).Clear && b.Probe(b.Ferry.Crossing).Barrier!=b.Ferry.Crossing.Track,
                            "flatcar locked across the gap");
                    }
                    else if(returning)
                        Require(!next.Gone && next.Circuit.Receiver.Gone && game.Lives==3,"safe pedal return");
                    else Require(next.Gone,"tap clears "+solution);
                }
                game.Fit();
                Require(cam.transform.position==startPosition && Mathf.Approximately(cam.orthographicSize,startSize),
                    "camera moved during level "+(l+1));
                Require(game.State==TrainGame.Mode.Won && game.Lives==3,"perfect completion");
                Debug.Log($"Solution {l+1} (1-based): {solution}");
            }
            cam.targetTexture=null;
            RenderTexture.ReleaseTemporary(surface);
            cam.ResetAspect();
            game.Load(0);
        }
        public static void CheckRewind(TrainGame game)
        {
            var cam=game.GetComponent<Camera>();
            void Check(bool ok,string rule)
            {
                if(!ok) throw new InvalidOperationException("Rewind • "+rule);
            }
            void Tap(Vector2 p)=>game.Tap(cam.WorldToScreenPoint(Playfield.At(p)));
            void Finish()
            {
                for(int i=0;i<600 && game.Busy;i++) game.Step(1/60f);
                Check(!game.Busy,"move timed out");
            }
            game.Load(Layouts.RewindLevel-1);
            var r=game.Board.Rewind;
            Check(r!=null && r.NeedsRewind && game.Board.Probe(r.Crossing).Obstacle==r.Engine &&
                game.Board.Probe(r.Engine).Obstacle==r.Crossing,"interlocking cables");
            game.Tap(game.HintButton);
            Check(game.SuggestedTrain==r.Engine,"first hint");
            Tap(r.Engine.Home);
            Finish();
            Check(game.Lives==2 && r.NeedsRewind,"forward tap must recoil");
            Tap(r.Crossing.Home);
            Finish();
            Check(game.Lives==1 && r.NeedsRewind,"blue is blocked before rewind");
            Tap(r.Button);
            game.Step(.5f);
            var midway=game.PositionOf(r.Engine);
            Check(r.Moving && midway.x<r.Origin.x && midway.x>r.Bay.x,"partial rewind");
            game.Pause();
            game.Step(1);
            Check(r.Moving && game.PositionOf(r.Engine)==midway,"pause");
            game.Pause();
            Tap(r.Button);
            Finish();
            Check(r.Parked && r.Engine.Home==r.Bay && game.Lives==1 &&
                !game.Board.Probe(r.Engine).Clear && game.Board.Probe(r.Crossing).Clear,"parked state");
            Tap(r.Button);
            Check(!game.Busy,"single rewind");
            game.Tap(game.HintButton);
            Check(game.SuggestedTrain==r.Crossing,"blue hint");
            Tap(r.Crossing.Home);
            Finish();
            Tap(r.Button);
            Finish();
            Check(game.Board.Won && game.Lives==1,"forward key after crossing");
            game.Load(Layouts.RewindLevel-1);
            r=game.Board.Rewind;
            Check(r.NeedsRewind && r.Engine.Home==r.Origin && game.Lives==3,"reset");
            Tap(r.Button);
            Tap(r.Crossing.Home);
            Finish();
            Check(r.Crossing.Gone && !r.Engine.Gone && game.Lives==3,"queue blue during rewind");
            Tap(r.Bay);
            Finish();
            Check(game.Board.Won && game.Lives==3,"perfect solution");
        }

        public static void CheckHook(TrainGame game)
        {
            var cam=game.GetComponent<Camera>();
            void Check(bool pass,string rule)
            {
                if(!pass) throw new InvalidOperationException("Cable hook • "+rule);
            }
            void Tap(Vector2 p)=>game.Tap(cam.WorldToScreenPoint(Playfield.At(p)));
            void Finish()
            {
                for(int i=0;i<600 && game.Busy;i++) game.Step(1/60f);
                Check(!game.Busy,"move timed out");
            }
            game.Load(Layouts.HookLevel-1);
            var hook=game.Board.Hook;
            Check(hook!=null && !hook.Released && game.Board.Probe(hook.Crossing).Clear,"raised cable");
            game.Tap(game.HintButton);
            Check(game.SuggestedTrain==hook.Crossing,"safe first hint");
            Tap(Playfield.PadCentre(hook.Carrier));
            game.Step(.16f);
            game.Pause();
            game.Step(.7f);
            Check(!hook.Released,"pause during release");
            game.Pause();
            Finish();
            var hit=game.Board.Probe(hook.Crossing);
            Check(hook.Released && hit.Obstacle==hook.Owner && hit.WireIndex>=0 && game.Lives==3,"cable must block without taking a life");
            game.Tap(game.HintButton);
            Check(game.SuggestedTrain==hook.Owner,"clear the fallen lead");
            Tap(hook.Crossing.Home);
            Finish();
            Check(game.Lives==2 && !hook.Crossing.Gone && game.PositionOf(hook.Crossing)==hook.Crossing.Home,"one life on recoil");
            Tap(hook.Owner.Home);
            Tap(hook.Crossing.Home);
            Finish();
            Check(game.Board.Won && game.Lives==2,"recovery");

            game.Load(Layouts.HookLevel-1);
            hook=game.Board.Hook;
            Check(!hook.Released && game.Lives==3,"reset");
            Tap(hook.Crossing.Home);
            Tap(hook.Carrier.Home);
            Tap(hook.Owner.Home);
            Finish();
            Check(game.Board.Won && game.Lives==3,"rapid blue-first solution");
        }

        public static void CheckFerry(TrainGame game)
        {
            var cam=game.GetComponent<Camera>();
            void Check(bool pass,string rule)
            {
                if(!pass) throw new InvalidOperationException("Rail ferry • "+rule);
            }
            void Tap(Vector2 p)=>game.Tap(cam.WorldToScreenPoint(Playfield.At(p)));
            void Finish()
            {
                for(int i=0;i<600 && game.Busy;i++) game.Step(1/60f);
                Check(!game.Busy,"motion must finish");
            }
            game.Load(39);
            var ferry=game.Board.Ferry;
            Check(ferry!=null && !ferry.Docked && game.Board.Pieces.Count==2,"level 40");
            Tap(ferry.Crossing.Home);
            Finish();
            Check(game.Lives==2 && game.PositionOf(ferry.Crossing)==ferry.Crossing.Home && !ferry.Docked,
                "one life and recoil at the open edge");
            Tap(ferry.Carrier.Home+RailFerry.EngineOffset);
            game.Step(.26f);
            var position=game.PositionOf(ferry.Carrier);
            game.Pause();
            game.Step(.65f);
            Check(position!=ferry.Carrier.Home && position==game.PositionOf(ferry.Carrier) && !ferry.Docked,
                "pause approach");
            game.Pause();
            Finish();
            Check(ferry.Docked && !game.Board.Won && game.Board.Cleared==0,"docking is not an exit");
            Tap(ferry.Centre);
            Check(!game.Busy && game.Lives==2,"latched deck cannot depart early");
            game.Tap(game.HintButton);
            Check(game.SuggestedTrain==ferry.Crossing,"next hint");
            game.Load(39);
            ferry=game.Board.Ferry;
            Check(!ferry.Docked && game.Lives==3,"restart");
            Tap(Playfield.PadCentre(ferry.Carrier));
            Tap(ferry.Carrier.Home);
            Tap(Playfield.PadCentre(ferry.Crossing));
            Tap(ferry.Crossing.Home);
            Check(game.MovingCount==1,"serialize rapid taps");
            // The sprung cab may lean, but the axles must stay level all the
            // way from the left bank through the right-hand arch.
            var crossing=ferry.Crossing;
            var carriage=GameObject.Find((game.Board.Pieces.IndexOf(crossing)+1)+" "+crossing.Paint)
                .transform.Find("Carriage");
            var start=carriage.position;
            float crossingTime=0;
            float travelTime=CableTow.TravelSeconds(crossing.Run);
            bool reachedArch=false;
            for(int i=0;i<600 && game.Busy && !crossing.Gone;i++)
            {
                game.Step(1/60f);
                var delta=carriage.position-start;
                Check(Mathf.Abs(delta.y)+Mathf.Abs(delta.z)<.0001f,"crossing chassis stays level");
                // A queued train waits for docking. Once launched it must
                // follow the normal travel curve, even over the joints.
                if(!reachedArch && (delta.x>0 || crossingTime>0))
                {
                    crossingTime+=TrainGame.AnimationSpeed/60f;
                    float expected=crossing.Run*CableTow.ClearProgress(crossingTime/travelTime);
                    Check(Mathf.Abs(Mathf.Min(delta.x*100,crossing.Run)-expected)<.02f,
                        "crossing keeps normal pace");
                }
                reachedArch|=delta.x>=crossing.Run*.01f;
            }
            Check(reachedArch,"crossing reaches the arch");
            Finish();
            Check(game.Board.Won && game.Lives==3 && game.State==TrainGame.Mode.Won,"automatic departure");
        }

        public static void CheckPedal(TrainGame game,int hz=60)
        {
            var cam=game.GetComponent<Camera>();
            void Check(bool ok,string rule)
            {
                if(!ok) throw new InvalidOperationException("Pedal • "+rule);
            }
            void Tap(Vector2 point)=>game.Tap(cam.WorldToScreenPoint(Playfield.At(point)));
            foreach(bool pad in new[]{false,true})
            {
                game.Load(Layouts.PedalLevel-1);
                var b=game.Board;
                var p=b.Pedal;
                Check(p!=null && b.Pieces.Count==2 && !p.Powered,"reset");
                Tap(p.Centre);
                Tap(p.Receiver.Home);
                Check(!game.Busy && game.Lives==3 && b.Locked(p.Receiver),"passive trigger");
                game.Tap(game.HintButton);
                Check(game.SuggestedTrain==p.Driver,"hint");
                Tap(pad ? Playfield.PadCentre(p.Driver) : p.Driver.Home);
                Check(game.MovingCount==1 && b.Probe(p.Driver).Clear,"start");
                bool compressed=false,paused=false,together=false;
                float last=0;
                for(int i=0;i<hz*8 && game.Busy;i++)
                {
                    game.Step(1f/hz);
                    Check(p.Signal>=last && (p.Signal==0 || p.Press==1),"signal order");
                    last=p.Signal;
                    if(p.Press>0 && p.Press<1) compressed=true;
                    if(!p.Powered) Check(game.PositionOf(p.Receiver)==p.Receiver.Home,"early launch");
                    if(!paused && p.Signal>.25f && p.Signal<.8f)
                    {
                        Tap(p.Receiver.Home);
                        Check(game.MovingCount==1,"tap during transmission");
                        game.Pause();
                        game.Step(.5f);
                        Check(last==p.Signal && game.State==TrainGame.Mode.Paused,"pause");
                        game.Pause();
                        paused=true;
                    }
                    if(game.MovingCount==2 && game.PositionOf(p.Driver)!=p.Driver.Track.Exit &&
                        game.PositionOf(p.Receiver)!=p.Receiver.Home) together=true;
                }
                Check(compressed && paused && together && p.Powered,"wheel, light and overlapping runs");
                Check(b.Won && game.State==TrainGame.Mode.Won && game.Lives==3,"one-tap completion");
            }
            Debug.Log("Validation passed • pedal at "+hz+" Hz, engine and controller");
        }

        public static void CheckPortal(TrainGame game,int hz=60)
        {
            const int index=Layouts.PortalLevel-1;
            var cam=game.GetComponent<Camera>();
            void Check(bool ok,string rule)
            {
                if(!ok) throw new InvalidOperationException("Portal • "+rule);
            }
            void Tap(Vector2 point)=>game.Tap(cam.WorldToScreenPoint(Playfield.At(point)));
            void Finish()
            {
                for(int i=0;i<hz*10 && game.Busy;i++) game.Step(1f/hz);
                Check(!game.Busy,"motion did not finish");
            }
            game.Load(index);
            var route=game.Board.Passage;
            Check(route!=null && game.Board.Pieces.Count==1,"intro");
            var engine=route.Engine;
            Check(Mathf.Abs(game.Board.Probe(engine).Distance-route.Length)<.01f,"full path");
            Tap(route.Destination.Start);
            Check(!game.Busy,"portal should not accept taps");
            Tap(Playfield.PadCentre(engine));
            for(int i=0;i<hz*3 && game.PositionOf(engine).y!=route.Destination.Start.y;i++)
                game.Step(1f/hz);
            Vector2 here=game.PositionOf(engine);
            Check(here.y==route.Destination.Start.y && !engine.Gone && !game.Board.Won,"second track");
            game.Pause();
            game.Step(.55f);
            Check(game.PositionOf(engine)==here,"pause");
            game.Pause();

            var lower=GameObject.Find("Rail 2");
            var motes=GameObject.Find("Portal outlet/Portal motes").GetComponent<MeshRenderer>();
            Check(motes.sharedMaterial.shader.isSupported,"particle shader");
            for(int i=0;i<hz*5 && !engine.Gone;i++) game.Step(1f/hz);
            Check(engine.Gone && game.Busy && lower.activeInHierarchy && !GameObject.Find("Rail 1"),
                "only the inlet rail may start winding");
            var roller=GameObject.Find("Rolling rail").GetComponent<MeshRenderer>();
            MeshRenderer[] Trails()=>Array.FindAll(roller.transform.parent.GetComponentsInChildren<MeshRenderer>(),
                r=>r.name=="Rail trail" && r.enabled);
            game.Step(.19f);
            Check(roller.enabled && lower.activeInHierarchy,"lower rail waits");
            var first=Trails();
            Check(first.Length==1 && first[0].sharedMaterial.shader.isSupported,"only the inlet leaves a trail");
            float firstTrackZ=first[0].bounds.center.z;
            var trailState=new MaterialPropertyBlock();
            first[0].GetPropertyBlock(trailState);
            float progress=trailState.GetFloat("_Progress");
            float phase=motes.sharedMaterial.GetFloat("_Clock");
            game.Pause();
            game.Step(1);
            first[0].GetPropertyBlock(trailState);
            Check(progress>0 && trailState.GetFloat("_Progress")==progress,"trail pauses with the roller");
            Check(lower.activeInHierarchy && motes.sharedMaterial.GetFloat("_Clock")==phase,"paused handoff");
            game.Pause();
            for(int i=0;i<hz*2 && lower.activeInHierarchy;i++) game.Step(1f/hz);
            Check(!lower.activeInHierarchy && game.Busy && roller.enabled &&
                roller.bounds.size.y>.45f && motes.gameObject.activeInHierarchy,"coil exits lower portal");
            Check(Trails().Length==0,"inlet trail clears before the outlet begins");
            game.Step(.19f);
            var second=Trails();
            Check(second.Length==1 && second[0].bounds.center.z<firstTrackZ,"outlet trail follows the lower track");
            Finish();
            Check(!roller.enabled && !motes.gameObject.activeInHierarchy,"both portals close");
            Check(Trails().Length==0,"no lingering trail when the last arch closes");
            Check(game.State==TrainGame.Mode.Won && game.Lives==3 && game.PositionOf(engine)==route.Destination.Exit,
                "one tap from controller");

            foreach(bool cable in new[]{false,true})
            {
                var board=Layouts.Get(index);
                route=board.Passage;
                engine=route.Engine;
                var rail=route.Destination;
                var at=rail.Exit-Vector2.right*145;
                if(cable)
                {
                    at+=Vector2.down*120;
                    rail=new Track(new List<Vector2>{at,at+Vector2.right*145},0,0,0,null);
                    board.Tracks.Add(rail);
                }
                var block=new Piece(rail,Paint.Blue,at,at+new Vector2(38,cable ? 246 : 145),null,0,.5f,3,0);
                board.Pieces.Add(block);
                var hit=board.Probe(engine);
                Check(hit.Obstacle==block && hit.Distance>route.Transfer && (hit.WireIndex>=0)==cable,$"second rail obstacle {cable} distance {hit.Distance} wire {hit.WireIndex}");
                game.LoadFixture(index,board);
                Tap(engine.Home);
                bool emerged=false;
                for(int i=0;i<hz*10 && game.Busy;i++)
                {
                    game.Step(1f/hz);
                    var pos=game.PositionOf(engine);
                    emerged|=pos.y==route.Destination.Start.y && pos.x>route.Destination.Start.x+60;
                }
                Check(emerged && !game.Busy && !engine.Gone && game.PositionOf(engine)==engine.Home &&
                    game.Lives==2 && board.Cleared==0,"return and single life");
                Tap(block.Home);
                Finish();
                Check(block.Gone && !board.Empty(route.Destination),"keep destination rail");
                Tap(engine.Home);
                Finish();
                Check(game.State==TrainGame.Mode.Won && game.Lives==2,"retry");
            }
        }

        public static void CheckWideEngine(TrainGame game)
        {
            game.LoadFixture(Layouts.WideLevel-1,Layouts.WideFixture());
            var board=game.Board;
            var engine=board.Pieces.Find(p=>p.Track.Gauge>1);
            var hit=board.Probe(engine);
            if(hit.WireIndex<0 || !board.Probe(hit.Obstacle).Clear)
                throw new InvalidOperationException("Wide load needs one removable cable");
            var line=new Track(new List<Vector2>(engine.Track.Points),0,0,0,null);
            var regular=new Piece(line,engine.Paint,engine.Home,engine.Outlet,null,0,.5f,null,0);
            var control=new Puzzle(180);
            control.Pieces.Add(regular);
            control.Pieces.Add(hit.Obstacle);
            if(!control.Probe(regular).Clear)
                throw new InvalidOperationException("Normal train should fit past the same cable");

            void Send(Piece p)
            {
                game.Tap(game.GetComponent<Camera>().WorldToScreenPoint(Playfield.At(p.Home)));
                for(int frame=0;game.Busy && frame<900;frame++) game.Step(1/60f);
                if(game.Busy || game.Lives!=2) throw new InvalidOperationException("Wide load recoil or lives");
            }
            Send(engine);
            if(engine.Gone || game.PositionOf(engine)!=engine.Home)
                throw new InvalidOperationException("Wide load did not return");
            Send(hit.Obstacle);
            Send(engine);
            if(!engine.Gone) throw new InvalidOperationException("Wide load did not clear");
        }

        // Each obstacle only disappears when its owner leaves. Factor the geometric
        // checks out of the search, but evaluate locks and shutters at every state.
        static void CheckProgression()
        {
            var first=new Dictionary<string,int>();
            void Record(string mechanic,int number,bool present)
            {
                if(present && !first.ContainsKey(mechanic)) first.Add(mechanic,number);
            }
            int tested=0;
            for(int level=0;level<Layouts.Count;level++)
            {
                var board=Layouts.Get(level);
                int id=Layouts.LayoutId(level);
                if(id<1 || id>Layouts.Count || Layouts.IndexOf(id)!=level)
                    throw new InvalidOperationException("Duplicate or missing layout "+id);
                var pieces=board.Pieces;
                Record("Ice",level+1,pieces.Exists(p=>p.Ice>0));
                Record("Curves",level+1,board.Tracks.Exists(t=>!t.Straight));
                Record("Rock",level+1,board.Tracks.Exists(t=>t.Gate>0));
                Record("Garage",level+1,board.Shutters.Exists(s=>s.Top==null));
                Record("Key",level+1,board.Tracks.Exists(t=>t.Key>0));
                Record("Lock",level+1,board.Tracks.Exists(t=>t.Lock>0));
                Record("Layer",level+1,board.Shutters.Exists(s=>s.Top!=null));
                Record("Hook",level+1,board.Hook!=null);
                Record("Rewind",level+1,board.Rewind!=null);
                if(board.Rewind!=null)
                {
                    if(level+1==Layouts.RewindLevel && pieces.Exists(p=>board.Probe(p).Clear))
                        throw new InvalidOperationException("Rewind is optional");
                    board.Rewind.Begin();
                    board.Rewind.Advance(2);
                }
                Record("Pair",level+1,pieces.Exists(p=>p.Partner!=null));
                Record("Portal",level+1,board.Passage!=null);
                Record("Pedal",level+1,board.Pedal!=null);
                Record("Wide",level+1,board.Tracks.Exists(t=>t.Gauge>1));
                int count=pieces.Count;
                // A hook can introduce a new obstacle after an exit. Check
                // every subset, including the yellow-first recovery route.
                if(board.Hook!=null && board.Shutters.Count==0 && !pieces.Exists(p=>p.Partner!=null))
                {
                    for(int mask=0;mask<(1<<count)-1;mask++)
                    {
                        for(int i=0;i<count;i++) pieces[i].Gone=(mask&(1<<i))!=0;
                        if(!pieces.Exists(p=>!p.Gone && board.Probe(p).Clear))
                            throw new InvalidOperationException("Hook dead end after removals "+mask);
                    }
                    continue;
                }
                if(level>=24)
                {
                    // Certificate for large boards. Include even future obstacles
                    // except those that can only appear after this train leaves.
                    // Any legal prefix can skip its removed trains in this order.
                    // Locks, keys and ice can only ease as more trains leave.
                    foreach(var p in pieces)
                    foreach(var q in pieces)
                    {
                        if(p==q || q.Partner!=null || p.Follower ||
                           p.Track.Cover?.Top?.Contains(q)==true || q.Track.Cover?.Top?.Contains(p)==true) continue;
                        foreach(var point in p.RestWire)
                            if(Vector2.Distance(point,q.Outlet)<50)
                                throw new InvalidOperationException($"Covered socket on level {level+1}, train {pieces.IndexOf(p)+1}");
                    }
                    while(!board.Won)
                    {
                        var next=pieces.Find(board.SafeMove);
                        if(next==null) throw new InvalidOperationException($"No safe order on level {level+1}");
                        if(board.Ferry?.Carrier==next)
                        {
                            if(board.Ferry.Docked) throw new InvalidOperationException("Repeated carrier move");
                            // The carrier remains on the board throughout the crossing.
                            if(board.Probe(board.Ferry.Crossing).Clear)
                                throw new InvalidOperationException("Open crossing before docking");
                            // Validate the second move with the same state transition as gameplay.
                            board.Ferry.Dock();
                            continue;
                        }
                        if(next.Circuit!=null && !next.Circuit.Receiver.Gone)
                        {
                            var trigger=next.Circuit;
                            var plan=board.Probe(next);
                            var tow=new CableTow(next,plan,null);
                            for(int i=0;i<240 && !trigger.Powered;i++)
                            {
                                tow.AdvanceTo((i+1)/60f);
                                trigger.Advance(tow);
                            }
                            if(!trigger.Powered || !board.Probe(trigger.Receiver).Clear)
                                throw new InvalidOperationException("Blocked pedal receiver on "+(level+1));
                            trigger.Receiver.Gone=true;
                            if(!plan.Clear) continue;
                        }
                        next.Gone=true;
                        if(board.Ferry?.Crossing==next) board.Ferry.Carrier.Gone=true;
                        if(next.Partner!=null) next.Partner.Gone=true;
                    }
                    continue;
                }
                var blockers=new int[count];
                for(int i=0;i<count;i++)
                for(int j=0;j<count;j++)
                {
                    if(i==j) continue;
                    for(int k=0;k<count;k++) pieces[k].Gone=k!=i && k!=j;
                    var hit=board.Probe(pieces[i],true);
                    if(!hit.Clear) blockers[i]|=1<<j;
                    if(pieces[i].Track.Cover!=pieces[j].Track.Cover) continue;
                    foreach(var point in pieces[i].Wire)
                        if(Vector2.Distance(point,pieces[j].Outlet)<52)
                            throw new InvalidOperationException($"Covered socket on level {level+1}, train {i+1}");
                }
                var reachable=new bool[1<<count];
                reachable[0]=true;
                for(int state=0;state<reachable.Length-1;state++)
                {
                    if(!reachable[state]) continue;
                    tested++;
                    for(int i=0;i<count;i++) pieces[i].Gone=(state&(1<<i))!=0;
                    int visible=0;
                    for(int i=0;i<count;i++)
                        if(!pieces[i].Gone && !board.Hidden(pieces[i].Track)) visible|=1<<i;
                    bool any=false;
                    for(int i=0;i<count;i++)
                    {
                        if(pieces[i].Gone || board.Locked(pieces[i]) || board.BarrierClosed(pieces[i].Track) || (blockers[i]&visible)!=0) continue;
                        reachable[state|(1<<i)]=true;
                        any=true;
                    }
                    if(!any) throw new InvalidOperationException($"Dead end on level {level+1}, cleared mask {state}");
                }
            }
            foreach(var (name,expected) in new[]{("Ice",7),("Curves",9),("Rock",12),("Garage",20),
                ("Key",30),("Lock",30),("Layer",45),("Hook",Layouts.HookLevel),("Pair",60),("Rewind",Layouts.RewindLevel),("Portal",Layouts.PortalLevel),("Wide",Layouts.WideLevel),("Pedal",Layouts.PedalLevel)})
                if(!first.TryGetValue(name,out int actual) || actual!=expected)
                    throw new InvalidOperationException($"{name} first appears on {actual}, expected {expected}");
            Debug.Log($"Validation passed • {tested} reachable unfinished states on 1–24 and safe orders for 25–{Layouts.Count}, no dead ends");
        }

        static float CordLength(Vector2[] points)
        {
            float sum=0;
            for(int i=1;i<points.Length;i++) sum+=Vector2.Distance(points[i-1],points[i]);
            return sum;
        }

        public static void CheckTowing()
        {
            int total=0;
            for(int l=0;l<Layouts.Count;l++)
            {
                var board=Layouts.Get(l);
                foreach(var p in board.Pieces)
                {
                    foreach(var q in board.Pieces) q.Gone=q!=p;
                    var move=board.Probe(p,true);
                    var tow=new CableTow(p,move,null);
                    var sparse=new CableTow(p,move,null);
                    float initial=CordLength(p.Wire),previous=initial;
                    var end=p.Partner==null ? p.Outlet : p.Partner.Attachment(p.Partner.Run);
                    float exitReach=Vector2.Distance(p.Attachment(move.Distance),end);
                    for(int i=0;i<=120;i++)
                    {
                        float time=tow.TravelTime*i/120f;
                        tow.AdvanceTo(time);
                        float length=CordLength(tow.Points);
                        const float tolerance=.05f;
                        if(!(Mathf.Abs(length-p.FreeLength(tow.Distance))<tolerance &&
                             length<=previous+tolerance && length<=initial+tolerance &&
                             length>=exitReach-tolerance))
                            throw new InvalidOperationException($"Cord length on level {l+1}, train {p.Home}, frame {i}");
                        previous=length;
                        if(i==120 && Mathf.Abs(length-exitReach)>tolerance)
                            throw new InvalidOperationException("Plug released with slack");
                        if(i==0)
                            for(int j=0;j<p.Wire.Length;j++)
                                if(Vector2.Distance(tow.Points[j],p.Wire[j])>.01f)
                                    throw new InvalidOperationException($"Cable jumped on launch in level {l+1} train {board.Pieces.IndexOf(p)+1}");
                        var anchor=p.Partner==null ? p.Outlet : p.Partner.Attachment(p.Partner.Run*CableTow.ClearProgress(time/tow.TravelTime));
                        if(Vector2.Distance(tow.Plug,anchor)>.01f ||
                           Vector2.Distance(tow.Points[0],p.Attachment(tow.Distance))>.01f)
                            throw new InvalidOperationException("Detached before exit");
                        if(i%4!=0) continue;
                        sparse.AdvanceTo(time);
                        for(int j=0;j<tow.Points.Length;j++)
                            if(!(Vector2.Distance(tow.Points[j],sparse.Points[j])<.01f))
                                throw new InvalidOperationException("Frame-dependent towing");
                    }
                    if(p.Partner!=null)
                    {
                        tow.AdvanceTo(tow.TravelTime+tow.Duration);
                        if(CordLength(tow.Points)>.01f) throw new InvalidOperationException("Paired lead left behind");
                        total++;
                        continue;
                    }
                    sparse.AdvanceTo(sparse.TravelTime+.01f);
                    if(sparse.Pop!=0 || Vector2.Distance(sparse.Plug,p.Outlet)>.01f)
                        throw new InvalidOperationException("Plug did not hold tension");
                    if(tow.Duration>.48f) throw new InvalidOperationException("Slow plug exit");
                    for(int i=1;i<=24;i++)
                    {
                        float time=tow.TravelTime+tow.Duration*i/24;
                        tow.AdvanceTo(time);
                        if(i%4!=0) continue;
                        sparse.AdvanceTo(time);
                        if(Vector2.Distance(tow.Plug,sparse.Plug)>.01f) throw new InvalidOperationException("Frame-dependent exit");
                    }
                    tow=new CableTow(p,move,null);
                    tow.AdvanceTo(tow.TravelTime+tow.Duration*.4f);
                    if(tow.Pop<.99f || tow.Reel<=0 || tow.Reel>=1)
                        throw new InvalidOperationException("Plug release failed");
                    tow.AdvanceTo(tow.TravelTime+tow.Duration);
                    foreach(var point in tow.Points)
                        if(!(Vector2.Distance(point,p.Track.Exit)<.01f))
                            throw new InvalidOperationException("Lead missed exit");
                    total++;
                }
            }
            Debug.Log("Validation passed • "+total+" length-limited leads, taut exits and pinned plugs");
        }
        static void CheckSway()
        {
            // A long lead trails the hitch, swings back, then settles as it tightens.
            var p=Layouts.Get(1).Pieces[0];
            var tow=new CableTow(p,new Move(p.Track.Length-p.Start),null);
            var still=new Vector2[p.Wire.Length];
            float Offset(float fraction)
            {
                tow.AdvanceTo(fraction*tow.TravelTime);
                p.Shape(tow.Distance,still);
                int mid=still.Length/2;
                return tow.Points[mid].x-still[mid].x;
            }
            float lag=Offset(.12f),back=Offset(.37f);
            if(!(lag<0 && back>0 && back<-lag && Mathf.Abs(Offset(.9f))<back && Mathf.Abs(Offset(1))<.01f))
                throw new InvalidOperationException("Cable swing failed to settle");
        }

        static void CheckCableContacts()
        {
            int tested=0;
            for(int level=0;level<Layouts.Count;level++)
            {
                var puzzle=Layouts.Get(level);
                foreach(var p in puzzle.Pieces)
                foreach(var q in puzzle.Pieces)
                {
                    if(p==q || p.Partner!=null || p.Track.Cover?.Top?.Contains(q)==true) continue;
                    foreach(var other in puzzle.Pieces) other.Gone=other!=p && other!=q;
                    Move hit=puzzle.Probe(p,true);
                    if(hit.WireIndex<0) continue;
                    tested++;
                    float speed=hit.Distance*1.48f/CableTow.TravelSeconds(hit.Distance);
                    var tow=new CableTow(p,hit,new CableImpact(p,hit,speed));
                    for(int i=0;i<30;i++)
                    {
                        tow.AdvanceTo(tow.TravelTime+tow.Duration*i/30);
                        if(tow.Plug!=p.Outlet || Mathf.Abs(CordLength(tow.Points)-p.FreeLength(tow.Distance))>.05f)
                            throw new InvalidOperationException("Cable stretched on rebound");
                    }
                    tow=new CableTow(p,hit,new CableImpact(p,hit,speed));
                    tow.AdvanceTo(tow.TravelTime+.16f);
                    if(tow.Plug!=p.Outlet || tow.Pop!=0 || tow.Distance<=hit.Distance+48)
                        throw new InvalidOperationException("Blocked tow failed");
                    tow.AdvanceTo(tow.TravelTime+tow.Duration);
                    for(int j=0;j<p.Wire.Length;j++)
                        if(tow.Points[j]!=p.Wire[j]) throw new InvalidOperationException($"Tow did not reset, level {level} train {p.Home} sample {j} delta {(tow.Points[j]-p.Wire[j]).magnitude}");
                    var dense=new CableImpact(p,hit,speed);
                    var sparse=new CableImpact(p,hit,speed);
                    float max=0, recoil=0, rebound=0;
                    var axis=p.Track.Direction(Mathf.Min(p.Track.Length,p.Start+hit.Distance));
                    for(int tick=1;tick<=216;tick++)
                    {
                        float t=tick/240f;
                        dense.AdvanceTo(t);
                        max=Mathf.Max(dense.Deflection,max);
                        float bend=Vector2.Dot(dense.Displacement(hit.WireIndex),axis);
                        if(bend<dense.TrainTravel-hit.Distance-.01f)
                            throw new InvalidOperationException($"Cable crossed the nose in level {level+1}");
                        if(bend<0)
                        {
                            if(rebound>0) throw new InvalidOperationException($"Extra cable swing in level {level+1}");
                            recoil=Mathf.Max(recoil,-bend);
                        }
                        else if(recoil>0) rebound=Mathf.Max(rebound,bend);
                        if(dense.Displacement(0)!=Vector2.zero || dense.Displacement(q.Wire.Length-1)!=Vector2.zero)
                            throw new InvalidOperationException("Cable moved an anchor");
                        if(tick%8!=0) continue;
                        sparse.AdvanceTo(t);
                        if(sparse.TrainTravel!=dense.TrainTravel || sparse.Displacement(hit.WireIndex)!=dense.Displacement(hit.WireIndex))
                            throw new InvalidOperationException("Frame-dependent pressure");
                    }
                    if(!(max>48 && max<70 && recoil<max && rebound>0 && rebound<recoil) ||
                       dense.Deflection!=0 || dense.TrainTravel!=0)
                        throw new InvalidOperationException($"Cable recovery failed in level {level+1} at {p.Home}");
                }
            }
            Debug.Log("Validation passed • "+tested+" cable contacts, fixed anchors, release and 30/240 Hz equivalence");
        }

        public static void Build()
        {
            IcePreview();
            Check();
            EditorSceneManager.OpenScene(PathToScene);
            var report=BuildPipeline.BuildPlayer(new[]{PathToScene},"Builds/Train Out.app",BuildTarget.StandaloneOSX,BuildOptions.None);
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new Exception("Build failed");
        }
        public static void Photo(Camera cam,string name,int w=1164,int h=1351,Vector2? detail=null)
        {
            RenderTexture rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var prev=RenderTexture.active;
            var aspect=cam.aspect;
            var original=cam.targetTexture;
            cam.targetTexture=rt;
            cam.aspect=(float)w/h;
            cam.GetComponent<TrainGame>().Fit();
            if(detail.HasValue)
            {
                cam.orthographicSize=1.18f;
                cam.transform.position=Playfield.At(detail.Value)-cam.transform.forward*36;
            }
            cam.Render();
            RenderTexture.active=rt;
            Texture2D tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,w,h),0,0);
            tex.Apply();
            File.WriteAllBytes("Validation/"+name+".png",tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            RenderTexture.active=prev;
            cam.targetTexture=original;
            cam.aspect=aspect;
            cam.GetComponent<TrainGame>().Fit();
            RenderTexture.ReleaseTemporary(rt);
        }
    }
}
