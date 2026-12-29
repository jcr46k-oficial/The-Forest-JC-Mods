using System;
using UnityEngine;
using UnityEngine.PostProcessing;
using TheForest.Utils;
using Model=UnityEngine.PostProcessing.ColorGradingModel;
namespace JCBV {
 // Intercept only value copies before their normal renderer consumers.
 public static class Luz {
    internal static readonly Ajustes p=Ajustes.Load();
    static float rain, amount, day, high, low, cover, night, open, deltaEV;
    static int stamp=-1;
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
        // Use the same continuous weather and elevation for all render paths.
        deltaEV=day*p.ev*(p.bias-.018f-.112f*high*(1-.64f*cover)-.012f*rain);
    }
    static void ResetLight(){stamp=-1;rain=amount=day=night=deltaEV=0;}
    public static void Clear(){DebugPanel.Close();ResetLight();}
    public static void Frame(float height,float cave) {
        DebugPanel.Poll();
        if(p.mix==0&&!p.log)return;
        int f=Time.frameCount;
        if(stamp==f)return;
        if(!LocalPlayer.MainCam||!LocalPlayer.Transform||LocalPlayer.IsInEndgame){ResetLight();return;}
        var w=TheForest.Utils.Scene.WeatherSystem;
        float cloud=0; bool wet=false;
        if(w){cloud=w.CloudCovergage;wet=w.Raining;}
        float target=wet?1:0;
        float damp=stamp<0?1:Sat(Time.deltaTime*.40f);
        Build(height,cave,cloud,rain+(target-rain)*damp);
        stamp=f;
        if(p.log) Registro.Sample(p,height,cave,cover,rain,deltaEV);
    }
    public static Color Sun(Color c) {
        float w=day*p.sun*p.temp;
        if(w==0)return c;
        // Near-neutral at noon, less blue light near the horizon. Keep the native dusk curve.
        c=Grey(c,w*(.055f*high+.25f*cover));
        return Tint(c,w,1+.031f*low+.010f*high,1-.008f*low,1-.096f*low-.024f*high*open);
    }
    public static float Direct(float v) {
        float w=day*p.sun;
        return w==0?v:v*(1+w*(p.direct*(1-.036f*high-.016f*cover)-1));
    }
    public static float Moon(float v){return night==0?v:v*(1+night*(p.moon-1));}
    public static Color Zenith(Color c) {
        float w=day*p.light;
        // In the probe these RGB values already include the current ambient intensity.
        c=Tint(c,w,p.fill*(1.043f+.048f*cover),p.fill*1.116f,p.fill*(1.226f-.086f*cover-.042f*low));
        return Tint(c,night*p.light,p.moon,p.moon,p.moon*.976f);
    }
    public static Color Horizon(Color c) {
        float w=day*p.light;
        c=Tint(c,w,p.fill*(.984f+.026f*low),p.fill*(1.022f+.022f*cover),p.fill*(1.093f+.016f*cover-.045f*low));
        return Tint(c,night*p.light,p.moon,p.moon,p.moon*.983f);
    }
    public static Color Earth(Color c) {
        float f=p.fill*(.784f+.082f*cover);
        c=Tint(c,day*p.light,1.026f*f,f,.964f*f);
        return Tint(c,night*p.light,p.moon,p.moon,p.moon);
    }
    public static Color Fog(Color c) {
        float w=day*p.fog*p.air;
        if(w==0)return c;
        c=Grey(c,w*(.12f+.24f*cover+.10f*rain));
        return Tint(c,w,1+.056f*low,1+.004f*high,1+.041f*high*open-.054f*low);
    }
    public static float Haze(float v) {
        float w=day*p.fog;
        return w==0?v:v*(1+w*(p.mist*(.96f+.045f*cover+.046f*rain)-1));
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
        return w==0?v:v*(1+w*(-.105f*open*high+.13f*cover+.085f*rain+.035f*low));
    }
    public static Vector3 Sky(Vector3 v) {
        if(day*p.sky>0)v.y*=1-day*p.sky*(.053f*high+.042f*cover);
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
        float t=p.transmission;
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
            s.basic.contrast*=1+w*(1.014f*p.contrast-1);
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
