using System;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Runtime.CompilerServices;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Op=Mono.Cecil.Cil.OpCodes;

class Verificar {
 static Assembly Load(byte[] bytes){return Assembly.Load(bytes);}
 static int Main(string[] args) {
  try{
   string dir=args[0];
   using(var resolver=new DefaultAssemblyResolver()) {
    resolver.AddSearchDirectory(dir);
    var rp=new ReaderParameters{AssemblyResolver=resolver};
    using(var u=ModuleDefinition.ReadModule(Path.Combine(dir,"UnityEngine.dll"),rp))
    using(var a=ModuleDefinition.ReadModule(args[1],rp))
    using(var b=ModuleDefinition.ReadModule(args[2],rp)){
     var deps=new Dictionary<string,Assembly>();
     AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs e){
        var n=new AssemblyName(e.Name).Name;
        if(deps.ContainsKey(n))return deps[n];
        var path=Path.Combine(dir,n+".dll");
        if(!File.Exists(path))return null;
        return deps[n]=Load(File.ReadAllBytes(path));
     };
     foreach(var m in u.GetTypes().SelectMany(t=>t.Methods).Where(f=>f.IsInternalCall).ToList()){
        m.IsInternalCall=false;m.IsIL=true;m.IsManaged=true;
        m.Body=new Mono.Cecil.Cil.MethodBody(m);
        var il=m.Body.GetILProcessor();
        il.Emit(Op.Ldnull);il.Emit(Op.Throw);
     }
     using(var s=new MemoryStream()){u.Write(s);deps["UnityEngine"]=Load(s.ToArray());}
     bool baseline=args[5]=="Base";
     var img=Load(File.ReadAllBytes(baseline?args[1]:args[2]));
     deps["Assembly-CSharp"]=img;
     var lib=Assembly.LoadFile(Path.GetFullPath(args[3]));
     deps["JCBV"]=lib;
     var prior=a.GetTypes().SelectMany(t=>t.Methods).ToArray();int index=0;
     int count=0,checks=0,links=0;
     foreach(var m in b.GetTypes().SelectMany(t=>t.Methods)){
        var old=prior[index++];if(old.FullName!=m.FullName)throw new Exception(m.FullName);
        if(!m.HasBody)continue;
        bool touched=m.DeclaringType.FullName=="uSkyManager"&&m.Name=="get_bottomTint";
        foreach(var i in m.Body.Instructions){
           var f=i.Operand as MethodReference;
           if(f!=null&&f.DeclaringType.FullName=="JCBV.Luz"){links++;touched=true;}
        }
        if(touched) {
            if(!baseline)RuntimeHelpers.PrepareMethod(img.ManifestModule.ResolveMethod(m.MetadataToken.ToInt32()).MethodHandle);
            foreach(var i in old.Body.Instructions.Where(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).DeclaringType.Name=="JCPlay")){
                string target=i.Operand.ToString();
                if(m.Body.Instructions.Count(s=>s.Operand is MethodReference&&s.Operand.ToString()==target)!=
                    old.Body.Instructions.Count(s=>s.Operand is MethodReference&&s.Operand.ToString()==target))throw new Exception(target);
            }
            count++;
        }else{
            if(old.Body.CodeSize!=m.Body.CodeSize)throw new Exception(m.FullName);
            checks++;
        }
     }
     if(count!=15||links!=23||prior.Length!=b.GetTypes().Sum(t=>t.Methods.Count))throw new Exception("Enlaces");
     foreach(var t in lib.GetTypes())foreach(var f in t.GetMethods(BindingFlags.Static|BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly))
          RuntimeHelpers.PrepareMethod(f.MethodHandle);
     if(!baseline)Console.WriteLine("JIT .NET x64 OK | "+count+" metodos + biblioteca | "+links+" enlaces | "+checks+" cuerpos externos del mismo tamano");
     Assembly test=Load(File.ReadAllBytes(args[4]));
     test.GetType("Pruebas").GetMethod("Run").Invoke(null,new object[]{args[5]});
    }
   }
   return 0;
  } catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
}
