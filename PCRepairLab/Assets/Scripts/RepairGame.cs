using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace PcFixLab
{
    public enum GameScreen { Menu, Workshop, Completed, Finished, Failed }
    public sealed partial class RepairGame : MonoBehaviour
    {
        public WorkshopWorld World {get;private set;}
        public CareerProfile Profile {get;private set;}
        public SimulationSession Session {get;private set;}
        GameScreen screen=GameScreen.Menu;
        public event Action<GameScreen> StateChanged;
        public event Action<OperationResult> OperationCompleted;
        public GameScreen Screen {get=>screen;private set{if(screen==value)return;screen=value;StateChanged?.Invoke(value);}}
        public Interactable Selected {get;private set;}
        const float W=1440,H=900;
        ICareerRepository repository;WorkshopAudio workshopAudio;OrbitCameraRig orbit;PartPlacementController placement;RuntimeMetrics metrics;
        bool paused,showHelp,showCredits,smokeMode,soundOn=true,confirmReset;
        [NonSerialized] bool initialized;
        string overlay="",toast="",testResult="Sin prueba de arranque.",verificationPath;
        float toastUntil,saveClock;
        float uiScale,uiOffsetX,uiOffsetY;
        PartKind shopKind;
        Interactable hovered;
        Font font;Texture2D circle;
        readonly Dictionary<string,GUIStyle> styles=new Dictionary<string,GUIStyle>();
        readonly Color ink=new Color(.88f,.93f,.92f),muted=new Color(.51f,.63f,.65f),mint=new Color(.36f,.88f,.74f),orange=new Color(1,.62f,.36f);
        readonly Color panel=new Color(.035f,.065f,.082f,.97f),line=new Color(.14f,.23f,.25f);
        ContractDefinition Contract=>Session?.Contract;
        bool Modal=>paused||showHelp||showCredits||overlay!=""||confirmReset;
        void OnEnable(){initialized=false;}
        void Start(){InitializeGame();}
        void InitializeGame()
        {
            // Unity pierde modelos C# no serializables al recargar scripts en Play Mode.
            // Reconstruir la vista y restaurar el guardado evita referencias a perfiles y diccionarios perdidos.
            foreach(var previous in FindObjectsByType<WorkshopWorld>(FindObjectsSortMode.None))
            {previous.gameObject.SetActive(false);Destroy(previous.gameObject);}
            foreach(var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if(camera.gameObject.name=="Camera · orbital de taller"&&camera.transform.parent==null)
                {camera.gameObject.SetActive(false);Destroy(camera.gameObject);}
            styles.Clear();if(font!=null)Destroy(font);if(circle!=null)Destroy(circle);
            paused=false;showHelp=false;showCredits=false;overlay="";confirmReset=false;Time.timeScale=1;Screen=GameScreen.Menu;Session=null;Selected=null;hovered=null;
            var args=Environment.GetCommandLineArgs();smokeMode=Array.IndexOf(args,"--smoke-test")>=0;
#if UNITY_EDITOR
            smokeMode|=UnityEditor.SessionState.GetBool("PcFixLab.RunVerification",false);
            UnityEditor.SessionState.SetBool("PcFixLab.RunVerification",false);
#endif
            int oi=Array.IndexOf(args,"--verify-output");
            verificationPath=oi>=0&&oi+1<args.Length?args[oi+1]:Path.GetFullPath(Path.Combine(Application.dataPath,"..",Application.isEditor?"..":".","Verification"));
            font=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},18);circle=MakeCircle();
            World=new GameObject("U-iPC · modular workshop").AddComponent<WorkshopWorld>();World.Build();World.InitializeParts();
            workshopAudio=GetComponent<WorkshopAudio>();if(workshopAudio==null)workshopAudio=gameObject.AddComponent<WorkshopAudio>();workshopAudio.Initialize();
            orbit=GetComponent<OrbitCameraRig>();if(orbit==null)orbit=gameObject.AddComponent<OrbitCameraRig>();orbit.ResetView();
            placement=GetComponent<PartPlacementController>();if(placement==null)placement=gameObject.AddComponent<PartPlacementController>();placement.Initialize(this);
            metrics=GetComponent<RuntimeMetrics>();if(metrics==null)metrics=gameObject.AddComponent<RuntimeMetrics>();
            repository=new PlayerPrefsCareerRepository();
            LoadCareer();
            if(Session!=null)World.BindSession(Session);
            initialized=true;
            if(smokeMode)StartCoroutine(SmokeTest());
        }
        void LoadCareer()
        {if(smokeMode){Profile=new CareerProfile();return;}Profile=repository.Load(out var active);Session=active;}
        bool saveWarning;
        void Save(){if(smokeMode||repository==null)return;try{repository.Save(Profile,Session);saveWarning=false;}catch(PlayerPrefsException){if(!saveWarning){saveWarning=true;Notify("El perfil de Windows no permite guardar. La partida seguirá en memoria.");Debug.LogWarning("U-iPC: guardado no disponible por permisos del perfil.");}}}
        void OnApplicationQuit(){Save();}
        void OnDestroy(){Save();Time.timeScale=1;}
        void Update()
        {
            if(!initialized){InitializeGame();return;}
            if(World==null)return;
            metrics.Sample();workshopAudio.SetMuted(!soundOn);
            placement.Tick(Screen==GameScreen.Workshop&&!Modal,IsOverUi());
            if(Input.GetKeyDown(KeyCode.M)&&!Modal)BeginPlacement();
            if(Input.GetKeyDown(KeyCode.Escape))
            {if(overlay!="")overlay="";else if(showHelp)showHelp=false;else if(showCredits)showCredits=false;else if(confirmReset)confirmReset=false;else if(Screen==GameScreen.Workshop)paused=!paused;}
            if(Input.GetKeyDown(KeyCode.H))showHelp=!showHelp;
            if(Input.GetKeyDown(KeyCode.R)&&!Modal)ResetCamera();
            Time.timeScale=Modal?0:1;
            if(Screen==GameScreen.Workshop&&!Modal)
            {
                Session.Tick(Time.unscaledDeltaTime);saveClock+=Time.unscaledDeltaTime;
                if(saveClock>=10){saveClock=0;Save();}
                if(Session.Status==JobStatus.Failed){Screen=GameScreen.Failed;World.StopFans();Save();}
                if(!IsOverUi())
                {

                    var ray=World.SceneCamera.ScreenPointToRay(Input.mousePosition);
                    hovered=Physics.Raycast(ray,out RaycastHit hit,100)?hit.collider.GetComponentInParent<Interactable>():null;
                    if(Input.GetMouseButtonUp(0)&&hovered!=null&&!placement.Active)Select(hovered);
                }else hovered=null;
            }else hovered=null;
            Vector3 target=World.CameraTarget;if(Screen==GameScreen.Menu)target+=new Vector3(-.65f,.12f,0);
            orbit.Move(World.SceneCamera,target,Screen==GameScreen.Workshop&&!Modal&&!IsOverUi()&&!placement.Active);
        }
        Vector2 UiMouse()
        {float s=Mathf.Min(UnityEngine.Screen.width/W,UnityEngine.Screen.height/H);return new Vector2((Input.mousePosition.x-(UnityEngine.Screen.width-W*s)/2)/s,((UnityEngine.Screen.height-Input.mousePosition.y)-(UnityEngine.Screen.height-H*s)/2)/s);}
        bool IsOverUi(){var m=UiMouse();return m.x<320||m.x>1100||m.y<170||m.y>620;}
        public void Select(Interactable item){if(Screen!=GameScreen.Workshop)return;Selected=item;Play(SoundCue.Click);}
        public void StartWorkshop(){if(Session!=null&&Session.Status!=JobStatus.Delivered){Resume();return;}StartContract(Profile.Unlocked);}
        void StartContract(int level)
        {
            if(Session!=null&&(Session.Status==JobStatus.Active||Session.Status==JobStatus.Ready)){Notify("Ya hay un encargo activo. Continúa o cancélalo desde pausa.");return;}
            Session=new SimulationSession(Profile,level);BindSession();
        }
        void Resume(){BindSession();}
        void BindSession()
        {
            placement?.Cancel();World.BindSession(Session);Selected=null;paused=false;overlay="";ResetCamera();
            Screen=Session.Status==JobStatus.Delivered?GameScreen.Completed:Session.Status==JobStatus.Failed?GameScreen.Failed:GameScreen.Workshop;
            testResult=Session.Powered?(Session.BootProblem()??"POST correcto. Revisa estabilidad y entrega."):"Equipo apagado.";
            World.SetMonitor(testResult,Session.Powered);Save();
            Notify("Revisa el síntoma, diagnostica y respeta el presupuesto.");
        }
        void Execute(OperationResult result)
        {
            Notify(result.Message);Play(result.Success?SoundCue.Click:SoundCue.Error);
            World.SetPower(Session.Connected);World.SetCover(Session.CoverOpen);
            foreach(var p in World.Parts.Values)World.RefreshPart(p);
            if(!Session.Powered)World.StopFans();
            if(Session.Status==JobStatus.Delivered){Screen=GameScreen.Completed;overlay="";World.Customer.Celebrate();Play(SoundCue.Success);}
            if(Session.Status==JobStatus.Failed){Screen=GameScreen.Failed;overlay="";}
            OperationCompleted?.Invoke(result);Save();
        }
        public void RestartOrder(){if(Session==null||Session.Status==JobStatus.Delivered)return;Session=Session.Retry();BindSession();}
        public void NextOrder(){if(Session==null||Session.Status!=JobStatus.Delivered)return;Session=null;Screen=GameScreen.Menu;Save();}
        public void NewWorkshop(){Profile=new CareerProfile();Session=null;confirmReset=false;Screen=GameScreen.Menu;Save();}
        public bool ToggleConnection(){var r=Session.ToggleConnection();Execute(r);return r.Success;}
        public bool ToggleCover(){var r=Session.ToggleCover();Execute(r);return r.Success;}
        public bool Perform(RepairablePart part,RepairAction action)
        {
            if(action==RepairAction.Diagnose&&Contract.Difficulty!=Difficulty.Guided){Selected=part;overlay="tests";return true;}
            if(action==RepairAction.Replace){Selected=part;shopKind=part.Kind;overlay="shop";return true;}
            var r=new PartRepairCommand(part.Kind,action).Execute(Session);Execute(r);return r.Success;
        }
        public void PowerDown(){if(Session.Powered)RunTest();}
        public bool RunTest()
        {
            var r=Session.TestBoot();testResult=r.Message;Execute(r);World.SetMonitor(r.Message,Session.Powered);return r.Success;
        }
        void ResetCamera(){orbit?.ResetView();}
        void Notify(string s){toast=s;toastUntil=Time.unscaledTime+8;}
        public void ShowNotice(string s){Notify(s);}
        void Play(SoundCue cue){if(soundOn)workshopAudio?.Play(cue);}
        public bool InstallPhysically(RepairablePart part)
        {var r=new PartRepairCommand(part.Kind,RepairAction.Reinstall).Execute(Session);Execute(r);return r.Success;}
        void BeginPlacement()
        {if(placement.Active){placement.Cancel();Notify("Colocación cancelada.");return;}
         bool ok=placement.Begin(Selected as RepairablePart);Notify(ok?"MONTAJE 3D: mantén clic izquierdo y arrastra a la zona verde; suelta para montar. M cancela.":"Selecciona una pieza retirada que pueda volver a montarse. Apaga, desconecta y abre.");}
        IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(verificationPath,name+".png"));
            yield return null;yield return null;
        }
        IEnumerator SmokeTest()
        {
            Directory.CreateDirectory(verificationPath);yield return new WaitForSecondsRealtime(1);
            yield return Capture("01-campaign");
            bool passed=true;var notes=new List<string>();
            for(int i=0;i<12;i++)
            {
                Session=new SimulationSession(Profile,i);BindSession();
                Execute(Session.TestBoot());if(Session.Powered)Execute(Session.TestBoot());Execute(Session.ToggleConnection());Execute(Session.ToggleCover());
                for(int j=0;j<5;j++)
                {
                    var part=Session.Parts[j];if(part.IsHealthy)continue;
                    Execute(Session.Diagnose((PartKind)j,DiagnosticTool.Visual));
                    if(part.LooseCable)Execute(Session.Perform((PartKind)j,RepairAction.Reconnect));
                    if(part.Unseated)
                    {
                        Execute(Session.Perform((PartKind)j,RepairAction.Remove));
                        if(i==4&&j==0)
                        {
                            yield return new WaitForSecondsRealtime(.4f);Select(World.Parts[(PartKind)j]);
                            bool started=placement.Begin(World.Parts[(PartKind)j]);
                            bool rejected=started&&!placement.CompleteDrop()&&!part.IsInstalled;notes.Add((rejected?"PASS ":"FAIL ")+"Physics: outside drop rejected without installing");passed &= rejected;
                            started=placement.Begin(World.Parts[(PartKind)j]);
                            placement.MoveForVerification(World.Parts[(PartKind)j].MountedPosition);
                            yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
                            yield return Capture("06-montaje-trigger");
                            bool mounted=started&&placement.CompleteDrop()&&placement.TriggerEntries>0;
                            notes.Add((mounted?"PASS ":"FAIL ")+"Physics: Rigidbody + OnTriggerEnter + accepted drop");passed &= mounted;
                        }
                        else Execute(Session.Perform((PartKind)j,RepairAction.Reinstall));
                    }
                    Execute(Session.Diagnose((PartKind)j,part.CorrectTool));
                    if(part.IsFaulty)
                    {
                        Execute(Session.Perform((PartKind)j,RepairAction.Remove));
                        var item=PartCatalog.Items.Where(it=>Session.Contract.Compatible(it,(PartKind)j)).OrderBy(it=>it.Price).First();
                        if(Profile.Stock(item.Id)==0)Execute(Session.Buy(item.Id));
                        Execute(Session.Perform((PartKind)j,RepairAction.Replace,item.Id));
                    }
                    if(part.HasDust)Execute(Session.Perform((PartKind)j,RepairAction.Clean));
                    if(part.NeedsPaste){Execute(Session.Perform((PartKind)j,RepairAction.Remove));Execute(Session.Perform((PartKind)j,RepairAction.ApplyPaste));Execute(Session.Perform((PartKind)j,RepairAction.Reinstall));}
                }
                if(i==0){paused=true;yield return Capture("09-pausa-audio");paused=false;Selected=World.Parts[PartKind.Memory];overlay="shop";shopKind=PartKind.Memory;yield return Capture("07-tienda");overlay="";}
                if(i==4){Selected=World.Parts[PartKind.Memory];overlay="tests";yield return Capture("08-diagnostico");overlay="";}
                if(i==0||i==4||i==8){yield return new WaitForSecondsRealtime(.4f);yield return Capture("world-"+i/4);if(i==8)yield return new WaitForSecondsRealtime(12);}
                Execute(Session.ToggleCover());Execute(Session.ToggleConnection());Execute(Session.TestBoot());
                if(Session.Contract.NeedsStress)Execute(Session.StressTest());Execute(Session.Deliver());
                bool ok=Session.Status==JobStatus.Delivered;passed &= ok;notes.Add((ok?"PASS ":"FAIL ")+(i+1)+" "+Session.Contract.Title);
            }
            yield return Capture("05-final-contract");
            metrics.Write(verificationPath);
            File.WriteAllLines(Path.Combine(verificationPath,"smoke-test-v2.txt"),notes);
            Debug.Log("UIPC SMOKE: "+(passed?"PASSED":"FAILED")+" · 12 contracts");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit(passed?0:2);
#endif
        }
    }
}
