using System;
using System.Linq;
using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Phase 3. Cache only literal shader parameter names with the exact Unity
// overload forwarding to PropertyToID. No materials or texture sizes change.
static class JCBP
{
    static int Slots(StackBehaviour b) {
        if(b==StackBehaviour.Pop0||b==StackBehaviour.Push0)return 0;
        if(b==StackBehaviour.Varpop||b==StackBehaviour.Varpush||b==StackBehaviour.PopAll)return -1;
        return b.ToString().Split('_').Length;
    }
    // Track the arguments pushed above the literal inside a single basic block.
    static Instruction Consumer(Instruction start,HashSet<Instruction> incoming) {
        int height=0;
        for(var i=start.Next;i!=null&&!incoming.Contains(i);i=i.Next){
            int pop,push;
            if(i.OpCode==OpCodes.Call || i.OpCode==OpCodes.Callvirt || i.OpCode==OpCodes.Newobj) {
                var r=(MethodReference)i.Operand;
                pop=r.Parameters.Count+((r.HasThis && i.OpCode!=OpCodes.Newobj)?1:0);
                push=(i.OpCode==OpCodes.Newobj||r.ReturnType.MetadataType!=MetadataType.Void)?1:0;
                if(height<pop) {
                    if(i.OpCode!=OpCodes.Newobj && r.Parameters.Count==height+1 &&
                        (r.DeclaringType.FullName=="UnityEngine.Shader" || r.DeclaringType.FullName=="UnityEngine.Material") &&
                        (r.Name.StartsWith("Set") || r.Name.StartsWith("Get")) &&
                        r.Parameters[0].ParameterType.MetadataType==MetadataType.String) return i;
                    return null;
                }
            } else {
                if(i.OpCode.FlowControl!=FlowControl.Next)return null;
                pop=Slots(i.OpCode.StackBehaviourPop);
                push=Slots(i.OpCode.StackBehaviourPush);
                if(pop<0||push<0||pop>height)return null;
            }
            height+=push-pop;
        }
        return null;
    }

