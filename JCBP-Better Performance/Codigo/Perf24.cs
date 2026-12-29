using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using O=Mono.Cecil.Cil.OpCodes;

partial class Enlazar {
 static void Slots24(){
    var field=F(Grass,"ListOfFreePoolItems");
    Check(field.IsPrivate && field.FieldType.FullName=="System.Collections.Generic.List`1<System.Int32>","Pool incompatible");
    var type=rt.GetType("JCFreeSlots");
    field.FieldType=g.ImportReference(type);
    var ctor=Edit(Grass,".ctor");
    Check(At(ctor,237).Operand==field && At(ctor,232).OpCode==O.Newobj,"Constructor");
    At(ctor,232).Operand=g.ImportReference(type.Methods.Single(x=>x.IsConstructor));
    foreach(var p in new[]{"Init","BurstInit","StateChangedMethod","DrawGrass"}){
        var m=Edit(Grass,p);
        int[] offsets=p=="Init"?new[]{1733,1793}:p=="BurstInit"?new[]{371,394}:
            p=="StateChangedMethod"?new[]{175}:new[]{666,726,1545,1567};
        Check(m.Body.Instructions.Count(i=>i.Operand==field)==offsets.Length,"Accesos al pool");
        foreach(int at in offsets){
            var i=At(m,at);
            var old=(MethodReference)i.Operand;
            string name=old.Name;
            if(name=="get_Item"||name=="RemoveAt"){
                Check(i.Previous.OpCode==O.Ldc_I4_0&&i.Previous.Previous.Operand==field,"FIFO");
                name=name=="get_Item"?"First":"RemoveFirst";
            }
            Check(i.OpCode==O.Callvirt&&old.DeclaringType.Name=="List`1","Lista incorrecta");
            i.Operand=g.ImportReference(type.Methods.Single(f=>f.Name==name));
        }
    }
 }
 static void Light24(){
    var m=Edit("DeferredShadingCamera","OnRenderImage");
    string[] keys={"_LightColor","_LightPosition","_LightType","_LightFakeReflection","_LightSpotDirection","_LightProjectTexture"};
    int[] stores={663,722,757,796,835,1053,1147,1219,1260,1354,1395};
    int n=0;
    foreach(int off in new[]{635,674,733,768,807,919,1064,1158,1230,1271,1365}){
        var lit=At(m,off);int group=Array.IndexOf(keys,(string)lit.Operand);
        var idx=lit.Next;var call=At(m,stores[n++]);
        var concat=At(m,off+18);
        Check(group>=0&&idx.OpCode==O.Ldloca_S&&idx.Operand==m.Body.Variables[off<900?8:9] &&
             ((MethodReference)concat.Operand).Name=="Concat","Nombre de luz");
        var setter=((MethodReference)call.Operand).Resolve();
        var impl=setter.Body.Instructions.Where(i=>i.Operand is MethodReference).Select(i=>(MethodReference)i.Operand).ToArray();
        Check(impl.Length==2&&impl[0].FullName=="System.Int32 UnityEngine.Shader::PropertyToID(System.String)"&&
            impl[1].Name==setter.Name&&impl[1].Parameters[0].ParameterType.MetadataType==MetadataType.Int32&&
            impl[1].Parameters[1].ParameterType.FullName==setter.Parameters[1].ParameterType.FullName&&impl[1].Resolve().IsPublic,"Material");
        call.Operand=g.ImportReference(impl[1]);
        Cut(m,idx.Next.Offset,concat.Offset);
        lit.OpCode=O.Ldc_I4;lit.Operand=group;idx.OpCode=O.Ldloc;concat.Operand=Fn("LightKey");
    }
 }
 static void Shadow24(){
    var m=Edit("SunshineCamera","RenderCascades");
    var entry=m.Body.Instructions[0];
    Start(m,A(),Instruction.Create(O.Ldfld,F("SunshineCamera","refreshRequested")),Call("SkipShadow"),Instruction.Create(O.Brfalse,entry),Op(O.Ret));
    m=Edit("SunshineCamera","get_ShadowsActive");
    var path=Local(m,((MethodReference)At(m,56).Operand).ReturnType);
    Same(m,50,67,56);Same(m,50,95,56);
    Capture(m,56,path);Reuse(m,67,73,path);Reuse(m,95,101,path);
 }
 static void Water24(){
    var m=Edit("Ceto.PlanarReflection","RenderReflectionFor");
    // Releer posiciones y rotaciones. Solo se comparten las referencias de ambas camaras.
    foreach(int[] set in new[]{new[]{1,57,175,275},new[]{13,51,262,288}}){
        var tr=Local(m,((MethodReference)At(m,set[0]).Operand).ReturnType);
        foreach(int i in set.Skip(1)){Same(m,set[0]-1,i-1,set[0]);Reuse(m,i-1,i,tr);}
        Capture(m,set[0],tr);
    }
    m=Edit("Ceto.ImageBlur","Blur");
    var spare=Local(m,m.Body.Variables[3].VariableType);var enabled=Local(m,g.TypeSystem.Boolean);
    var release=(MethodReference)At(m,122).Operand;
    var alloc=At(m,93);var next=At(m,108);var move=At(m,127);
    Before(m,At(m,85),Call("ReuseWater"),Instruction.Create(O.Stloc,enabled),Op(O.Ldnull),Instruction.Create(O.Stloc,spare));
    var head=Instruction.Create(O.Ldloc,spare);
    Before(m,alloc,head,Instruction.Create(O.Brfalse,alloc),Instruction.Create(O.Ldloc,spare),Instruction.Create(O.Br,next));
    Check(At(m,144).Operand==alloc,"Bucle de agua");At(m,144).Operand=head;
    var normal=At(m,121);
    Before(m,normal,Instruction.Create(O.Ldloc,enabled),Instruction.Create(O.Brfalse,normal),
        Op(O.Ldloc_3),Instruction.Create(O.Stloc,spare),Instruction.Create(O.Br,move));
    var copy=At(m,149);
    Before(m,copy,Instruction.Create(O.Ldloc,spare),Instruction.Create(O.Brfalse,copy),Instruction.Create(O.Ldloc,spare),Instruction.Create(O.Call,release));
 }
 static void Reads24(){
    var m=Edit("DeferredShadingCamera","OnRenderImage");
    // Los getters leen la luz o su transform sin escrituras. Ningun setter entre lecturas.
    foreach(var row in new[]{new[]{942,11,958,975,991,1008,1024},new[]{1087,17,1103,1119},new[]{1294,20,1310,1326}}){
        var v=m.Body.Variables[row[1]];
        Check(At(m,row[0]+2).Next.Operand==v,"Luz local");
        foreach(int p in row.Skip(2)){Same(m,row[0],p,row[0]+2);Reuse(m,p,p+2,v);}
    }
    Same(m,1181,1200,1183);
    var kind=Local(m,((MethodReference)At(m,1183).Operand).ReturnType);
    Capture(m,1183,kind);Reuse(m,1200,1202,kind);
    // Cada origen conserva su Y original y su propia consulta de fisica.
    m=Edit("ForceLocalPosZero","LateUpdate");
    foreach(var row in new[]{new[]{70,0,89,114},new[]{298,3,317,343}}){
        foreach(int pos in row.Skip(2)){
            Same(m,row[0],pos,row[0]+6);Reuse(m,pos,pos+6,m.Body.Variables[row[1]]);
        }
    }
    // No mantener referencias entre iteraciones. checkSoundAlert puede modificar el mundo.
    m=Edit("animalSoundDetect","Update");
    var obj=Local(m,((MethodReference)At(m,91).Operand).DeclaringType);
    var point=Local(m,((MethodReference)At(m,96).Operand).ReturnType);
    foreach(int start in new[]{23,199}){
        Same(m,start+52,start+113,start+73);
        Capture(m,start+73,point);Reuse(m,start+113,start+134,point);
        Capture(m,start+11,obj);
        foreach(int other in new[]{start+26,start+52}){
            Same(m,start,other,start+11);Reuse(m,other,other+11,obj);
        }
    }
 }
 static void Perf24(){Reads24();Slots24();Light24();Shadow24();Water24();}
}
