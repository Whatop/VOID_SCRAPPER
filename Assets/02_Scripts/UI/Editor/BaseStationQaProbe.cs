using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Object = UnityEngine.Object;

// Base/station adapter for the existing isolated-save/native-input recorder.
// Does not start, modify, or validate any boss encounter.
public static partial class BaseStationQaProbe
{
    const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly Type Harness = typeof(DefenseOverseerQaProbe);
    static object Q(string name) => Harness.GetField(name, Static).GetValue(null);
    static void Set(string name, object value) => Harness.GetField(name, Static).SetValue(null,value);
    static object Call(string name, params object[] values) => Harness.GetMethod(name,Static).Invoke(null,values);
    static IEnumerable<float> Steps(string name, params object[] values) => (IEnumerable<float>)Call(name,values);
    static object Get(object owner,string name) => Call("Get",owner,name);
    static void Field(object owner,string name,object value) => EnemyRosterRenderProbe.Set(owner,name,value);
    static object Invoke(object owner,string name,params object[] args) => EnemyRosterRenderProbe.Call(owner,name,args);
    static void Note(string value) => Call("Note",value);
    static void Require(bool value,string message) { if(!value)throw new Exception(message); Note("PASS "+message); }
    static string Dir => (string)Harness.GetProperty("Dir",Static).GetValue(null);
    static PlayerHealth Player => (PlayerHealth)Q("player");
    static Camera View => (Camera)Q("camera");
    static string label="setup";
    static Transform aim;
    static bool firing;
    static double nextSample;
    static readonly List<string> telemetry=new List<string>{"case,realtime,gametime,hp,x,y,control,invincible,floor,pause,aim"};
    public static void Run()
    {
        string group="Initial";var args=Environment.GetCommandLineArgs();
        for(int i=0;i<args.Length-1;i++)if(args[i]=="-baseStationGroup")group=args[i+1];
        DefenseOverseerQaProbe.RunScenario(typeof(BaseStationQaProbe),"Logs/BaseStationPass/",group);
    }
    [MenuItem("VOID SCRAPPER/Blockout/Run Recorded QA")]
    public static void RunBlockout()
    {
        string group="BlockoutInitial";var args=Environment.GetCommandLineArgs();
        for(int i=0;i<args.Length-1;i++)if(args[i]=="-blockoutGroup")group=args[i+1];
        if (group.StartsWith("BlockoutFollowup")) BaseStationBlockout.InspectFollowup(group);
        DefenseOverseerQaProbe.RunScenario(typeof(BaseStationQaProbe),group.StartsWith("BlockoutFollowup")?"Logs/BaseStationFollowup/":group.StartsWith("BlockoutUI")?"Logs/BaseStationUI/":group.StartsWith("BlockoutArt")?"Logs/BaseStationModularArt/":"Logs/BaseStationBlockout/",group);
    }
    public static string State()=>label;
    public static void RunProduction()
    {
        string group="ProductionUIFinal";var args=Environment.GetCommandLineArgs();
        for(int i=0;i<args.Length-1;i++)if(args[i]=="-productionGroup")group=args[i+1];
        if(!group.StartsWith("Production"))throw new ArgumentException("Production group required");
        DefenseOverseerQaProbe.RunScenario(typeof(BaseStationQaProbe),"Logs/BaseStationProduction/",group);
    }
    public static void DriveCombat() { }
    static void Keys(params Key[] keys)=>Call("Keys",(object)keys);
    static void StopInput(){Keys();firing=false;aim=null;Set("desiredFire",false);Set("desiredDash",false);}
    public static void SampleCombat()
    {
        var qa=(Keyboard)Q("qaKeyboard");
        if(InputSystem.devices.OfType<Keyboard>().Any(k=>k!=qa&&k.escapeKey.isPressed))
        {StopInput();Note("USER ESCAPE: cancelled; no automatic retry");throw new OperationCanceledException("User Escape");}
        if(Player==null)return;
        if(aim!=null&&View!=null)Set("desiredAim",(Vector2)View.WorldToScreenPoint(aim.position));
        if(firing){Set("walking",true);Set("desiredFire",true);}
        if(EditorApplication.timeSinceStartup>=nextSample)
        {
            nextSample=EditorApplication.timeSinceStartup+.25;
            Vector3 p=Player.transform.position;
            telemetry.Add(label+","+Time.realtimeSinceStartupAsDouble+","+Time.time+","+Player.CurrentHp+","+p.x+","+p.y+","+Player.GetComponent<PlayerController2D>().ControlEnabled+","+Player.IsInvincible+","+Player.MinimumHealthFloor+","+GameplayPauseManager.IsPaused+","+(aim!=null?aim.name:"none"));
            File.WriteAllLines(Dir+"base-station-telemetry.csv",telemetry);
        }
    }
    static void Capture(string name)
    {
        Canvas.ForceUpdateCanvases();
        foreach(var t in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))t.ForceMeshUpdate();
        Call("Capture",name);
        if (SessionState.GetString("DefenseOverseerQA.Group", "").StartsWith("BlockoutUI") || SessionState.GetString("DefenseOverseerQA.Group", "").StartsWith("Production")) DumpUiBounds(name);
    }
    static IEnumerable<float> Navigate(Vector3 target,float seconds=15)
    {
        Set("walking",true);double end=EditorApplication.timeSinceStartup+seconds;
        while(!Player.IsDead&&Vector2.Distance(Player.transform.position,target)>.15f&&EditorApplication.timeSinceStartup<end)
        {Call("SetMove",(Vector2)(target-Player.transform.position));yield return .04f;}
        Keys();yield return .2f;
        Note("INPUT navigation distance="+Vector2.Distance(Player.transform.position,target)+" hp="+Player.CurrentHp);
    }
    static void FixtureMove(Vector3 point)
    {StopInput();Call("SetupMove",point);Note("FIXTURE relocation outside normal-input acceptance: "+point);}
    static IEnumerable<float> StartRun(int seed)
    {
        var result=Object.FindFirstObjectByType<RunResultPanelUI>(FindObjectsInactive.Include);
        if((Player!=null && Player.IsDead) || (result!=null && ((GameObject)Get(result,"panelRoot")).activeInHierarchy))
        {foreach(var d in BlockoutDeathResult())yield return d;}
        StopInput();Set("desiredAim",new Vector2(479,269));yield return .3f;
        SceneFlowManager.Instance.LoadSettlement();foreach(var d in Steps("Scene","Settlement"))yield return d;
        foreach(var d in Steps("Dialogue"))yield return d;
        Set("desiredAim",new Vector2(479,269));yield return .3f;
        UnityEngine.Random.InitState(seed);RunManager.Instance.StartNewRun(WeaponTreeType.MachineGun,ExpeditionDepth.Normal);
        if(productionFixtureDepth!=ExpeditionDepth.Normal)
        {
            RunManager.Instance.CurrentRun.PrepareNextRegion(productionFixtureDepth,RunManager.Instance.CurrentRun.SeaRegionType);
            Note("GENERATION-ONLY FIXTURE: precombat RunContext region="+productionFixtureDepth+"; seeded access, no boss encounter exercised or natural unlock claim");
        }
        if(SessionState.GetString("DefenseOverseerQA.Group","").StartsWith("Blockout"))
        {
            GameStateManager.Instance.ChangeState(GameState.ExpeditionLoading);
            EditorSceneManager.LoadSceneInPlayMode(BaseStationBlockout.ScenePath,new LoadSceneParameters(LoadSceneMode.Single));
            GameStateManager.Instance.ChangeState(GameState.Expedition);
        }
        else SceneFlowManager.Instance.LoadExpedition();
        foreach(var d in Steps("Scene","Expedition"))yield return d;
        Call("Ready");foreach(var d in Steps("Dialogue"))yield return d;
        Set("walking",true);ShopStructure.ResetGlobalHostility(true);
        Note("SETUP isolated fresh-save depth="+RunManager.Instance.CurrentRun.ExpeditionDepth+"; MG production ship="+RunManager.Instance.CurrentRun.SelectedShipId+
            " HP="+Player.CurrentHp+" armor="+Player.GetComponent<PlayerArmor>().CurrentArmor+" no equipment injection; state-aware input driver; no boss activation");
        File.WriteAllText(Dir+"run-"+seed+".json",JsonUtility.ToJson(RunManager.Instance.CurrentRun,true));
        if(SessionState.GetString("DefenseOverseerQA.Group","").StartsWith("Production")) ProductionPlacementEvidence(seed);
    }
    public static IEnumerable<float> Check()
    {
        foreach(var d in Steps("Until",(Func<bool>)(()=>PermanentProgress.Instance!=null&&SceneFlowManager.Instance!=null),"Boot owners",80f))yield return d;
        if(SessionState.GetString("DefenseOverseerQA.Group","").StartsWith("Blockout") || SessionState.GetString("DefenseOverseerQA.Group","").StartsWith("Production"))
        {foreach(var d in BlockoutChecks())yield return d;yield break;}
        if(SessionState.GetString("DefenseOverseerQA.Group","").StartsWith("Status"))
        {foreach(var d in StatusChecks())yield return d;yield break;}
        if(SessionState.GetString("DefenseOverseerQA.Group","").StartsWith("Edges"))
        {foreach(var d in Edges())yield return d;yield break;}
        foreach(var d in StartRun(74101))yield return d;
        label="station-approach";Call("BeginRecording",label);
        var shop=Object.FindFirstObjectByType<ShopStructure>();Require(shop!=null,"actual generated full station");
        var trade=Object.FindFirstObjectByType<ShopTradeUI>(FindObjectsInactive.Include);
        FixtureMove(shop.PortalArrivalPoint.position+Vector3.down*2.5f);yield return .5f;Capture("01-station-approach");
        foreach(var d in Navigate(shop.PortalArrivalPoint.position))yield return d;
        Require(shop.CanUseService(Player.gameObject),"normal WASD enters service rectangle");
        Require(!trade.IsOpen,"arrival does not automatically open shop");Capture("02-service-prompt");yield return .15f;
        foreach(var d in Steps("PressInteract"))yield return d;
        Require(trade.IsOpen&&GameplayPauseManager.IsPaused,"real F opens existing paused trade UI");Capture("03-trade");yield return .15f;
        foreach(var d in Steps("ClickUi",(Button)Get(trade,"maintenanceTabButton")))yield return d;
        var maintenance=(ShopMaintenanceBayUI)Get(trade,"maintenanceBayUI");Require(maintenance.IsOpen,"real pointer opens maintenance");Capture("04-maintenance");yield return .15f;
        foreach(var d in Steps("ClickUi",(Button)Get(maintenance,"exitButton")))yield return d;
        foreach(var d in Steps("ClickUi",(Button)Get(trade,"exitButton")))yield return d;
        Require(!trade.IsOpen&&!GameplayPauseManager.IsPaused,"normal close releases pause");
        foreach(var d in Navigate(shop.PortalArrivalPoint.position+Vector3.down*2.5f))yield return d;
        Require(!shop.CanUseService(Player.gameObject),"normal departure leaves service");Capture("05-departure");yield return .15f;
        Call("EndRecording");

        label="station-state-fixtures";Call("BeginRecording",label);
        FixtureMove(shop.PortalArrivalPoint.position);yield return .4f;
        shop.TakeDamage(1);Note("FIXTURE authoritative 1 shield damage for recoverable Warning; not normal-input combat");yield return .4f;
        Require(shop.CurrentState==ShopStructureState.Warning&&shop.CanUseService(Player.gameObject),"Warning permits service");Capture("06-warning");yield return 6.3f;
        Require(shop.CurrentState==ShopStructureState.Neutral,"Warning recovers normally");Capture("07-warning-recovered");yield return .15f;
        foreach(var d in Steps("PressInteract"))yield return d;
        Require(trade.IsOpen,"service reopened");
        FixtureMove(shop.transform.position);yield return .2f;
        Require(!trade.IsOpen&&!GameplayPauseManager.IsPaused,"outside-area invalidation closes UI and releases pause");
        trade.Open(shop,Player.gameObject);Require(!trade.IsOpen,"direct UI body bypass rejected");
        FixtureMove(shop.PortalArrivalPoint.position);yield return .2f;
        foreach(var d in Steps("PressInteract"))yield return d;
        float shield=shop.CurrentShield;ShopStructure.SetGlobalHostile();yield return .25f;
        Require(!trade.IsOpen&&!GameplayPauseManager.IsPaused,"shared hostility immediately releases trade/pause");
        Require(shop.CurrentShield==shield,"remote hostility preserves shield");Capture("08-hostile-intact");yield return .15f;
        shop.TakeDamage(shop.CurrentShield);Note("FIXTURE shield break");yield return .3f;Capture("09-hostile-shield-broken");yield return .15f;
        shop.TakeDamage(shop.CurrentBodyHp);Note("FIXTURE destruction retains existing death rewards");yield return .4f;
        Require(shop.IsDead&&!shop.CanUseService(Player.gameObject),"dead station rejects service");Capture("10-station-destroyed");yield return .15f;Call("EndRecording");

        foreach(var d in StartRun(74102))yield return d;
        var bases=Object.FindObjectsByType<FieldBaseController>(FindObjectsSortMode.None).OrderBy(b=>b.name).ToArray();
        Require(bases.Length>=2,"generated A and B bases");shop=Object.FindFirstObjectByType<ShopStructure>();
        foreach(var owner in bases.Take(2))
        {
            label=owner.name;Call("BeginRecording",label);
            var node=owner.GetComponentInChildren<FieldBaseSecurityNode>();var prison=(HarvestObjectHealth)Get(owner,"npcPrisonMachine");
            var guards=owner.GetComponentsInChildren<EnemyRoleController>().Where(r=>r.RoleType==EnemyRoleType.Defender).ToArray();
            var route=owner.GetComponentsInChildren<FieldBaseCargoRoute2D>().First();
            Note("GENERATED "+label+" guards="+guards.Length+" turrets="+owner.GetComponentsInChildren<BaseTurretController>().Length+" routes="+owner.GetComponentsInChildren<FieldBaseCargoRoute2D>().Length);
            FixtureMove(node.transform.position+Vector3.down*2);yield return .5f;Capture(label+"-power-online");yield return .15f;
            Keys(Key.F);double limit=EditorApplication.timeSinceStartup+6;
            while(!node.IsDisabled&&!Player.IsDead&&EditorApplication.timeSinceStartup<limit)yield return .05f;
            StopInput();Note("NORMAL INPUT node outcome disabled="+node.IsDisabled+" playerHp="+Player.CurrentHp);
            if(!node.IsDisabled){node.ForceDisable(false);Note("FIXTURE security shutdown after retained input attempt");}
            yield return .3f;
            Require(owner.IsSecurityOffline&&owner.GetComponentsInChildren<BaseTurretController>().All(t=>!t.PoweredOn),"shutdown powers off authored turrets");
            Require(guards.Any(g=>!g.GetComponent<EnemyHealth>().IsDead),"surviving guards remain alive");
            Capture(label+"-power-offline");yield return .15f;
            foreach(var path in owner.GetComponentsInChildren<FieldBaseCargoRoute2D>())
            {
                FixtureMove(path.GetEntryPosition()+Vector2.down*1.5f);yield return .3f;
                Capture(label+"-entrance-"+path.name);yield return .15f;
                foreach(var d in Navigate(path.GetEntryPosition(),4))yield return d;
            }
            FixtureMove(prison.transform.position+Vector3.down*2);yield return .5f;
            Require(owner.PortalAvailability==FieldBasePortalAvailability.Available,"pre-rescue actual generated station available");Capture(label+"-pre-rescue-available");yield return .15f;
            owner.ConfigurePortalDestination(owner.transform,Vector2.zero);Capture(label+"-pre-rescue-missing");yield return .2f;
            Require(owner.PortalAvailability==FieldBasePortalAvailability.MissingStation,"local placeholder rejected");
            owner.ConfigurePortalDestination(shop.PortalArrivalPoint,Vector2.zero);
            ShopStructure.SetGlobalHostile();yield return .2f;Capture(label+"-pre-rescue-hostile");yield return .15f;
            Require(owner.PortalAvailability==FieldBasePortalAvailability.HostileStation,"hostile destination explicitly unavailable");ShopStructure.ResetGlobalHostility(true);
            float hp=Player.CurrentHp;int completions=0;owner.ObjectiveCompleted+=_=>completions++;
            aim=prison.transform;firing=true;limit=EditorApplication.timeSinceStartup+12;
            while(prison!=null&&!prison.IsDead&&!Player.IsDead&&EditorApplication.timeSinceStartup<limit)yield return .05f;
            StopInput();Note("NORMAL INPUT prison outcome dead="+(prison==null||prison.IsDead)+" playerHp="+Player.CurrentHp);
            if(prison!=null&&!prison.IsDead){prison.TakeDamage(999);Note("FIXTURE prison destruction after retained input attempt");}
            yield return .25f;Capture(label+"-rescue-lock");yield return 3.2f;
            if(Player.IsDead)
            {
                Note("NORMAL DEATH during rescue with surviving guards; sequence and preparation not accepted");
                Capture(label+"-death-during-rescue");yield return 4;
                var result=Object.FindFirstObjectByType<RunResultPanelUI>(FindObjectsInactive.Include);
                foreach(var d in Steps("ClickUi",(Button)Get(result,"continueButton")))yield return d;
                foreach(var d in Steps("Scene","Settlement"))yield return d;
                Call("EndRecording");yield break;
            }
            Require(owner.IsPortalSpawned,"existing rescue flow completes preparation");
            Require(Player.GetComponent<PlayerController2D>().ControlEnabled,"normal rescue releases its input lock");
            Note("GUARDS during rescue health "+hp+" -> "+Player.CurrentHp+"; live="+guards.Count(g=>g!=null&&!g.GetComponent<EnemyHealth>().IsDead)+"; no invulnerability or health floor added");
            var portal=((GameObject)Get(owner,"activePortal")).GetComponent<FieldBaseTransferPortal>();
            Capture(label+"-portal-ready");yield return .15f;
            FixtureMove(portal.transform.position+Vector3.down*.5f);yield return .3f;
            foreach(var d in Steps("PressInteract"))yield return d;
            Require(Vector2.Distance(Player.transform.position,shop.PortalArrivalPoint.position)<.8f,"F transfers through existing portal owner");
            Require(!Object.FindFirstObjectByType<ShopTradeUI>(FindObjectsInactive.Include).IsOpen,"portal arrival does not open service");
            Capture(label+"-arrival");yield return .15f;Call("EndRecording");
        }
        StopInput();SceneFlowManager.Instance.LoadSettlement();foreach(var d in Steps("Scene","Settlement"))yield return d;
        Require(!Object.FindObjectsByType<FieldBaseTransferPortal>(FindObjectsSortMode.None).Any(),"normal scene unload removes base portals");
        Require(!GameplayPauseManager.IsPaused,"teardown has no service pause owner");Capture("99-teardown");yield return .2f;
    }
}
