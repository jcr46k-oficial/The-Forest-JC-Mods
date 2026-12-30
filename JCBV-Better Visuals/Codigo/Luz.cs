using System;
using UnityEngine;
using UnityEngine.PostProcessing;
using TheForest.Utils;
using Model=UnityEngine.PostProcessing.ColorGradingModel;
namespace JCBV {
 // Intercept only value copies before their normal renderer consumers.
 public static partial class Luz {
    internal static readonly Ajustes p=Ajustes.Load();
    static float rain, amount, day, high, low, cover, night, open, deltaEV;
    static int stamp=-1;
    static float gentle,clean;
    static bool exterior;
    // Limits are applied to render consumers. Never overwrite the saved settings.
    static int memoryMB;
    public static int PhysicalMemory(){
        if(memoryMB<=0)memoryMB=SystemInfo.systemMemorySize;
        return memoryMB;
    }
    public static float ShadowRange(float v){
        if(p.motor==0)return v;
        float limit=p.motor==1?110f:p.motor==2?76f:52f;
        if(p.shadowLimit>=24f)limit=Math.Min(limit,p.shadowLimit);
        return Math.Min(v,limit);
    }
    // Keep native height fading. Gently soften hard edges, especially under clouds.
    public static float SunShadow(float v){
        if(p.motor==0||day<=0||v<=0)return v;
        return v*(1-day*(1-p.shadowPower))*(1-day*p.fillShadow*p.sun*(.085f+.065f*cover+.025f*rain));
    }
    public static int ShadowMaps(int n){
        if(p.ram!=0&&!startedRam)StartRam(true);
        if(p.motor==0||n<=0)return n;
        return p.motor==3?0:Math.Min(n,2);
    }
    public static int SunMaps(int n){return n<1?n:Math.Max(1,ShadowMaps(n));}
    public static int ShadowRig(int i){return p.motor==0?i:Math.Max(i,p.motor==3?2:1);}
    public static int ShadowPixels(int i){return p.motor==0?i:Math.Min(i,p.motor==3?0:1);}
    public static int Distant(int i){return p.motor>0&&i==0?1:i;}
    public static int AmbientPass(int i){return p.motor>=2?3:i;}
    public static int Waves(int i){return p.motor==0?i:Math.Max(i,p.motor==3?2:1);}
    public static int Relief(int i){return p.motor>0&&i==0?1:i;}
    public static float GrassRange(float v){
        if(p.motor==0)return v;
        return Math.Min(v,p.motor==1?128f:p.motor==2?96f:68f);
    }
    public static float GrassAmount(float v){return p.motor==3?Math.Min(.33f,v):v;}
    static float Sat(float x){return x>0?(x>=1?1:x):0;}
    static float Smooth(float a,float b,float v) {
        float t=Sat((v-a)/(b-a));return t*t*(3-2*t);
    }
    static Color Tint(Color c,float w,float r,float g,float b) {
        if(w<=0)return c;
        c.r*=1+w*(r-1); c.g*=1+w*(g-1); c.b*=1+w*(b-1);
        return c;
    }
    static Color Grey(Color c,float w) {
        if(w<=0)return c;
        float y=.2126f*c.r+.7152f*c.g+.0722f*c.b;
        c.r+=w*(y-c.r);c.g+=w*(y-c.g);c.b+=w*(y-c.b);
        return c;
    }
    internal static void Build(float height,float cave,float skyCover,float wet) {
        float outside=1-Smooth(.015f,.90f,cave);
        amount=p.mix*outside;
        high=Smooth(.10f,.79f,height);
        float daylight=Smooth(-.07f,.18f,height);
        day=daylight*amount;
        night=(1-daylight)*amount*p.night;
        cover=Sat(skyCover);
        open=1-cover;
        low=(1-high)*open;
        rain=Sat(wet);
        gentle=p.soft*outside*daylight;
        clean=p.clear?p.strength*outside*p.fog*Smooth(-.07f,.10f,height):0;
        // Use the same continuous weather and elevation for all render paths.
        deltaEV=day*p.ev*(p.bias-.018f-.112f*high*(1-.64f*cover)-.012f*rain)
             -gentle*p.ev*(.115f+.20f*high)*(1-.42f*cover);
    }
    static void ResetLight(){worldView=deepCave=false;shadows.last=water.last=-1;stamp=farFrame=-1;exterior=false;gentle=clean=rain=amount=day=night=deltaEV=0;}
    public static void Clear(){ReleaseWorld();Proyeccion.Stop();DebugPanel.Close();ResetLight();farHits=kept=0;}
    public static void Frame(float height,float cave) {
        int f=Time.frameCount;
        if(stamp==f)return;
        DebugPanel.Poll();
        if(!LocalPlayer.MainCam||!LocalPlayer.Transform||LocalPlayer.IsInEndgame){ResetLight();return;}
        if(p.ram!=0){
            if(!stopRead)stopRead=true;
            if(!startedRam)StartRam(false);
            else if(f>=nextRamCheck)CheckBuffer();
        }
        if(p.mix==0&&!p.log)return;
        var w=TheForest.Utils.Scene.WeatherSystem;
        float cloud=0; bool wet=false;
        if(w){cloud=w.CloudCovergage;wet=w.Raining;}
        float target=wet?1:0;
        float damp=stamp<0?1:Sat(Time.deltaTime*.40f);
        bool submerged=TheForest.Graphics.WaterEngine.IsUnderWater;
        exterior=!submerged&&!LocalPlayer.IsInClosedArea;
        Build(height,exterior?cave:1,cloud,rain+(target-rain)*damp);
        if(!exterior){clean=gentle=deltaEV=0;}
        stamp=f;
        Observe(cave);
        Proyeccion.Poll();
        if(p.log) Registro.Sample(p,height,cave,cover,rain,deltaEV);
    }
    public static Color Sun(Color c) {
        float w=day*p.sun*p.temp;
        if(w==0)return c;
        // Near-neutral at noon, less blue light near the horizon. Keep the native dusk curve.
        c=Grey(c,w*(.055f*high+.25f*cover));
        c=Tint(c,w*p.warmth*open,1.062f,1.006f,.902f);
        return Tint(c,w,1+.031f*low+.010f*high,1-.008f*low,1-.096f*low-.024f*high*open);
    }
    public static float Direct(float v) {
        float w=day*p.sun;
        return w==0?v:v*(1+w*(p.direct*(1-.036f*high-.016f*cover)-1))*(1-gentle*p.sun*(.046f+.052f*high));
    }
    public static float Moon(float v){return night==0?v:v*(1+night*(p.moon-1));}
    public static Color Zenith(Color c) {
        float w=day*p.light;
        // In the probe these RGB values already include the current ambient intensity.
        c=Tint(c,w,p.fill*(1.043f+.048f*cover),p.fill*1.116f,p.fill*(1.226f-.086f*cover-.042f*low));
        if(p.motor!=0)c=Tint(c,w*p.fillShadow,1.018f+.015f*low,1.006f,.968f+.018f*cover);
        return Tint(c,night*p.light,p.moon,p.moon,p.moon*.976f);
    }
    public static Color Horizon(Color c) {
        float w=day*p.light;
        c=Tint(c,w,p.fill*(.984f+.026f*low),p.fill*(1.022f+.022f*cover),p.fill*(1.093f+.016f*cover-.045f*low));
        c=Tint(c,day*p.light*p.fillShadow,1.067f,1.055f,1.044f);
        return Tint(c,night*p.light,p.moon,p.moon,p.moon*.983f);
    }
    public static Color Earth(Color c) {
        float f=p.fill*(.784f+.082f*cover+.164f*p.fillShadow*(1-.50f*cover));
        if(p.motor!=0)f*=1+day*p.fillShadow*(.029f+.022f*low);
        c=Tint(c,day*p.light,1.026f*f,f,.964f*f);
        return Tint(c,night*p.light,p.moon,p.moon,p.moon);
    }
    public static Color Fog(Color c) {
        float w=day*p.fog*p.air;
        if(w==0)return c;
        c=Grey(c,w*(.12f+.24f*cover+.10f*rain));
        c=Tint(c,w,1+.056f*low,1+.004f*high,1+.041f*high*open-.054f*low);
        // Reduce direct fog colour without changing survival visibility or alpha.
        float brightness=1-w*(1-p.fogLight)*(1-.65f*rain);
        c=Tint(c,1,brightness,brightness,brightness);
        return Tint(c,clean*p.air,.734f,.716f,.712f);
    }
    // Only the positive distance copied to the atmosphere shader is scaled.
    // Preserve zero/special states, the weather simulation and camera culling.
    public static float AirDistance(float v) {
        if(clean<=0||!(v>0&&v<=4000))return v;
        return v*(1+5*clean*(1-.85f*rain));
    }
    public static float Haze(float v) {
        float w=day*p.fog;
        float native=w==0?v:v*(1+w*(p.mist*(.96f+.045f*cover+.046f*rain)-1));
        // Clear dry daylight. Keep a soft, damped contribution from the rain transition.
        return clean<=0?native:native*(1-clean*(1-.34f*rain));
    }
    public static Vector3 Rayleigh(Vector3 v) {
        float w=day*p.sky;
        if(w==0)return v;
        // Blend the supplied coefficients towards a normalized visible-light ratio.
        // Preserve their green reference, then reduce chroma under cloud cover.
        float desat=.09f+.29f*cover+.10f*rain;
        float refG=v.y;
        float r=v.x+.32f*(.53f*refG-v.x);
        float b=v.z+.32f*(2.02f*refG-v.z);
        v.x+=w*(r+(refG-r)*desat-v.x);
        v.z+=w*(b+(refG-b)*desat-v.z);
        return v;
    }
    public static float Mie(float v) {
        float w=day*p.sky;
        return w==0?v:v*(1+w*(-.105f*open*high+.13f*cover+.085f*rain+.035f*low))*(1-.44f*clean*p.sky)*(1-w*p.fog*(1-p.fogLight)*.65f*open);
    }
    public static Vector3 Sky(Vector3 v) {
        if(day*p.sky>0)v.y*=1-day*p.sky*(.053f*high+.042f*cover);
        if(gentle*p.sky>0)v.y*=1-gentle*p.sky*(.053f+.076f*high);
        if(night*p.sky>0)v.z*=1+night*p.sky*(p.moon-1);
        return v;
    }
    public static Color NightSky(Color c) {
        return Tint(c,night*p.sky,1,.987f,.933f);
    }
    public static Color Clouds(Color c) {
        float w=day*p.clouds;
        c=Grey(c,w*(.10f+.19f*cover));
        return Tint(c,w,1+.05f*low-.05f*rain,1-.033f*rain,1+.045f*high-.038f*low-.024f*rain);
    }
    public static Vector3 Reflection(Vector3 c) {
        float w=day*p.reflections;
        if(w==0)return c;
        float f=1+w*(p.reflect*(.966f-.034f*high+.022f*rain)-1);
        c.x*=f;c.y*=f;c.z*=f;
        return c;
    }
    // AFS initializes these global inputs once, before weather data is available.
    public static Color Leaf(Color c) {
        float t=p.transmission*(1+.055f*p.fillShadow);
        return Tint(c,p.mix*p.leaves,1.086f*t,1.031f*t,.956f*t);
    }
    public static Color Specular(Color c) {
        return Tint(c,p.mix*p.leaves,.878f,.88f,.908f);
    }

