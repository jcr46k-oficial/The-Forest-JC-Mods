// Pruebas locales de JCBP y JC Mods. Solo se modifican copias en memoria.
// Compilar x64 con csc de .NET Framework y la referencia a Mono.Cecil.
// Argumentos: directorio Managed, copia con Optimizacion, DLL con JCBP activo y JCForest.dll.
// La prueba de bloom ejecuta la secuencia de operaciones sobre texturas simuladas.
// No arranca The Forest ni escribe en las bibliotecas del juego.
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Diagnostics;
using Op=Mono.Cecil.Cil.OpCodes;
public partial class Compare {
 static BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static Assembly engine;
 static object Blank(Type t) {
    var o=FormatterServices.GetUninitializedObject(t);
    GC.SuppressFinalize(o);
    if(engine.GetType("UnityEngine.Object").IsAssignableFrom(t))
        engine.GetType("UnityEngine.Object").GetField("m_CachedPtr",flags).SetValue(o,new IntPtr(1));
    return o;
 }
 static void Set(object obj,string field,object val) {
    var type=obj as Type ?? obj.GetType();
    var f=type.GetField(field,flags);
    if(f==null)throw new Exception(type+"::"+field);
    f.SetValue(obj is Type ? null : obj,val);
 }
 static object Read(object obj,string field) { return obj.GetType().GetField(field,flags).GetValue(obj); }
 static void Assert(bool b,string msg){if(!b)throw new Exception(msg);}
 static MethodDefinition Get(ModuleDefinition m,string t,string n,int args=-1) {
    return m.GetType(t).Methods.Single(x=>x.Name==n && (args==-1||x.Parameters.Count==args));
 }
 static ILProcessor Reset(MethodDefinition m){
    m.IsInternalCall=false; m.IsIL=true;m.IsManaged=true;
    m.Body=new Mono.Cecil.Cil.MethodBody(m);
    return m.Body.GetILProcessor();
 }
 static void Redirect(MethodDefinition m,string fn,bool self=false) {
    var il=Reset(m);
    if(self)il.Emit(Op.Ldarg_0);
    foreach(var a in m.Parameters)il.Emit(Op.Ldarg,a);
    il.Emit(Op.Call,m.Module.ImportReference(typeof(Compare).GetMethod(fn)));
    if(m.ReturnType.MetadataType==MetadataType.Class)il.Emit(Op.Castclass,m.ReturnType);
    if(m.ReturnType.MetadataType==MetadataType.ValueType)il.Emit(Op.Unbox_Any,m.ReturnType);
    il.Emit(Op.Ret);
 }
 static object pos;
 public static object Position(){return pos;}
 public static int comparisons,distances;
 public static void CountSort(){comparisons++;}
 public static void CountDistance(){distances++;}
 static void Count(MethodDefinition m, string fn){
    var il=m.Body.GetILProcessor();
    il.InsertBefore(m.Body.Instructions[0],Instruction.Create(Op.Call,m.Module.ImportReference(typeof(Compare).GetMethod(fn))));
 }
 static Type vector;
 static object Vec(float x,float y,float z){return Activator.CreateInstance(vector,new object[]{x,y,z});}
 public static int particleCount=50,readbacks,uploads;
 public static int PartCount(){return particleCount;}
 public static int GetParticles(Array result){readbacks++;return particleCount;}
 public static void SetParticles(Array result,int n){uploads++;}
 static Dictionary<object,int[]> sizes=new Dictionary<object,int[]>();
 static HashSet<object> live=new HashSet<object>();
 static List<string> trace=new List<string>();
 static int peak;
 static object backdrop,output;
 public static object Alloc(int w,int h,int depth,int fmt,int rw) {
    Assert(depth==0,"profundidad");
    var rt=Blank(engine.GetType("UnityEngine.RenderTexture"));
    sizes[rt]=new[]{w,h}; live.Add(rt);peak=Math.Max(peak,live.Count);return rt;
 }
 public static int Width(object rt){return sizes[rt][0];}
 public static int Height(object rt){return sizes[rt][1];}
 public static void Release(object rt){Assert(live.Remove(rt),"doble liberacion");}
 public static void SaveTex(object obj,int id,object rt){backdrop=rt;output=rt;}
 public static void Blit(object src,object dst,object mat,int pass) {
    Assert(live.Contains(dst) && (pass==0||live.Contains(src)) && (pass!=3||live.Contains(backdrop)),"lectura despues de liberar");
    trace.Add(pass+"@"+Width(dst)+"x"+Height(dst));
 }
 public static int levels=1;
 public static int Levels(){return levels;}
 static void SetupEngine(ModuleDefinition u){
    foreach(var m in u.GetTypes().SelectMany(t=>t.Methods).Where(f=>f.IsInternalCall).ToList()){
        var il=Reset(m);il.Emit(Op.Ldnull);il.Emit(Op.Throw);
    }
    string pre="UnityEngine.";
    Redirect(Get(u,pre+"Transform","get_position"),"Position");
    var inv=Reset(Get(u,pre+"Transform","InverseTransformDirection",1));
    inv.Emit(Op.Ldarg_1);inv.Emit(Op.Ret);
    Redirect(Get(u,pre+"ParticleSystem","get_particleCount"),"PartCount");
    Redirect(Get(u,pre+"ParticleSystem","GetParticles",1),"GetParticles");
    Redirect(Get(u,pre+"ParticleSystem","SetParticles",2),"SetParticles");
    Count(Get(u,pre+"Vector2","Distance"),"CountDistance");
    Redirect(Get(u,pre+"RenderTexture","GetTemporary",5),"Alloc");
    Redirect(Get(u,pre+"RenderTexture","ReleaseTemporary",1),"Release");
    foreach(string t in new[]{"Texture","RenderTexture"}){
        foreach(var m in u.GetType(pre+t).Methods.Where(x=>x.Name=="get_width"||x.Name=="get_height"))
            Redirect(m,m.Name=="get_width"?"Width":"Height",true);
    }
    Reset(Get(u,pre+"Texture","set_filterMode")).Emit(Op.Ret);
    Reset(Get(u,pre+"Texture","set_wrapMode")).Emit(Op.Ret);
    Reset(Get(u,pre+"Object","set_name")).Emit(Op.Ret);
    Redirect(u.GetType(pre+"Graphics").Methods.Single(m=>m.Name=="Blit" && m.Parameters.Count==4 && m.Parameters[3].ParameterType.MetadataType==MetadataType.Int32),"Blit");
    Redirect(u.GetType(pre+"Material").Methods.Single(m=>m.Name=="SetTexture"&&m.Parameters.Count==2 && m.Parameters[0].ParameterType.MetadataType==MetadataType.Int32),"SaveTex",true);
 }
 static Assembly Load(ModuleDefinition m) {using(var s=new MemoryStream()){m.Write(s);return Assembly.Load(s.ToArray());}}
 const string pp="UnityEngine.PostProcessing.";
 const string grid="TheForest.Utils.CullingGrid";
 static Assembly ForTest(ModuleDefinition m){
    foreach(var t in m.GetTypes())foreach(var f in t.Methods.Where(x=>x.Name==".cctor")) Reset(f).Emit(Op.Ret);
    Count(Get(m,grid,"<Update>m__0"),"CountSort");
    var bloom=Get(m,pp+"BloomComponent","Prepare");
    var il=bloom.Body.GetILProcessor();
    var first=bloom.Body.Instructions.Single(i=>i.Offset==363);
    var end=bloom.Body.Instructions.Single(i=>i.Operand is FieldReference && ((FieldReference)i.Operand).Name=="_BloomTex").Next.Next;
    while(bloom.Body.Instructions.First()!=first)il.Remove(bloom.Body.Instructions.First());
    while(bloom.Body.Instructions.Last()!=end)il.Remove(bloom.Body.Instructions.Last());
    il.Emit(Op.Ret);
    il.InsertBefore(first,Instruction.Create(Op.Ldc_I4,800));
    il.InsertBefore(first,Instruction.Create(Op.Stloc,bloom.Body.Variables[5]));
    il.InsertBefore(first,Instruction.Create(Op.Ldc_I4,450));
    il.InsertBefore(first,Instruction.Create(Op.Stloc,bloom.Body.Variables[6]));
    il.InsertBefore(first,Instruction.Create(Op.Ldarg_2));
    il.InsertBefore(first,Instruction.Create(Op.Stloc,bloom.Body.Variables[4]));
    il.InsertBefore(first,Instruction.Create(Op.Call,m.ImportReference(typeof(Compare).GetMethod("Levels"))));
    il.InsertBefore(first,Instruction.Create(Op.Stloc,bloom.Body.Variables[11]));
    Observe25(m);Scene22(m);Regions24(m);Redirect(Get(m,"Ceto.ImageBlur","DownSample"),"WaterPass");Redirect(Get(m,"Ceto.ImageBlur","FourTapCone"),"Cone");return Load(m);
 }
 static readonly Dictionary<string,int> ids=new Dictionary<string,int>();
 static int lookups;
 public static int ShaderId(string name){
    ++lookups; if(!ids.ContainsKey(name))ids[name]=ids.Count+1;return ids[name];
 }
 static void Jit(Assembly img,ModuleDefinition a,ModuleDefinition b){
    int verified=0;
    var src=a.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody).ToArray(); int cursor=0;
    foreach(var m in b.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody)){
       var k=m.MetadataToken.ToInt32(); if(cursor==src.Length || src[cursor].FullName!=m.FullName){Assert(m.DeclaringType.Namespace=="LocalMods","extra");RuntimeHelpers.PrepareMethod(img.ManifestModule.ResolveMethod(k).MethodHandle);verified++;continue;} var old=src[cursor++];
       Assert(old.FullName==m.FullName,"identidad");
       if(old.Body.Instructions.Select(i=>i.ToString()).SequenceEqual(m.Body.Instructions.Select(i=>i.ToString())))continue;
       RuntimeHelpers.PrepareMethod(img.ManifestModule.ResolveMethod(k).MethodHandle);verified++;
    }
    Assert(verified==90,"cambios "+verified); Console.WriteLine("JIT con motor simulado: "+verified+" metodos OK");
 }
 static List<string> Grids(Assembly a){
    var t=a.GetType(grid);var g=Blank(t);
    Set(g,"_gridSize",25);Set(g,"_gridWorldSize",75f);Set(g,"_onRadius",300f);
    Set(a.GetType("TheForest.Utils.LocalPlayer"),"Transform",Blank(engine.GetType("UnityEngine.Transform")));
    t.GetMethod("Awake",flags).Invoke(g,null);
    var run=(Action)Delegate.CreateDelegate(typeof(Action),g,t.GetMethod("Update",flags));
    var cells=(Array)Read(g,"_rendererGrid");
    var enabled=cells.GetType().GetElementType().GetField("_enabled",flags);
    var trace=new List<string>(); comparisons=0; distances=0;
    var rand=new Random(6161);
    for(int i=0;i<900;i++){
        float x=i<200?0:i<750?(i-475)*3:rand.Next(-1800,1800);
        float z=i<200?0:i<750?(float)Math.Cos(i/50.0)*350:rand.Next(-1800,1800);
        pos=Vec(x,14,z);run();
        var mask=new char[625];int j=0;
        foreach(var c in cells)mask[j++]=(bool)enabled.GetValue(c)?'1':'0';
        trace.Add(new String(mask));
    }
    Assert(trace.Distinct().Count()>50,"trayectoria");
    Console.WriteLine("Cuadricula: "+distances+" distancias, "+comparisons+" comparaciones de orden");
    return trace;
 }
 static List<int> Lod(Assembly a) {
    var t=a.GetType("LOD_Settings"); var settings=Blank(t);
    var manager=a.GetType("LOD_Manager"); var mgr=Blank(manager);Set(manager,"instance",mgr);
    var test=t.GetMethod("GetLOD",flags);var results=new List<int>();
    var rand=new Random(147);
    float[] edge={0,1,19.5f,20f,20.5f,21,40,39.5f,40.5f,100,99.5f,100.5f,float.PositiveInfinity,float.NaN};
    foreach(var r in new[]{new float[]{20,40},new float[]{20,40,100},new float[]{0,0,0},new float[]{20,20},new float[]{40,20,100},new float[]{-1,20,40},new float[]{20,float.NaN,100}}) {
       Set(settings,"BaseRanges",r);Set(settings,"currentRanges",r);
       foreach(var pad in new float[]{0,1,3,20,-2}) {
           Set(mgr,"Padding",pad);
           for(int k=0;k<3000;k++){
              bool flat=k%2==0;Set(settings,"Use2dDistance",flat);
              float x=k<140?edge[k%edge.Length]:(float)(rand.NextDouble()*130-25);
              object p=Vec(x,k<140?0:rand.Next(-10,10),k<140?0:rand.Next(-15,15));
              results.Add((int)test.Invoke(settings,new object[]{p,rand.Next(-2,5)}));
           }
       }
    }
    Assert(results.Distinct().Count()>3,"datos LOD"); return results;
 }
 static float[] Particles(Assembly a) {
    var t=a.GetType("particleController");var c=Blank(t);
    var ps=engine.GetType("UnityEngine.ParticleSystem");
    Set(c,"p",Blank(ps));Set(c,"applyLocalDrift",true);
    Set(c,"velocityTarget",Blank(engine.GetType("UnityEngine.Transform")));
    var update=(Action)Delegate.CreateDelegate(typeof(Action),c,t.GetMethod("LateUpdate",flags));
    var result=new List<float>(); var vel=ps.GetNestedType("Particle").GetProperty("velocity");
    readbacks=uploads=0;
    for(int i=0;i<360;i++){
       pos=Vec(i/5,i/50,0.000001f*(i/20));Set(c,"driftAmount",i%3==0?0f:0.25f);
       update();
       var all=(Array)Read(c,"particles");
       foreach(var p in all.Cast<object>().Take(particleCount)){
          var v=vel.GetValue(p,null);foreach(var k in new[]{"x","y","z"}) result.Add((float)Read(v,k));
       }
    }
    Assert(result.Any(x=>x!=0),"datos de particulas");
    Console.WriteLine("Particulas: "+readbacks+" lecturas y "+uploads+" escrituras");
    return result.ToArray();
 }
 static string[] Bloom(Assembly a,bool mod) {
    var t=a.GetType(pp+"BloomComponent"); var b=Activator.CreateInstance(t);
    var context=Blank(a.GetType(pp+"PostProcessingContext"));
    var factory=Activator.CreateInstance(a.GetType(pp+"RenderTextureFactory"));
    Set(context,"renderTextureFactory",factory);Set(b,"context",context);
    var mat=Blank(engine.GetType("UnityEngine.Material"));var r=new List<string>();
    var run=t.GetMethods(flags|BindingFlags.DeclaredOnly).Single(x=>x.Name=="Prepare" && x.GetParameters().Length==3);
    for(levels=1;levels<=16;levels++){
       sizes.Clear();live.Clear();trace.Clear();peak=0;
       run.Invoke(b,new object[]{null,mat,null});
       Assert(trace.Count==levels*2,"pases bloom");
       if(mod||levels>1) Assert(live.Count==1&&live.Contains(output),"vigencia bloom");
       Assert(peak==(mod?levels+1:levels*2),"pico de temporales "+peak+" en "+levels);
       r.Add(string.Join(",",trace));
       if(levels==5)Console.WriteLine("Bloom, 5 niveles: "+peak+" temporales simultaneas");
       factory.GetType().GetMethod("ReleaseAll",flags).Invoke(factory,null);
       Assert(live.Count==0,"limpieza");
    }
    return r.ToArray();
 }
