using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text.Json;
using ps_inventory_data_exporter;

sealed class FakeItem : GameItem
{
    internal List<GraphNodeStorage> Links;
    public override List<GraphNodeStorage> children => Links;
    private FakeItem() : base("unused") { }
    public override void Destroy() => throw new Exception("Mutation called");
    public override void Validate() => throw new Exception("Mutation called");
}
sealed class FakeNode : GraphNodeStorage
{
    public List<GraphNodeStorage> parents { get; } = new();
    public List<GraphNodeStorage> children { get; } = new();
    public void Validate() => throw new Exception("Mutation called");
    public bool MayHaveValidInventorySlot(GameItem i) => throw new Exception("Mutation called");
    public SlotMarker TryFindOneValidInventorySlot(GameItem i) => throw new Exception("Mutation called");
    public bool AddParent(GraphNodeStorage i) => throw new Exception("Mutation called");
    public bool RemoveParent(GraphNodeStorage i) => throw new Exception("Mutation called");
}
class Program
{
    static int checks;
    static void Check(bool okay,string name) { if(!okay)throw new Exception(name);checks++;Console.WriteLine("PASS "+name); }
    static object Blank(Type t) => FormatterServices.GetUninitializedObject(t);
    static void Set(object target, string name, object value)
    {
        for(Type t=target.GetType();t!=null;t=t.BaseType)
        {
            var f=t.GetField(name,BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly)
                ??t.GetField("<"+name+">k__BackingField",BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly);
            if(f!=null){f.SetValue(target,value);return;}
        }
        throw new Exception("Missing fixture field "+name);
    }
    static FakeItem Item(string identifier,int uid)
    {
        var i=(FakeItem)Blank(typeof(FakeItem));i.Links=new();
        Set(i,"identifier",identifier);Set(i,"uniqueId",uid);Set(i,"name",identifier);Set(i,"unitCount",1);
        Set(i,"state",new TagSystem());Set(i,"modifiedState",new TagSystem());
        var shape=new GridShapeBuilder(2,1);Set(shape,"data",new byte[]{1,0});
        Set(shape,"minX",3);Set(shape,"minY",4);Set(shape,"orientation",1);Set(shape,"flipped",true);
        Set(i,"shape",shape);Set(i,"modifiedShape",new GridShapeBuilder(shape));
        i.itemTypes=new List<string>{"livestock"};i.itemFeatures=new();return i;
    }
    static GameGridInventory Inventory(GraphNodeStorage parent,params GameItem[] items)
    {
        var inv=(GameGridInventory)Blank(typeof(GameGridInventory));
        Set(inv,"parent",parent);Set(inv,"items",new List<GameItem>(items));
        Set(inv,"inventoryShape",new GridShapeBuilder(10,10));inv.identifier="fixture_grid";
        foreach(var item in items)Set(item,"parentInventory",inv);
        return inv;
    }
    static TagState Tag(string key,bool enabled=false)
    {
        return new TagState(key,"fixture:"+key){valueEnabled=enabled,valueInt=0,valueFloat=1.2345678f,
            valueLong=9223372036854775000L,valueDouble=1.23456789012345,valueBool=false,valueString="raw\\\"\n🧀"};
    }
    static JsonElement Find(JsonElement root,int uid)
    {
        foreach(var r in root.GetProperty("inventoryItems").EnumerateArray())if(r.GetProperty("uniqueId").GetInt32()==uid)return r;
        throw new Exception("Record not found "+uid);
    }
    public static void Main()
    {
        FakeItem cageA=Item("animal_cage",100),cageB=Item("animal_cage",200),rat=Item("rat",51001),newborn=Item("rat",7000);
        FakeItem robot=Item("vacuum_robot",300),battery=Item("energy_credit",301),waste=Item("feces_small",302),soldRat=Item("rat",8000);
        rat.state.dict.Add("UNKNOWN_FUTURE_TAG",Tag("UNKNOWN_FUTURE_TAG"));
        rat.state.dict.Add("ANIMAL_PREGNANT_TAG",Tag("ANIMAL_PREGNANT_TAG",true));
        rat.modifiedState.dict.Add("UNKNOWN_EFFECTIVE_TAG",Tag("UNKNOWN_EFFECTIVE_TAG",true));
        var feature=(ItemFeature)Blank(typeof(ItemFeature));
        feature.valueStage=ItemFeature.ValueStage.Innate;
        feature.featureType=ItemFeature.FeatureType.Normale;rat.itemFeatures.Add(feature);
        var top=new FakeNode();var main=Inventory(top,cageA,cageB);top.children.Add(main);
        var windowA=new FakeNode();windowA.parents.Add(cageA);cageA.Links.Add(windowA);
        var gridA=Inventory(windowA,newborn,robot);windowA.children.Add(gridA);
        var windowB=new FakeNode();windowB.parents.Add(cageB);cageB.Links.Add(windowB);
        var gridB=Inventory(windowB,rat);windowB.children.Add(gridB);
        // A loop and two distinct robot inventories exercise graph deduplication and slot ownership.
        windowA.children.Add(windowA);
        var machineWindow=new FakeNode();machineWindow.parents.Add(robot);robot.Links.Add(machineWindow);
        GameGridInventory storage=Inventory(machineWindow,waste),power=Inventory(machineWindow,battery);
        machineWindow.children.Add(storage);machineWindow.children.Add(power);
        var soldRoot=new FakeNode();soldRoot.children.Add(Inventory(soldRoot,soldRat));
        var identities=new SavedIdentityIndex();
        identities.AddSource("mainInvJSON",new SaveState{saveItems=new List<SaveItemNode>{new SaveItemNode{identifier="rat",uniqueId=51001,uuid=81001,childItems=new List<long>(),childItemInventoryNode=new List<int>()}}});
        int before=rat.state.dict.Count;
        var snapshot=new RawInventoryCapture().CaptureGraph(new[]{rat},new Dictionary<string,GraphNodeStorage>{{"mainInvJSON",top},{"soldInvJSON",soldRoot}},identities);
        CultureInfo.CurrentCulture=new CultureInfo("fr-FR");
        snapshot["source"]="synthetic_fixture_not_live_game";
        string json=JsonCodec.Encode(snapshot);System.IO.Directory.CreateDirectory("verification/results");
        File.WriteAllText("verification/results/fixture-raw.json",json);
        using var document=JsonDocument.Parse(json);var root=document.RootElement;var r=Find(root,51001);
        Check(root.GetProperty("itemCount").GetInt32()==8,"graph captures nested and sold items missing from initial list");
        Check(root.GetProperty("dataQuality").GetProperty("captureComplete").GetBoolean(),"capture has no field-read errors");
        Check(r.GetProperty("saveUuid").GetInt64()==81001,"saved Rat # aligns by uniqueId");
        Check(r.GetProperty("saveInventorySource").GetString()=="mainInvJSON","saved ID retains inventory provenance");
        Check(Find(root,7000).GetProperty("saveUuid").ValueKind==JsonValueKind.Null,"unsaved newborn has no fabricated saved Rat #");
        Check(r.GetProperty("parentRecordIds")[0].GetString()==Find(root,200).GetProperty("recordId").GetString(),"live parent follows move into cage B, independent of saved mapping");
        Check(r.GetProperty("ancestorCageRecordIds")[0].GetString()==Find(root,200).GetProperty("recordId").GetString(),"rat cage ancestry follows observed graph");
        Check(Find(root,301).GetProperty("parentRecordIds")[0].GetString()==Find(root,300).GetProperty("recordId").GetString(),"machine battery and storage graph owners retained");
        Check(Find(root,8000).GetProperty("inventoryDisposition").GetString()=="historical","sold inventory separated from current inventory");
        Check(root.GetProperty("cleanerRecordIds").GetArrayLength()==1,"confirmed vacuum_robot ID indexed without filtering unknown items");
        var tag=r.GetProperty("state").GetProperty("UNKNOWN_FUTURE_TAG");
        Check(tag.EnumerateObject().Count()==9,"all nine raw TagState fields captured");
        Check(tag.GetProperty("valueLong").GetInt64()==9223372036854775000L,"64-bit raw storage preserved");
        Check(!tag.GetProperty("valueEnabled").GetBoolean()&&!tag.GetProperty("valueBool").GetBoolean(),"disabled and false raw slots retained");
        Check(r.GetProperty("state").GetProperty("ANIMAL_PREGNANT_TAG").GetProperty("valueEnabled").GetBoolean()&&!r.GetProperty("state").GetProperty("ANIMAL_PREGNANT_TAG").GetProperty("valueBool").GetBoolean(),"enabled marker is preserved separately from boolean value");
        Check(r.GetProperty("modifiedState").TryGetProperty("UNKNOWN_EFFECTIVE_TAG",out _),"modified tag state captured separately");
        Check(r.GetProperty("itemShape").GetProperty("data")[1].GetByte()==0&&r.GetProperty("itemShape").GetProperty("<orientation>k__BackingField").GetInt32()==1,"shape bytes including zeros and orientation retained");
        Check(r.GetProperty("itemModifiedShape").GetProperty("<minX>k__BackingField").GetInt32()==3,"both shapes exported");
        Check(r.GetProperty("itemFeatures")[0].GetProperty("valueStage").GetString()=="Innate"&&r.GetProperty("itemFeatures")[0].GetProperty("featureType").GetString()=="Normale","real ItemFeature enums serialize as quoted JSON strings");
        Check(rat.state.dict.Count==before&&!rat.state.dict.ContainsKey("ANIMAL_AGE_TAG"),"capture does not insert absent tags");
        Check(rat.parentInventory==gridB&&main.childItems.Count==2&&gridA.childItems.Count==2,"capture leaves live item placement unchanged");
        Check(root.GetProperty("dataQuality").GetProperty("graphNodes").GetInt32()<30,"cycle-safe graph traversal completes");
        using var edge=JsonDocument.Parse(JsonCodec.Encode(new object[]{double.NaN,float.PositiveInfinity,DateTime.MinValue.ToString("o"),"\ud800",-2.5,decimal.MaxValue}));
        Check(edge.RootElement[0].GetProperty("$number").GetString()=="NaN","non-finite raw numbers retain explicit representation");
        Check(edge.RootElement[4].GetDouble()==-2.5,"JSON numbers use invariant culture");
        var index=new SavedIdentityIndex();index.AddSource("mainInvJSON",new SaveState{saveItems=new List<SaveItemNode>{new SaveItemNode{identifier="rat",uniqueId=2,uuid=10}}});
        index.AddSource("soldInvJSON",new SaveState{saveItems=new List<SaveItemNode>{new SaveItemNode{identifier="rat",uniqueId=2,uuid=12}}});
        Check((long)index.Get(2,"rat")["uuid"]==12&&(bool)index.Get(2,"rat")["ambiguous"],"duplicate saved candidates preserve tooltip selection and ambiguity");
        Check(!root.TryGetProperty("rules",out _),"gameplay rules and calculations removed from exporter");
        var fixtures=new SavedIdentityIndex();fixtures.AddSource("trashcanInvJSON",new SaveState{saveItems=new List<SaveItemNode>{new SaveItemNode{identifier="trashcan",uniqueId=-102,uuid=0}}});
        Check((long)fixtures.Get(-102,"trashcan")["uuid"]==0,"negative fixture IDs and zero saved UUID remain valid");
        var unknown=Item("future_equipment",9000);Set(unknown,"state",null);
        var partial=new RawInventoryCapture().CaptureGraph(new[]{unknown},null,null);
        var partialQuality=(Dictionary<string,object>)partial["dataQuality"];
        Check(!(bool)partialQuality["captureComplete"]&&((List<object>)partialQuality["errors"]).Count>0,"missing raw state is explicitly reported as incomplete");
        var temporary=Path.Combine(Path.GetTempPath(),"pside-check-"+Guid.NewGuid().ToString("N"));
        try
        {
            string first=SnapshotFiles.Write(temporary,"11_04_12-00-00-GameDay48",json);
            string second=SnapshotFiles.Write(temporary,"11_04_12-00-00-GameDay48","{}");
            Check(first!=second&&File.ReadAllText(first)==json,"same-second exports never overwrite an earlier snapshot");
            Check(File.ReadAllText(second)=="{}"&&System.IO.Directory.GetFiles(temporary,"*.partial").Length==0,"only complete JSON files are published");
        }
        finally { if(System.IO.Directory.Exists(temporary))System.IO.Directory.Delete(temporary,true); }
        PsliBridgeTests.Run(Check, snapshot);
        ShortcutTests.Run(Check);
        ExportNoticeTests.Run(Check);
        Console.WriteLine("CHECKS PASSED: "+checks);
    }
}
