using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;
using O=Mono.Cecil.Cil.OpCodes;

class Enlace {
 const string Atm="TheForestAtmosphere", Sky="uSkyManager", Grade="UnityEngine.PostProcessing.ColorGradingComponent";
 const string BaseGame="3FCB3958D5C6A04C16B010A056BC0798EC4E1A4705CDC1E974D70BA2FB5C1C59";
 const string Off="A24E2F862432540E12BC8E6DD4113F5627FFFC665BA2A19BB865266823691BA7";
 const string On="2EF1CA3222971165F9036953E1B0C2924D472ED26C15D519BD408CE662AFB4F3";
 static ModuleDefinition g,rt;
 static TypeDefinition api;
 static HashSet<string> changed=new HashSet<string>();
 static int calls;
 static void Check(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
 static MethodDefinition Edit(string t,string n){
    var m=g.GetType(t).Methods.Single(x=>x.Name==n);
    changed.Add(m.FullName);return m;
 }
 static TypeReference Import(TypeReference t){
    if(t is ByReferenceType)return new ByReferenceType(Import(t.GetElementType()));
    if(t.Scope.Name=="Assembly-CSharp")return g.GetType(t.FullName);
    return g.ImportReference(t);
 }
 static Instruction Call(string name){
    var def=api.Methods.Single(x=>x.Name==name&&x.IsStatic&&x.IsPublic);
    var fn=new MethodReference(name,Import(def.ReturnType),g.ImportReference(api));
    foreach(var par in def.Parameters)fn.Parameters.Add(new ParameterDefinition(Import(par.ParameterType)));
    calls++;
    return Instruction.Create(O.Call,fn);
 }
 static Instruction A(){return Instruction.Create(O.Ldarg_0);}
 static Instruction Field(string name){return Instruction.Create(O.Ldfld,g.GetType(Atm).Fields.Single(x=>x.Name==name));}
 static void Put(MethodDefinition m,Instruction anchor,params Instruction[] seq) {
    var il=m.Body.GetILProcessor();
    foreach(var i in seq)il.InsertBefore(anchor,i);
 }
 static void Before(MethodDefinition m,Instruction anchor,params Instruction[] seq) {
    foreach(var b in m.Body.Instructions){
        if(b.Operand==anchor)b.Operand=seq[0];
        if(b.Operand is Instruction[]){
            var arr=(Instruction[])b.Operand;
            for(int j=0;j<arr.Length;j++)if(arr[j]==anchor)arr[j]=seq[0];
        }
    }
    Put(m,anchor,seq);
 }
 static Instruction[] Match(MethodDefinition m,OpCode code,string type,string name,int count){
    var hits=m.Body.Instructions.Where(i=>i.OpCode==code && i.Operand is MemberReference &&
        ((MemberReference)i.Operand).Name==name && ((MemberReference)i.Operand).DeclaringType.FullName==type).ToArray();
    Check(hits.Length==count,m.FullName+" / "+name+" / "+hits.Length);
    return hits;
 }
 static void Output(string t,string n,string hook){
    var m=Edit(t,n);
    Before(m,m.Body.Instructions.Single(i=>i.OpCode==O.Ret),Call(hook));
 }
 // Both getters read pure Vector3 results into successive locals. Scope is one invocation only.
 static void Reuse(MethodDefinition m,string getter,int count,int first) {
    var points=Match(m,O.Call,Sky,getter,count);
    Check(points[0].Next.OpCode==(first==0?O.Stloc_0:O.Stloc_1),"Ubicacion de vector");
    foreach(var point in points.Skip(1)) {
        Check(point.Previous.OpCode==O.Ldarg_0,"Receptor");
        point.Previous.OpCode=O.Nop;
        point.OpCode=first==0?O.Ldloc_0:O.Ldloc_1;
        point.Operand=null;
    }
 }
 static void Patch() {
    var m=Edit(Atm,"Update");
    var frame=Match(m,O.Stfld,Atm,"LdotDown",1)[0];
    Put(m,frame.Next,A(),Field("LdotUp"),A(),Field("LdotDown"),Instruction.Create(O.Sub),A(),Field("caveAmt"),Call("Frame"));
    Before(m,Match(m,O.Callvirt,"UnityEngine.Light","set_color",2)[0],Call("Sun"));
    var direct=Match(m,O.Callvirt,"UnityEngine.Light","set_intensity",3);
    Before(m,direct[0],Call("Direct"));
    Before(m,direct[2],Call("Moon"));
    Before(m,Match(m,O.Stfld,Atm,"FogColor",2)[0],Call("Fog"));
    m=Edit(Atm,"OnDisable");
    Put(m,m.Body.Instructions[0],Call("Clear"));
    m=Edit(Atm,"SetSHAmbientLighting");
    foreach(var i in Match(m,O.Ldfld,Atm,"temp_SkyColor",1))Put(m,i.Next,Call("Zenith"));
    foreach(var i in Match(m,O.Ldfld,Atm,"temp_GroundColor",1))Put(m,i.Next,Call("Earth"));
    var eq=Match(m,O.Ldfld,Atm,"temp_EquatorColor",4);
    var tmp=new VariableDefinition(((FieldReference)eq[0].Operand).FieldType);
    m.Body.Variables.Add(tmp);
    Put(m,eq[0].Next,Call("Horizon"),Instruction.Create(O.Dup),Instruction.Create(O.Stloc,tmp));
    foreach(var i in eq.Skip(1)){
        Check(i.Previous.OpCode==O.Ldarg_0,"Hemisferio");
        i.Previous.OpCode=O.Nop;i.OpCode=O.Ldloc;i.Operand=tmp;
    }
    m=Edit(Atm,"UpdateShaderParameters");
    foreach(var i in Match(m,O.Ldfld,Atm,"InscatteringIntensity",2))Put(m,i.Next,Call("Haze"));
    Output(Sky,"get_betaR_RayleighOffset","Rayleigh");
    Output(Sky,"get_skyMultiplier","Sky");
    Output(Sky,"get_getNightHorizonColor","NightSky");
    Output(Sky,"get_getNightZenithColor","NightSky");
    m=Edit(Sky,"get_mieConst");
    Reuse(m,"get_BetaR",4,0);
    Reuse(Edit(Sky,"get_bottomTint"),"get_betaR_RayleighOffset",3,1);
    Put(m,Match(m,O.Ldfld,Sky,"MieScattering",1)[0].Next,Call("Mie"));
    m=Edit(Sky,"InitMaterial");
    var refl=m.Body.Instructions.Single(i=>i.OpCode==O.Ldstr&&(string)i.Operand=="_SkyReflectionFinalColor").Next;
    Check(refl.OpCode==O.Ldloc_S&&((VariableDefinition)refl.Operand).VariableType.FullName=="UnityEngine.Vector3","Reflejo");
    Put(m,refl.Next,Call("Reflection"));
    Output("uSky.DistanceCloud","get_CurrentSkyColor","Clouds");
    string afs="SetupAdvancedFoliageShader";
    m=Edit(afs,"afsSetupTerrainEngine");
    Put(m,Match(m,O.Ldfld,afs,"VertexLitTranslucencyColor",1)[0].Next,Call("Leaf"));
    foreach(var i in Match(m,O.Ldfld,afs,"VertexLitSpecularReflectivity",1).Concat(Match(m,O.Ldflda,afs,"VertexLitSpecularReflectivity",1))){
        var to=i.Next;
        while(to.OpCode!=O.Call||((MethodReference)to.Operand).Name!="SetGlobalColor")to=to.Next;
        Before(m,to,Call("Specular"));
    }
    m=Edit(Grade,"GenerateLut");
    var store=m.Body.Instructions.First(i=>i.OpCode==O.Stloc_0);
    Check(m.Body.Variables[0].VariableType.FullName=="UnityEngine.PostProcessing.ColorGradingModel/Settings","LUT");
    Put(m,store.Next,Instruction.Create(O.Ldloca,m.Body.Variables[0]),A(),Call("Grade"));
    m=Edit(Grade,"Prepare");
    Put(m,Match(m,O.Ldfld,"UnityEngine.PostProcessing.ColorGradingModel/BasicSettings","postExposure",1)[0].Next,A(),Call("Exposure"));
    Check(calls==23,"Suma de enlaces "+calls);
 }
 static void LongBranches(MethodDefinition m){
    foreach(var i in m.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget)){
        var code=i.OpCode.Code.ToString().Replace("_S","").Replace("_","").ToLowerInvariant();
        var field=typeof(O).GetFields().Single(f=>f.Name.Replace("_","").ToLowerInvariant()==code);
        i.OpCode=(OpCode)field.GetValue(null);
    }
 }
    static int Slots(StackBehaviour b) {
        if (b == StackBehaviour.Pop0 || b == StackBehaviour.Push0) return 0;
        Check(b != StackBehaviour.Varpop && b != StackBehaviour.Varpush &&
              b != StackBehaviour.PopAll, "Operacion de pila desconocida");
        return b.ToString().Split('_').Length;
    }
    // Analizar la copia ya serializada. No ejecutar codigo de juego en el instalador.
    public static void CheckFlow(MethodDefinition m) {
        var heights = new Dictionary<Instruction,int>();
        var queue = new Queue<Instruction>();
        Action<Instruction,int> visit = (i,n) => {
            Check(i != null, "Destino de salto inexistente en " + m.FullName);
            int old;
            if (heights.TryGetValue(i,out old)) Check(n == old, "Pilas incompatibles en " + i);
            else { heights.Add(i,n); queue.Enqueue(i); }
        };
        visit(m.Body.Instructions[0],0);
        foreach (var h in m.Body.ExceptionHandlers) {
            Check((h.HandlerType == ExceptionHandlerType.Finally || h.HandlerType == ExceptionHandlerType.Catch) && h.TryStart != null &&
                h.TryEnd == h.HandlerStart && h.HandlerEnd != null, "Bloques finally");
            visit(h.HandlerStart,h.HandlerType == ExceptionHandlerType.Catch ? 1 : 0);
        }
        while (queue.Count > 0) {
            var i = queue.Dequeue();
            var depth = heights[i];
            var code = i.OpCode.Code;
            if (code == Code.Ret) {
                Check(depth == (m.ReturnType.MetadataType == MetadataType.Void ? 0 : 1), "Retorno en " + m);
                continue;
            }
            if (code == Code.Endfinally || code == Code.Leave || code == Code.Leave_S) {
                Check(depth == 0,"Salida de bloque en " + m);
                if (code != Code.Endfinally) visit((Instruction)i.Operand,0);
                continue;
            }
            int pop, push;
            if (code == Code.Call || code == Code.Callvirt || code == Code.Newobj) {
                var r = (MethodReference)i.Operand;
                pop = r.Parameters.Count + (r.HasThis && code != Code.Newobj ? 1 : 0);
                push = code == Code.Newobj || r.ReturnType.MetadataType != MetadataType.Void ? 1 : 0;
            } else {
                pop = Slots(i.OpCode.StackBehaviourPop);
                push = Slots(i.OpCode.StackBehaviourPush);
            }
            int next = depth - pop + push;
            Check(depth >= pop && next <= m.Body.MaxStackSize, "Pila incorrecta en " + m + " / " + i);
            if (i.OpCode.OperandType == OperandType.InlineBrTarget ||
                i.OpCode.OperandType == OperandType.ShortInlineBrTarget) visit((Instruction)i.Operand,next);
            if (i.Operand is Instruction[]) foreach (var b in (Instruction[])i.Operand) visit(b,next);
            if (i.OpCode.FlowControl != FlowControl.Branch && i.OpCode.FlowControl != FlowControl.Throw)
                visit(i.Next,next);
        }
        Check(heights.Count == m.Body.Instructions.Count, "Ruta inaccesible en " + m);
    }

