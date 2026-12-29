// IrisXe 2.0. Complemento local de The Forest (Windows x64). El juego no carga este programa.
// Compilar con csc de .NET Framework y la copia de Mono.Cecil de Optimizacion.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;

static class IrisXe
{
    const string BaseHash = "4C665B969B3C5A2B8274CD96FFAB4AC76150EC134C2713FB64AC882D879CEDA9";
    const string UnityHash = "ADEC7F60E0024771165A254E4A3E1CDCD78612FC91F690212D621A65C2FB5D5D";
    static readonly HashSet<string> changed = new HashSet<string>();
    static ModuleDefinition game, unity;

    static void Check(bool ok, string error) {
        if (!ok) throw new InvalidDataException(error);
    }
    static byte[] CheckedFile(string path, string expected) {
        var data = File.ReadAllBytes(path);
        using (var sha = SHA256.Create())
            Check(BitConverter.ToString(sha.ComputeHash(data)).Replace("-","") == expected,
                  "Version incompatible de " + Path.GetFileName(path));
        return data;
    }
    static MethodDefinition Find(ModuleDefinition mod, string type, string name, int argc = -1) {
        return mod.GetType(type).Methods.Single(m => m.Name == name &&
            (argc < 0 || m.Parameters.Count == argc));
    }
    static MethodDefinition Edit(string type, string name, int argc = -1) {
        var m = Find(game, type, name, argc);
        Check(m.HasBody && (!m.Body.HasExceptionHandlers || type == GridType) && changed.Add(m.FullName), m.FullName);
        return m;
    }
    static Instruction At(MethodDefinition m, int offset) {
        return m.Body.Instructions.Single(i => i.Offset == offset);
    }
    static bool Refers(Instruction i, string type, string name) {
        var r = i.Operand as MemberReference;
        return r != null && r.DeclaringType.FullName == type && r.Name == name;
    }
    static void Before(MethodDefinition m, Instruction anchor, params Instruction[] block) {
        var il = m.Body.GetILProcessor();
        foreach (var i in block) il.InsertBefore(anchor, i);
    }
    const string GridType = "TheForest.Utils.CullingGrid";
    const string Factory = "UnityEngine.PostProcessing.RenderTextureFactory";
    const string BloomType = "UnityEngine.PostProcessing.BloomComponent";
    static VariableDefinition Local(MethodDefinition m, TypeReference t) {
        var slot = new VariableDefinition(t);
        m.Body.Variables.Add(slot);
        return slot;
    }
    static void RemoveRange(MethodDefinition m, Instruction first, Instruction stop) {
        var del = new HashSet<Instruction>();
        for (var i = first; i != stop; i = i.Next) del.Add(i);
        foreach (var i in m.Body.Instructions.Where(i => !del.Contains(i))) {
            Check(!del.Contains(i.Operand as Instruction) &&
                (!(i.Operand is Instruction[]) || !((Instruction[])i.Operand).Any(del.Contains)),
                "Salto dentro de la zona reemplazada en " + m.Name);
        }
        var il = m.Body.GetILProcessor();
        foreach (var i in del) il.Remove(i);
    }
    static void Grid() {
        // Comprobar cada celda como antes. Una celda visible ya habilitada suma
        // una permanencia. Las entradas nuevas se agregan a la lista sin sumarla.
        // Solo si todas permanecen podemos omitir ordenacion, barridos y borrado.
        var m = Edit(GridType,"Update");
        var active = (FieldReference)At(m,399).Operand;
        var already = (FieldReference)At(m,338).Operand;
        var frame = (FieldReference)At(m,333).Operand;
        var count = new MethodReference("get_Count",game.TypeSystem.Int32,active.FieldType) { HasThis = true };
        Check(active.Name == "_activeCells" && already.Name == "_activeAt" && frame.Name == "_frameCount" &&
              m.Body.InitLocals && m.Body.ExceptionHandlers.Count == 2 &&
              At(m,350).Operand == At(m,368) && Refers(At(m,345),GridType+"/Cell","_enabled"), "Cuadricula");
        var stayed = Local(m,game.TypeSystem.Int32);
        var inc = Instruction.Create(OpCodes.Ldloc,stayed);
        Before(m,At(m,368),Instruction.Create(OpCodes.Br,At(m,368)),inc,
            Instruction.Create(OpCodes.Ldc_I4_1),Instruction.Create(OpCodes.Add),Instruction.Create(OpCodes.Stloc,stayed));
        At(m,350).Operand = inc;
        Before(m,At(m,398),Instruction.Create(OpCodes.Ldloc,stayed),
            Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,active),
            Instruction.Create(OpCodes.Callvirt,count),Instruction.Create(OpCodes.Beq,At(m,717)));
        // En las transiciones solo hay que recalcular las distancias de salida.
        // El primer barrido ya midio las celdas marcadas en este fotograma.
        Before(m,At(m,425),Instruction.Create(OpCodes.Ldloc,m.Body.Variables[12]),
            Instruction.Create(OpCodes.Ldfld,already),Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld,frame),Instruction.Create(OpCodes.Beq,At(m,450)));
    }
    static void LayerDistances() {
        var m = Edit("CullDistanceManager","Update");
        var zone = Local(m,game.TypeSystem.Boolean);
        var end = At(m,230);
        var overlook = At(m,240);
        Check(Refers(end,"TheForest.Utils.LocalPlayer","get_IsInEndgame") &&
              Refers(overlook,"TheForest.Utils.LocalPlayer","get_IsInOverlookArea") &&
              At(m,235).Operand == At(m,299) && At(m,245).Operand == At(m,299), "Zonas");
        // Ambos getters solo leen un campo estatico. Evaluar una vez por camara.
        Before(m,At(m,139),Instruction.Create(OpCodes.Call,(MethodReference)end.Operand),
            Instruction.Create(OpCodes.Call,(MethodReference)overlook.Operand),
            Instruction.Create(OpCodes.Ldc_I4_0),Instruction.Create(OpCodes.Ceq),
            Instruction.Create(OpCodes.And),Instruction.Create(OpCodes.Stloc,zone));
        end.OpCode = OpCodes.Ldloc;
        end.Operand = zone;
        RemoveRange(m,overlook,At(m,250));
    }
    static void Distances() {
        // El limite superior de un intervalo es el inferior del siguiente.
        // Conservar Distance, el criterio inclusivo, el margen y la histeresis.
        var m = Edit("LOD_Settings","GetLOD");
        var v = m.Body.Variables;
        var first = At(m,76);
        var next = At(m,222);
        Check(At(m,231).Operand == first && At(m,151).Operand == next && At(m,163).Operand == next &&
              Refers(At(m,91),"LOD_Settings","currentRanges") && Refers(At(m,122),"LOD_Settings","currentRanges"),
              "Intervalos LOD");
        Before(m,At(m,68),Instruction.Create(OpCodes.Ldloc_3),Instruction.Create(OpCodes.Neg),
            Instruction.Create(OpCodes.Stloc,v[5]));
        At(m,231).Operand = At(m,103);
        RemoveRange(m,first,At(m,103));
        // Probar primero el limite superior. Para objetos mas lejanos no hace
        // falta calcular la diferencia con el limite inferior de este intervalo.
        var advance = Instruction.Create(OpCodes.Ldloc,v[6]);
        Before(m,next,advance,Instruction.Create(OpCodes.Stloc,v[5]));
        var test = Instruction.Create(OpCodes.Ldloc,v[6]);
        Before(m,At(m,168),test,Instruction.Create(OpCodes.Ldloc_0),Instruction.Create(OpCodes.Sub),
            Instruction.Create(OpCodes.Stloc,v[8]),Instruction.Create(OpCodes.Ldloc,v[8]),
            Instruction.Create(OpCodes.Ldc_R4,0f),Instruction.Create(OpCodes.Blt_Un,advance),
            Instruction.Create(OpCodes.Ldloc_0),Instruction.Create(OpCodes.Ldloc,v[5]),
            Instruction.Create(OpCodes.Sub),Instruction.Create(OpCodes.Stloc,v[7]),
            Instruction.Create(OpCodes.Ldloc,v[7]),Instruction.Create(OpCodes.Ldc_R4,0f),
            Instruction.Create(OpCodes.Blt_Un,advance));
        RemoveRange(m,At(m,132),test);

        var owner = Edit("LOD_Manager","Update");
        var uses = owner.Body.Instructions.Where(i=>i.Offset>=593 && Refers(i,"LOD_Manager","get_StipplingRangeMultiplier")).ToArray();
        Check(uses.Length == 10 && uses.All(i=>i.Previous.OpCode == OpCodes.Ldarg_0),"Transiciones de detalle");
        var multiplier = Local(owner,game.TypeSystem.Single);
        Before(owner,uses[0].Next,Instruction.Create(OpCodes.Dup),Instruction.Create(OpCodes.Stloc,multiplier));
        foreach (var call in uses.Skip(1)) {
            call.Previous.OpCode = OpCodes.Ldloc;
            call.Previous.Operand = multiplier;
            owner.Body.GetILProcessor().Remove(call);
        }
    }
    static void Drift() {
        var m = Edit("particleController","LateUpdate");
        var delta = m.Body.Variables[0];
        var scale = At(m,190);
        Check(Refers(At(m,185),"particleController","driftAmount") &&
            Refers(scale,"UnityEngine.Vector3","op_Multiply") && At(m,183).OpCode==OpCodes.Ldloc_0 &&
            Refers(At(m,152),"UnityEngine.ParticleSystem","GetParticles") &&
            Refers(At(m,246),"particleController","lastPos"),"Deriva de particulas");
        var work = At(m,140);
        // El mismo vector corregia cada particula. Escalarlo fuera del bucle.
        Before(m,work,Instruction.Create(OpCodes.Ldloc_0),Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld,(FieldReference)At(m,185).Operand),
            Instruction.Create(OpCodes.Call,(MethodReference)scale.Operand),Instruction.Create(OpCodes.Stloc_0));
        RemoveRange(m,At(m,184),At(m,195));
        // Comparacion exacta para no perder movimientos submilimetricos.
        // Con deriva nula tampoco se necesita una transferencia ida y vuelta.
        foreach (var axis in new[]{"x","y","z"}) {
            var f = unity.GetType("UnityEngine.Vector3").Fields.Single(t=>t.Name==axis);
            Before(m,work,Instruction.Create(OpCodes.Ldloca,delta),Instruction.Create(OpCodes.Ldfld,game.ImportReference(f)),
                Instruction.Create(OpCodes.Ldc_R4,0f),Instruction.Create(OpCodes.Bne_Un,work));
        }
        Before(m,work,Instruction.Create(OpCodes.Br,At(m,234)));
    }
    static void TemporaryTargets() {
        // Los unicos consumidores de esta sobrecarga son los intermedios de
        // color de TAA y FXAA. TAA toma la profundidad de la entrada original.
        var m = Edit(Factory,"Get",1);
        var copies = game.GetTypes().SelectMany(t=>t.Methods).Where(f=>f.HasBody)
            .SelectMany(f=>f.Body.Instructions.Where(i=>i.Operand==m).Select(i=>f)).ToArray();
        Check(copies.Length==2 && copies.All(f=>f.Name=="OnRenderImage" &&
            f.DeclaringType.FullName=="UnityEngine.PostProcessing.PostProcessingBehaviour") &&
            Refers(At(m,14),"UnityEngine.RenderTexture","get_depth"),"Destino de color");
        At(m,13).OpCode = OpCodes.Ldc_I4_0;
        m.Body.GetILProcessor().Remove(At(m,14));

        // Remove devuelve si la textura pertenecia al conjunto. Usar ese valor
        // mantiene la deteccion de una doble liberacion con una sola busqueda.
        var free = Edit(Factory,"Release");
        var contains = At(free,20);
        Check(((MethodReference)contains.Operand).Name=="Contains" &&
            ((MethodReference)At(free,54).Operand).Name=="Remove","Conjunto de texturas");
        contains.Operand = At(free,54).Operand;
        At(free,25).Operand = At(free,60);
        RemoveRange(free,At(free,47),At(free,60));
    }
    static void Bloom() {
        // Misma piramide, formatos y pases de filtrado. Devolver cada temporal
        // tras su ultimo uso. El resultado se mantiene hasta el pase de composicion.
        var m = Edit(BloomType,"Prepare");
        var v = m.Body.Variables;
        Check(Refers(At(m,635),"UnityEngine.Graphics","Blit") &&
              Refers(At(m,836),Factory,"Release") && At(m,818).Operand==At(m,677) &&
              At(m,657).Operand==v[20] && At(m,665).Operand==v[17] &&
              At(m,847).Operand==v[22],"Piramide bloom");
        var context = (FieldReference)At(m,824).Operand;
        var pool = (FieldReference)At(m,829).Operand;
        var release = (MethodReference)At(m,836).Operand;
        Action<int,int> recycle = (off,index) => Before(m,At(m,off),
            Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,context),
            Instruction.Create(OpCodes.Ldfld,pool),Instruction.Create(OpCodes.Ldloc,v[index]),
            Instruction.Create(OpCodes.Callvirt,release));
        recycle(535,16);
        recycle(640,17);
        recycle(640,21);
        // Limpiar unicamente las ranuras escritas. Con un solo nivel el resultado
        // pertenece al primer vector y tampoco debe liberarse antes del compositor.
        At(m,818).Operand = At(m,788);
        At(m,816).OpCode = OpCodes.Ldloc;
        At(m,816).Operand = v[11];
        RemoveRange(m,At(m,677),At(m,788));
        RemoveRange(m,At(m,823),At(m,841));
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
    public static bool EqualInstruction(Instruction x, Instruction y) {
        if (x.Offset != y.Offset || x.OpCode != y.OpCode) return false;
        if (x.Operand is Instruction[]) return ((Instruction[])x.Operand).Select(i=>i.Offset)
            .SequenceEqual(((Instruction[])y.Operand).Select(i=>i.Offset));
        if (x.Operand is Instruction) return ((Instruction)x.Operand).Offset == ((Instruction)y.Operand).Offset;
        if (x.Operand is MemberReference || x.Operand is CallSite)
            return x.Operand.ToString() == y.Operand.ToString();
        if (x.Operand is VariableDefinition || x.Operand is ParameterDefinition)
            return x.Operand.ToString() == y.Operand.ToString();
        return Object.Equals(x.Operand,y.Operand);
    }
    static void Verify(ModuleDefinition before, ModuleDefinition after) {
        Check(before.Architecture == after.Architecture && before.Runtime == after.Runtime &&
            before.AssemblyReferences.Select(x=>x.FullName).SequenceEqual(after.AssemblyReferences.Select(x=>x.FullName)),
            "Cambios de plataforma o dependencias");
        var methods = after.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody).ToArray();
        var old = before.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody).ToArray();
        Check(old.Length == 38094 && methods.Length == old.Length, "Cantidad de metodos");
        int edits = 0;
        for (int k = 0; k < methods.Length; k++) {
            var a = old[k];
            var b = methods[k];
            Check(a.FullName == b.FullName, "Orden de metodos");
            var x = a.Body.Instructions;
            var y = b.Body.Instructions;
            if (changed.Contains(a.FullName)) {
                CheckFlow(b);
                edits++;
                Check(a.Body.ExceptionHandlers.Count == b.Body.ExceptionHandlers.Count, "Manejadores");
                Console.WriteLine("Verificado: " + b.DeclaringType.Name + "." + b.Name);
                continue;
            }
            Check(x.Count == y.Count && a.Body.CodeSize == b.Body.CodeSize &&
                a.Body.ExceptionHandlers.Count == b.Body.ExceptionHandlers.Count, a.FullName);
            for (int j = 0; j < x.Count; j++)
                if (!EqualInstruction(x[j],y[j])) throw new InvalidDataException("Cambio inesperado en " + a.FullName);
        }
        Check(edits == 8 && edits == changed.Count, "Lista de cambios");
        Console.WriteLine("Verificacion correcta. Metodos ajustados: {0}. Sin cambios de instrucciones: {1}.",
            edits, methods.Length - edits);
    }
    public static int Build(string[] args) {
        try {
            Check(args.Length == 3 && !File.Exists(args[1]), "Indica la DLL base, la salida nueva y Managed");
            var dir = Path.GetFullPath(args[2]);
            var baseData = CheckedFile(args[0],BaseHash);
            var unityData = CheckedFile(Path.Combine(dir,"UnityEngine.dll"),UnityHash);
            using (var resolver = new DefaultAssemblyResolver()) {
                foreach (var d in resolver.GetSearchDirectories()) resolver.RemoveSearchDirectory(d);
                resolver.AddSearchDirectory(dir);
                var p = new ReaderParameters { AssemblyResolver = resolver };
                using (game = ModuleDefinition.ReadModule(new MemoryStream(baseData),p))
                using (unity = ModuleDefinition.ReadModule(new MemoryStream(unityData),p))
                using (var ms = new MemoryStream()) {
                    Grid();
                    LayerDistances();
                    Distances();
                    Drift();
                    TemporaryTargets();
                    Bloom();
                    game.Write(ms);
                    var bytes = ms.ToArray();
                    using (var a = ModuleDefinition.ReadModule(new MemoryStream(baseData)))
                    using (var b = ModuleDefinition.ReadModule(new MemoryStream(bytes))) Verify(a,b);
                    using (var f = new FileStream(args[1],FileMode.CreateNew,FileAccess.Write))
                        f.Write(bytes,0,bytes.Length);
                }
            }
            return 0;
        } catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
    }
}
