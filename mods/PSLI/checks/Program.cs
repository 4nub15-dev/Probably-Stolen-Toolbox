using System.Xml.Linq;
if(args.Length!=1)throw new ArgumentException("Pass the staged or installed mod directory.");
var root=XDocument.Load(Path.Combine(args[0],"manifest.xml")).Root!;
if(root.Element("ID")?.Value!="ps_livestock_identifier")throw new Exception("Wrong manifest.");
var declared=root.Element("Capabilities")?.Elements("Capability").Select(e=>e.Value.Trim().ToLowerInvariant()).ToList()??throw new Exception("Capabilities element missing.");
if(declared.Count!=1||declared[0]!="files"||!declared.All(ModCapability.IsKnown))throw new Exception("Manifest must declare exactly the known files capability.");
if(ModCapability.Undeclared(new[]{"files"},declared).Count!=0)throw new Exception("Files capability remains undeclared.");
Console.WriteLine("PASS: game's actual ModCapability checker accepts the files declaration; no undeclared file capability.");
Console.WriteLine("This targeted declaration check does not execute the complete native mod scanner or game loader.");