// Pruebas de las rutas de JCBP 2.2. Se simulan las llamadas nativas de Unity.
 const string grass="AdvancedTerrainGrass.GrassManager";
 const string content="AdvancedTerrainGrass.GrassCellContent";
 const string cell="AdvancedTerrainGrass.GrassCell";
 static int enumerators,positions,childLookups;
 static readonly List<object> nodes=new List<object>();
 static readonly List<object> points=new List<object>();
 static readonly List<int> children=new List<int>();
 static readonly List<int> draws=new List<int>();
 static readonly List<float> inputs=new List<float>();
 static object remote;
 static object Node(float x,float y,float z,int count){
    var t=Blank(engine.GetType("UnityEngine.Transform"));
    nodes.Add(t);points.Add(Vec(x,y,z));children.Add(count);return t;
 }
 static int Index(object obj){return nodes.FindIndex(n=>Object.ReferenceEquals(n,obj));}
 public static object Point(object obj){int k=Index(obj);positions++;return k<0?pos:points[k];}
 public static object Remote(){return remote;}
 public static void EnumStart(){enumerators++;}
 public static int Children(object obj){return children[Index(obj)];}
 public static object Child(object obj,int k){
    Assert(k==0&&Children(obj)>0,"Indice de hijo");childLookups++;return nodes[Index(obj)+1];
 }
 public static float Noise(float x,float z){return (float)(.5+Math.Sin(x+z)*.45);}
 public static float DeltaTime(){return 1f/60;}
 public static void Draw(object item){draws.Add((int)Read(item,"PoolItemIndex"));}
 public static void Vectors(object a,object b,float effect){
    foreach(var p in new[]{a,b})foreach(string f in new[]{"x","y","z"})inputs.Add((float)Read(p,f));
    inputs.Add(effect);
 }
 static void ZeroResult(MethodDefinition m){
    var il=Reset(m);m.Body.InitLocals=true;m.Body.Variables.Add(new VariableDefinition(m.ReturnType));
    il.Emit(Op.Ldloc_0);il.Emit(Op.Ret);
 }
 static void Engine22(ModuleDefinition u){
    const string tr="UnityEngine.Transform";
    Count(Get(u,tr,"GetEnumerator"),"EnumStart");
    Redirect(Get(u,tr,"get_position"),"Point",true);
    Redirect(Get(u,tr,"get_childCount"),"Children",true);
    Redirect(Get(u,tr,"GetChild"),"Child",true);
    Redirect(Get(u,"UnityEngine.GameObject","get_transform"),"Remote");
    Redirect(Get(u,"UnityEngine.Mathf","PerlinNoise"),"Noise");
    Redirect(Get(u,"UnityEngine.Time","get_deltaTime"),"DeltaTime");
    var ip=Reset(Get(u,tr,"InverseTransformPoint",1));ip.Emit(Op.Ldarg_1);ip.Emit(Op.Ret);
    ZeroResult(Get(u,tr,"get_rotation"));Reset(Get(u,tr,"set_rotation")).Emit(Op.Ret);
    ZeroResult(Get(u,"UnityEngine.Quaternion","FromToRotation"));
    var sl=Get(u,"UnityEngine.Vector3","Slerp");var il=Reset(sl);
    il.Emit(Op.Ldarg_0);il.Emit(Op.Box,sl.ReturnType);il.Emit(Op.Ldarg_1);il.Emit(Op.Box,sl.ReturnType);
    il.Emit(Op.Ldarg_2);il.Emit(Op.Call,u.ImportReference(typeof(Compare).GetMethod("Vectors")));
    il.Emit(Op.Ldarg_1);il.Emit(Op.Ret);
 }
 static void Slice(MethodDefinition m,Instruction first,Instruction end){
    var il=m.Body.GetILProcessor();
    while(m.Body.Instructions.First()!=first)il.Remove(m.Body.Instructions.First());
    while(m.Body.Instructions.Last()!=end)il.Remove(m.Body.Instructions.Last());
    end.OpCode=Op.Ret;end.Operand=null;
 }
 static void Scene22(ModuleDefinition m){
    // Extraer el bloque de calculo de distancia que termina antes de actualizar el animador.
    var ai=Get(m,"mutantAI","Update");
    var a=ai.Body.Instructions.Single(i=>i.Operand is FieldReference&&((FieldReference)i.Operand).Name=="mainPlayerHeight"&&i.Offset<850);
    while(!(a.Operand is MethodReference && ((MethodReference)a.Operand).Name=="resetPlayerRedReaction"))a=a.Previous;
    var end=(Instruction)a.Next.Next.Next.Next.Operand;
    Slice(ai,a.Next,end);
    // Extraer la rama de dibujo para una celda ya visible. Registrar en lugar de llamar a la GPU.
    var draw=Get(m,grass,"DrawGrass");
    var start=draw.Body.Instructions.First(i=>i.Operand is FieldReference&&((FieldReference)i.Operand).Name=="numOfVisibleCells"&&i.OpCode==Op.Stfld&&i.Offset>800&&i.Previous.OpCode==Op.Add);
    var last=draw.Body.Instructions.First(i=>i.Offset>start.Offset && i.OpCode==Op.Switch).Next;
    Slice(draw,start.Next,(Instruction)((Instruction)last.Operand).Operand);
    var prv=draw.Body.GetILProcessor();
    var first=draw.Body.Instructions[0];
    prv.InsertBefore(first,Instruction.Create(Op.Ldc_I4_0));prv.InsertBefore(first,Instruction.Create(Op.Stloc,draw.Body.Variables[15]));
    var rec=Reset(Get(m,content,"DrawCellContent_Delegated"));
    rec.Emit(Op.Ldarg_0);rec.Emit(Op.Call,m.ImportReference(typeof(Compare).GetMethod("Draw")));rec.Emit(Op.Ret);
    SetSeed(m);
 }
 static void SetSeed(ModuleDefinition m){
    var il=Reset(Get(m,grass,".cctor"));
    il.Emit(Op.Ldc_R4,1f/4294967296f);
    il.Emit(Op.Stsfld,m.GetType(grass).Fields.Single(f=>f.Name=="OneOverInt32MaxVal"));il.Emit(Op.Ret);
 }
 static Array Elements(Type t,params object[] items){
    var arr=Array.CreateInstance(t,items.Length);
    for(int i=0;i<items.Length;i++)arr.SetValue(items[i],i);return arr;
 }
 static float[] Heads(Assembly image,bool opt){
    nodes.Clear();points.Clear();children.Clear();inputs.Clear();
    var h=Blank(image.GetType("HeadLookController"));
    Set(h,"segments",Elements(image.GetType("BendingSegment")));
    var joint=image.GetType("NonAffectedJoints");
    var js=Array.CreateInstance(joint,30);
    for(int i=0;i<30;i++){
        var j=Blank(joint);int n=i%3;
        Set(j,"joint",Node(i,0,3,n));Set(j,"effect",i/30f);
        for(int k=0;k<n;k++)Node(i+2,k+5,i-1,0);
        js.SetValue(j,i);
    }
    Set(h,"nonAffectedJoints",js);
    var run=h.GetType().GetMethod("LateUpdate",flags);
    enumerators=childLookups=0;
    for(int tick=0;tick<100;tick++){
        points[2]=Vec(tick,-tick,3);run.Invoke(h,null);
    }
    Assert(enumerators==(opt?0:6000)&&childLookups==4000&&inputs.Count==21000,"Recorrido de hijos "+enumerators+" / "+childLookups);
    return inputs.ToArray();
 }
 static float[] Enemies(Assembly image,bool opt){
    nodes.Clear();points.Clear();children.Clear();
    var npc=Blank(image.GetType("mutantAI"));var self=Node(0,0,0,0);
    var player=Node(0,0,0,0);remote=Node(0,0,0,0);
    Set(npc,"thisTr",self);Set(image.GetType("TheForest.Utils.LocalPlayer"),"Transform",player);
    var go=engine.GetType("UnityEngine.GameObject");
    var players=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(go));
    Set(npc,"allPlayers",players);
    var obj=Blank(go);players.Add(obj);
    var run=npc.GetType().GetMethod("Update",flags);var results=new List<float>();
    var r=new Random(725);
    for(int i=0;i<2000;i++){
        for(int k=0;k<3;k++)points[k]=Vec(r.Next(-3000,3000)/3f,r.Next(-30,80),r.Next(-4000,4000)/7f);
        bool other=i%2==1;players[0]=other?obj:null;
        positions=0;run.Invoke(npc,null);
        Assert(positions==(opt?(other?3:2):7),"Lecturas de posicion "+positions);
        foreach(var f in new[]{"mainPlayerDist","mainPlayerHeight","mainPlayerAngle"})results.Add((float)Read(npc,f));
    }
    return results.ToArray();
 }

 static List<int> Drawing(Assembly image){
    var gm=Blank(image.GetType(grass));var one=Blank(image.GetType(cell));
    var parts=Array.CreateInstance(image.GetType(content),31);
    for(int i=0;i<31;i++){
        var part=Blank(image.GetType(content));Set(part,"PoolItemIndex",i);
        Set(part,"state",i%4==0?-1:2);parts.SetValue(part,i);
    }
    Set(gm,"Cells",Elements(image.GetType(cell),one));Set(gm,"CellContent",parts);
    Set(gm,"resultIndices",new int[1]);
    var queue=new List<int>();Set(gm,"CellsOrCellContentsToInit",queue);
    var indices=new List<int>();Set(one,"CellContentIndexes",indices);
    var run=gm.GetType().GetMethod("DrawGrass",flags);
    var log=new List<int>();
    for(int state=0;state<=5;state++)for(int size=0;size<=31;size++){
        indices.Clear();queue.Clear();draws.Clear();Set(one,"state",state);Set(one,"update",false);
        for(int j=0;j<size;j++)indices.Add((j*17+state)%31);
        Set(one,"CellContentCount",size);run.Invoke(gm,null);
        if(state>=3)Assert(draws.SequenceEqual(indices.Where(k=>k%4!=0)),"Orden de dibujo");
        else Assert(draws.Count==0,"Celda inactiva");
        log.Add(draws.Count);log.AddRange(draws);log.Add(queue.Count);
        log.Add((int)Read(one,"state"));log.Add((bool)Read(one,"update")?1:0);
    }
    return log;
 }
 static byte[] Terrain(Assembly image){
    var gm=Blank(image.GetType(grass));var one=Blank(image.GetType(cell));var item=Blank(image.GetType(content));
    Set(gm,"Cells",Elements(image.GetType(cell),one));Set(gm,"CellContent",Elements(image.GetType(content),item));
    Set(one,"CellContentCount",1);Set(one,"CellContentIndexes",new List<int>{0});
    var mt=engine.GetType("UnityEngine.Matrix4x4");
    var buf=Array.CreateInstance(mt,1024);Set(gm,"tempMatrixArray",Elements(buf.GetType(),(object)buf));
    Set(gm,"Noise",new[]{.23f});Set(gm,"MinSize",new[]{.32f});Set(gm,"MaxSize",new[]{2.61f});
    Set(gm,"CurrentDetailDensity",1f);Set(gm,"BucketSize",1f);
    Set(gm,"TerrainDetailSize",Activator.CreateInstance(engine.GetType("UnityEngine.Vector2"),new object[]{8f,8f}));
    Set(gm,"NumberOfBucketsPerCell",8);Set(gm,"mapByte",new[]{Enumerable.Repeat((byte)16,64).ToArray()});
    Set(gm,"TerrainHeightmapWidth",65);Set(gm,"TerrainHeightmapHeight",65);
    Set(gm,"OneOverHeightmapWidth",1f/64);Set(gm,"OneOverHeightmapHeight",1f/64);
    Set(gm,"OneOverHeightmapWidthRight",63f);Set(gm,"OneOverHeightmapHeightUp",63f);
    Set(gm,"OneOverTerrainSize",Vec(1f/64,1,1f/64));Set(gm,"TerrainSizeOverHeightmap",1f);
    Set(gm,"TerrainPosition",Vec(-200,0,-200));
    var heights=new float[65*65];Set(gm,"TerrainHeights",heights);
    var rot=image.GetType("AdvancedTerrainGrass.RotationMode");
    var run=gm.GetType().GetMethod("InitCellContent",flags);
    var r=new Random(390);var ms=new MemoryStream();var writer=new BinaryWriter(ms);
    var fields=mt.GetFields(flags).Where(f=>!f.IsStatic&&f.FieldType==typeof(float)).OrderBy(f=>f.Name).ToArray();
    Assert(fields.Length==16,"Componentes de matriz");
    for(int i=0;i<24;i++){
        for(int k=0;k<heights.Length;k++)heights[k]=i%4==0?0:(float)r.NextDouble()*10;
        Set(item,"Pivot",Vec(i%4==0?0:10+i,0,i%4==0?0:40-i));
        Set(gm,"InstanceRotation",Elements(rot,Enum.ToObject(rot,i%3)));
        Set(gm,"WriteNormalBuffer",new[]{i%2==0});
        Set(item,"Instances",0);
        run.Invoke(gm,new object[]{0});
        Assert((int)Read(item,"Instances")==1024,"Densidad");
        foreach(var matrix in buf)foreach(var f in fields){
            float value=(float)f.GetValue(matrix);
            Assert(!float.IsInfinity(value)&&!float.IsNaN(value),"Matriz no finita");
            writer.Write(value);
        }
    }
    writer.Flush();return ms.ToArray();
 }
 static void Verify22(Assembly old,Assembly now){
    Assert(Terrain(old).SequenceEqual(Terrain(now)),"Matrices de vegetacion");
    Console.WriteLine("24576 matrices de hierba identicas byte a byte");
    Assert(Drawing(old).SequenceEqual(Drawing(now)),"Dibujo");
    Console.WriteLine("192 combinaciones de estado y contenido, mismo orden de dibujo");
    Assert(Heads(old,false).SequenceEqual(Heads(now,true)),"Articulaciones");
    Console.WriteLine("3000 actualizaciones de articulaciones, 6000 enumeradores antes y 0 ahora");
    Assert(Enemies(old,false).SequenceEqual(Enemies(now,true)),"Distancias");
    Console.WriteLine("2000 escenarios de IA, 7 lecturas de posicion reducidas a 2 o 3");
 }
