// Diagnostics in a memory-only copy of Unity. Never shipped inside the game DLL.
using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Op=Mono.Cecil.Cil.OpCodes;

public partial class Compare {
 static float nearTest,farTest,aspectTest,fovTest;
 static int sampleTest;
 static object[] direction;
 static Array leftTest,rightTest;
 static List<object> outputs;
 public static object AxisX(){return direction[0];}
 public static object AxisY(){return direction[1];}
 public static object AxisZ(){return direction[2];}
 public static float Near(){return nearTest;}
 public static float Far(){return farTest;}
 public static float Aspect(){return aspectTest;}
 public static float FieldOfView(){return fovTest;}
 public static void Fill25(float far,int eye,Array points){
    Assert(points.Length==4&&far==farTest&&(eye==0||eye==1),"entradas estereo");
    for(int i=0;i<4;i++) {
        Assert(points.GetValue(i).Equals(Vec(0,0,0)),"residuo de camara");
        // Model even a partial write on every fifth invocation.
        if(sampleTest%5==0&&i==2)continue;
        points.SetValue(Vec(i+eye*.7f,-i-.2f*eye,far-i),i);
    }
    if(eye==0)leftTest=points;else rightTest=points;
 }
 public static void Record25(object a,object b,object c){
    outputs.Add(a);outputs.Add(b);outputs.Add(c);
 }
 static void Engine25(ModuleDefinition u){
    string c="UnityEngine.Camera",t="UnityEngine.Transform";
    Redirect(Get(u,c,"get_nearClipPlane"),"Near");
    Redirect(Get(u,c,"get_farClipPlane"),"Far");
    Redirect(Get(u,c,"get_aspect"),"Aspect");
    Redirect(Get(u,c,"get_fieldOfView"),"FieldOfView");
    Redirect(Get(u,t,"get_right"),"AxisX");
    Redirect(Get(u,t,"get_up"),"AxisY");
    Redirect(Get(u,t,"get_forward"),"AxisZ");
    var transform=Reset(Get(u,t,"TransformVector",1));transform.Emit(Op.Ldarg_1);transform.Emit(Op.Ret);
    var fn=Get(u,c,"CalculateFrustumCorners",4);var il=Reset(fn);
    il.Emit(Op.Ldarg_2);il.Emit(Op.Ldarg_3);il.Emit(Op.Ldarg,fn.Parameters[3]);
    il.Emit(Op.Call,u.ImportReference(typeof(Compare).GetMethod("Fill25")));il.Emit(Op.Ret);
 }
 static void Observe25(ModuleDefinition m){
    var fn=Get(m,"TheForestAtmosphere","UpdateShaderParameters");
    var stop=fn.Body.Instructions.First(i=>i.OpCode==Op.Ldfld&&((FieldReference)i.Operand).Name=="AtmosphereMesh").Previous;
    Assert(stop.OpCode==Op.Ldarg_0,"punto de medida");
    var il=fn.Body.GetILProcessor();
    foreach(int index in new[]{0,12,13}){
        var v=fn.Body.Variables[index];
        il.InsertBefore(stop,Instruction.Create(Op.Ldloc,v));
        il.InsertBefore(stop,Instruction.Create(Op.Box,v.VariableType));
    }
    il.InsertBefore(stop,Instruction.Create(Op.Call,m.ImportReference(typeof(Compare).GetMethod("Record25"))));
    il.InsertBefore(stop,Instruction.Create(Op.Ret));
 }
 static List<object> Projections(Assembly image,bool reuse){
    var type=image.GetType("TheForestAtmosphere");
    var objects=new[]{Blank(type),Blank(type),Blank(type)};
    var cameras=objects.Select(o=>Blank(engine.GetType("UnityEngine.Camera"))).ToArray();
    var run=type.GetMethod("UpdateShaderParameters",flags);
    var unique=new HashSet<Array>();
    sourceTransform=Blank(engine.GetType("UnityEngine.Transform"));
    outputs=new List<object>();
    for(sampleTest=0;sampleTest<1200;sampleTest++){
        int x=sampleTest,slot=x%objects.Length;
        nearTest=.01f+x%7*.03f;farTest=61+x%547;aspectTest=(x%3==0?1.33f:1.77f);fovTest=48+x%62;
        float s=(float)Math.Sin(.02*x),c=(float)Math.Cos(.02*x);
        direction=new[]{Vec(c,0,-s),Vec(0,1,0),Vec(s,0,c)};
        leftTest=rightTest=null;
        run.Invoke(objects[slot],new[]{cameras[(x/7)%cameras.Length]});
        Assert(leftTest!=null&&rightTest!=null&&leftTest!=rightTest,"alias de ojos");
        unique.Add(leftTest);unique.Add(rightTest);
    }
    Assert(unique.Count==(reuse?6:2400),"buffers "+unique.Count);
    Assert(outputs.Count==3600,"proyecciones");
    return outputs;
 }
 static void Verify25(Assembly old,Assembly current){
    var baseline=Projections(old,false);var optimized=Projections(current,true);
    for(int i=0;i<baseline.Count;i++)Assert(baseline[i].Equals(optimized[i]),"matriz "+i);
    Console.WriteLine("JCBP 2.5 | 3600 matrices identicas en 1200 llamadas y 3 componentes. 2400 arrays -> 6, dos por instancia.");
 }
 static IEnumerable<string> Passes25(MethodDefinition fn){
    foreach(var op in fn.Body.Instructions){
        var target=op.Operand as MethodReference;
        if(target!=null&&new[]{"Blit","DrawMesh","GetTemporaryRT","ReleaseTemporaryRT","Get","Release","SetRenderTarget",
           "CalculateFrustumCorners","WorldToViewportPoint","ViewportToWorldPoint","SetGlobalVector","SetGlobalTexture",
           "SetVector","SetMatrix","SetGlobalMatrix","SetFloat","SetGlobalFloat","SetRow","TransformVector"}.Contains(target.Name))
            yield return target.DeclaringType.FullName+"."+target.Name;
    }
 }
 static void CheckPasses25(ModuleDefinition original,ModuleDefinition result){
    var specs=new[]{
        new[]{"SunshineCamera","ConfigureShaders","get_AttachedCamera","1","get_SunLightCamera","1","get_farClipPlane","2"},
        new[]{"TheForestAtmosphere","UpdateShaderParameters","get_transform","1","Tan","1","get_farClipPlane","1","get_forward","1"},
        new[]{"SetupAdvancedFoliageShader","afsLightingSettings","get_color","1"},
        new[]{pp+"DepthOfFieldComponent","Prepare","get_width","2","get_height","2"},
        new[]{pp+"ScreenSpaceReflectionComponent","PopulateCommandBuffer","get_width","1","get_height","1","get_nearClipPlane","2","get_farClipPlane","1"},
        new[]{pp+"MotionBlurComponent/ReconstructionFilter","ProcessImage","get_width","1","get_height","1"},
        new[]{"SunshinePostprocess","OnPreCull","PropertyToID","0"}
    };
    foreach(var row in specs){
        var before=Get(original,row[0],row[1]);var after=Get(result,row[0],row[1]);
        Assert(Passes25(before).SequenceEqual(Passes25(after)),row[0]+" render order");
        for(int j=2;j<row.Length;j+=2){
            int n=after.Body.Instructions.Count(i=>i.Operand is MethodReference&&((MethodReference)i.Operand).Name==row[j]);
            Assert(n==int.Parse(row[j+1]),row[0]+" "+row[j]+" = "+n);
        }
    }
    var table=Get(result,"LocalMods.JCBPShaderIds",".cctor").Body.Instructions
        .Where(i=>i.OpCode==Op.Ldstr).ToDictionary(i=>((FieldReference)i.Next.Next.Operand).FullName,i=>(string)i.Operand);
    var names=Get(result,"SunshinePostprocess","OnPreCull").Body.Instructions
        .Where(i=>i.OpCode==Op.Ldsfld&&table.ContainsKey(((FieldReference)i.Operand).FullName))
        .Select(i=>table[((FieldReference)i.Operand).FullName]);
    Assert(names.SequenceEqual(new[]{"worldLightRay","worldRay","worldRayU","worldRayV","_ScatterRamp","ScatterColor","ScatterDitherMap","ScatterIntensityVolumeSky","ScatterDitherData","BlurDepthTollerance","_SunshineScreenCopy","_STempRT","_STempPingPongRT","_ScatterTexture","BlurXY","BlurXY"}),"Nombres de Sunshine");
    Console.WriteLine("JCBP 2.5 | Orden de operaciones graficas comprobado en 7 rutas. 16 enlaces de Sunshine verificados.");
 }
}
