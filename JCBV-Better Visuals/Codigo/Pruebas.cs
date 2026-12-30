using System;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using JCBV;
using UnityEngine.PostProcessing;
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
    Req(Math.Abs(get("p95")-16.6667f)<.01f&&Math.Abs(get("low")-10)<.01f,"1% bajo");
    for(int i=0;i<340;i++)push(1f/30);
    Req((int)type.GetField("count",flags).GetValue(window)==300&&Math.Abs(get("low")-30)<.01f,"Ventana movil");
    Console.WriteLine("Panel OK | 60 FPS, 16.67 ms, 1 % bajo 10 FPS tras 3 pausas, retorno a 30 FPS");
 }
 static void RenderTests(bool off,object settings){
    const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static;
    var type=typeof(Luz);
    var outside=type.GetField("exterior",flags);
    var ev=type.GetField("deltaEV",flags);
    var field=settings.GetType().GetField("clear",BindingFlags.NonPublic|BindingFlags.Instance);
    outside.SetValue(null,true);
    build(1,0,0,0);
    float noon=(float)ev.GetValue(null);
    Req(off?noon==0:noon<-.39f&&noon>-.46f,"EV al mediodia");
    Req(Luz.Haze(1)==(off?1:0)&&Luz.AirDistance(700)==(off?700:4200),"Aire diurno");
    Req(Luz.AirDistance(0)==0&&Luz.AirDistance(-2)==-2&&Luz.AirDistance(5000)==5000,"Valores especiales");
    Req(Luz.Scatter(true)==off&&Luz.PostPass(true)==off&&!Luz.PostPass(false)&&!Luz.Scatter(false),"Sunshine");
    Req(!Luz.ReadyMaterial(null)&&Luz.FogPass(true,null)&&Luz.BloomPass(true,null)&&Luz.BlurPass(true,null),"Sin recursos");
    Req(!Luz.BlurPass(false,null)&&!Luz.BloomPass(false,null)&&!Luz.FogPass(false,null),"No reactivar efectos");
    Req(Luz.KeepLut(false,1,1)==!off&&!Luz.KeepLut(true,1,1)&&!Luz.KeepLut(false,1,1.001f)&&
        !Luz.KeepLut(false,float.NaN,float.NaN)&&!Luz.KeepLut(false,float.PositiveInfinity,float.PositiveInfinity),"LUT");
    build(1,0,1,1);
    Req(off?Luz.Haze(1)==1:Luz.Haze(1)>.3f&&Luz.Haze(1)<.4f&&Luz.AirDistance(700)<1300,"Lluvia");
    build(-1,0,0,0);
    Req(Luz.Haze(1)==1&&Luz.AirDistance(700)==700&&(float)ev.GetValue(null)==0&&
        Luz.PostPass(true)&&Luz.Scatter(true)&&Luz.SunMist(1)==1,"Bruma nocturna");
    float prevMist=1;
    for(int i=-100;i<=200;i++){
        build(i*.001f,0,0,0);
        float now=Luz.SunMist(1);
        Req(now>=0&&now<=prevMist&&prevMist-now<.01f,"Transicion solar");
        prevMist=now;
    }
    Req(prevMist==(off?1:0),"Dispersión de día");
    var cam=(Camera)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Camera));
    var ctx=new PostProcessingContext();
    ctx.camera=cam;
    var blur=new MotionBlurComponent();blur.context=ctx;
    var bloom=new BloomComponent();bloom.context=ctx;
    var fog=new FogComponent();fog.context=ctx;
    var main=typeof(TheForest.Utils.LocalPlayer).GetField("MainCam");
    var stamp=type.GetField("stamp",flags);
    stamp.SetValue(null,123);
    Req(Luz.BlurPass(true,blur)&&Luz.BloomPass(true,bloom)&&Luz.FogPass(true,fog),"Camara auxiliar");
    main.SetValue(null,cam);
    Req(Luz.BlurPass(true,blur)==off&&Luz.BloomPass(true,bloom)==off&&Luz.FogPass(true,fog)==off,"Camara principal");
    var taa=new TaaComponent();taa.context=ctx;
    Req(Luz.Sharp(.21f,taa)==(off?.21f:.58f)&&Luz.Moving(.85f,taa)==(off?.85f:.72f),"TAA");
    Req(Luz.Jitter(.7f,taa)==(off?.7f:.8f)&&Luz.Stable(.89f,taa)==(off?.89f:.93f),"Muestreo TAA");
    Req(Luz.AOPasses(2,cam)==(off?2:1)&&Luz.HalfAO(false,cam)==!off&&Luz.HalfAO(false,null)==false,"AO");
    Req(Math.Abs(Luz.Occlusion(1,cam)-(off?1:.62f))<.0001f&&Luz.Occlusion(1,null)==1,"AO sol");
    var cls=type.Assembly.GetType("JCBV.Adaptive",true);
    var inst=Activator.CreateInstance(cls,BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{4},null);
    var tick=(Func<float,bool>)Delegate.CreateDelegate(typeof(Func<float,bool>),inst,cls.GetMethod("Add",BindingFlags.NonPublic|BindingFlags.Instance));
    var level=cls.GetField("level",BindingFlags.NonPublic|BindingFlags.Instance);
    var pause=cls.GetMethod("Suspend",BindingFlags.Instance|BindingFlags.NonPublic);
    for(int i=0;i<180;i++)tick(.028f);
    Req((int)level.GetValue(inst)==2,"Prueba de escala");
    pause.Invoke(inst,null);pause.Invoke(inst,null);
    Req((int)level.GetValue(inst)==1,"Interrupcion y pausa");
    for(int i=0;i<720;i++)tick(.028f);
    pause.Invoke(inst,null);
    for(int i=0;i<180;i++)tick(.028f);
    Req((int)level.GetValue(inst)==1,"Escalado sin beneficio");
    cls.GetMethod("Reset",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(inst,null);
    for(int i=0;i<1200;i++)tick(i%87==0?.105f:.016f);
    Req((int)level.GetValue(inst)==1,"Picos aislados");
    for(int i=0;i<850;i++)tick((int)level.GetValue(inst)==1?.036f:(int)level.GetValue(inst)==2?.029f:.023f);
    Req((int)level.GetValue(inst)==3&&!tick(float.NaN),"Carga alta");
    for(int i=0;i<2350;i++)tick(.016f);
    Req((int)level.GetValue(inst)==1,"Recuperacion");
    Req(Luz.Glare(1,bloom)==(off?1:1-.58f),"Bloom parcial");
    build(-1,0,0,0);
    Req(Luz.FogPass(true,fog)&&Luz.Glare(1,bloom)==1,"Camara nocturna");
    foreach(string key in new[]{"noMotion","noBloom","farReuse"}){
        var f=settings.GetType().GetField(key,BindingFlags.NonPublic|BindingFlags.Instance);
        Req((bool)f.GetValue(settings),"Ajuste "+key);
        f.SetValue(settings,false);
    }
    Req(Luz.BlurPass(true,blur)&&Luz.BloomPass(true,bloom),"Efectos originales");
    main.SetValue(null,null);stamp.SetValue(null,-1);
    field.SetValue(settings,false);build(1,0,0,0);
    Req(Luz.Scatter(true)&&Luz.PostPass(true)&&Luz.AirDistance(700)==700,"Interruptor aire");
    field.SetValue(settings,true);outside.SetValue(null,false);build(1,1,0,0);
    Req(Luz.Scatter(true)&&Luz.PostPass(true)&&Luz.AirDistance(700)==700&&Luz.Haze(1)==1&&(float)ev.GetValue(null)==0,"Interior");
    var decision=type.GetMethod("Candidate",flags);
    Func<int,int,float,float,float,float,bool> allow=delegate(int n,int last,float dt,float d,float dot,float fov){
        return (bool)decision.Invoke(null,new object[]{n,last,dt,d,dot,fov});
    };
    Req(allow(10,9,.021f,.01f,1,0)&&!allow(10,8,.021f,.01f,1,0)&&!allow(10,10,.021f,.01f,1,0)&&
        !allow(10,-1,.021f,.01f,1,0)&&!allow(10,9,.051f,.01f,1,0)&&!allow(10,9,.021f,1,1,0)&&
        !allow(10,9,.021f,.01f,.90f,0)&&!allow(10,9,.021f,.01f,1,.2f),"Sombra y movimiento");
    var same=type.GetMethod("Similar",flags);
    var a=new Matrix4x4();var b=a;
    Req((bool)same.Invoke(null,new object[]{a,b}),"Matriz estable");
    for(int i=0;i<16;i++){
        b=a;b[i]=.015f;
        Req(!(bool)same.Invoke(null,new object[]{a,b}),"Matriz nueva");
        b[i]=float.NaN;
        Req(!(bool)same.Invoke(null,new object[]{a,b}),"Matriz no valida");
    }
    Console.WriteLine("Aire, EV, lluvia, noche, cueva, LUT y guardas de sombra OK | EV despejado {0:F4}",noon);
 }
 public static void Run(string profile){
    DebugWindow();
    var flags31=BindingFlags.Static|BindingFlags.NonPublic;
    var quiet=(Func<bool,float,float,float,float,bool>)Delegate.CreateDelegate(typeof(Func<bool,float,float,float,float,bool>),typeof(Luz).GetMethod("Quiet",flags31));
    var inside=(Func<float,float,float,float,bool>)Delegate.CreateDelegate(typeof(Func<float,float,float,float,bool>),typeof(Luz).GetMethod("InView",flags31));
    var middle=(Func<float,float,float,float>)Delegate.CreateDelegate(typeof(Func<float,float,float,float>),typeof(Luz).GetMethod("Middle",flags31));
    Req(quiet(true,.033f,.01f,1,0)&&!quiet(false,.033f,.01f,1,0)&&quiet(false,.032f,0,-1,0),"Umbrales sol y agua");
    Req(!quiet(true,.01f,0,1,0)&&!quiet(true,.05f,0,.99f,0)&&!quiet(false,.033f,0,1,.04f),"Movimiento y zoom");
    Req(inside(1.04f,.5f,30,100)&&!inside(1.6f,.5f,30,100)&&!inside(.5f,.5f,-1,100),"Visibilidad");
    for(int i=0;i<375;i++)for(int k=i;k<=375;k++){
        float x=middle(k,i,.32f);Req(x>=i&&x<=k&&(k-i>12||x==k),"Rangos LOD");
    }
    Console.WriteLine("Mundo OK | 70875 intervalos y pruebas de camara");
    SkyBench(profile);
    if(profile=="Base")return;
    var p=typeof(Luz).GetField("p",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
    string loaded=(string)p.GetType().GetField("profile",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(p);
    Req(loaded==profile,"Perfil "+loaded+" esperado "+profile);
    var motor=p.GetType().GetField("motor",BindingFlags.Instance|BindingFlags.NonPublic);
    bool bp=typeof(TheForestAtmosphere).Assembly.GetType("LocalMods.JCBPShaderIds")!=null;
    int initial=(int)motor.GetValue(p);
    Req((int)p.GetType().GetField("world",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(p)==(bp?1:0),"Mundo INI");
    Req(initial==(bp?2:0),"Motor INI");
    for(int i=0;i<=3;i++){
        motor.SetValue(p,i);
        build(1,0,0,0);
        Req((Luz.SunShadow(1)<1)==(profile!="Vanilla"&&i>0)&&Luz.SunShadow(1)>=.91f&&Luz.SunShadow(0)==0,"Sombra solar");
        build(1,1,0,0);Req(Luz.SunShadow(1)==1,"Sombra interior");
        build(-1,0,0,0);Req(Luz.SunShadow(1)==1,"Sombra noche");
        Req(Luz.ShadowRange(230)==new int[]{230,110,76,52}[i]&&Luz.ShadowRange(30)==30,"Rango sombras");
        Req(Luz.GrassRange(180)==new int[]{180,128,96,68}[i]&&Luz.GrassRange(30)==30,"Hierba");
        Req(Luz.GrassAmount(.2f)==.2f&&Luz.GrassAmount(.45f)==(i==3?.33f:.45f),"Densidad");
        Req(Luz.ShadowMaps(4)==new int[]{4,2,2,0}[i]&&Luz.ShadowMaps(0)==0&&Luz.SunMaps(1)==1,"Cascadas");
        Req(Luz.ShadowRig(0)==new int[]{0,1,1,2}[i]&&Luz.ShadowRig(5)==5&&Luz.ShadowPixels(0)==0,"Luces");
        Req(Luz.Relief(2)==2&&Luz.Relief(0)==(i==0?0:1)&&Luz.Distant(0)==(i==0?0:1),"Relieve y lejanas");
        Req(Luz.Waves(0)==new int[]{0,1,1,2}[i]&&Luz.Waves(2)==2&&Luz.AmbientPass(2)==(i>=2?3:2)&&Luz.AmbientPass(3)==3,"Agua y AO");
    }
    motor.SetValue(p,initial);
    Console.WriteLine("Motor OK | JCBP "+bp+" | nivel "+initial+" | cuatro perfiles");
    bool off=profile=="Vanilla";
    RenderTests(off,p);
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
