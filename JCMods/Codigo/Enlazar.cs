using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;
using O=Mono.Cecil.Cil.OpCodes;
partial class Enlazar {
 static ModuleDefinition g,rt;
 static TypeDefinition api;
 static readonly HashSet<string> changed=new HashSet<string>();
 const string World="TheForest.Buildings.World.";
 const string Player="TheForest.Items.Inventory.PlayerInventory";
 static void Check(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
 static MethodDefinition Find(string type,string method,int count=-1){
    return g.GetType(type).Methods.Single(x=>x.Name==method&&(count<0||x.Parameters.Count==count));
 }
 static FieldDefinition F(string t,string name){return g.GetType(t).Fields.Single(x=>x.Name==name);}
 static MethodDefinition Edit(string t,string n,int count=-1){
    var m=Find(t,n,count);changed.Add(m.FullName);return m;
 }
 static TypeReference Import(TypeReference type){
    if(type is ByReferenceType)return new ByReferenceType(Import(type.GetElementType()));
    if(type.Scope.Name=="Assembly-CSharp")return g.GetType(type.FullName);
    return g.ImportReference(type);
 }
 static MethodReference Fn(string method){
    var def=api.Methods.Single(i=>i.Name==method&&i.IsStatic&&i.IsPublic);
    var call=new MethodReference(method,Import(def.ReturnType),g.ImportReference(api));
    foreach(var p in def.Parameters)call.Parameters.Add(new ParameterDefinition(Import(p.ParameterType)));
    return call;
 }
 static FieldReference Stage(){return g.ImportReference(api.Fields.Single(i=>i.Name=="Stage"));}
 static Instruction At(MethodDefinition m,int offset){return m.Body.Instructions.Single(i=>i.Offset==offset);}
 static Instruction Op(OpCode code){return Instruction.Create(code);}
 static Instruction Call(string name){return Instruction.Create(O.Call,Fn(name));}
 static Instruction A(){return Op(O.Ldarg_0);}
 static void Before(MethodDefinition m,Instruction first,params Instruction[] seq){
    foreach(var i in seq)m.Body.GetILProcessor().InsertBefore(first,i);
 }
 static void Start(MethodDefinition m,params Instruction[] seq){Before(m,m.Body.Instructions[0],seq);}
 static void After(MethodDefinition m,int offset,params Instruction[] seq){Before(m,At(m,offset).Next,seq);}
 static void Gameplay(){
    // Only divert the true result of MainEffect, never the full-inventory path.
    var collect=Edit("TheForest.Items.World.PickUp","Collect");
    var success=At(collect,312);
    Check(success.OpCode==O.Brtrue && success.Operand==At(collect,328),"Recogida");
    var ci=collect.Body.GetILProcessor();
    var pick=A();success.Operand=pick;ci.Append(pick);
    ci.Append(Call("CavePickup"));ci.Emit(O.Brfalse,At(collect,328));
    ci.Emit(O.Ldarg_0);ci.Emit(O.Call,Find("TheForest.Items.World.PickUp","CollectBonuses"));ci.Emit(O.Ret);

    var expanded=Edit("LocalMods.JCMICLimits","Expanded");
    expanded.Body=new MethodBody(expanded);
    var il=expanded.Body.GetILProcessor();
    il.Emit(O.Ldarg_0);il.Emit(O.Ldarg_1);il.Emit(O.Call,Fn("Scale"));il.Emit(O.Ret);
    var max=Edit(Player,"GetMaxAmountOf");
    After(max,29,Op(O.Ldarg_1),Call("Effective"));
    var slow=Edit("HudGui","ShowItemInfoViewDelayed");
    var delay=slow.Body.Instructions.Single(i=>i.OpCode==O.Ldc_R4 && (float)i.Operand==.08f);
    Before(slow,delay.Next,Call("Tooltip"));
    Start(Edit(Player,"Update"),A(),Call("Tick"));
    const string craft="TheForest.Buildings.Creation.Craft_Structure";
    After(Edit(craft,"GetBuildInputDown"),97,Call("BuildButton"));
    var place=Edit("KeepAboveTerrain","Update");
    After(place,233,Call("Turn"));
    After(place,322,A(),Call("Precise"));
    var trees=Edit("ShelterTrigger","CheckRegrowTrees");
    After(trees,0,Call("Regrow"));After(trees,89,Call("TreeDivisor"));
    After(Edit(World+"RainCollector","Update"),32,Call("Gather"));
    After(Edit(World+"TreesapSource","AddRandomAmount"),17,Call("Gather"));
    const string lamp="TheForest.Items.World.BatteryBasedLight";
    After(Edit(lamp,"Update"),80,Call("Power"));
    var beam=Edit(lamp,"SetIntensity");
    Start(beam,Op(O.Ldarg_1),Call("Beam"),Instruction.Create(O.Starg,beam.Parameters[0]));
    var sky=Edit("Atmosphere","Update");
    var ambient=sky.Body.Instructions.Where(i=>i.Operand is MethodReference &&
      ((MethodReference)i.Operand).Name=="set_ambientLight").ToArray();
    Check(ambient.Length==2,"Iluminacion");foreach(var setter in ambient)Before(sky,setter,Call("Ambient"));
    foreach(var type in new[]{"LogHolder",World+"MultiItemHolder",World+"MultiHolder"}){
        foreach(var name in type.EndsWith(".MultiHolder")?new[]{"RockContentUpdate","LogContentUpdate","StickContentUpdate"}:new[]{"Update"}){
            var m=Edit(type,name);
            var actions=m.Body.Instructions.Where(i=>i.OpCode==O.Call&&((MethodReference)i.Operand).Name=="GetButtonDown" &&
                (i.Previous.Operand as string=="Take"||i.Previous.Operand as string=="Craft")).ToArray();
            Check(actions.Length==2,"Almacen "+m);
            foreach(var call in actions)call.Operand=Fn("Transfer");
        }
    }
 }
 static void Save(){
    var dir=Edit("TheForest.Utils.SaveSlotUtils","GetLocalSlotPath",0);
    var entry=dir.Body.Instructions.First();
    Start(dir,Instruction.Create(O.Ldsfld,Stage()),Instruction.Create(O.Brfalse,entry),Instruction.Create(O.Ldsfld,Stage()),Op(O.Ret));
    foreach(var name in new[]{"ShouldUseCloud","CloudSave"}){
        var m=Edit("CoopSteamCloud",name);
        Check(m.ReturnType.MetadataType==MetadataType.Boolean,"Cloud");
        Start(m,Instruction.Create(O.Ldsfld,Stage()),Instruction.Create(O.Brfalse,m.Body.Instructions[0]),Op(O.Ldc_I4_0),Op(O.Ret));
    }
 }
// JCBP 2.2. Los desplazamientos corresponden al perfil base 151 verificado.
 // Todos los temporales pertenecen a la llamada. No se guardan datos de escena.
 const string Grass="AdvancedTerrainGrass.GrassManager";
 static VariableDefinition Local(MethodDefinition m,TypeReference t){
    var v=new VariableDefinition(t);m.Body.Variables.Add(v);return v;
 }
 static void Cut(MethodDefinition m,params int[] ranges){
    var drop=new HashSet<Instruction>();
    for(int j=0;j<ranges.Length;j+=2){
        var end=At(m,ranges[j+1]);
        for(var i=At(m,ranges[j]);i!=end;i=i.Next){
            Check(i!=null&&drop.Add(i),"Intervalo de IL "+m);
        }
    }
    foreach(var i in m.Body.Instructions.Where(i=>!drop.Contains(i))){
        var targets=i.Operand as Instruction[];
        Check(!drop.Contains(i.Operand as Instruction) && (targets==null || !targets.Any(drop.Contains)),"Salto a bloque retirado "+m);
    }
    foreach(var h in m.Body.ExceptionHandlers)
        Check(!new[]{h.TryStart,h.TryEnd,h.HandlerStart,h.HandlerEnd,h.FilterStart}.Any(drop.Contains),"Region protegida "+m);
    var il=m.Body.GetILProcessor();
    foreach(var i in m.Body.Instructions.Where(drop.Contains).Reverse().ToArray())il.Remove(i);
 }
 static void Reuse(MethodDefinition m,int first,int last,VariableDefinition v){
    var start=At(m,first);var end=At(m,last);
    Cut(m,start.Next.Offset,end.Next.Offset);
    start.OpCode=O.Ldloc;start.Operand=v;
 }
 static void Capture(MethodDefinition m,int offset,VariableDefinition v){
    After(m,offset,Op(O.Dup),Instruction.Create(O.Stloc,v));
 }
 static void Same(MethodDefinition m,int a,int b,int last){
    var end=At(m,last);var j=At(m,b);
    for(var i=At(m,a);;i=i.Next,j=j.Next){
        Check(i.OpCode==j.OpCode&&(Object.Equals(i.Operand,j.Operand)||
            (i.Operand is MemberReference && j.Operand is MemberReference &&
             ((MemberReference)i.Operand).FullName==((MemberReference)j.Operand).FullName)),"Expresiones distintas en "+m+" "+i+" / "+j);
        if(i==end)return;
    }
 }
 static void GrassDraw(){
    var m=Edit(Grass,"DrawGrass");
    var p=Local(m,((MethodReference)At(m,109).Operand).ReturnType);
    Same(m,103,180,109);
    Capture(m,109,p);Reuse(m,180,186,p);
    var cell=Local(m,g.GetType("AdvancedTerrainGrass.GrassCellContent"));
    // Una consulta de indice por elemento. Se mantienen la prueba de estado y el orden de dibujo.
    foreach(int at in new[]{1038,1146,1274}){
        Same(m,at,at+31,at+19);
        Check(At(m,at+19).OpCode==O.Ldelem_Ref&&At(m,at+26).OpCode==O.Beq,"Estado de hierba");
        Capture(m,at+19,cell);Reuse(m,at+31,at+50,cell);
    }
 }
 static void GrassBuild(){
    var m=Edit(Grass,"InitCellContent");
    var v=m.Body.Variables;
    // Cada muestra lateral comparte una coordenada con el centro del mapa de alturas.
    foreach(int start in new[]{955,1000,1025,1070}){
        bool y=start<1025;
        Same(m,y?733:714,start,y?749:730);
        Reuse(m,start,start+16,v[y?31:30]);
    }
    // Las otras cuatro coordenadas mantienen el desplazamiento original antes de multiplicar.
    foreach(int start in new[]{721,740}){
        var scale=Local(m,g.TypeSystem.Single);
        foreach(int dest in start==721?new[]{945,990}:new[]{1052,1097}){
            Same(m,start,dest,start+8);Reuse(m,dest,dest+8,scale);
        }
        Capture(m,start+8,scale);
    }
    // Los seis productos cruzados de la rotacion se repiten en la diagonal opuesta.
    foreach(var pair in new[]{new[]{2196,2304},new[]{2217,2325},new[]{2250,2434},
                              new[]{2271,2455},new[]{2380,2488},new[]{2401,2509}}){
        int a=pair[0],b=pair[1];
        Same(m,a,b,a+20);
        var term=Local(m,g.TypeSystem.Single);
        Capture(m,a+20,term);Reuse(m,b,b+20,term);
    }
    // La escala uniforme ya esta en V_50. Aplicarla en la primera escritura
    // evita releer y volver a guardar los nueve componentes de la matriz.
    foreach(int at in new[]{1448,1461,1474})
        Check(At(m,at).Operand==v[50]&&At(m,at).OpCode==O.Ldloc_S,"Escala de hierba");
    int n=0;
    foreach(int at in new[]{2185,2239,2293,2347,2369,2423,2477,2531,2553}){
        var store=At(m,at);
        Check(store.OpCode==O.Stfld&&store.Operand==At(m,2582+29*n++).Operand,"Matriz de hierba");
        Before(m,store,Op(O.Conv_R4),Instruction.Create(O.Ldloc,v[50]),Op(O.Mul));
    }
    Cut(m,2558,2819);
    Reuse(m,3074,3080,v[50]);
 }
 static void HeadJoints(){
    var m=Edit("HeadLookController","LateUpdate");
    var tr=F("NonAffectedJoints","joint").FieldType;
    var tmp=Local(m,tr);
    var def=tr.Resolve();
    var count=g.ImportReference(def.Methods.Single(f=>f.Name=="get_childCount"));
    var child=g.ImportReference(def.Methods.Single(f=>f.Name=="GetChild"&&f.Parameters.Count==1));
    // Los dos foreach terminan al primer hijo. Unity crea un enumerador de clase
    // sin IDisposable. Consultar el mismo primer hijo solo si existe.
    foreach(var s in new[]{new[]{51,57,73,115,158},new[]{1086,1093,1110,1145,1190}}){
        var entry=At(m,s[0]);var store=At(m,s[2]);var exit=At(m,s[4]);
        var h=m.Body.ExceptionHandlers.Single(e=>e.TryStart==At(m,s[1])&&e.HandlerEnd==exit);
        Check(h.HandlerType==ExceptionHandlerType.Finally && ((MethodReference)entry.Operand).Name=="GetEnumerator" &&
            At(m,s[3]).OpCode==O.Leave && ((Instruction)At(m,s[3]).Operand).Operand==exit,"Recorrido de articulaciones");
        m.Body.ExceptionHandlers.Remove(h);
        Cut(m,entry.Next.Offset,s[2],s[3],s[4]);
        entry.OpCode=O.Stloc;entry.Operand=tmp;
        Before(m,store,Instruction.Create(O.Ldloc,tmp),Instruction.Create(O.Callvirt,count),Instruction.Create(O.Brfalse,exit),
               Instruction.Create(O.Ldloc,tmp),Op(O.Ldc_I4_0),Instruction.Create(O.Callvirt,child));
    }
 }
 static void EnemyPositions(){
    var m=Edit("mutantAI","Update");
    var v=m.Body.Variables;
    // La proyeccion de la altura en la copia local nunca se lee. Conservar
    // el vector original para la ruta sin jugador remoto. V_2 es el enemigo.
    Check(m.Body.Instructions.Count(i=>i.Operand==v[1]||i.OpCode==O.Ldloc_1||i.OpCode==O.Stloc_1)==2,"Posicion del jugador");
    Cut(m,664,666,678,690);
    foreach(int a in new[]{736,793,920,966}){
        Same(m,666,a,672);Reuse(m,a,a+6,v[2]);
    }
    foreach(int a in new[]{804,843}){
        Same(m,755,a,772);Reuse(m,a,a+17,v[4]);
    }
    foreach(int a in new[]{940,977,1004}){
        Same(m,653,a,658);Reuse(m,a,a+5,v[1]);
    }
 }
 static void Perf(){
    Perf25();Perf24();GrassDraw();GrassBuild();HeadJoints();EnemyPositions();
    int count=0,groups=0;
    foreach(string type in new[]{"TheForestAtmosphere","playerAnimatorControl","PlayerStats","Fish","mutantAnimatorControl","dummyAnimatorControl","mutantAI","CoopMutantTransformDelayer"}){
        var m=Find(type,type=="Fish"?"LateUpdate":"Update");
        foreach(var name in new[]{"get_deltaTime","get_time"}){
            var calls=m.Body.Instructions.Where(i=>i.OpCode==O.Call&&((MethodReference)i.Operand).Name==name &&
                ((MethodReference)i.Operand).DeclaringType.FullName=="UnityEngine.Time").ToArray();
            if(calls.Length<3)continue;
            changed.Add(m.FullName);groups++;count+=calls.Length;
            var temp=new VariableDefinition(g.TypeSystem.Single);m.Body.Variables.Add(temp);
            Start(m,Instruction.Create(O.Ldc_R4,-1f),Instruction.Create(O.Stloc,temp));
            foreach(var i in calls){
                i.OpCode=O.Ldloca;i.Operand=temp;
                Before(m,i.Next,Call(name=="get_time"?"ClockTime":"Delta"));
            }
        }
    }
    foreach(string type in new[]{"mutantVis","creatureVis"}){
        var m=Edit(type,"Update");
        var calls=m.Body.Instructions.Where(i=>i.OpCode==O.Call&&((MethodReference)i.Operand).Name=="get_main" &&
            ((MethodReference)i.Operand).DeclaringType.FullName=="UnityEngine.Camera").ToArray();
        Check(calls.Length==2,"Camara");
        var temp=new VariableDefinition(((MethodReference)calls[0].Operand).ReturnType);m.Body.Variables.Add(temp);
        Before(m,calls[0].Next,Op(O.Dup),Instruction.Create(O.Stloc,temp));
        calls[1].OpCode=O.Ldloc;calls[1].Operand=temp;
    }
    Console.WriteLine("JCBP: {0} lecturas en {1} grupos, dos consultas redundantes de camara eliminadas.",count,groups);
 }
 static void LongBranches(MethodDefinition m){
    foreach(var i in m.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget)){
        var code=i.OpCode.Code.ToString().Replace("_S","").Replace("_","").ToLowerInvariant();
        var field=typeof(O).GetFields().Single(f=>f.Name.Replace("_","").ToLowerInvariant()==code);
        i.OpCode=(OpCode)field.GetValue(null);
    }
 }
 static int Main(string[] args){
    try{
        using(var resolver=new DefaultAssemblyResolver()){
            foreach(var s in resolver.GetSearchDirectories())resolver.RemoveSearchDirectory(s);
            resolver.AddSearchDirectory(args[3]);resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(args[1])));
            var rp=new ReaderParameters{AssemblyResolver=resolver};
            using(g=ModuleDefinition.ReadModule(args[0],rp))
            using(rt=ModuleDefinition.ReadModule(args[1],rp)){
                api=rt.GetType("JCPlay");Gameplay();Save();if(args[4]=="1")Perf();
                foreach(var m in g.GetTypes().SelectMany(t=>t.Methods).Where(m=>changed.Contains(m.FullName)))LongBranches(m);
                Check(!g.AssemblyReferences.Any(r=>r.Name=="Assembly-CSharp"),"Referencia circular interna");
                using(var f=new FileStream(args[2],FileMode.CreateNew,FileAccess.ReadWrite))g.Write(f);
            }
            using(var after=ModuleDefinition.ReadModule(args[2],rp)){
                var all=after.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody).ToArray();
                var methods=all.Where(m=>changed.Contains(m.FullName)).ToArray();
                Check(methods.Length==changed.Count,"Metodo ausente");
                foreach(var m in methods){
                    foreach(var i in m.Body.Instructions)
                        if(i.OpCode.OperandType==OperandType.InlineBrTarget)Check(i.Operand is Instruction,m.FullName);
                    IrisXe.CheckFlow(m);
                }
                Check(all.Length==38101-(args[4]=="1"?0:6),"Numero de metodos "+all.Length);
                File.WriteAllLines(args[2]+".audit",methods.Select(m=>m.MetadataToken.ToInt32().ToString()).ToArray());
                Console.WriteLine("JC Mods: "+changed.Count+" rutas comprobadas.");
            }
        }return 0;
    }catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
}
