using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Collections.Generic;
class Auditoria {
 static Dictionary<string,MethodDefinition> Read(ModuleDefinition m){
    return m.GetTypes().SelectMany(t=>t.Methods).Where(f=>f.HasBody).GroupBy(f=>f.FullName).SelectMany(g=>g.Select((v,i)=>new{key=g.Key+"#"+i,method=v})).ToDictionary(x=>x.key,x=>x.method);
 }
 static int Main(string[] args){
    using(var a=ModuleDefinition.ReadModule(args[0]))
    using(var b=ModuleDefinition.ReadModule(args[1])){
        var first=Read(a);var last=Read(b);
        foreach(var f in first.Keys)if(!last.ContainsKey(f))throw new Exception(f);
        Console.WriteLine("Metodos con cuerpo "+first.Count+" -> "+last.Count);
        int changed=0;
        foreach(var e in last){
            var m=e.Value;
            if(!first.ContainsKey(e.Key)||!first[e.Key].Body.Instructions.Select(i=>i.ToString()).SequenceEqual(m.Body.Instructions.Select(i=>i.ToString()))){
                changed++;
                Console.WriteLine("Cambio "+e.Key);
            }
        }
        Console.WriteLine("Rutas distintas "+changed);
        var frames=last.Values.Where(f=>new[]{"Update","FixedUpdate","LateUpdate","OnPreRender","OnRenderImage","OnPreCull","OnWillRenderObject"}.Contains(f.Name)).ToArray();
        Console.WriteLine("Callbacks "+frames.Length);
        var candidates=frames.SelectMany(f=>f.Body.Instructions.Where(i=>i.Operand is MethodReference).Select(i=>new{fn=f,call=(MethodReference)i.Operand}))
        .Where(p=>new[]{"Raycast","RaycastAll","OverlapSphere","Find","FindObjectsOfType","GetComponent","get_materials","get_sharedMaterials","Load","UnloadUnusedAssets","GetTemporary","ReadPixels","GetData","GetParticles","get_position","Concat","Format","GetEnumerator","Invoke"}.Contains(p.call.Name));
        foreach(var group in candidates.GroupBy(p=>p.call.DeclaringType.Name+"."+p.call.Name).OrderByDescending(g=>g.Count())){
            var most=group.GroupBy(p=>p.fn).OrderByDescending(g=>g.Count()).First();
            Console.WriteLine(group.Key+" "+group.Count()+" max "+most.Count()+" "+most.Key.DeclaringType.FullName+"."+most.Key.Name);
        }
    }
    return 0;
 }
}