 static int Main(string[] args) {
    try {
        if(args.Length!=4)throw new ArgumentException("Origen JCBV.dll Salida CarpetaManaged");
        var bytes=File.ReadAllBytes(args[0]);string hash;
        using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
        Check(hash==BaseGame||hash==Off||hash==On,"Base no admitida");
        Check(!File.Exists(args[2]),"La salida ya existe");
        using(var resolver=new DefaultAssemblyResolver()){
            foreach(var s in resolver.GetSearchDirectories())resolver.RemoveSearchDirectory(s);
            resolver.AddSearchDirectory(args[3]);
            resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(args[1])));
            var rp=new ReaderParameters{AssemblyResolver=resolver};
            using(g=ModuleDefinition.ReadModule(new MemoryStream(bytes),rp))
            using(rt=ModuleDefinition.ReadModule(args[1],rp)){
                api=rt.GetType("JCBV.Luz");
                Check(api!=null&&rt.Assembly.Name.Name=="JCBV","Biblioteca JCBV");
                Patch();
                foreach(var m in g.GetTypes().SelectMany(t=>t.Methods).Where(m=>changed.Contains(m.FullName)))LongBranches(m);
                using(var s=new FileStream(args[2],FileMode.CreateNew,FileAccess.ReadWrite))g.Write(s);
            }
            using(var final=ModuleDefinition.ReadModule(args[2],rp)) {
                Check(final.AssemblyReferences.Count(t=>t.Name=="JCBV")==1&&!final.AssemblyReferences.Any(t=>t.Name=="Assembly-CSharp"),"Referencias");
                var parts=final.GetTypes().SelectMany(t=>t.Methods).Where(m=>changed.Contains(m.FullName)).ToArray();
                Check(parts.Length==changed.Count,"Metodos");
                int n=0;
                foreach(var part in parts) {
                    CheckFlow(part);
                    foreach(var i in part.Body.Instructions) {
                        var f=i.Operand as MethodReference;
                        if(f!=null&&f.DeclaringType.FullName=="JCBV.Luz") {
                            Check(api.Methods.Any(k=>k.FullName==f.FullName),"Firma de "+f);
                            n++;
                        }
                    }
                }
                Check(n==calls,"Cantidad final de llamadas");
                Console.WriteLine("JCBV 1.1.1 | "+parts.Length+" metodos, "+n+" llamadas verificadas");
            }
        }
        return 0;
    } catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
}
