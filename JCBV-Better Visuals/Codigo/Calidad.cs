using System;
using UnityEngine;
using UnityEngine.PostProcessing;
using LP=TheForest.Utils.LocalPlayer;
namespace JCBV {
 public static partial class Luz {
    static bool Tune(TaaComponent c){return p.taa&&p.mix>0&&MainView(c);}
    public static float Sharp(float v,TaaComponent c){return Tune(c)?Math.Max(v,Proyeccion.Active?.40f:.58f):v;}
    public static float Jitter(float v,TaaComponent c){return Tune(c)?.80f:v;}
    public static float Stable(float v,TaaComponent c){return Tune(c)?.93f:v;}
    public static float Moving(float v,TaaComponent c){return Tune(c)?.72f:v;}
    static bool ScreenAO(Camera c){
        return p.ao&&p.mix>0&&!object.ReferenceEquals(c,null)&&object.ReferenceEquals(c,LP.MainCam);
    }
    public static float Occlusion(float v,Camera c){
        return ScreenAO(c)?v*(1-.38f*gentle):v;
    }
    public static bool HalfAO(bool v,Camera c){return v||ScreenAO(c);}
    public static int AOPasses(int v,Camera c){return v>1&&ScreenAO(c)?1:v;}
 }
 internal sealed class Adaptive {
    internal int level;
    int samples,slow,fast,tests;
    float sum,worst,wait=2,baseline,trial,hold;
    internal bool limited {get{return hold>0;}}
    internal Adaptive(int mode){level=mode==4?1:mode;}
    internal void Reset(){
        samples=slow=fast=tests=0;sum=worst=baseline=trial=hold=0;wait=2;
    }
    // An interrupted trial cannot count as a successful reduction.
    internal void Suspend(){
        float remaining=hold;
        if(baseline>0&&level>1)level--;
        Reset();hold=remaining;
    }
    internal bool Add(float dt){
        if(!(dt>0&&dt<.12f))return false;
        if(hold>0)hold-=dt;
        if(wait>0){wait-=dt;return false;}
        sum+=dt;worst=Math.Max(worst,dt);samples++;
        if(sum<1.2f||samples<12)return false;
        // Ignore one isolated stall per window. Reject a lower resolution if it did not help.
        float mean=(sum-worst)/(samples-1);
        sum=worst=0;samples=0;
        if(baseline>0){
            trial+=mean;
            if(++tests<2)return false;
            bool undo=trial*.5f>=baseline*.97f;
            baseline=trial=0;tests=0;
            if(undo){level--;Reset();hold=30;return true;}
            wait=1;return false;
        }
        slow=mean>.0189f&&hold<=0?slow+1:0;
        fast=mean<.0174f?fast+1:0;
        if(slow>=2&&level<3){
            level++;Reset();baseline=mean;wait=1.5f;return true;
        }
        if(fast>=6&&level>1){
            level--;Reset();wait=5;return true;
        }
        return false;
    }
    internal static int Percent(int level){return level==1?85:level==2?80:level==3?70:100;}
 }
}
