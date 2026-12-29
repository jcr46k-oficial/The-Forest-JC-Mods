using System;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using JCBV;
using Model=UnityEngine.PostProcessing.ColorGradingModel;

public class Pruebas {
 delegate void Shape(ref Model.Settings settings,bool hdr);
 static Action<float,float,float,float> build=(Action<float,float,float,float>)Delegate.CreateDelegate(typeof(Action<float,float,float,float>),typeof(Luz).GetMethod("Build",BindingFlags.NonPublic|BindingFlags.Static));
 static Shape grade=(Shape)Delegate.CreateDelegate(typeof(Shape),typeof(Luz).GetMethod("Apply",BindingFlags.NonPublic|BindingFlags.Static));
 static Color c=new Color(.20588f,.20588f,.20588f,.83f),hold;
 static Vector3 vec=new Vector3(1.2f,1.6f,3.7f),outV;
 static float holdF;
 static void Req(bool ok,string s){if(!ok)throw new Exception(s);}
 static float Gap(Color a,Color b){return Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)+Math.Abs(a.a-b.a);}
 static double TimeIt(Action act) {
    for(int i=0;i<1000;i++)act();
    var values=new double[5];
    for(int j=0;j<5;j++){
        var watch=Stopwatch.StartNew();
        for(int i=0;i<120000;i++)act();
        watch.Stop();values[j]=watch.Elapsed.TotalMilliseconds*1000000/120000;
    }
    Array.Sort(values);
    return values[2];
 }
 static Model.Settings Initial(){
    Model.Settings s=new Model.Settings();
    s.tonemapping.tonemapper=Model.Tonemapper.Neutral;
    s.tonemapping.neutralWhiteLevel=17.55f;s.tonemapping.neutralWhiteIn=5.95f;s.tonemapping.neutralWhiteClip=8.66f;
    s.basic.saturation=1;s.basic.contrast=1;
    s.channelMixer.green=new Vector3(0,1,0);
    return s;
 }
 static void SkyBench(string profile) {
    var type=typeof(uSkyManager);
    var obj=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type);
    var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    type.GetField("LinearSpace",flags).SetValue(obj,true);
    type.GetField("RayleighScattering",flags).SetValue(obj,2f);
    type.GetField("MieScattering",flags).SetValue(obj,.16f);
    type.GetField("Wavelengths",flags).SetValue(obj,new Vector3(400,400,320));
    type.GetField("SkyTint",flags).SetValue(obj,new Color(.044f,.044f,.044f,1));
    type.GetField("m_GroundColor",flags).SetValue(obj,new Color(.279f,.279f,.279f,1));
    var mie=(Func<Vector3>)Delegate.CreateDelegate(typeof(Func<Vector3>),obj,type.GetMethod("get_mieConst",flags));
    var ground=(Func<Vector3>)Delegate.CreateDelegate(typeof(Func<Vector3>),obj,type.GetMethod("get_bottomTint",flags));
    build(.76f,0,.20f,.1f);
    var a=mie();var b=ground();
    Req(a.x>0&&b.x>0&&b.z>0,"Constantes atmosfericas");
    double ns=TimeIt(delegate{outV=mie();outV=ground();});
    Console.WriteLine("{0} | par Mie + suelo en ns {1:F1} | Mie.X {2:G8} B.X {3:G8} B.Z {4:G8}",profile,ns,a.x,b.x,b.z);
 }
 static void DebugWindow(){
    var type=typeof(Luz).Assembly.GetType("JCBV.FrameWindow",true);
    var window=Activator.CreateInstance(type,true);
    var flags=BindingFlags.NonPublic|BindingFlags.Instance;
    var push=(Func<float,bool>)Delegate.CreateDelegate(typeof(Func<float,bool>),window,type.GetMethod("Add",flags));
    Func<string,float> get=delegate(string field){return (float)type.GetField(field,flags).GetValue(window);};
    Req(!push(0)&&!push(float.NaN)&&!push(float.PositiveInfinity)&&!push(-1),"Datos invalidos");
    for(int i=0;i<300;i++)push(1f/60);
    Req(Math.Abs(get("fps")-60)<.01f&&Math.Abs(get("ms")-16.6667f)<.01f&&Math.Abs(get("low")-60)<.01f,"FPS y ms");
    for(int i=0;i<3;i++)push(.1f);
    for(int i=0;i<30;i++)push(1f/60);
    Req(Math.Abs(get("low")-10)<.01f,"1% bajo");
    for(int i=0;i<340;i++)push(1f/30);
    Req((int)type.GetField("count",flags).GetValue(window)==300&&Math.Abs(get("low")-30)<.01f,"Ventana movil");
    Console.WriteLine("Panel OK | 60 FPS, 16.67 ms, 1 % bajo 10 FPS tras 3 pausas, retorno a 30 FPS");
 }
 public static void Run(string profile){
    DebugWindow();
    SkyBench(profile);
    if(profile=="Base")return;
    var p=typeof(Luz).GetField("p",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
    string loaded=(string)p.GetType().GetField("profile",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(p);
    Req(loaded==profile,"Perfil "+loaded+" esperado "+profile);
    bool off=profile=="Vanilla";
    int total=0;
    foreach(float cover in new float[]{0,.5f,1})
    foreach(float cave in new float[]{0,.42f,1}){
       Color last=c;
       for(int i=-1000;i<=1000;i++){
           build(i*.001f,cave,cover,cover);
           var v=Luz.Rayleigh(vec);
           Req(v.x>0&&v.z>0&&v.y==vec.y,"Rayleigh");
           var z=Luz.Zenith(c);
           Req(i==-1000||Gap(z,last)<.002f,"Transicion");
           last=z;
           foreach(var rgb in new[]{z,Luz.Horizon(c),Luz.Earth(c),Luz.Sun(c),Luz.Clouds(c),Luz.Fog(c),Luz.NightSky(c)}){
               Req(rgb.a==c.a&&rgb.r>=0&&rgb.g>=0&&rgb.b>=0&&Gap(rgb,c)<.25f,"Rango");
               if(cave==1||off)Req(Gap(rgb,c)==0,"Mezcla cero");
               if(i<=-70)Req(rgb.r<=c.r&&rgb.g<=c.g&&rgb.b<=c.b,"Noche");
           }
           if(cave==1||off)Req(Luz.Direct(1)==1&&Luz.Haze(1)==1&&Luz.Mie(1)==1&&v.x==vec.x&&v.z==vec.z&&Luz.Reflection(vec).x==vec.x,"Cueva");
           Req(Luz.Moon(1)<=1,"Luz lunar");
           total++;
       }
    }
    build(1,0,0,0);
    var settings=Initial();grade(ref settings,false);
    Req(settings.tonemapping.neutralWhiteLevel==17.55f,"LDR");
    settings=Initial();settings.tonemapping.tonemapper=Model.Tonemapper.ACES;grade(ref settings,true);
    Req(settings.tonemapping.neutralWhiteLevel==17.55f&&settings.tonemapping.tonemapper==Model.Tonemapper.ACES,"ACES");
    settings=Initial();grade(ref settings,true);
    var green=settings.channelMixer.green;
    Req(Math.Abs(green.x+green.y+green.z-1)<.00001f,"Grises");
    Req((settings.tonemapping.neutralWhiteLevel>17.55f)==!off,"Neutral");
    Req((settings.basic.saturation<1)==!off,"Croma");
    Req((Luz.Zenith(c).b>c.b&&Luz.Earth(c).b<c.b)==!off,"Sonda");
    Req((Luz.Leaf(c).g>c.g&&Luz.Specular(c).r<c.r)==!off,"AFS");
    Req(Luz.Leaf(c).a==c.a&&Luz.Specular(c).a==c.a,"Alfa AFS");
    Console.WriteLine("{0} | {1} estados OK | cenitB {2:F5} sueloB {3:F5} saturacion {4:F4} blanco {5:F4}",profile,total,Luz.Zenith(c).b,Luz.Earth(c).b,settings.basic.saturation,settings.tonemapping.neutralWhiteLevel);
    if(profile!="NaturalLite")return;
    Action frame=delegate{build(.76f,0,.2f,.1f);};
    Action probe=delegate{hold=Luz.Zenith(c);hold=Luz.Horizon(c);hold=Luz.Earth(c);};
    Action sky=delegate{outV=Luz.Rayleigh(vec);outV=Luz.Sky(vec);holdF=Luz.Mie(1);hold=Luz.NightSky(c);hold=Luz.NightSky(c);};
    Action lighting=delegate{hold=Luz.Sun(c);holdF=Luz.Direct(1);holdF=Luz.Moon(1);};
    Action air=delegate{hold=Luz.Clouds(c);hold=Luz.Fog(c);holdF=Luz.Haze(1);holdF=Luz.Haze(1);outV=Luz.Reflection(vec);};
    Action lut=delegate{var s=Initial();grade(ref s,true);holdF=s.basic.saturation;};
    Action afs=delegate{hold=Luz.Leaf(c);hold=Luz.Specular(c);};
    Console.WriteLine("Mediana ns .NET (5x120000) estado {0:F1} SH {1:F1} cielo {2:F1} sol/luna {3:F1} aire/reflejo {4:F1} LUT {5:F1} AFS {6:F1}",
       TimeIt(frame),TimeIt(probe),TimeIt(sky),TimeIt(lighting),TimeIt(air),TimeIt(lut),TimeIt(afs));
    GC.KeepAlive(hold);GC.KeepAlive(holdF);GC.KeepAlive(outV);
 }
}