    internal static void Apply(ref Model.Settings s,bool linearHDR) {
        float w=p.mix*p.color;
        if(w>0) {
            // Row sums stay constant, so neutral surfaces stay neutral.
            var a=s.channelMixer.green;
            float amount=(p.experimental?.056f:.024f)*w;
            a.x+=amount*.62f; a.y-=amount; a.z+=amount*.38f;
            s.channelMixer.green=a;
            s.basic.saturation*=1+w*(.981f*p.saturation-1);
            s.basic.contrast*=1+w*((1.014f-.014f*p.soft)*p.contrast-1);
        }
        if(!linearHDR||p.tone==0||s.tonemapping.tonemapper!=Model.Tonemapper.Neutral)return;
        float m=p.mix*p.tone;
        s.tonemapping.neutralWhiteIn*=1+.046f*m;
        s.tonemapping.neutralWhiteLevel*=1+.058f*m;
        if(p.experimental)s.tonemapping.neutralWhiteClip*=1+.036f*m;
    }
    public static void Grade(ref Model.Settings s,ColorGradingComponent component) {
        if(p.mix==0&&!p.log)return;
        var ctx=component.context;
        if(ctx==null||!ctx.profile||!ctx.camera)return;
        string name=ctx.profile.name;
        if(name!="Post_High"&&name!="Post_High(Clone)"&&name!="Post_High (Clone)")return;
        bool linear=QualitySettings.activeColorSpace==ColorSpace.Linear;
        bool hdr=ctx.isHdr;
        if(p.log)Registro.Grade(name,hdr,linear,(int)s.tonemapping.tonemapper);
        if(p.mix>0)Apply(ref s,hdr&&linear);
    }
    public static float Exposure(float value,ColorGradingComponent component) {
        if(deltaEV==0||component.context==null||
           !object.ReferenceEquals(component.context.camera,LocalPlayer.MainCam))return value;
        return value+deltaEV;
    }
 }
}

