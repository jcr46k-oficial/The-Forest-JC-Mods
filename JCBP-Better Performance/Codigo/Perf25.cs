using System;
using System.Linq;
using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;
using O=Mono.Cecil.Cil.OpCodes;

// Offsets in the validated base 151, before any JCBV hooks. No runtime detours.
partial class Enlazar {
 static bool Jump25(Instruction i,Instruction dst){
    return i.Operand==dst || (i.Operand is Instruction[] && ((Instruction[])i.Operand).Contains(dst));
 }
 // The first read must dominate each reuse. Never replace the middle of a branch target.
 static void Dominates25(MethodDefinition m,Instruction first,Instruction[] uses){
    Check(m.Body.ExceptionHandlers.Count==0,"No handler expected "+m.FullName);
    var q=new Queue<Instruction>();
    var seen=new HashSet<Instruction>();
    q.Enqueue(m.Body.Instructions[0]);
    while(q.Count>0){
        var k=q.Dequeue();
        if(k==null || k==first || !seen.Add(k))continue;
        Check(!uses.Contains(k),"Missing first read "+k+" "+m.FullName);
        if(k.Operand is Instruction)q.Enqueue((Instruction)k.Operand);
        if(k.Operand is Instruction[])foreach(var dest in (Instruction[])k.Operand)q.Enqueue(dest);
        var flow=k.OpCode.FlowControl;
        if(flow!=FlowControl.Branch && flow!=FlowControl.Return && flow!=FlowControl.Throw)q.Enqueue(k.Next);
    }
 }
 static void Share25(MethodDefinition m,string name,int length,params int[] offsets){
    var end=offsets.Select(p=>At(m,p)).ToArray();
    var first=end.Select(i=>{
        Check(i.Operand is MethodReference && ((MethodReference)i.Operand).Name==name,"Expected "+name+" at "+i);
        for(int j=1;j<length;j++)i=i.Previous;
        return i;
    }).ToArray();
    Dominates25(m,end[0],first.Skip(1).ToArray());
    for(int j=0;j<end.Length;j++){
        // All selectors in this group have the same receiver, fields and operands.
        if(j>0)Same(m,first[0].Offset,first[j].Offset,end[0].Offset);
        for(var p=first[j];p!=end[j];p=p.Next)
            Check(!m.Body.Instructions.Any(b=>Jump25(b,p.Next)),"Branched expression "+p);
    }
    var local=Local(m,((MethodReference)end[0].Operand).ReturnType);
    var il=m.Body.GetILProcessor();
    for(int j=1;j<end.Length;j++){
        var next=end[j].Next;
        while(first[j].Next!=next)il.Remove(first[j].Next);
        first[j].OpCode=O.Ldloc;first[j].Operand=local;
    }
    Before(m,end[0].Next,Op(O.Dup),Instruction.Create(O.Stloc,local));
 }
 static void Corners25(MethodDefinition m,int offset,string fieldName){
    var count=At(m,offset-1);var alloc=At(m,offset);
    var store=alloc.Next;
    Check(count.OpCode==O.Ldc_I4_4 && alloc.OpCode==O.Newarr &&
        ((TypeReference)alloc.Operand).FullName=="UnityEngine.Vector3" && store.OpCode==O.Stloc_S &&
        !m.Body.Instructions.Any(i=>Jump25(i,count)||Jump25(i,alloc)||Jump25(i,store)),"Frustum allocation");
    var field=new FieldDefinition(fieldName,FieldAttributes.Private|FieldAttributes.NotSerialized,
        ((VariableDefinition)store.Operand).VariableType);
    Check(!m.DeclaringType.Fields.Any(f=>f.Name==fieldName),"Field collision");
    m.DeclaringType.Fields.Add(field);
    // Keep the two eyes distinct and restore the freshly-zeroed array contract even
    // if the platform only writes part of the buffer. Each instance owns its arrays.
    var clear=g.ImportReference(g.TypeSystem.Object.Resolve().Module.GetType("System.Array")
        .Methods.Single(x=>x.Name=="Clear"&&x.IsStatic&&x.Parameters.Count==3));
    var create=Op(O.Pop);
    Before(m,count,A(),Instruction.Create(O.Ldfld,field),Op(O.Dup),Instruction.Create(O.Brfalse,create),
        Op(O.Dup),Op(O.Ldc_I4_0),Op(O.Ldc_I4_4),Instruction.Create(O.Call,clear),
        Instruction.Create(O.Br,store),create,A());
    Before(m,store,Instruction.Create(O.Stfld,field),A(),Instruction.Create(O.Ldfld,field));
 }
 static void Atmosphere25(){
    var m=Edit("TheForestAtmosphere","UpdateShaderParameters");
    Check(m.Body.CodeSize==1234,"Atmosphere build");
    // Forward times near is identical for all four corners. Keep the signs and
    // normalization of each original row, including the independent stereo loop.
    Share25(m,"op_Multiply",6,175,252,306,360);
    Share25(m,"Tan",4,96,147);
    Share25(m,"get_farClipPlane",2,14,500,540);
    Share25(m,"get_transform",2,68,119,159,571,610,972,1133);
    Corners25(m,458,"jcFrustumLeft25");
    Corners25(m,466,"jcFrustumRight25");
 }
 static void Shadows25(){
    var m=Edit("SunshineCamera","ConfigureShaders");
    Check(m.Body.CodeSize==3005,"Sunshine build");
    // No render, camera setters or callbacks between projection queries.
    // Keep the light camera and the view camera in distinct locals.
    Share25(m,"get_farClipPlane",3,97,629,680,740,798,1439,1490,1550,1608,1955,2006,2066,2124,2347);
    Share25(m,"get_farClipPlane",3,247,279,318,357,1160,1676,2363);
    Share25(m,"get_transform",3,1179,1210,1241,1695,1726,1757);
    Share25(m,"get_AttachedCamera",2,131,242,258,297,336,392,408,880,1043,1124,1174,1640);
    Share25(m,"get_SunLightCamera",2,69,92,113,379,505,529,553,577,1315,1339,1363,1387,1831,1855,1879,1903,2252,2404,2441);
    m=Edit("SetupAdvancedFoliageShader","afsLightingSettings");
    Share25(m,"get_color",3,137,156,175);
 }
 static void Post25(){
    const string post="UnityEngine.PostProcessing.";
    var m=Edit(post+"MotionBlurComponent/ReconstructionFilter","ProcessImage");
    Share25(m,"get_height",2,6,103,157,236,325,489,577);
    Share25(m,"get_width",2,97,149,228,317,481,567);
    m=Edit(post+"DepthOfFieldComponent","Prepare");
    Share25(m,"get_height",3,242,313,397,514,593);
    Share25(m,"get_width",3,231,302,386,501,580);
    Share25(m,"get_height",2,56,97); // Source texture, not the camera.
    m=Edit(post+"ScreenSpaceReflectionComponent","PopulateCommandBuffer");
    Share25(m,"get_height",3,69,98);
    Share25(m,"get_width",3,55,84);
    Share25(m,"get_farClipPlane",2,781,829,842,849);
    Share25(m,"get_nearClipPlane",2,823,836); // Only on the finite branch.
 }
 static void SunshineIds25(){
    var m=Edit("SunshinePostprocess","OnPreCull");
    var init=Edit("LocalMods.JCBPShaderIds",".cctor");
    var type=init.DeclaringType;
    var ret=init.Body.Instructions.Single(i=>i.OpCode==O.Ret);
    var shader=(MethodReference)At(m,1092).Operand;
    Check(shader.DeclaringType.FullName=="UnityEngine.Shader" && shader.Name=="PropertyToID","Shader binding");
    var dict=new Dictionary<string,FieldReference>();
    foreach(var i in init.Body.Instructions.Where(i=>i.OpCode==O.Ldstr)){
        Check(i.Next.OpCode==O.Call&&i.Next.Next.OpCode==O.Stsfld,"ID table");
        dict[(string)i.Operand]=(FieldReference)i.Next.Next.Operand;
    }
    int added=0;
    Action<int,string,int> bind=(pos,key,call)=>{
        var read=At(m,pos);
        Check(read.OpCode==O.Ldstr&&(string)read.Operand==key,"Shader parameter "+key);
        FieldReference field;
        if(!dict.TryGetValue(key,out field)){
            var item=new FieldDefinition("Sun25_"+(++added),
                FieldAttributes.Assembly|FieldAttributes.Static|FieldAttributes.InitOnly,g.TypeSystem.Int32);
            type.Fields.Add(item);
            Before(init,ret,Instruction.Create(O.Ldstr,key),Instruction.Create(O.Call,shader),Instruction.Create(O.Stsfld,item));
            dict.Add(key,item);field=item;
        }
        var inst=At(m,call);
        var method=(MethodReference)inst.Operand;
        if(method.FullName==shader.FullName){
            Check(read.Next==inst&&!m.Body.Instructions.Any(i=>Jump25(i,inst)),"PropertyToID sequence");
            m.Body.GetILProcessor().Remove(inst);
        }else{
            Check(method.Parameters.Count==2&&method.Parameters[0].ParameterType.MetadataType==MetadataType.String &&
                (method.Name=="SetGlobalTexture"||method.Name=="SetGlobalVector"||method.Name=="SetVector"),"Setter "+key);
            var byId=method.DeclaringType.Resolve().Methods.Single(x=>x.Name==method.Name&&x.Parameters.Count==2&&
                x.Parameters[0].ParameterType.MetadataType==MetadataType.Int32&&
                x.Parameters[1].ParameterType.FullName==method.Parameters[1].ParameterType.FullName&&x.HasThis==method.HasThis);
            inst.Operand=g.ImportReference(byId);
        }
        read.OpCode=O.Ldsfld;read.Operand=field;
    };
    bind(806,"ScatterDitherData",902);
    bind(1087,"_SunshineScreenCopy",1092);
    bind(1160,"_STempRT",1165);
    bind(1172,"_STempPingPongRT",1177);
    bind(1254,"_ScatterTexture",1266);
    bind(1441,"BlurXY",1466);
    bind(1513,"BlurXY",1538);
    Check(added==4,"Unexpected new IDs "+added);
 }
 static void Perf25(){Atmosphere25();Shadows25();Post25();SunshineIds25();}
}
