#if TOWN_COMMUTE_QA
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziAI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TuanTuanTown.Sandbox.S10
{
    // Compiled only by CommuteBuild. Use a dedicated save folder.
    public sealed class CommuteProbe : MonoBehaviour
    {
        static readonly string Folder = Path.Combine(Application.dataPath, "..", "Runs", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        public static string SaveFolder => Path.Combine(Folder, "Saves");
        static int Option(string key, int fallback)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, key);
            return i >= 0 && i+1 < args.Length && int.TryParse(args[i+1], out int n) ? n : fallback;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("Commute QA");
            DontDestroyOnLoad(go);
            go.AddComponent<CommuteProbe>();
        }

        sealed class Trip
        {
            public TuanziAIController worker;
            public ITownBuilding home, job;
            public int stage, cycles;
            public Vector3 previous;
            public float outward, back, maxStep, rested;
            public (int, TuanziAIState, ITownBuilding, WorkStationKind, bool, bool) last;
            public bool doorIn, doorBack, gust;
        }

        readonly List<double> frames = new List<double>(32768);
        double start, lastFrame;
        UnityEngine.Camera renderCamera;
        UnityEngine.Rendering.RenderPipeline.StandardRequest request;
        int rendered;

        void LateUpdate()
        {
            if (renderCamera==null) return;
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(renderCamera,request);
            rendered++;
        }
        bool failed;
        bool testWind;
        void Log(string message) => Debug.Log($"[Trip] {Time.realtimeSinceStartupAsDouble-start:F2} {message}");

        IEnumerator Start()
        {
            Application.runInBackground = true;
            testWind=Option("-gust",0)==1;
            Application.logMessageReceived += RecordError;
            int seed = Option("-townSeed", 481);
            Directory.CreateDirectory(SaveFolder);
            start = Time.realtimeSinceStartupAsDouble;
            Log($"seed={seed} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} {SystemInfo.processorType} {Screen.width}x{Screen.height} {Folder}");
            yield return null;
            TownSessionLaunchRequest.RequestNewGame(SaveFolder, seed);
            SceneManager.LoadScene(TownReleasePaths.TownReleaseSceneName);
            yield return new WaitForSecondsRealtime(3);
            var town = FindObjectOfType<TownReleaseController>();
            town.Progression.SkipTutorial();
            town.SetSimSpeed(1);
            var grid = town.GridBuilding;
            grid.SetUnlockedZoneTier(grid.MaxTier);
            grid.EnforceEconomyCosts = false;
            var workers = town.Tuanzis.Where(w=>w && !w.IsTemporaryVisitor).Take(2).ToArray();
            if (workers.Length < 2) throw new Exception("Need two residents");
            var rect = grid.Grid.UnlockedPrimaryRect;
            var near = grid.Grid.WorldToPrimaryCell(workers[0].transform.position);
            var cells = new List<Vector2Int>();
            foreach(var p in rect.allPositionsWithin)
                if(p.x>=rect.xMin+3 && p.y>=rect.yMin+3 && p.x<rect.xMax-6 && p.y<rect.yMax-6) cells.Add(p);
            PlacedBuildingInstance Place(string id, Vector2Int target, int rot)
            {
                foreach(var p in cells.OrderBy(c=>(c-target).sqrMagnitude))
                    if(grid.TryPlaceBuilding(id,4,rot,p,rot,false,out var b,out _)) return b;
                throw new Exception("Placement failed " + id);
            }
            var far = Option("-edge",0)==1 ? cells.OrderByDescending(c=>(c-near).sqrMagnitude).First() :
                Vector2Int.RoundToInt(rect.center) + new Vector2Int(36,-26);
            int angle = Option("-rotation",0) & 3;
            var bakery = Place("B_CozyBakery",far,angle);
            var shop = Place("B_ResearchInstitute",far+new Vector2Int(0,far.y>near.y?-9:9),(angle+1)%4);
            var other = Place("B_GardenVilla",far+new Vector2Int(far.x>near.x?-9:9,0),2);
            grid.NavMeshManager.ForceRebuildImmediate();
            town.Workforce.SyncAllBuildingsFromRegistry();
            Log($"bounds={rect} crowd={town.Tuanzis.Count()} buildings={grid.GetAllBuildings().Count()} near={near} jobs={bakery.EntranceWorldPosition}/{shop.EntranceWorldPosition} alternate={other.EntranceWorldPosition}");
            yield return new WaitForSecondsRealtime(3);
            if (Option("-renderTown",1)==1)
            {
                var cam=town.CameraController.ControlledCamera;
                var target=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32)
                {
                    antiAliasing=1
                };
                target.Create();
                renderCamera=cam;
                cam.enabled=false;
                request=new UnityEngine.Rendering.RenderPipeline.StandardRequest {destination=target};
                foreach (var canvas in FindObjectsOfType<Canvas>())
                {
                    if (!canvas.isRootCanvas || canvas.renderMode!=RenderMode.ScreenSpaceOverlay) continue;
                    canvas.renderMode=RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera=cam;
                    canvas.planeDistance=cam.nearClipPlane+.5f;
                }
                yield return new WaitForSecondsRealtime(2);
                SaveFrame(target,"town");
                Log($"Offscreen {cam.name} draws={rendered}");
                Log($"Target {target.width}x{target.height}");
            }
            else ScreenCapture.CaptureScreenshot(Path.Combine(Folder,"town.png"));
            yield return new WaitForSecondsRealtime(1);
            town.SetSimSpeed(Option("-townSpeed",1));
            var trips = new Trip[workers.Length];
            for(int i=0;i<trips.Length;i++)
            {
                var w=workers[i];
                var job=i==0?bakery:shop;
                town.Workforce.AssignWorkerToBuilding(w,job,false);
                w.Needs.satiety=w.Needs.mood=100;
                w.Needs.stamina=5;
                trips[i]=new Trip{worker=w,job=job,previous=w.transform.position};
            }
            Log($"speed={workers[0].SimulationSpeedMultiplier} cap={Application.targetFrameRate} vsync={QualitySettings.vSyncCount} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            rendered=0;
            start=lastFrame=Time.realtimeSinceStartupAsDouble;
            double next=0;
            int timeout=Option("-timeout",450);
            while(lastFrame-start<timeout && !failed)
            {
                yield return null;
                double now=Time.realtimeSinceStartupAsDouble;
                frames.Add(1000*(now-lastFrame));
                lastFrame=now;
                bool sample=now-start>=next;
                if(sample) next+=5;
                foreach(var trip in trips) Observe(trip,sample);
                town.CameraController.SetTargetPivot((trips[0].stage==5?workers[1]:workers[0]).transform.position);
                if(trips.All(t=>t.stage==5)) break;
            }
            if(request!=null)
            {
                SaveFrame(request.destination,"return");
                Log($"submitted={rendered}");
                if(rendered<frames.Count) failed=true;
            }
            foreach(var t in trips)
            {
                Log($"RESULT {t.worker.DisplayName} {t.job.BuildingId} stage={t.stage} outward={t.outward:F1} return={t.back:F1} maxStep={t.maxStep:F2} doors={t.doorIn}/{t.doorBack} cycles={t.cycles}");
                if(testWind && (!t.gust || t.maxStep>.45f)) failed=true;
                if(t.stage!=5 || !t.doorIn || !t.doorBack || t.outward<15 || t.back<15) failed=true;
            }
            File.WriteAllLines(Path.Combine(Folder,"frames-ms.txt"),frames.Select(x=>x.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)));
            frames.Sort();
            double P(double q)=>frames[(int)((frames.Count-1)*q)];
            Log($"PERF {Screen.width}x{Screen.height} frames={frames.Count} fps={1000/frames.Average():F2} p50={P(.5):F2} p95={P(.95):F2} p99={P(.99):F2} max={frames.Last():F2} over33={frames.Count(x=>x>33.34)}");
            Log(failed?"FAIL":"PASS");
            Application.Quit(failed?1:0);
        }

        void SaveFrame(RenderTexture target, string name)
        {
            var saved=RenderTexture.active;
            RenderTexture.active=target;
            var shot=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            shot.Apply();
            if (!shot.GetPixels32().Any(p=>p.r+p.g+p.b>100)) throw new Exception("Empty render");
            RenderTexture.active=saved;
            File.WriteAllBytes(Path.Combine(Folder,name+".png"),shot.EncodeToPNG());
            Destroy(shot);
        }

        void RecordError(string message,string stack,LogType type)
        {
            if(type==LogType.Exception || type==LogType.Error || type==LogType.Assert) failed=true;
            if(type==LogType.Exception) Application.Quit(2);
        }

        void Observe(Trip t,bool sample)
        {
            if (t.stage==5) return;
            var w=t.worker;
            var pos=w.transform.position;
            float step=Vector3.Distance(t.previous,pos);
            if(step>.45f && step>t.maxStep) Log($"STEP {w.DisplayName} {t.previous} to {pos} wind={w.IsWindTumbling} dt={Time.deltaTime}");
            var old=t.previous;
            t.previous=pos;
            float planarStep = Vector2.Distance(new Vector2(pos.x,pos.z), new Vector2(old.x,old.z));
            if(t.stage==1 && !w.IsWindTumbling) t.outward+=planarStep;
            if(t.stage==3 && !w.IsWindTumbling) t.back+=planarStep;
            t.maxStep=Mathf.Max(t.maxStep,step);
            var room=w.ActiveInteriorBuilding;
            bool bed=w.IsInsideBuildingInterior && w.ActiveWorkStationKind==WorkStationKind.CottageBed;
            if(t.stage==0 && bed) { t.home=room; t.stage=1; Log($"HOME {w.DisplayName} {room.InstanceId} {room.EntranceWorldPosition}"); }
            if(t.stage==0 && w.CurrentState==TuanziAIState.SlackSleep) { Log("Failed initial walk home"); failed=true; }
            if(t.stage==1 && room==t.job && w.IsOpeningBuildingDoor) t.doorIn=true;
            if(t.stage==1 && room==t.job && w.IsInsideBuildingInterior && w.IsActivelyWorking)
            { t.stage=2; t.cycles=w.WorkCyclesCompleted; }
            if(t.stage==2 && w.CurrentState==TuanziAIState.SeekRest)
            {
                t.cycles=w.WorkCyclesCompleted-t.cycles;
                if(t.cycles<1) failed=true;
                t.stage=3;
            }
            if(testWind && t.stage==3 && !t.gust && t.back>14 && !w.IsInsideOrTransitioningInterior && !w.IsWindTumbling)
            {
                t.gust=w.TriggerWindTumble((t.job.WorldCenter-pos).normalized,2.1f,4.2f);
                Log($"GUST {w.DisplayName} {pos} started={t.gust}");
            }
            if(t.stage==3 && w.IsOpeningBuildingDoor && room==t.home) t.doorBack=true;
            if(t.stage==3 && bed)
            {
                if(room!=t.home) { Log($"WRONG HOME {w.DisplayName} {t.home.InstanceId} -> {room.InstanceId}"); failed=true; }
                t.stage=4;
                t.rested=w.Stamina;
            }
            if(t.stage==4 && bed && w.Stamina>t.rested+5)
            {
                t.stage=5;
                Log($"RETURN {w.DisplayName} {room.InstanceId} stamina={w.Stamina:F1} food={w.Satiety:F1}");
            }
            var state=(t.stage,w.CurrentState,room,w.ActiveWorkStationKind,w.IsOpeningBuildingDoor,w.IsWindTumbling);
            if(sample || state!=t.last)
            {
                var a=w.Agent;
                var nav=a.enabled && a.isOnNavMesh?$"{a.pathStatus} to={a.destination}":"inside/off";
                Log($"{w.DisplayName} {t.stage}/{w.CurrentState}/{room?.BuildingId}/{w.ActiveWorkStationKind}/{w.IsOpeningBuildingDoor} {pos} stamina={w.Stamina:F1} food={w.Satiety:F1} wind={w.IsWindTumbling} {nav}");
                t.last=state;
            }
        }
    }
}
#endif
