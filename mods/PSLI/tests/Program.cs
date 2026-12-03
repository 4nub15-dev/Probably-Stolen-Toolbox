using PSLivestockIdentifier;
using UnityEngine;
static class Program {
 static int checks;
 static ModEntry mod;
 static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
 static GameItem Rat(int uid,string sex="MALE",int age=0,bool own=true){var r=new GameItem{uniqueId=uid,Owned=own,onCycleEndSlotItemFunc=(i,g,s)=>{}};r.ModifyTag("ANIMAL_SEXE_TAG",t=>t.SetString(sex));r.ModifyTag("ANIMAL_AGE_TAG",t=>t.SetInt(age));return r;}
 static void Start(params GameItem[] items){mod?.OnDisable();ModHelper.Config=new();ModLog.Messages.Clear();PlayerStore.Instance=new();ModHelper.ModFolder=Path.Combine(Path.GetTempPath(),"PSLI-tests",Guid.NewGuid().ToString("N"));StoreStation.Instance=new(){dayCounter=48};PlayerStore.Instance.items.AddRange(items);mod=new();mod.Init(new());mod.OnEnable();ModHook.Load();}
 static string Name(GameItem rat)=>ModHook.Tooltip(rat).Lines.FirstOrDefault(l=>l.color==RenderHandler.ColorPalette.None).text;
 static string DataPath()=>RatIdentityFileStore.PathFor(ModHelper.ModFolder,PlayerStore.Instance.saveSlotId,PlayerStore.Instance.runID);
 static RatIdentityData Data()=>JsonUtility.FromJson<RatIdentityData>(File.ReadAllText(DataPath()));
 static void Cycle(GameItem rat)=>rat.onCycleEndSlotItemFunc(rat,new(),new());
 static void Main(string[] args){
  var probe = new RatIdentityFileStore(Path.Combine(Path.GetTempPath(), "PSLI-tests", Guid.NewGuid().ToString("N")), 4, "probe");
  Directory.CreateDirectory(Path.GetDirectoryName(probe.RegistryPath));
  const string incomplete = "{\"schema\":1,\"runId\":\"probe\",\"slot\":4}";
  File.WriteAllText(probe.RegistryPath, incomplete);
  bool rejected = false;
  try { probe.LoadOrCreate(out _); } catch (System.Runtime.Serialization.SerializationException) { rejected = true; }
  Check(rejected && File.ReadAllText(probe.RegistryPath) == incomplete, "header-only registry rejected and preserved");
  var registry=new RatIdentityRegistry(new(){runId="r",slot=1});
  Check(registry.Assign(1,"MALE",48,0,"homebred").name=="m.48a","homebred name");
  Check(registry.Assign(2,"FEMALE",48,0,"homebred").name=="f.48a","separate female suffix");
  Check(registry.Assign(3,"MALE",48,6,"caught").name=="m.42z","caught age subtraction");
  Check(registry.Assign(4,"MALE",48,6,"unknown").name=="m.42y","unknown shares caught ledger");
  Check(registry.Assign(5,"MALE",48,6,"purchased").name=="m.42$a","purchased name");
  Check(registry.Assign(6,"MALE",48,6,"purchased").name=="m.42$b","second purchase");
  Check(registry.Assign(3,"MALE",99,0,"homebred").name=="m.42z","never rename existing UID");
  for(int i=0;i<60;i++)registry.Assign(100+i,"MALE",48,0,i%2==0?"homebred":"unknown");
  Check(registry.Data.rats.Select(r=>r.name).Distinct().Count()==registry.Data.rats.Count,"forward/backward collision safety and overflow");
  Check(RatIdentityRegistry.Letters(26,false)=="aa"&&RatIdentityRegistry.Letters(26,true)=="zz","alphabet extension");
  bool invalid=false;try{registry.Assign(9,"MALE",2,5,"unknown");}catch(ArgumentException){invalid=true;}Check(invalid,"invalid age not fabricated");
  var a=Rat(6001,age:6);var b=Rat(6002,age:6);Start(b,a);
  Check(Name(a)=="m.42z"&&Name(b)=="m.42y","bootstrap sorted by UID, not hover order");
  var tip=ModHook.Tooltip(a);Check(tip.Lines.Count==2&&tip.Lines[0].color==RenderHandler.ColorPalette.None&&tip.Lines[1]==("UID: 6001",RenderHandler.ColorPalette.Gray),"tooltip default name and grey UID");
  Check(!a.state.dict.Keys.Any(k=>k.StartsWith("PSRITM_"))&&PlayerStore.Instance.modData.Count==0,"no metadata or registry added to native state");
  a.ModifyTag("CUSTOM_NAME_TAG",t=>t.SetString("Atlas"));Name(a);Check(a.state.dict["CUSTOM_NAME_TAG"].GetString()=="Atlas","preserve custom names");
  string saved=File.ReadAllText(DataPath());mod.OnDisable();
  var loaded=Rat(6001,age:7);PlayerStore.Instance=new(){items=new(){loaded}};StoreStation.Instance.dayCounter=49;mod=new();mod.Init(new());mod.OnEnable();ModHook.Load();
  Check(Name(loaded)=="m.42z","save reload permanent name");
  var c=Rat(6003,age:7);PlayerStore.Instance.items.Add(c);Check(Name(c)=="m.42x","departed rat's suffix retained");
  var trader=Rat(7000,age:5,own:false);Start(trader);Check(Name(trader)==null&&PlayerStore.Instance.modData.Count==0,"seller rat has no allocated name");
  trader.Owned=true;trader.ModifyTag("BOUGHT_PRICE_TAG",t=>t.Enable().SetInt(120));Check(Name(trader)=="m.43$a","purchase observed immediately on hover");
  var mother=Rat(8000,"FEMALE",5);GameItem pup=null;
  mother.onCycleEndSlotItemFunc=(i,g,s)=>{pup=Rat(8001);pup.state.dict.Remove("ANIMAL_AGE_TAG");PlayerStore.Instance.items.Add(pup);ModHook.Place(new(){pup});};
  Start(mother);ModHook.NightStart();Cycle(mother);ModHook.NightEnd();
  Check(Name(pup)=="m.49a"&&Data().rats.Single(r=>r.uid==8001).origin=="homebred","birth observed before placement can label unknown, next-day date");
  StoreStation.Instance.dayCounter=49;ModHook.Wake();Check(Name(pup)=="m.49a","wake does not rename newborn");
  var trap=new GameItem{identifier="mouse_trap",uniqueId=9000,TrapSlot=new()};trap.ModifyTag("MOUSE_TRAP_TAG",t=>t.Enable());GameItem caught=null;
  trap.onCycleEndSlotItemFunc=(i,g,s)=>{caught=Rat(9001,age:6);trap.TrapSlot.childItem=caught;PlayerStore.Instance.items.Add(caught);};
  Start(trap);ModHook.NightStart();Cycle(trap);ModHook.NightEnd();Check(Name(caught)=="m.43z"&&Data().rats.Single(r=>r.uid==9001).origin=="caught","trap capture origin and next-day date");
  var unknownNewborn=Rat(9100);unknownNewborn.state.dict.Remove("ANIMAL_AGE_TAG");PlayerStore.Instance.items.Add(unknownNewborn);Check(Name(unknownNewborn)=="m.49z","missing native age means zero, unknown stays reverse");
  var oldCallback=trap.onCycleEndSlotItemFunc;mod.OnDisable();Check(trap.onCycleEndSlotItemFunc!=oldCallback,"disable restores original callback");
  mod.OnDisable();var starter=Rat(9200);PlayerStore.Instance=new(){runID="",saveSlotId=-1,items=new(){starter}};mod=new();mod.Init(new());mod.OnEnable();Check(Name(starter)==null&&PlayerStore.Instance.modData.Count==0,"no naming before InitialSave establishes run identity");PlayerStore.Instance.runID="initialized";PlayerStore.Instance.saveSlotId=9;Check(Name(starter)!=null,"new game naming starts after run initialization");
  var x=Rat(42);Start(x);PlayerStore.Instance=new(){runID="another-run",saveSlotId=8,items=new(){Rat(42,"FEMALE",3)}};StoreStation.Instance.dayCounter=12;ModHook.Load();Check(Name(PlayerStore.Instance.items[0])=="f.9z","slot/run isolation with reused UID");
  File.WriteAllText(DataPath(),"bad json");ModHook.Load();Check(Name(PlayerStore.Instance.items[0])==null&&File.ReadAllText(DataPath())=="bad json","corrupt registry retained, no renaming");
  var throwing=Rat(77);var deliberate=new InvalidOperationException("game failure");throwing.onCycleEndSlotItemFunc=(i,g,s)=>throw deliberate;Start(throwing);bool propagated=false;try{Cycle(throwing);}catch(InvalidOperationException e){propagated=ReferenceEquals(e,deliberate);}Check(propagated,"original game exception propagates unchanged");
  var dup1=Rat(88);var dup2=Rat(88);Start(dup1,dup2);Check(Name(dup1)==null&&Name(dup2)==null,"duplicate live UIDs not merged");
  var noUid=Rat(0);Start(noUid);int uidCounter=PlayerStore.Instance.currentUniqueId;int uidCalls=GameItem.GetUidCalls;int tagWrites=GameItem.TagWrites;PlayerStore.Instance.modData=null;ModHook.Load();Check(Name(noUid)==null&&ModHook.Tooltip(noUid).Lines.Single().text=="UID: unavailable","unassigned UID is deferred");Check(noUid.uniqueId==0&&PlayerStore.Instance.currentUniqueId==uidCounter&&GameItem.GetUidCalls==uidCalls&&GameItem.TagWrites==tagWrites&&PlayerStore.Instance.modData==null,"zero UID/counter/tags/null dictionary remain unchanged");
  noUid.uniqueId=9350;Check(Name(noUid)!=null&&GameItem.GetUidCalls==uidCalls,"name appears once the game itself supplies a UID");
  var immutable=Rat(101,"FEMALE",4);Start(immutable);string tagsBefore=JsonUtility.ToJson(immutable.state);var nativeData=PlayerStore.Instance.modData;tagWrites=GameItem.TagWrites;uidCalls=GameItem.GetUidCalls;for(int n=0;n<4;n++){Name(immutable);ModHook.Place(new(){immutable});ModHook.Load();}Check(tagsBefore==JsonUtility.ToJson(immutable.state)&&ReferenceEquals(nativeData,PlayerStore.Instance.modData)&&nativeData.Count==0&&GameItem.GetUidCalls==uidCalls&&GameItem.TagWrites==tagWrites,"hover/move/reload do not mutate serialized game state");
  var vanillaFixture=Path.Combine(Path.GetDirectoryName(ModHelper.ModFolder),"vanilla-sentinel-"+Guid.NewGuid().ToString("N")+".es3");File.WriteAllBytes(vanillaFixture,new byte[]{0,1,2,3,0,255});var vanillaBefore=File.ReadAllBytes(vanillaFixture);Name(immutable);ModHook.Place(new(){immutable});Check(File.ReadAllBytes(vanillaFixture).SequenceEqual(vanillaBefore),"native-save fixture bytes unchanged by observation and sidecar writes");
  var sourceRoot=ModHelper.ModFolder;var sourcePath=DataPath();var sourceBytes=File.ReadAllBytes(sourcePath);mod.OnDisable();ModHelper.ModFolder=Path.Combine(Path.GetTempPath(),"PSLI-tests",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(ModHelper.ModFolder);File.WriteAllText(Path.Combine(ModHelper.ModFolder,"identity-import.txt"),sourceRoot);PlayerStore.Instance.items=new(){Rat(101,"FEMALE",6)};StoreStation.Instance.dayCounter=49;mod=new();mod.Init(new());mod.OnEnable();Check(Name(PlayerStore.Instance.items[0])=="f.43z","new registry uses observed age without importing old folder");Check(File.Exists(DataPath())&&File.ReadAllBytes(sourcePath).SequenceEqual(sourceBytes),"new registry stays local and leaves the old registry untouched");
  Check(DataPath().StartsWith(Path.Combine(ModHelper.ModFolder,"GameSlot4"))&&DataPath().Contains("Run-"),"data stays in mod slot/run folder");var second=Rat(102,"FEMALE",5);PlayerStore.Instance.items.Add(second);Name(second);Check(File.Exists(DataPath()+".bak"),"atomic update retains previous backup");
  var runAPath=DataPath();mod.OnDisable();PlayerStore.Instance=new(){runID="same-slot-new-run",saveSlotId=4,items=new(){Rat(101,"FEMALE",2)}};StoreStation.Instance.dayCounter=48;mod=new();mod.Init(new());mod.OnEnable();Check(Name(PlayerStore.Instance.items[0])=="f.46z"&&DataPath()!=runAPath&&File.Exists(runAPath),"different playthrough in same slot has separate files and preserves old data");
  var mismatched=JsonUtility.ToJson(new RatIdentityData{runId="wrong",slot=4});File.WriteAllText(DataPath(),mismatched);ModHook.Load();Check(Name(PlayerStore.Instance.items[0])==null&&File.ReadAllText(DataPath())==mismatched,"wrong-run external file is not overwritten");
  string legacyJson=JsonUtility.ToJson(new RatIdentityData{runId="legacy-run",slot=6,rats=new(){new(){uid=333,name="m.12$b",origin="purchased",birthDay=12,firstSeenDay=17}}});mod.OnDisable();ModHelper.ModFolder=Path.Combine(Path.GetTempPath(),"PSLI-tests",Guid.NewGuid().ToString("N"));PlayerStore.Instance=new(){runID="legacy-run",saveSlotId=6,items=new(){Rat(333,age:5)}};PlayerStore.Instance.modData["ps_rat_identifier_tooltip:rat_identities_v1"]=legacyJson;StoreStation.Instance.dayCounter=18;var legacyDictionary=PlayerStore.Instance.modData;mod=new();mod.Init(new());mod.OnEnable();Check(Name(PlayerStore.Instance.items[0])=="m.13z"&&File.Exists(DataPath()),"old modData ignored while new external identity is assigned");Check(ReferenceEquals(legacyDictionary,PlayerStore.Instance.modData)&&legacyDictionary.Count==1&&legacyDictionary.Values.Single()==legacyJson,"legacy vanilla data preserved byte-for-byte, not removed");
  var failRoot=Path.Combine(Path.GetTempPath(),"PSLI-tests",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(failRoot);File.WriteAllText(Path.Combine(failRoot,"GameSlot4"),"blocks directory creation");mod.OnDisable();ModHelper.ModFolder=failRoot;PlayerStore.Instance=new(){items=new(){Rat(4444)}};mod=new();mod.Init(new());mod.OnEnable();Check(Name(PlayerStore.Instance.items[0])==null,"failed sidecar write does not display uncommitted name");
  var cage=new GameItem{identifier="animal_cage",uniqueId=444};Start(cage);PlayerStore.Instance.mainInvJSON=JsonUtility.ToJson(new SaveState{saveItems=new(){new(){identifier="animal_cage",uniqueId=444,uuid=69}}});
  Check(ModHook.Tooltip(cage).Lines.Single().text=="Cage #69","cage saved number preserved");
  ModHelper.Config.Entries["show_cage_uid"].Value=true;Check(ModHook.Tooltip(cage).Lines.Last().text=="Cage UID: 444","optional cage UID preserved");
  Console.WriteLine($"PASS: {checks} identity assertions. Simulated game API; no in-game execution claimed.");mod.OnDisable();int copyChecks=SnapshotTests.Run(args.Length>0?args[0]:null);Console.WriteLine($"TOTAL PASS: {checks+copyChecks} assertions.");
 }
}