static object lastWater;
 static int taps;
 public static void WaterPass(object src,object dst){
    Assert(ReferenceEquals(lastWater,src)&&!ReferenceEquals(src,dst)&&live.Contains(dst),"agua: destino");
    lastWater=dst;
 }
 public static void Cone(object src,object dst,int i){
    Assert(i==taps++&&live.Contains(src),"agua: orden"); WaterPass(src,dst);
 }
 public static void FinishWater(object src,object dst){
    Assert(ReferenceEquals(src,lastWater)&&live.Contains(src)&&!live.Contains(dst),"agua: final");
    lastWater=dst;
 }
 static void WaterCases(Assembly image,Type play,bool reuse){
    var t=image.GetType("Ceto.ImageBlur");var obj=Blank(t);
    Set(obj,"m_blurMaterial",Blank(engine.GetType("UnityEngine.Material")));
    Set(obj,"<BlurMode>k__BackingField",Enum.ToObject(t.GetNestedType("BLUR_MODE",BindingFlags.Public|BindingFlags.NonPublic),2));
    Set(play,"experimental",reuse);
    for(int i=0;i<=12;i++){
        live.Clear();sizes.Clear();taps=peak=0;
        Set(obj,"<BlurIterations>k__BackingField",i);
        object src=Blank(engine.GetType("UnityEngine.RenderTexture"));sizes[src]=new[]{1600,900};lastWater=src;
        t.GetMethod("Blur",flags).Invoke(obj,new[]{src});
        Assert(ReferenceEquals(src,lastWater)&&taps==i&&live.Count==0&&peak==(i==0?0:2),"agua fugas");
        Assert(sizes.Count==(i==0?1:reuse?3:i+2),"agua temporales "+sizes.Count+" i="+i+" reuse="+reuse+" mods="+string.Join(";", AppDomain.CurrentDomain.GetAssemblies().Where(x=>x.GetName().Name=="JCForest").Select(x=>x.Location).ToArray()));
    }
    Set(play,"experimental",false);
 }
 static void Verify24(Assembly companion,Assembly old,Assembly current){
    var api=companion.GetType("JCPlay");
    var summary=(Func<float[],string>)Delegate.CreateDelegate(typeof(Func<float[],string>),api.GetMethod("Summary"));
    Assert(summary(Enumerable.Repeat(20f,4096).ToArray()).StartsWith("4096,50.000,20.000"),"metricas");
    var skip=(Func<int,int,int,bool>)Delegate.CreateDelegate(typeof(Func<int,int,int,bool>),api.GetMethod("CanSkip"));
    int skips=0;
    for(int mode=0;mode<4;mode++)for(int f=0;f<240;f++)for(int step=1;step<=10;step++){
        bool omitted=skip(mode,f,step);
        Assert(omitted==(mode==3 || (mode==1&&f>3&&f%step!=0)),"sombra");
        if(omitted)skips++;
    }
    var lookup=(Func<int,int,int>)Delegate.CreateDelegate(typeof(Func<int,int,int>),api.GetMethod("LightKey"));
    string[] p={"_LightColor","_LightPosition","_LightType","_LightFakeReflection","_LightSpotDirection","_LightProjectTexture"};
    int start=lookups;
    for(int loop=0;loop<100;loop++)for(int i=0;i<6;i++)for(int j=1;j<=20;j++){
        int id=lookup(i,j);Assert(id==ids[p[i]+j],"luz");
    }
    Assert(lookups-start==120,"cache");
    Console.WriteLine("12000 accesos, 120 conversiones. 9600 casos de sombras, "+skips+" omisiones validas.");
    var t=companion.GetType("JCFreeSlots");var slots=Activator.CreateInstance(t);
    var add=(Action<int>)Delegate.CreateDelegate(typeof(Action<int>),slots,t.GetMethod("Add"));
    var take=(Action<int>)Delegate.CreateDelegate(typeof(Action<int>),slots,t.GetMethod("RemoveFirst"));
    var peek=(Func<int,int>)Delegate.CreateDelegate(typeof(Func<int,int>),slots,t.GetMethod("First"));
    var clear=(Action)Delegate.CreateDelegate(typeof(Action),slots,t.GetMethod("Clear"));
    var list=new List<int>();var random=new Random(24);
    for(int i=0;i<100000;i++){
        if(i%2048==0){clear();list.Clear();}
        if(list.Count==0||random.Next(3)>0){list.Add(i);add(i);}
        else {Assert(peek(0)==list[0],"orden FIFO");take(0);list.RemoveAt(0);}
    }
    Console.WriteLine("100000 operaciones FIFO OK");
    WaterCases(old,api,false);WaterCases(current,api,false);WaterCases(current,api,true);
    Console.WriteLine("Agua: 39 casos, orden y liberaciones correctos. Pico de dos temporales.");
    foreach(int n in new[]{32,256,2048,8192}){
        clear();list.Clear();
        for(int i=0;i<n;i++){add(i);list.Add(i);}
        var before=new List<double>();var after=new List<double>();var timer=new Stopwatch();
        for(int round=0;round<9;round++)for(int turn=0;turn<2;turn++){
            bool fast=(round+turn)%2==0;
            int check=0;timer.Restart();
            if(fast)for(int j=0;j<100000;j++){int id=peek(0);take(0);add(id);check+=id;}
            else for(int j=0;j<100000;j++){int id=list[0];list.RemoveAt(0);list.Add(id);check+=id;}
            timer.Stop();GC.KeepAlive(check);
            if(round!=0)(fast?after:before).Add(timer.Elapsed.TotalMilliseconds);
        }
        before.Sort();after.Sort();Console.WriteLine("FIFO n="+n+" lista/cola ms por 100k: "+((before[3]+before[4])/2).ToString("F3")+" / "+((after[3]+after[4])/2).ToString("F3"));
    }
 }
 static int alerts;
 static object sourceTransform;
 static List<float> rays=new List<float>();
 public static object SelfTransform(){return sourceTransform;}
 public static bool Active(){return true;}
 public static void Alert(){alerts++;}
 public static void RecordPoint(object vectorValue){
    foreach(var name in new[]{"x","y","z"})rays.Add((float)Read(vectorValue,name));
 }
 static void Mock24(ModuleDefinition u){
    Redirect(Get(u,"UnityEngine.Component","get_transform"),"SelfTransform");
    Redirect(Get(u,"UnityEngine.GameObject","get_activeSelf"),"Active");
    Redirect(Get(u,"UnityEngine.Time","get_time"),"DeltaTime");
 }
 static void Regions24(ModuleDefinition m){
    var callback=Reset(Get(m,"animalSoundDetect","checkSoundAlert"));
    callback.Emit(Op.Call,m.ImportReference(typeof(Compare).GetMethod("Alert")));callback.Emit(Op.Ret);
    var fn=Get(m,"ForceLocalPosZero","LateUpdate");
    var ops=fn.Body.Instructions;
    var end=ops.Where(i=>i.OpCode==Op.Stfld&&((FieldReference)i.Operand).Name=="pos").Take(2).ToArray();
    var start=ops.Where(i=>i.OpCode==Op.Bne_Un).Take(2).Select(i=>i.Next).ToArray();
    var proc=fn.Body.GetILProcessor();
    Slice(fn,start[0],end[1].Next);
    while(end[0].Next!=start[1])proc.Remove(end[0].Next);
    foreach(var store in end){
        proc.InsertBefore(store,Instruction.Create(Op.Dup));
        proc.InsertBefore(store,Instruction.Create(Op.Box,((FieldReference)store.Operand).FieldType));
        proc.InsertBefore(store,Instruction.Create(Op.Call,m.ImportReference(typeof(Compare).GetMethod("RecordPoint"))));
    }
 }
 static float[] CheckOrigins(Assembly img,bool optimized){
    nodes.Clear();points.Clear();children.Clear();rays.Clear();
    var ray=Blank(img.GetType("ForceLocalPosZero"));sourceTransform=Node(0,0,0,0);Set(ray,"tr",sourceTransform);
    var test=ray.GetType().GetMethod("LateUpdate",flags);
    positions=0;
    for(int i=0;i<1000;i++){points[0]=Vec(-i,i/3f,i*.23f);test.Invoke(ray,null);}
    Assert(positions==(optimized?2000:6000)&&rays.Count==6000,"rayos");
    var control=Blank(img.GetType("mutantController"));Set(img.GetType("TheForest.Utils.Scene"),"MutantControler",control);
    var go=engine.GetType("UnityEngine.GameObject");
    foreach(string name in new[]{"activeWorldCannibals","activeBabies"}){
        var list=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(go));list.Add(null);list.Add(Blank(go));Set(control,name,list);
    }
    remote=Node(0,0,0,0);points[0]=Vec(0,0,0);
    var sound=Blank(img.GetType("animalSoundDetect"));var update=sound.GetType().GetMethod("Update",flags);
    alerts=positions=0;
    for(int i=0;i<100;i++){Set(sound,"checkEnemyTimer",0f);points[1]=Vec(i,0,0);update.Invoke(sound,null);}
    Assert(alerts==50&&positions==(optimized?400:450),"alertas "+alerts+" / "+positions);
    return rays.ToArray();
 }

 static int Main(string[] args) {
    try {
       string dir=args[0];
       using(var resolver=new DefaultAssemblyResolver()){
         resolver.AddSearchDirectory(dir);
         var rp=new ReaderParameters{AssemblyResolver=resolver};
         using(var u=ModuleDefinition.ReadModule(Path.Combine(dir,"UnityEngine.dll"),rp))
         using(var a=ModuleDefinition.ReadModule(args[1],rp))
         using(var b=ModuleDefinition.ReadModule(args[2],rp)){
             SetupEngine(u);Mock24(u);Engine25(u);ZeroResult(Get(u,"UnityEngine.RenderTexture","get_format")); Redirect(u.GetType("UnityEngine.Graphics").Methods.Single(f=>f.Name=="Blit"&&f.Parameters.Count==2&&f.Parameters[1].ParameterType.Name=="RenderTexture"),"FinishWater");Engine22(u);Redirect(Get(u,"UnityEngine.Shader","PropertyToID"),"ShaderId");engine=Load(u);vector=engine.GetType("UnityEngine.Vector3");
             var deps=new Dictionary<string,Assembly>();
             AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs e){
                var n=new AssemblyName(e.Name).Name;if(n=="UnityEngine")return engine;
                var path=Path.Combine(dir,n+".dll");
                if(!File.Exists(path))return null;
                if(!deps.ContainsKey(n))deps[n]=Assembly.Load(File.ReadAllBytes(path));
                return deps[n];
             };
             var img=Assembly.Load(File.ReadAllBytes(args[2])); deps["Assembly-CSharp"]=img; var companion=Assembly.Load(File.ReadAllBytes(args[3])); deps["JCForest"]=companion; CheckPasses25(a,b);Jit(img,a,b); foreach(var method in companion.GetType("JCPlay").GetMethods(flags).Where(z=>z.DeclaringType.Name=="JCPlay" && !z.ContainsGenericParameters)) RuntimeHelpers.PrepareMethod(method.MethodHandle); Console.WriteLine("JIT JCPlay OK");
             var old=ForTest(a);var now=ForTest(b);Verify22(old,now);Verify25(old,now);Verify24(companion,old,now);Assert(CheckOrigins(old,false).SequenceEqual(CheckOrigins(now,true)),"origen");Console.WriteLine("2000 origenes identicos y 50 alertas correctas");
             Assert(Grids(old).SequenceEqual(Grids(now)),"cuadricula");
             var v=Lod(old); Assert(v.SequenceEqual(Lod(now)),"LOD");
             Console.WriteLine("Visibilidad identica en 900 fotogramas y "+v.Count+" casos de LOD");
             Assert(Particles(old).SequenceEqual(Particles(now)),"particulas");
             Assert(Bloom(old,false).SequenceEqual(Bloom(now,true)),"bloom");
             Console.WriteLine("Particulas y pases de bloom equivalentes. 16 niveles de piramide verificados.");
         }
       }
       return 0;
    } catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
}