namespace JCBV {
 using System.IO;
 using System.Runtime.InteropServices;
 using System.Threading;
 public static partial class Luz {
    [StructLayout(LayoutKind.Sequential)]
    struct RamInfo {
        public uint size,load;
        public ulong total,available,page,freePage,space,freeSpace,extended;
    }
    [DllImport("kernel32.dll")]
    static extern bool GlobalMemoryStatusEx(ref RamInfo info);
    static bool HasRoom(){
        RamInfo m=new RamInfo();
        m.size=(uint)Marshal.SizeOf(typeof(RamInfo));
        return GlobalMemoryStatusEx(ref m)&&m.total>=8UL<<30&&m.available>=3UL<<30;
    }
    static bool startedRam;
    static volatile bool stopRead;
    static volatile int readMiB;
    static int bufferMB,nextRamCheck;
    internal static string MemoryStatus(){
        return bufferMB>0?" · Buf "+bufferMB+" / Pre "+readMiB:"";
    }
    static void CheckBuffer(){
        nextRamCheck=Time.frameCount+600;
        try{
            if(QualitySettings.asyncUploadBufferSize<64&&HasRoom())
                QualitySettings.asyncUploadBufferSize=64;
            bufferMB=QualitySettings.asyncUploadBufferSize;
        }catch(Exception){nextRamCheck=int.MaxValue;}
    }
    static void StartRam(bool menu){
        startedRam=true;
        CheckBuffer();
        try{
            if(!menu||stopRead||!HasRoom())return;
            string data=Application.dataPath;
            Thread worker=new Thread(new ThreadStart(delegate(){WarmWorld(data);}));
            worker.IsBackground=true;
            worker.Priority=System.Threading.ThreadPriority.BelowNormal;
            worker.Start();
        }catch(Exception){}
    }
    // Prime only the OS file cache. No Unity API or retained asset copies on this thread.
    static void WarmWorld(string data){
        try{
            byte[] block=new byte[128*1024];
            int total=0,check=0;
            const int limit=384<<20;
            foreach(string file in new string[]{"level2","sharedassets2.assets","sharedassets2.assets.resS"}){
                if(stopRead||total>=limit)return;
                string path=Path.Combine(data,file);
                if(!File.Exists(path))continue;
                using(FileStream input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,4096,FileOptions.None)){
                    while(!stopRead&&total<limit){
                        if(total>=check){
                            if(!HasRoom())return;
                            check=total+(2<<20);
                            Thread.Sleep(10);
                            if(stopRead)return;
                        }
                        int count=input.Read(block,0,Math.Min(block.Length,limit-total));
                        if(count==0)break;
                        total+=count;
                        readMiB=total>>20;
                    }
                }
            }
        }catch(Exception){}
    }
 }
}
