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
 const string PP="UnityEngine.PostProcessing.";
 static void Filter(string type,string hook){
    var m=Edit(PP+type+"Component","get_active");
    Before(m,m.Body.Instructions.Single(i=>i.OpCode==O.Ret),A(),Call(hook));
 }
 static void RetainLut(){
    var m=Edit("ImageEffectOptimizer","Update");
    var cg=g.GetType(PP+"ColorGradingModel");
    var read=Match(m,O.Callvirt,cg.FullName,"get_settings",1)[0];
    var write=Match(m,O.Callvirt,cg.FullName,"set_settings",1)[0];
    var s=m.Body.Variables[0];
    Check(s.VariableType.FullName==cg.FullName+"/Settings"&&read.Next.OpCode==O.Stloc_0&&
          write.Previous.OpCode==O.Ldloc_0,"Ajustes de color");
    var basic=g.GetType(s.VariableType.FullName).Fields.Single(f=>f.Name=="basic");
    var contrast=g.GetType(basic.FieldType.FullName).Fields.Single(f=>f.Name=="contrast");
    Match(m,O.Stfld,basic.FieldType.FullName,"contrast",2);
    Match(m,O.Stfld,basic.FieldType.FullName,"postExposure",2);
    var old=new VariableDefinition(g.TypeSystem.Single);
    var model=new VariableDefinition(cg);
    var dirty=new VariableDefinition(g.TypeSystem.Boolean);
    m.Body.Variables.Add(old);m.Body.Variables.Add(model);m.Body.Variables.Add(dirty);
    Put(m,read.Next.Next,Instruction.Create(O.Ldloca,s),Instruction.Create(O.Ldflda,basic),
          Instruction.Create(O.Ldfld,contrast),Instruction.Create(O.Stloc,old));
    Put(m,write.Previous,Instruction.Create(O.Dup),Instruction.Create(O.Stloc,model),
          Instruction.Create(O.Dup),Instruction.Create(O.Callvirt,cg.Methods.Single(f=>f.Name=="get_isDirty")),
          Instruction.Create(O.Stloc,dirty));
    var end=write.Next;
    Put(m,end,Instruction.Create(O.Ldloc,dirty),Instruction.Create(O.Ldloc,old),Instruction.Create(O.Ldloca,s),
          Instruction.Create(O.Ldflda,basic),Instruction.Create(O.Ldfld,contrast),Call("KeepLut"),
          Instruction.Create(O.Brfalse,end),Instruction.Create(O.Ldloc,model),Instruction.Create(O.Ldc_I4_0),
          Instruction.Create(O.Callvirt,cg.Methods.Single(f=>f.Name=="set_isDirty")));
 }
 static void FarCascade(){
    const string type="FarShadowCascade";
    var m=Edit(type,"SetShadowCamera");
    var first=Match(m,O.Call,type,"SetFarShadowMatrix",1)[0].Next;
    var draw=Match(m,O.Callvirt,"UnityEngine.Camera","Render",1)[0];
    var restore=Match(m,O.Call,"UnityEngine.QualitySettings","set_shadowDistance",2)[1];
    var end=restore.Next;
    Check(first.Offset==822&&draw.Next.Next==restore&&end.Offset==857&&end.OpCode==O.Ldarg_0,"Sombra lejana");
    var fields=g.GetType(type).Fields;
    var eye=fields.Single(x=>x.Name=="eyeCamera");
    var tex=fields.Single(x=>x.Name=="m_shadowTexture");
    var matrix=fields.Single(x=>x.Name=="m_shadowMatrix");
    Put(m,first,A(),Instruction.Create(O.Ldfld,eye),A(),Instruction.Create(O.Ldfld,tex),
        A(),Instruction.Create(O.Ldflda,matrix),Call("ReuseFar"),Instruction.Create(O.Brtrue,end));
    Put(m,end,A(),Instruction.Create(O.Ldfld,eye),A(),Instruction.Create(O.Ldfld,tex),
        A(),Instruction.Create(O.Ldflda,matrix),Call("RecordFar"));
 }
 static void Render(){
    var m=Edit("Sunshine","get_ScatterActive");
    Put(m,Match(m,O.Ldfld,"Sunshine","ScatterEnabled",1)[0].Next,Call("Scatter"));
    m=Edit("ImageEffectOptimizer","Update");
    var force=Match(m,O.Ldfld,"ImageEffectOptimizer","SunshinePP",1)[0].Next;
    Check(force.OpCode==O.Ldc_I4_1&&force.Next.OpCode==O.Callvirt,"Activacion Sunshine");
    Put(m,force.Next,Call("PostPass"));
    m=Edit("SunshinePostprocess","OnPreCull");
    Put(m,Match(m,O.Callvirt,"SunshineCamera","get_GoodToGo",1)[0].Next,Call("PostPass"));
    foreach(var i in Match(m,O.Ldfld,"Sunshine","ScatterIntensity",2))Put(m,i.Next,Call("SunMist"));
    m=Edit("SunshineCamera","OnPostProcess");
    foreach(var i in Match(m,O.Ldfld,"Sunshine","ScatterIntensity",2))Put(m,i.Next,Call("SunMist"));
    m=Edit("SunshinePostprocess","OnEnable");
    var mat=(FieldReference)Match(m,O.Stfld,"SunshinePostprocess","blitMaterial",1)[0].Operand;
    Put(m,m.Body.Instructions[0],A(),Instruction.Create(O.Ldfld,mat),Call("ReadyMaterial"),
        Instruction.Create(O.Brtrue,m.Body.Instructions.Single(i=>i.OpCode==O.Ret)));
    Filter("Fog","FogPass");
    Filter("MotionBlur","BlurPass");
    Filter("Bloom","BloomPass");
    m=Edit(PP+"BloomComponent","Prepare");
    Put(m,Match(m,O.Ldfld,PP+"BloomModel/BloomSettings","intensity",1)[0].Next,A(),Call("Glare"));
    const string settings=PP+"AntialiasingModel/TaaSettings";
    m=Edit(PP+"TaaComponent","SetProjectionMatrix");
    Put(m,Match(m,O.Ldfld,settings,"jitterSpread",1)[0].Next,A(),Call("Jitter"));
    m=Edit(PP+"TaaComponent","Render");
    foreach(var i in Match(m,O.Ldfld,settings,"sharpen",2))Put(m,i.Next,A(),Call("Sharp"));
    foreach(var i in Match(m,O.Ldfld,settings,"stationaryBlending",2))Put(m,i.Next,A(),Call("Stable"));
    foreach(var i in Match(m,O.Ldfld,settings,"motionBlending",2))Put(m,i.Next,A(),Call("Moving"));
    const string ao="AmplifyOcclusionBase";
    var cam=g.GetType(ao).Fields.Single(x=>x.Name=="m_targetCamera");
    foreach(string n in new[]{"checkParamsChanged","updateParams","commandBuffer_FillComputeOcclusion","commandBuffer_Blur","UpdateGlobalShaderConstants","UpdateGlobalShaderConstants_AmbientOcclusion"}){
        m=Edit(ao,n);
        foreach(var i in m.Body.Instructions.ToArray()){
            var f=i.Operand as FieldReference;
            if(i.OpCode!=O.Ldfld||f==null||f.DeclaringType.FullName!=ao)continue;
            string hook=f.Name=="Downsample"?"HalfAO":f.Name=="BlurPasses"?"AOPasses":
                f.Name=="Intensity"||f.Name=="FadeToIntensity"?"Occlusion":null;
            if(hook!=null)Put(m,i.Next,A(),Instruction.Create(O.Ldfld,cam),Call(hook));
        }
    }
    RetainLut();
    FarCascade();
 }
 static void Engine(){
    const string q="TheForestQualitySettings", qs="UnityEngine.QualitySettings";
    var m=Edit("ImageEffectOptimizer","Update");
    foreach(var i in Match(m,O.Ldfld,q,"OceanQuality",3))Put(m,i.Next,Call("Waves"));
    Put(m,Match(m,O.Ldfld,q,"SSAO",1)[0].Next,Call("AmbientPass"));
    Put(m,Match(m,O.Ldfld,q,"FarShadowMode",1)[0].Next,Call("Distant"));
    foreach(var i in Match(m,O.Call,"UnityEngine.SystemInfo","get_systemMemorySize",2))i.Operand=Call("PhysicalMemory").Operand;
    // Lazily retain a single reference per invocation, even when early branches skip the first getter.
    var settings=new VariableDefinition(g.GetType(q));
    m.Body.Variables.Add(settings);
    Check(m.Body.InitLocals,"Settings local");
    foreach(var i in m.Body.Instructions.Where(x=>x.OpCode==O.Call&&((MethodReference)x.Operand).FullName.Contains("TheForestQualitySettings::get_UserSettings(")).ToArray()){
        var join=Instruction.Create(O.Nop);
        Before(m,i,Instruction.Create(O.Ldloc,settings),Instruction.Create(O.Dup),Instruction.Create(O.Brtrue,join),Instruction.Create(O.Pop));
        Put(m,i.Next,Instruction.Create(O.Dup),Instruction.Create(O.Stloc,settings),join);
    }
    m=Edit("CustomBillboard","get_ShouldUseHorizontal");
    Put(m,Match(m,O.Ldfld,q,"FarShadowMode",1)[0].Next,Call("Distant"));
    m=Edit(Atm,"Update");
    foreach(var i in Match(m,O.Call,qs,"set_shadowDistance",2))Before(m,i,Call("ShadowRange"));
    foreach(var i in Match(m,O.Call,qs,"set_shadowResolution",2))Before(m,i,Call("ShadowPixels"));
    m=Edit("DynamicShadowSettings","Update");
    Before(m,Match(m,O.Call,qs,"set_shadowDistance",1)[0],Call("ShadowRange"));
    Before(m,Match(m,O.Callvirt,"UnityEngine.Light","set_shadowStrength",1)[0],Call("SunShadow"));
    m=Edit(Atm,"SetShadowQualityLevel");
    Put(m,m.Body.Instructions[0],Instruction.Create(O.Ldarg_1),Call("ShadowRig"),Instruction.Create(O.Starg,m.Parameters[0]));
    m=Edit(q,"set_CascadeCount");
    foreach(var i in Match(m,O.Call,qs,"set_shadowCascades",3))Before(m,i,Call("ShadowMaps"));
    m=Edit(q,"UpdateUnityQualityShadowResolution");
    foreach(var i in Match(m,O.Call,qs,"set_shadowResolution",3))Before(m,i,Call("ShadowPixels"));
    m=Edit("Sunshine","get_LightDistance");
    Put(m,Match(m,O.Ldfld,"Sunshine","CustomLightDistance",1)[0].Next,Call("ShadowRange"));
    m=Edit("Sunshine","get_CascadeCount");
    Put(m,Match(m,O.Ldfld,"Sunshine","CustomCascadeCount",1)[0].Next,Call("SunMaps"));
    m=Edit(q,"SetTerrainQuality");
    var arg=m.Body.Instructions.Last(i=>i.OpCode==O.Ldarg_1);
    Check(arg.Next.OpCode==O.Brtrue||arg.Next.OpCode==O.Brtrue_S,"Terrain shader");
    Put(m,arg.Next,Call("Relief"));
    const string grass="TheForest.World.GrassModeManager";
    m=Edit(grass,"RefreshCpuSettings");
    Before(m,Match(m,O.Callvirt,"UnityEngine.Terrain","set_detailObjectDistance",1)[0],Call("GrassRange"));
    Before(m,Match(m,O.Callvirt,"UnityEngine.Terrain","set_detailObjectDensity",1)[0],Call("GrassAmount"));
    m=Edit(grass,"InitializeGpu");
    Before(m,Match(m,O.Callvirt,"AdvancedTerrainGrass.GrassManager","SetInitializationDistanceValue",1)[0],Call("GrassRange"));
    Before(m,Match(m,O.Callvirt,"AdvancedTerrainGrass.GrassManager","SetInitializationDensityValue",1)[0],Call("GrassAmount"));
    m=Edit(grass,"RefreshGpuSettings");
    foreach(var i in Match(m,O.Ldfld,grass,"_currentDensity",2))Put(m,i.Next,Call("GrassAmount"));
    foreach(var i in Match(m,O.Ldfld,grass,"GPUDistanceMultiplier",2)){
        Check(i.Next.OpCode==O.Mul,"Grass units");Put(m,i.Next.Next,Call("GrassRange"));
    }
 }
 static Instruction LoadField(string t,string name){
    return Instruction.Create(O.Ldfld,g.GetType(t).Fields.Single(f=>f.Name==name));
 }
 static void World(){
    const string sun="SunshineCamera", cam="UnityEngine.Camera", grp="AdvancedTerrainGrass.GrassManager";
    var m=Edit(sun,"RenderCascades");
    var start=m.Body.Instructions[0];
    Put(m,start,A(),LoadField(sun,"refreshRequested"),A(),LoadField(sun,"attachedCamera"),Call("SkipSun"),
        Instruction.Create(O.Brfalse,start),Instruction.Create(O.Ret));
    var done=Match(m,O.Stfld,sun,"refreshRequested",1)[0];
    Put(m,done.Next,A(),LoadField(sun,"attachedCamera"),Call("FinishSun"));
    // Keep custom reflections, settings, target creation, publication and exception handling intact.
    m=Edit("Ceto.PlanarReflection","RenderReflection");
    var check=Match(m,O.Callvirt,cam,"get_stereoEnabled",1)[0];
    var blur=Match(m,O.Callvirt,"Ceto.ImageBlur","Blur",1)[0];
    var publish=blur.Next;
    Check(check.Previous.OpCode==O.Ldloc_0&&publish.OpCode==O.Ldsfld&&m.Body.InitLocals,"Ceto");
    var normal=new VariableDefinition(g.TypeSystem.Boolean);m.Body.Variables.Add(normal);
    Before(m,check.Previous,Instruction.Create(O.Ldloc_0),Instruction.Create(O.Ldloc_1),
        LoadField("Ceto.CameraData","reflection"),LoadField("Ceto.ReflectionData","tex"),
        Call("SkipWater"),Instruction.Create(O.Brtrue,publish),Instruction.Create(O.Ldc_I4_1),Instruction.Create(O.Stloc,normal));
    Put(m,publish,Instruction.Create(O.Ldloc,normal),Instruction.Create(O.Brfalse,publish),
        Instruction.Create(O.Ldloc_0),Instruction.Create(O.Ldloc_1),LoadField("Ceto.CameraData","reflection"),
        LoadField("Ceto.ReflectionData","tex"),Call("FinishWater"));
    m=Edit("LOD_Settings","Update");
    var range=Match(m,O.Call,"LOD_Settings","GetRange",1)[0];
    Check(range.Previous.OpCode==O.Ldloc_3&&range.Next.OpCode==O.Stelem_R4,"LOD");
    Put(m,range.Next,A(),Instruction.Create(O.Ldloc_3),A(),LoadField("LOD_Settings","currentRanges"),Call("Foliage"));
    m=Edit("WallChunkLods","RefreshVisibility");
    foreach(var field in new[]{"_visibleDistanceLod1","_visibleDistanceLod2","_visibleDistanceBillboard"}){
        var pair=Match(m,O.Ldfld,"WallChunkLods",field,2);
        Check(pair[0].Next.OpCode==O.Ldarg_0&&pair[0].Next.Next==pair[1]&&pair[1].Next.OpCode==O.Mul,"Paredes");
        Put(m,pair[0].Next,Call("WallRange"));
        pair[1].Previous.OpCode=O.Dup;pair[1].OpCode=O.Nop;pair[1].Operand=null;
    }
    m=Edit(grp,"DrawGrass");
    var cull=Match(m,O.Ldfld,grp,"IngnoreOcclusion",2);
    var active=Match(m,O.Callvirt,"UnityEngine.Behaviour","get_isActiveAndEnabled",1)[0];
    Check(active.Next.OpCode==O.Brtrue||active.Next.OpCode==O.Brtrue_S,"Grass camera");
    var first=(Instruction)active.Next.Operand;
    Before(m,first,A(),LoadField(grp,"Cam"),Call("SkipGrass"),Instruction.Create(O.Brfalse,first),Instruction.Create(O.Ret));
    // Use the same decision at query and iteration, without writing manager flags or touching worker data.
    var vis=new VariableDefinition(g.TypeSystem.Boolean);m.Body.Variables.Add(vis);
    Put(m,cull[0].Next,A(),LoadField(grp,"Cam"),Call("IgnoreVisibility"),Instruction.Create(O.Dup),Instruction.Create(O.Stloc,vis));
    Check(cull[1].Previous.OpCode==O.Ldarg_0,"Grass flag");
    cull[1].Previous.OpCode=O.Nop;cull[1].OpCode=O.Ldloc;cull[1].Operand=vis;
    const string cell="AdvancedTerrainGrass.GrassCellContent";
    m=Edit(cell,"DrawCellContent_Delegated");
    var cast=Match(m,O.Ldfld,cell,"ShadowCastingMode",1)[0];
    Check(cast.Next.OpCode==O.Ldc_I4_1,"Grass receiver");
    Put(m,cast.Next.Next,A(),LoadField(cell,"Center"),Call("ReceiveGrass"));
    m=Edit("MultiTerrainBoost","calcFrustrum");
    var planes=Match(m,O.Call,"UnityEngine.GeometryUtility","CalculateFrustumPlanes",1)[0];
    Before(m,planes,A(),LoadField("MultiTerrainBoost","planes"));
    planes.Operand=Call("TerrainPlanes").Operand;
    m=Edit("mutantVis","Update");
    foreach(var x in Match(m,O.Call,"RendererExtensions","IsVisibleFrom",3)){
        Before(m,x,A(),LoadField("mutantVis","playerDist"));x.Operand=Call("EnemyVisible").Operand;
    }
    m=Edit("animalVis","Update");
    Put(m,Match(m,O.Ldfld,"animalVis","updateRate",1)[0].Next,A(),Call("AnimalRate"));
    foreach(string n in new[]{"FireLight","FlickerLight"}){
        m=Edit(n,"Update");
        var head=n=="FireLight"?Match(m,O.Ldfld,n,"burning",1)[0].Next.Next:m.Body.Instructions[0];
        Put(m,head,A(),Call("DeferFlicker"),Instruction.Create(O.Brfalse,head),Instruction.Create(O.Ret));
        if(n=="FireLight"){
            var reads=Match(m,O.Call,"UnityEngine.Time","get_time",8);
            var now=new VariableDefinition(g.TypeSystem.Single);m.Body.Variables.Add(now);
            Put(m,reads[0].Next,Instruction.Create(O.Dup),Instruction.Create(O.Stloc,now));
            foreach(var i in reads.Skip(1)){i.OpCode=O.Ldloc;i.Operand=now;}
        }
    }
    m=Edit("TheForets.Utils.LimitVelocity","Update");
    var speeds=Match(m,O.Callvirt,"UnityEngine.Rigidbody","get_velocity",2);
    Check(speeds[0].Next.OpCode==O.Stloc_0&&speeds[1].Previous.OpCode==O.Ldfld&&speeds[1].Previous.Previous.OpCode==O.Ldarg_0,"Velocidad");
    var read=speeds[0].Previous.Previous;
    Before(m,read,A(),LoadField("TheForets.Utils.LimitVelocity","_rb"),Call("Resting"),Instruction.Create(O.Brfalse,read),Instruction.Create(O.Ret));
    speeds[1].Previous.Previous.OpCode=O.Nop;speeds[1].Previous.OpCode=O.Nop;speeds[1].Previous.Operand=null;
    speeds[1].OpCode=O.Ldloc_0;speeds[1].Operand=null;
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
    var distance=Match(m,O.Ldfld,Atm,"Visibility",1)[0].Next;
    Check(distance.OpCode==O.Call&&((MethodReference)distance.Operand).Name=="SetGlobalFloat","Distancia de niebla");
    Put(m,distance,Call("AirDistance"));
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
    Render();
    Engine();World();
    Check(calls==106,"Suma de enlaces "+calls);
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
                Console.WriteLine("JCBV 1.5 | "+parts.Length+" metodos, "+n+" llamadas verificadas");
            }
        }
        return 0;
    } catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
}
