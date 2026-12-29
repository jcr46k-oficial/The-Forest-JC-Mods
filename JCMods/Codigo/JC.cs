using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class JC
{
    public static ModuleDefinition G, U;
    public static readonly HashSet<string> Edits = new HashSet<string>();
    public static void Require(bool ok,string message) { if(!ok) throw new InvalidDataException(message); }
    public static MethodDefinition Edit(MethodDefinition m) { Edits.Add(m.FullName); return m; }
    public static MethodDefinition Find(string type, string name) {
        return G.GetType(type).Methods.Single(x=>x.Name==name);
    }
    public static Instruction At(MethodDefinition method,int offset) {
        return method.Body.Instructions.Single(i=>i.Offset==offset);
    }
    public static FieldDefinition Field(string type,string name) {
        return G.GetType(type).Fields.Single(f=>f.Name==name);
    }
    public static FieldDefinition Transient(TypeDefinition type,string name,TypeReference ft) {
        var f=new FieldDefinition(name,FieldAttributes.NotSerialized|FieldAttributes.Assembly,ft);
        type.Fields.Add(f);return f;
    }
    public static TypeDefinition Helper(string name) {
        var t=new TypeDefinition("LocalMods",name,TypeAttributes.NotPublic|TypeAttributes.Abstract|TypeAttributes.Sealed,G.TypeSystem.Object);
        G.Types.Add(t);return t;
    }
    public static MethodDefinition Method(TypeDefinition t,string name,TypeReference ret, params TypeReference[] args) {
        var f=new MethodDefinition(name,MethodAttributes.Assembly|MethodAttributes.Static|MethodAttributes.HideBySig,ret);
        t.Methods.Add(f);
        foreach(var pt in args)f.Parameters.Add(new ParameterDefinition(pt));
        return f;
    }
    public static void Before(MethodDefinition m,Instruction spot,params Instruction[] instructions) {
        var il=m.Body.GetILProcessor();
        foreach(var ins in instructions)il.InsertBefore(spot,ins);
    }
    public static string Hash(string file) {
        using(var stream=File.OpenRead(file))using(var sha=SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
    }
    static void Audit(ModuleDefinition original,ModuleDefinition result,bool reserialized) {
        Require(original.Runtime==result.Runtime && original.Architecture==result.Architecture &&
            original.AssemblyReferences.Select(a=>a.FullName).SequenceEqual(result.AssemblyReferences.Select(a=>a.FullName)),
            "Cambio de plataforma o dependencias");
        var before=original.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody).ToArray();
        var after=result.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody).ToArray();
        Require(before.Length==38094 && before.Length<=after.Length,"Numero de metodos incorrecto");
        int changed=0;
        for(int j=0;j<after.Length;j++){
            var b=after[j];
            if(j>=before.Length){
                Require(b.DeclaringType.Namespace=="LocalMods","Metodo nuevo desconocido");
                IrisXe.CheckFlow(b);continue;
            }
            var a=before[j];
            Require(a.FullName==b.FullName && (!reserialized || a.MetadataToken==b.MetadataToken),"Identidad "+b.FullName);
            if(Edits.Contains(b.FullName)){
                IrisXe.CheckFlow(b);changed++;continue;
            }
            Require(a.Body.CodeSize==b.Body.CodeSize && a.Body.ExceptionHandlers.Count==b.Body.ExceptionHandlers.Count &&
                a.Body.Instructions.Count==b.Body.Instructions.Count,"Cambio inesperado "+b.FullName);
            for(int k=0;k<a.Body.Instructions.Count;k++)
                if(!IrisXe.EqualInstruction(a.Body.Instructions[k],b.Body.Instructions[k]))throw new InvalidDataException(b.FullName);
        }
        Require(changed==Edits.Count,"Metodos editados");
        Console.WriteLine("Comprobados {0} metodos modificados y {1} nuevos. Otros {2} intactos.",changed,after.Length-before.Length,before.Length-changed);
    }
    static void Build(string baseFile,string output,string managed,bool perf,int factor,bool qol,bool audit){
        Edits.Clear();
        using(var resolver=new DefaultAssemblyResolver()){
            foreach(var dir in resolver.GetSearchDirectories())resolver.RemoveSearchDirectory(dir);
            resolver.AddSearchDirectory(managed);
            var rp=new ReaderParameters{AssemblyResolver=resolver};
            using(G=ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(baseFile)),rp))
            using(U=ModuleDefinition.ReadModule(Path.Combine(managed,"UnityEngine.dll"),rp)){
                if(perf)JCBP.Patch();
                if(factor>0)JCMIC.Patch(G,factor);
                if(qol)JCQOL.Patch();
                using(var f=new FileStream(output,FileMode.CreateNew,FileAccess.ReadWrite))G.Write(f);
            }
        }
        if(audit)using(var before=ModuleDefinition.ReadModule(baseFile))
        using(var after=ModuleDefinition.ReadModule(output)) Audit(before,after,perf);
    }
    static int Main(string[] args){
        try {
            Require(args.Length==4,"Se requieren original, directorio de salida nuevo, Managed y perfil.");
            var original=Path.GetFullPath(args[0]);
            var work=Path.GetFullPath(args[1]);
            var managed=Path.GetFullPath(args[2]);
            var settings=args[3];
            bool matrix=settings=="matrix";
            Require(matrix || System.Text.RegularExpressions.Regex.IsMatch(settings,"^[01][0235][01]$"),"Perfil no valido");
            Require(Hash(original)=="3FCB3958D5C6A04C16B010A056BC0798EC4E1A4705CDC1E974D70BA2FB5C1C59","Original no reconocido");
            Require(Hash(Path.Combine(managed,"UnityEngine.dll"))=="ADEC7F60E0024771165A254E4A3E1CDCD78612FC91F690212D621A65C2FB5D5D","Motor no reconocido");
            var render=Path.Combine(work,"Render.dll");
            var iris=Path.Combine(work,"Iris.dll");
            if(matrix || settings[0]=='1'){
                Require(RenderMod.Build(new[]{original,render,managed})==0,"Fallo en la primera fase de JCBP");
                Require(IrisXe.Build(new[]{render,iris,managed})==0,"Fallo en la segunda fase de JCBP");
                Require(Hash(iris)=="C5F45003D099BFAA8080802BFDF5A45ADE403F832DD6DD7EA385A136424634CF","JCBP base no coincide");
            }
            foreach(int perf in new[]{1,0})foreach(int factor in new[]{5,3,2,0})foreach(int qol in new[]{1,0}){
                var key=perf.ToString()+factor+qol;
                if(!matrix && key!=settings)continue;
                var path=Path.Combine(work,key+".dll");
                if(key=="000") File.Copy(original,path);
                else Build(perf==1?iris:original,path,managed,perf==1,factor,qol==1,true);
                Console.WriteLine("JC {0} {1}",key,Hash(path));
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e.ToString());return 1;}
    }
}
