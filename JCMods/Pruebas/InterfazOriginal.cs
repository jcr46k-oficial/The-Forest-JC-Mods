using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Read-only comparison against the user's original Assembly-CSharp.dll.
class NativeUI {
    static void Check(bool ok,string what) { if(!ok)throw new InvalidOperationException(what); }
    static int Main(string[] args){
        try{
            using(var stock=ModuleDefinition.ReadModule(args[0]))
            using(var build=ModuleDefinition.ReadModule(args[1]))
            using(var mod=ModuleDefinition.ReadModule(args[2])){
                Check(build.GetType("LocalMods.JCQOL")==null,"Custom counter");
                Check(build.GetType("HudGui").Methods.All(m=>m.Name!="OnGUI"),"HUD overlay");
                int same=0;
                foreach(string type in new[]{"HudGui","TheForest.Items.UI.ItemAmountLabel","TheForest.Items.World.CaveMapDrawer","TheForest.Items.Inventory.MapInventoryItemView"}){
                    var a=stock.GetType(type);
                    var b=build.GetType(type);
                    Check(a.Fields.Select(f=>f.FullName).SequenceEqual(b.Fields.Select(f=>f.FullName)),type+" fields");
                    Check(a.Methods.Count==b.Methods.Count,type+" functions");
                    foreach(var m in a.Methods.Where(x=>x.HasBody)){
                        var cur=b.Methods.Single(n=>n.FullName==m.FullName);
                        if(m.Name=="ShowItemInfoViewDelayed"){
                            var calls=cur.Body.Instructions.Where(i=>i.Operand is MethodReference &&
                                ((MethodReference)i.Operand).DeclaringType.FullName=="JCPlay").ToArray();
                            Check(calls.Length==1&&((MethodReference)calls[0].Operand).Name=="Tooltip","Unexpected tooltip");
                            continue;
                        }
                        Check(m.Body.Instructions.Select(o=>o.ToString()).SequenceEqual(cur.Body.Instructions.Select(o=>o.ToString())),m.FullName);
                        same++;
                    }
                }
                foreach(var t in mod.GetTypeReferences()){
                    Check(!t.FullName.StartsWith("UnityEngine.GUI") && !t.FullName.Contains("CaveMapDrawer")
                         && t.FullName!="HudGui","UI dependency "+t);
                }
                foreach(var m in mod.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody)){
                    foreach(var op in m.Body.Instructions){
                        var member=op.Operand as MemberReference;
                        if(member==null||member.DeclaringType==null||member.DeclaringType.FullName!="UnityEngine.Screen")continue;
                        Check(m.DeclaringType.Name=="JCPlay"&&m.Name=="Measure"&&op.OpCode==OpCodes.Call&&
                          (member.Name=="get_width"||member.Name=="get_height"),"Acceso de pantalla "+member);
                    }
                    Check(!new[]{"Draw","SearchTick","MapTick","Shelter","Rack","Caption","Notice","Plan"}.Contains(m.Name),m.Name);
                    foreach(var i in m.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldstr))
                        Check(!new[]{"JCMAP","JCHUD","JCIS","Mapas"}.Contains((string)i.Operand),"Map configuration");
                }
                Console.WriteLine("UI nativa: {0} metodos originales. Sin interfaz adicional, mapa de JC ni contadores personalizados.",same);
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