    static MethodDefinition Numeric(MethodReference source,MethodDefinition property) {
        var t=JC.U.GetType(source.DeclaringType.FullName);
        var wrapper=t.Methods.Single(m=>m.FullName==source.FullName);
        if(!wrapper.HasBody)return null;
        var calls=wrapper.Body.Instructions.Where(i=>i.OpCode==OpCodes.Call||i.OpCode==OpCodes.Callvirt)
            .Select(i=>(MethodReference)i.Operand).ToArray();
        if(calls.Length!=2||calls[0].FullName!=property.FullName)return null;
        var target=calls[1];
        if(target.Name!=source.Name || target.DeclaringType.FullName!=source.DeclaringType.FullName ||
            target.HasThis!=source.HasThis || target.ReturnType.FullName!=source.ReturnType.FullName ||
            target.Parameters.Count!=source.Parameters.Count ||
            target.Parameters[0].ParameterType.MetadataType!=MetadataType.Int32||
            !target.Parameters.Skip(1).Select(p=>p.ParameterType.FullName)
                .SequenceEqual(source.Parameters.Skip(1).Select(p=>p.ParameterType.FullName))) return null;
        return t.Methods.SingleOrDefault(m=>m.FullName==target.FullName && m.IsPublic);
    }
    static void Shaders(TypeDefinition helper) {
        var g=JC.G;
        var ids=new Dictionary<string,FieldDefinition>(StringComparer.Ordinal);
        var names=JC.Helper("JCBPShaderIds");
        // This type is NOT beforefieldinit. Resolve on first render use, never
        // persist IDs across launches or initialize while installing the mod.
        var ctor=new MethodDefinition(".cctor",MethodAttributes.Static|MethodAttributes.Private|
            MethodAttributes.RTSpecialName|MethodAttributes.SpecialName|MethodAttributes.HideBySig,g.TypeSystem.Void);
        names.Methods.Add(ctor);
        var il=ctor.Body.GetILProcessor();
        var prop=JC.U.GetType("UnityEngine.Shader").Methods.Single(m=>m.Name=="PropertyToID");
        int count=0;
        foreach(var fn in new[]{
            "TheForestAtmosphere.Update","Frost.Update","Frost.OnRenderImage","Ceto.Ocean.Update",
            "Ceto.WaveSpectrum.Update","Ceto.UnderWater.Update","DeferredShadingCamera.OnRenderImage",
            "SkylightingAndGICamera.OnPreRender","Atmosphere.OnRenderImage","Atmosphere.Update",
            "SunshinePostprocess.OnPreCull",
            "SunshineCamera.ConfigureShaders",
            "SunshineCamera.OnPostProcess",
            "TheForestAtmosphere.UpdateShaderParameters",
            "Ceto.UnderWater.RenderOceanDepth",
            "Ceto.WaveSpectrum.GenerateDisplacement",
            "Ceto.WaveSpectrum.GenerateFoam",
            "Ceto.WaveSpectrum.GenerateSlopes",
            "TheForest.Graphics.WaterEngine.RenderUnderWater",
            "AfsWindFake.afsUpdateWind",
            "AfsWindFake.afsLightingSettings",
            "RTPFogUpdate.Refresh",
            "VolumetricClouds3.RaymarchedClouds.SetupShaderVariables",
            "SetupAdvancedFoliageShader.afsSetupTerrainEngine",
            "SetupAdvancedFoliageShader.UpdateLightingForClassicBillboards",
            "SetupAdvancedFoliageShader.UdpateSHLightingforBillboards",
            "Ceto.OverlayManager.RenderWaveOverlays",
            "ScionEngine.DepthOfField.CreateTiledData"
        }){
            var split=fn.LastIndexOf('.');
            var m=JC.Find(fn.Substring(0,split),fn.Substring(split+1));
            var incoming=new HashSet<Instruction>();
            foreach(var op in m.Body.Instructions) {
                if(op.Operand is Instruction)incoming.Add((Instruction)op.Operand);
                if(op.Operand is Instruction[])incoming.UnionWith((Instruction[])op.Operand);
            }
            foreach(var h in m.Body.ExceptionHandlers) {
                incoming.Add(h.TryStart);incoming.Add(h.TryEnd);incoming.Add(h.HandlerStart);incoming.Add(h.HandlerEnd);
            }
            foreach(var literal in m.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldstr).ToArray()){
                var call=Consumer(literal,incoming);
                if(call==null)continue;
                var numeric=Numeric((MethodReference)call.Operand,prop);
                if(numeric==null)continue;
                string text=(string)literal.Operand;
                FieldDefinition f;
                if(!ids.TryGetValue(text,out f)){
                    f=new FieldDefinition("Id"+ids.Count,FieldAttributes.Static|FieldAttributes.Assembly|FieldAttributes.InitOnly,g.TypeSystem.Int32);
                    ids.Add(text,f);
                    names.Fields.Add(f);
                    il.Emit(OpCodes.Ldstr,text);
                    il.Emit(OpCodes.Call,g.ImportReference(prop));
                    il.Emit(OpCodes.Stsfld,f);
                }
                literal.OpCode=OpCodes.Ldsfld;literal.Operand=f;
                call.Operand=g.ImportReference(numeric);
                JC.Edit(m);count++;
            }
        }
        il.Emit(OpCodes.Ret);
        JC.Require(count>=70,"Demasiadas pocas propiedades de shader validadas");
        Console.WriteLine("JCBP reutiliza {0} identificadores de shader en {1} llamadas.",ids.Count,count);
    }

    // Replace a transient array by a buffer local to the owning component.
    // Resize when the source length changes. Clear vectors for joints without
    // children, which would have remained zero when a new array was allocated.
    static MethodDefinition Buffer(TypeDefinition helper,MethodDefinition m,int offset,string name,bool clear) {
        var alloc=JC.At(m,offset);
        JC.Require(alloc.OpCode==OpCodes.Newarr && !m.IsStatic,name);
        var type=(TypeReference)alloc.Operand;
        var array=new ArrayType(type);
        var owner=m.DeclaringType;
        var field=JC.Transient(owner,"jc"+name,array);
        var g=JC.G;
        var fn=JC.Method(helper,name,array,g.TypeSystem.Int32,owner);
        var il=fn.Body.GetILProcessor();
        var create=il.Create(OpCodes.Ldarg_1);
        var read=il.Create(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Ldfld,field);
        il.Emit(OpCodes.Brfalse,create);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Ldfld,field);
        il.Emit(OpCodes.Ldlen);
        il.Emit(OpCodes.Conv_I4);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Bne_Un,create);
        if(clear){
            var arr=new TypeReference("System","Array",g,g.TypeSystem.Object.Scope);
            var zero=new MethodReference("Clear",g.TypeSystem.Void,arr){HasThis=false};
            zero.Parameters.Add(new ParameterDefinition(arr));
            zero.Parameters.Add(new ParameterDefinition(g.TypeSystem.Int32));
            zero.Parameters.Add(new ParameterDefinition(g.TypeSystem.Int32));
            il.Emit(OpCodes.Ldarg_1);il.Emit(OpCodes.Ldfld,field);
            il.Emit(OpCodes.Ldc_I4_0);il.Emit(OpCodes.Ldarg_0);il.Emit(OpCodes.Call,zero);
        }
        il.Emit(OpCodes.Br,read);
        il.Append(create);
        il.Emit(OpCodes.Ldarg_0);il.Emit(OpCodes.Newarr,type);il.Emit(OpCodes.Stfld,field);
        il.Append(read);
        il.Emit(OpCodes.Ldfld,field);il.Emit(OpCodes.Ret);
        Use(m,offset,fn);
        return fn;
    }
    static void Use(MethodDefinition m,int offset,MethodDefinition fn){
        var site=JC.At(m,offset);
        JC.Require(site.OpCode==OpCodes.Newarr && ((TypeReference)site.Operand).FullName==((ArrayType)fn.ReturnType).ElementType.FullName,
            "Tipo de buffer");
        site.OpCode=OpCodes.Ldarg_0;site.Operand=null;
        var il=m.Body.GetILProcessor();
        il.InsertAfter(site,il.Create(OpCodes.Call,fn));
        JC.Edit(m);
    }
    static void Buffers(TypeDefinition helper){
        var placement=JC.Find("KeepAboveTerrain","Update");
        var five=Buffer(helper,placement,4436,"Samples5",false);
        Buffer(helper,placement,4678,"Samples6",false);
        Use(placement,4750,five);
        Buffer(helper,JC.Find("HeadLookController","LateUpdate"),24,"JointOffsets",true);
        var camera=JC.Find("DeferredShadingCamera","OnRenderImage");
        var pair=Buffer(helper,camera,496,"Targets",false);
        Use(camera,1444,pair);
        Buffer(helper,JC.Find("DeferredShadingCamera","MultiBlit"),9,"ColorBuffers",false);
        var targets=JC.Field("DeferredShadingCamera","jcTargets");
        // Drop both temporary texture references after the synchronous blit.
        foreach(int offset in new[]{516,1464}){
            var call=JC.At(camera,offset);
            JC.Require(((MethodReference)call.Operand).Name=="MultiBlit","MultiBlit");
            var il=camera.Body.GetILProcessor();
            var after=call.Next;
            foreach(var index in new[]{OpCodes.Ldc_I4_0,OpCodes.Ldc_I4_1})
                JC.Before(camera,after,il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,targets),
                    il.Create(index),il.Create(OpCodes.Ldnull),il.Create(OpCodes.Stelem_Ref));
        }
    }
    public static void Patch(){
        var helper=JC.Helper("JCBP");
        Shaders(helper);
        Buffers(helper);
    }
}
