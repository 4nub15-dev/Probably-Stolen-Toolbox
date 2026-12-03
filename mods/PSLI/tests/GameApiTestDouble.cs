// Test doubles only. Production is compiled separately against the supplied game DLL.
using System.Text.Json;
public interface IMod { void Init(ModManifest m); void OnEnable(); void OnDisable(); }
public class ModManifest { public string ID="ps_livestock_identifier"; }
public class ModLog { public static List<string> Messages=new(); public ModLog(ModManifest m){} public void Log(string s)=>Messages.Add(s); public void Warning(string s)=>Messages.Add(s); }
public class ConfigEntry<T> { public T Value; }
public class ModConfig {
 public Dictionary<string,ConfigEntry<bool>> Entries=new();
 public ConfigEntry<bool> Define(string key,bool value,string section,Func<string> name,Func<string> tooltip=null,bool restart=false) { if(!Entries.ContainsKey(key))Entries[key]=new(){Value=value}; return Entries[key]; }
}
public static class ModHelper {
 public static ModConfig Config=new();
 public static string ModFolder;
 public static string GetModFolder(string id)=>ModFolder;
 public static ModConfig GetConfig(string id)=>Config;
 public static string GetModData(string mod,string key,string fallback="")=>throw new Exception("Mod must not call GetModData.");
 public static void SetModData(string mod,string key,string value)=>throw new Exception("Mod must not call SetModData.");
}
public static class ModHook {
 public static event Action<RichTextBuilder,GameItem> OnCreateTooltipLate;
 public static event Action OnGameLoadedLate,OnGoingSleepEarly,OnGoingSleepLate,OnWakingUpLate,OnShutterOpenedEarly,OnShutterClosedLate;
 public static event Action<List<GameItem>> OnPlaceInventorInventoryItemLate;
 public static RichTextBuilder Tooltip(GameItem i){var b=new RichTextBuilder();OnCreateTooltipLate?.Invoke(b,i);return b;}
 public static void Load()=>OnGameLoadedLate?.Invoke();
 public static void NightStart()=>OnGoingSleepEarly?.Invoke();
 public static void NightEnd()=>OnGoingSleepLate?.Invoke();
 public static void Wake()=>OnWakingUpLate?.Invoke();
 public static void Place(List<GameItem> items)=>OnPlaceInventorInventoryItemLate?.Invoke(items);
 public static void ShutterOpen()=>OnShutterOpenedEarly?.Invoke();
 public static void ShutterClose()=>OnShutterClosedLate?.Invoke();
}
public class TagState {
 public string text; public int valueInt; public bool valueEnabled;
 public string GetString()=>text;
 public TagState Enable(){valueEnabled=true;return this;}
 public TagState SetString(string s){text=s;return this;}
 public TagState SetInt(int i){valueInt=i;return this;}
}
public class TagSystem { public Dictionary<string,TagState> dict=new(); }
public class GameInventory { public GameItem childItem; }
public class GameSlotInventory:GameInventory {}
public class SlotMarker {}
public class GameItem {
 public string identifier="rat"; public int uniqueId;
 public bool Owned { get=>state.dict.GetValueOrDefault("IS_OWNED_TAG")?.valueEnabled==true; set { if(!state.dict.ContainsKey("IS_OWNED_TAG"))state.dict["IS_OWNED_TAG"]=new();state.dict["IS_OWNED_TAG"].valueEnabled=value; } }
 public GameItem(){Owned=true;}
 public TagSystem modifiedState=>state;
 public static int GetUidCalls,TagWrites;
 public TagSystem state=new(); public Action<GameItem,GameInventory,SlotMarker> onCycleEndSlotItemFunc;
 public GameSlotInventory TrapSlot;
 public GameGridInventory TankGrid;
 public int GetUniqueID(){GetUidCalls++;if(uniqueId==0)uniqueId=++PlayerStore.Instance.currentUniqueId;return uniqueId;}
 public bool IsTag(string s)=>state.dict.TryGetValue(s,out var t)&&t.valueEnabled;
 public GameItem ModifyTag(string s,Action<TagState> action,bool skipValidate=false){TagWrites++;if(!state.dict.ContainsKey(s))state.dict[s]=new();action(state.dict[s]);return this;}
}
public class PlayerStore {
 public static PlayerStore Instance; public static bool HasInstance=>Instance!=null;
 public int saveSlotId=4,currentUniqueId=10000;public string runID="test-run";
 public Dictionary<string,string> modData=new();public List<GameItem> items=new();
 public string mainInvJSON,backInvJSON,hiddenInvJSON,showcaseInvJSON,soldInvJSON,hirelingInvJSON,vendingMachineInvJSON,vendingFountainInvJSON,trashcanInvJSON,docInvJSON,cassettePlayerInvJSON;
 public List<GameItem> FindAllItem(bool isOwn=true)=>items.Where(i=>!isOwn||i.Owned).ToList();
}
public class StoreStation { public static StoreStation Instance=new();public int dayCounter=48;public static int GetDayCounter()=>Instance.dayCounter; }
public static class GeneralHelper {public static bool IsItemOwned(GameItem i)=>i.Owned;}
public static class RatTrap {public static GameSlotInventory GetTrapSlot(GameItem trap)=>trap.TrapSlot;}
public static class RenderHandler {public enum ColorPalette {None=-1,Gray=8950922}}
public class RichTextBuilder {
 public List<(string text,RenderHandler.ColorPalette color)> Lines=new();
 public RichTextBuilder AddLine(string text=null,bool ignoreEmpty=true,RenderHandler.ColorPalette color=RenderHandler.ColorPalette.None,bool bold=false,bool italic=false,bool underline=false,bool strikethrough=false,RenderHandler.ColorPalette backgroundColor=RenderHandler.ColorPalette.None,RenderHandler.ColorPalette underlineColor=RenderHandler.ColorPalette.None,RenderHandler.ColorPalette strikethroughColor=RenderHandler.ColorPalette.None){Lines.Add((text,color));return this;}
}
public class SaveState {public List<SaveItemNode> saveItems=new();}
public class SaveItemNode {public string identifier;public int uniqueId;public long uuid;}
namespace UnityEngine {
 public static class JsonUtility {
  private static readonly JsonSerializerOptions Options=new(){IncludeFields=true};
  public static string ToJson(object obj)=>JsonSerializer.Serialize(obj,obj.GetType(),Options);
  public static T FromJson<T>(string s)=>JsonSerializer.Deserialize<T>(s,Options);
 }
}

