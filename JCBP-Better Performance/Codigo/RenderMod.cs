// Optimización de renderizado local para la edición de Windows x64.
// Compilación con .NET Framework y Mono.Cecil 0.11.6. No ejecuta el juego.
using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Collections.Generic;
using System.Security.Cryptography;

static class RenderMod
{
    const string Original = "3FCB3958D5C6A04C16B010A056BC0798EC4E1A4705CDC1E974D70BA2FB5C1C59";
    static readonly HashSet<string> edited = new HashSet<string>();
    static void Require(bool test, string description) {
        if (!test) throw new InvalidDataException(description);
    }
    static MethodDefinition Edit(ModuleDefinition module, string type, string name) {
        var method = module.Types.Single(t => t.FullName == type).Methods.Single(m => m.Name == name);
        Require(method.HasBody && !method.Body.HasExceptionHandlers && edited.Add(method.FullName), method.FullName);
        return method;
    }
    static Instruction At(MethodDefinition method, int offset) {
        return method.Body.Instructions.Single(i => i.Offset == offset);
    }
    static bool Calls(Instruction i, string name) {
        var r = i.Operand as MethodReference;
        return r != null && r.Name == name;
    }
    static Instruction[] CallsTo(MethodDefinition m, string name) {
        return m.Body.Instructions.Where(i => Calls(i,name)).ToArray();
    }
    static FieldReference Field(Instruction i, string name) {
        var f = i.Operand as FieldReference;
        Require(f != null && f.Name == name, "Campo esperado: "+name);
        return f;
    }
    static void Before(MethodDefinition m, Instruction head, params Instruction[] list) {
        var il = m.Body.GetILProcessor();
        foreach (var i in list) il.InsertBefore(head,i);
    }
    // Guardar el valor una vez durante ESTA llamada. No retener objetos entre escenas.
    static VariableDefinition Store(MethodDefinition m, Instruction producer, TypeReference type) {
        var v = new VariableDefinition(type);
        m.Body.Variables.Add(v);
        Before(m,producer.Next,Instruction.Create(OpCodes.Dup),Instruction.Create(OpCodes.Stloc,v));
        return v;
    }
    static void ReplaceWithLocal(MethodDefinition m, Instruction head, Instruction end, VariableDefinition v) {
        var il=m.Body.GetILProcessor();
        var stop=end.Next;
        var del=new HashSet<Instruction>();
        for(var i=head.Next; i!=stop; i=i.Next) del.Add(i);
        Require(!m.Body.Instructions.Any(i=>del.Contains(i.Operand as Instruction)
            || (i.Operand is Instruction[] && ((Instruction[])i.Operand).Any(del.Contains))),"Salto interno al bloque");
        head.OpCode=OpCodes.Ldloc;
        head.Operand=v;
        foreach(var i in del) il.Remove(i);
    }
    static void Color(ModuleDefinition module) {
        var m=Edit(module,"ImageEffectOptimizer","Update");
        // El código original ya leyó el perfil y resolvió los objetivos de exposición y contraste.
        // Si ambos coinciden, continuar con los demás efectos sin ensuciar la LUT.
        var settings=m.Body.Variables[0];
        var basic=Field(At(m,112),"basic");
        var exposure=Field(At(m,117),"postExposure");
        var contrast=Field(At(m,278),"contrast");
        var normal=At(m,104);
        var next=At(m,443);
        Require(normal.OpCode==OpCodes.Ldloc_3 && Calls(next.Previous,"set_settings")
            && m.Body.Variables[1].VariableType.FullName=="System.Single"
            && m.Body.Variables[2].VariableType.FullName=="System.Single","Variables de color");
        Before(m,normal,
            Instruction.Create(OpCodes.Ldloca_S,settings), Instruction.Create(OpCodes.Ldflda,basic),
            Instruction.Create(OpCodes.Ldfld,exposure),Instruction.Create(OpCodes.Ldloc_1),
            Instruction.Create(OpCodes.Bne_Un,normal),
            Instruction.Create(OpCodes.Ldloca_S,settings), Instruction.Create(OpCodes.Ldflda,basic),
            Instruction.Create(OpCodes.Ldfld,contrast),Instruction.Create(OpCodes.Ldloc_2),
            Instruction.Create(OpCodes.Beq,next));
    }
    static void Stream(ModuleDefinition module) {
        var m=Edit(module,"StreamScrolling","LateUpdate");
        var get=CallsTo(m,"GetComponent");
        var mats=CallsTo(m,"get_materials");
        Require(get.Length==4 && mats.Length==3 && get.All(i=>((MethodReference)i.Operand).MetadataToken==
            ((MethodReference)get[0].Operand).MetadataToken),"Renderer de corriente");
        var renderer=((GenericInstanceMethod)get[0].Operand).GenericArguments[0];
        var mat=((ArrayType)((MethodReference)mats[0].Operand).ReturnType).ElementType;
        var r=Store(m,get[0],renderer);
        ReplaceWithLocal(m,get[1].Previous,get[1],r);
        var material=Store(m,At(m,66),mat);
        ReplaceWithLocal(m,At(m,84),At(m,101),material);
        ReplaceWithLocal(m,At(m,119),At(m,136),material);
    }
    static void Sky(ModuleDefinition module) {
        var camera=Edit(module,"Atmosphere","OnRenderImage");
        var gets=CallsTo(camera,"GetComponent");
        Require(gets.Length==11 && gets.All(i=>i.Previous.OpCode==OpCodes.Ldarg_0 &&
            ((GenericInstanceMethod)i.Operand).GenericArguments[0].FullName=="UnityEngine.Camera"),"Camara de cielo");
        var c=Store(camera,gets[0],((GenericInstanceMethod)gets[0].Operand).GenericArguments[0]);
        foreach(var i in gets.Skip(1)) ReplaceWithLocal(camera,i.Previous,i,c);

        var sky=Edit(module,"Atmosphere","Update");
        var shared=CallsTo(sky,"get_sharedMaterial").Where(i=>i.Offset>=801 && i.Offset<=1366).ToArray();
        Require(shared.Length==18 && shared.All(i=>Calls(i.Previous,"GetComponent")
            && Field(i.Previous.Previous,"AtmosphereMesh")!=null
            && i.Previous.Previous.Previous.OpCode==OpCodes.Ldarg_0),"Material de cielo");
        var material=Store(sky,shared[0],((MethodReference)shared[0].Operand).ReturnType);
        foreach(var i in shared.Skip(1)) ReplaceWithLocal(sky,i.Previous.Previous.Previous,i,material);

        var light=Edit(module,"TheForestAtmosphere","Update");
        var times=CallsTo(light,"get_deltaTime").Where(i=>i.Offset>=1837 && i.Offset<=2107).ToArray();
        Require(times.Length==11,"Interpolacion de luz");
        var delta=Store(light,times[0],module.TypeSystem.Single);
        foreach(var i in times.Skip(1)) ReplaceWithLocal(light,i,i,delta);
    }
    static void Corners(ModuleDefinition module) {
        var m=Edit(module,"SunshineCamera","ConfigureShaders");
        var arrays=m.Body.Instructions.Where(i=>i.OpCode==OpCodes.Newarr).ToArray();
        Require(arrays.Length==2 && arrays.All(i=>i.Previous.OpCode==OpCodes.Ldc_I4_4
            && ((TypeReference)i.Operand).FullName=="UnityEngine.Vector3"),"Esquinas de camara");
        // La API sobrescribe las cuatro esquinas. La segunda lectura empieza después
        // del último uso de los valores de la primera. El búfer pertenece a la cámara.
        var a=m.Body.Variables[29];
        var b=m.Body.Variables[30];
        var fill=CallsTo(m,"CalculateFrustumCorners");
        Require(fill.Length==2 && fill[0].Previous.Operand==a && fill[1].Previous.Operand==b
            && !m.Body.Instructions.Any(i=>i.Offset>=fill[1].Offset && i.Operand==a),"Uso de esquinas");
        var buffer=new FieldDefinition("renderModCorners",FieldAttributes.Private|FieldAttributes.NotSerialized,a.VariableType);
        m.DeclaringType.Fields.Add(buffer);
        var begin=arrays[0].Previous;
        var read=Instruction.Create(OpCodes.Ldarg_0);
        Before(m,begin,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,buffer),
            Instruction.Create(OpCodes.Brtrue,read),Instruction.Create(OpCodes.Ldarg_0));
        Before(m,arrays[0].Next,Instruction.Create(OpCodes.Stfld,buffer),read,Instruction.Create(OpCodes.Ldfld,buffer));
        ReplaceWithLocal(m,arrays[1].Previous,arrays[1],a);
    }
    // Verificar profundidad de pila, destino de cada salto y caídas al final.
    static void CheckStack(MethodDefinition m) {
        var seen=new Dictionary<Instruction,int>();
        var pending=new Queue<Instruction>();
        Action<Instruction,int> put=(i,d)=>{
            Require(i!=null,"Destino de salto nulo en "+m.FullName);
            if(seen.ContainsKey(i))Require(seen[i]==d,"Pilas incompatibles");
            else {seen.Add(i,d);pending.Enqueue(i);}
        };
        put(m.Body.Instructions[0],0);
        while(pending.Count>0) {
            var i=pending.Dequeue();
            int depth=seen[i], pop=0, push=0;
            var op=i.OpCode;
            var mr=i.Operand as MethodReference;
            if(op.Code==Code.Ret) { Require(depth==0,"Pila al salir");continue; }
            if(mr!=null && (op.Code==Code.Newobj || op.Code==Code.Call || op.Code==Code.Callvirt)) {
                pop=mr.Parameters.Count+(mr.HasThis && op.Code!=Code.Newobj?1:0);
                push=(op.Code==Code.Newobj || mr.ReturnType.FullName!="System.Void")?1:0;
            } else {
                string p=op.StackBehaviourPop.ToString(), q=op.StackBehaviourPush.ToString();
                Require(p.StartsWith("Pop")&&q.StartsWith("Push"),"Operacion de pila desconocida "+i);
                pop=p=="Pop0"?0:p.Split('_').Length;
                push=q=="Push0"?0:q.Split('_').Length;
            }
            Require(depth>=pop,"Pila insuficiente "+i);
            int after=depth-pop+push;
            Require(after<=m.Body.MaxStackSize,"Pila demasiado profunda "+i);
            if(i.Operand is Instruction)put((Instruction)i.Operand,after);
            if(i.Operand is Instruction[])foreach(var b in (Instruction[])i.Operand)put(b,after);
            if(op.FlowControl!=FlowControl.Branch && op.FlowControl!=FlowControl.Throw)put(i.Next,after);
        }
        Require(seen.Count==m.Body.Instructions.Count,"Instrucciones sin ruta en "+m.FullName);
    }
    static IEnumerable<MethodDefinition> Bodies(ModuleDefinition m) {
        return m.GetTypes().SelectMany(t=>t.Methods).Where(x=>x.HasBody);
    }
    static bool Equivalent(MethodDefinition a,MethodDefinition b) {
        if (a.Body.CodeSize!=b.Body.CodeSize || a.Body.Instructions.Count!=b.Body.Instructions.Count
            || a.Body.ExceptionHandlers.Count!=b.Body.ExceptionHandlers.Count
            || !a.Body.Variables.Select(x=>x.VariableType.FullName).SequenceEqual(b.Body.Variables.Select(x=>x.VariableType.FullName))) return false;
        for(int k=0;k<a.Body.Instructions.Count;k++){
            var i=a.Body.Instructions[k];
            var j=b.Body.Instructions[k];
            if (i.OpCode!=j.OpCode || i.Offset!=j.Offset) return false;
            if (i.Operand is Instruction[]) {
                if (!((Instruction[])i.Operand).Select(x=>x.Offset).SequenceEqual(((Instruction[])j.Operand).Select(x=>x.Offset))) return false;
            } else if(i.Operand!=null && i.Operand.ToString()!=j.Operand.ToString()) return false;
        }
        return true;
    }
    // Leer las ramas escritas en el candidato sin cargar la biblioteca como código ejecutable.
    static void TestMod(ModuleDefinition before, ModuleDefinition after) {
        Func<ModuleDefinition,string,string,MethodDefinition> get=(d,t,n)=>d.GetType(t).Methods.Single(x=>x.Name==n);
        Action<string,string,string,int,int> calls=(t,n,f,oldCount,newCount)=>{
            Require(CallsTo(get(before,t,n),f).Length==oldCount &&
                    CallsTo(get(after,t,n),f).Length==newCount,"Recuento: "+t+"."+f);
        };
        calls("StreamScrolling","LateUpdate","get_materials",3,1);
        calls("StreamScrolling","LateUpdate","GetComponent",4,1);
        calls("StreamScrolling","LateUpdate","SetTextureOffset",3,3);
        calls("Atmosphere","OnRenderImage","GetComponent",11,1);
        calls("Atmosphere","Update","get_sharedMaterial",19,2);
        calls("TheForestAtmosphere","Update","get_deltaTime",19,9);
        calls("SunshineCamera","ConfigureShaders","CalculateFrustumCorners",2,2);
        var corners=get(after,"SunshineCamera","ConfigureShaders").Body.Instructions.Single(i=>i.OpCode==OpCodes.Newarr);
        var branch=corners.Previous.Previous.Previous;
        Require(branch.OpCode==OpCodes.Brtrue && branch.Operand==corners.Next.Next &&
                Field(branch.Previous,"renderModCorners").Name==Field(corners.Next,"renderModCorners").Name,"Reutilizacion de esquinas");
        var color=get(after,"ImageEffectOptimizer","Update");
        var first=At(color,104);
        var tests=new float[] {0f, -0f, 0.0001f, 0.5f, 1f, -2f, 3.5f, Single.NaN, Single.PositiveInfinity, Single.NegativeInfinity};
        int count=0;
        // Interpretar la condición de color emitida. NaN siempre debe tomar la ruta normal.
        foreach(float e in tests) foreach(float c in tests) foreach(float targetE in tests) foreach(float targetC in tests) {
            var i=first;
            var stack=new Stack<float>();
            bool? bypass=null;
            for(int j=0;j<12 && !bypass.HasValue;j++) {
                switch(i.OpCode.Code) {
                    case Code.Ldloca_S: Require(((VariableDefinition)i.Operand).Index==0,"Ajustes");break;
                    case Code.Ldflda: Field(i,"basic");break;
                    case Code.Ldfld:
                        var field=((FieldReference)i.Operand).Name;
                        if (field=="farShadowCascade") throw new InvalidDataException();
                        Require(field=="postExposure" || field=="contrast","Campo de color");
                        stack.Push(field=="postExposure"?e:c);break;
                    case Code.Ldloc_1:stack.Push(targetE);break;
                    case Code.Ldloc_2:stack.Push(targetC);break;
                    case Code.Bne_Un:if(stack.Pop()!=stack.Pop()){i=(Instruction)i.Operand;continue;} break;
                    case Code.Beq:if(stack.Pop()==stack.Pop()){i=(Instruction)i.Operand;continue;} break;
                    case Code.Ldloc_3:bypass=false;break;
                    case Code.Ldarg_0:Field(i.Next,"farShadowCascade");bypass=true;break;
                    default:throw new InvalidDataException("Opcode no esperado en la prueba de color");
                }
                i=i.Next;
            }
            Require(bypass.HasValue && bypass.Value==(e==targetE && c==targetC) && stack.Count==0,"Control de color");
            count++;
        }
        Console.WriteLine("Control de color: "+count+" casos de prueba correctos.");
    }
    static void Verify(ModuleDefinition input,ModuleDefinition result) {
        Require(result.Architecture==input.Architecture && result.Runtime==input.Runtime &&
         result.AssemblyReferences.Select(r=>r.FullName).SequenceEqual(input.AssemblyReferences.Select(r=>r.FullName)),
         "Referencias de la biblioteca");
        var a=Bodies(input).ToList();
        var b=Bodies(result).ToList();
        Require(a.Count==b.Count && a.Count==38094,"Total de metodos");
        int count=0;
        for(int j=0;j<a.Count;j++){
            Require(a[j].FullName==b[j].FullName,"Identidad de metodo");
            if(edited.Contains(b[j].FullName)) {
                CheckStack(b[j]);
                Require(!Equivalent(a[j],b[j]),"No hay cambio previsto");
                count++;
                Console.WriteLine("Verificado: "+b[j].DeclaringType.Name+"."+b[j].Name);
            } else if(!Equivalent(a[j],b[j])) throw new InvalidDataException("Cambio no previsto en "+b[j].FullName);
        }
        Require(count==6 && edited.Count==count,"Lista de cambios");
        TestMod(input,result);
        Console.WriteLine("Metodos con cuerpo sin cambios de instrucciones: "+(a.Count-count));
    }
    public static int Build(string[] args) {
        try {
            Require(args.Length==3 && !File.Exists(args[1]),"Se requieren la DLL original y una salida nueva");
            var source=File.ReadAllBytes(args[0]);
            using(var sha=SHA256.Create())
                Require(BitConverter.ToString(sha.ComputeHash(source)).Replace("-","")==Original,"Version no compatible");
            using(var resolver=new DefaultAssemblyResolver()) {
                foreach(var dir in resolver.GetSearchDirectories()) resolver.RemoveSearchDirectory(dir);
                resolver.AddSearchDirectory(Path.GetFullPath(args[2]));
                using(var m=ModuleDefinition.ReadModule(new MemoryStream(source),new ReaderParameters{AssemblyResolver=resolver}))
                using(var stream=new MemoryStream()) {
                    Color(m); Stream(m); Sky(m); Corners(m);
                    m.Write(stream);
                    var data=stream.ToArray();
                    using(var baseline=ModuleDefinition.ReadModule(new MemoryStream(source)))
                    using(var candidate=ModuleDefinition.ReadModule(new MemoryStream(data)))
                        Verify(baseline,candidate);
                    using(var dest=new FileStream(args[1],FileMode.CreateNew,FileAccess.Write))dest.Write(data,0,data.Length);
                }
            }
            return 0;
        } catch(Exception e) { Console.Error.WriteLine(e.Message);return 1; }
    }
}