public class NewGameData { public static NewGameData Instance=new();public int saveSlot=4;public string saveFile; }
public static class SaveFiles {
 public static string Slot(int slot)=>"save_"+slot+".es3";
 public static string AbsolutePath(string relative)=>System.IO.Path.Combine(UnityEngine.Application.persistentDataPath,relative);
 public static string ResolveLoadFile(NewGameData data)=>data.saveFile!=null&&File.Exists(AbsolutePath(data.saveFile))?data.saveFile:Slot(data.saveSlot);
}
namespace UnityEngine {
 public enum LogType { Error, Assert, Warning, Log, Exception }
 public class Object {
  public static void DontDestroyOnLoad(Object item) { }
  public static void Destroy(Object item) { if(item is GameObject game)game.Active=false; }
 }
 public class Component : Object { public GameObject gameObject; }
 public class MonoBehaviour : Component { }
 public class GameObject : Object {
  public bool Active=true;
  public readonly string Name;
  public static readonly List<GameObject> Instances=new();
  public readonly List<Component> Components=new();
  public GameObject(string name){Name=name;Instances.Add(this);}
  public T AddComponent<T>() where T:Component,new(){var result=new T(){gameObject=this};Components.Add(result);return result;}
  public static void TickAll(){
   foreach(var g in Instances.Where(x=>x.Active))
    foreach(var c in g.Components){
     var callback=c.GetType().GetMethod("Update",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
     callback?.Invoke(c,null);
    }
  }
 }
 public static class Time { public static int frameCount=1; public static float unscaledTime=0f; }
 public static class Application {
  public static string persistentDataPath=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"PSLI-native-not-created");
  public delegate void LogCallback(string condition,string stackTrace,LogType type);
  public static event LogCallback logMessageReceived;
  public static void Emit(string text,LogType type=LogType.Log)=>logMessageReceived?.Invoke(text,"",type);
 }
}

// API surface used by the fish observer. Existing tests remain available.
public class GameGridInventory : GameInventory { public List<GameItem> childItems = new(); }
public static class MachineRAS {
 public const string RAS_TAG = "RAS_TAG";
 public static GameGridInventory GetTankGrid(GameItem machine) => machine.TankGrid;
}
public class FishSpecies {
 public string speciesID, roeIdentifier;
 public int[] stageStartDays;
 public bool CanBreed;
 public static readonly Dictionary<string, FishSpecies> All = new() {
  {"FISH_TILAPIA", new() {speciesID="FISH_TILAPIA",roeIdentifier="tilapia_roe",stageStartDays=new[]{0,1,3,5,8,13},CanBreed=true}},
  {"FISH_GUTTER_TILAPIA", new() {speciesID="FISH_GUTTER_TILAPIA",roeIdentifier="gutter_tilapia_roe",stageStartDays=new[]{0,1,3,6,10,16},CanBreed=true}},
  {"FISH_GRAFT_TILAPIA", new() {speciesID="FISH_GRAFT_TILAPIA",roeIdentifier="graft_tilapia_roe",stageStartDays=new[]{0,1,3,5,8,13},CanBreed=true}},
  {"FISH_EEL", new() {speciesID="FISH_EEL",stageStartDays=new[]{0,0,0,5,10,18}}},
  {"FISH_ELECTRIC_EEL", new() {speciesID="FISH_ELECTRIC_EEL",stageStartDays=new[]{0,0,0,5,10,18}}},
  {"FISH_STURGEON", new() {speciesID="FISH_STURGEON",stageStartDays=new[]{0,0,0,10,18,34}}}
 };
}