// JCBP 2.4. Mono 2.0, sin bibliotecas externas ni referencias persistentes a escenas.
using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public sealed class JCFreeSlots {
    readonly Queue<int> slots=new Queue<int>();
    public void Clear(){slots.Clear();}
    public void Add(int id){slots.Enqueue(id);}
    public int First(int index){
        if(index!=0)throw new ArgumentOutOfRangeException("index");
        return slots.Peek();
    }
    public void RemoveFirst(int index){
        if(index!=0)throw new ArgumentOutOfRangeException("index");
        slots.Dequeue();
    }
}
public static partial class JCPlay {
    // Dos bucles usan exactamente los sufijos 1..20 en cada lote.
    static class LightKeys {
        internal static readonly string[] Names={"_LightColor","_LightPosition","_LightType",
            "_LightFakeReflection","_LightSpotDirection","_LightProjectTexture"};
        internal static readonly int[] Ids=new int[120];
        internal static readonly bool[] Ready=new bool[120];
    }
    public static int LightKey(int group,int index){
        int i=group*20+index-1;
        if(!LightKeys.Ready[i]){
            LightKeys.Ids[i]=Shader.PropertyToID(LightKeys.Names[group]+index.ToString());
            LightKeys.Ready[i]=true;
        }
        return LightKeys.Ids[i];
    }
    public static bool SkipShadow(bool requested){
        if(requested)return false;
        var sun=Sunshine.Instance;
        if(System.Object.ReferenceEquals(sun,null))return false;
        int mode=(int)sun.UpdateInterval;
        if(mode!=1 && mode!=3)return false;
        if(!Application.isPlaying)return false;
        return CanSkip(mode,Time.frameCount,sun.UpdateIntervalFrames);
    }
    public static bool CanSkip(int mode,int frame,int interval){
        return mode==3 || (mode==1 && interval>1 && frame>3 && frame%interval!=0);
    }
    static bool profile,experimental;
    static float[] sample;
    static int count,previous=-1,gcBaseline;
    static long managedStart;
    static void LoadPerfConfig(){
        try{
            string path=Path.Combine(Home,"JCBP.ini");
            if(!File.Exists(path))return;
            foreach(string raw in File.ReadAllLines(path)){
                string line=raw.Trim();
                if(line=="Diagnostics=1")profile=true;
                if(line=="WaterReuse=1")experimental=true;
            }
        }catch(Exception){profile=experimental=false;}
    }
    public static bool ReuseWater(){return experimental;}
    public static string Summary(float[] values){
        Array.Sort(values);
        int n=values.Length;
        double total=0,worst1=0,worst01=0;
        int a=(n+99)/100,b=(n+999)/1000;
        for(int i=0;i<n;i++){
            total+=values[i];
            if(i>=n-a)worst1+=values[i];
            if(i>=n-b)worst01+=values[i];
        }
        return String.Format(CultureInfo.InvariantCulture,
            "{0},{1:F3},{2:F3},{3:F3},{4:F3},{5:F3},{6:F3},{7:F3},{8:F3}",
            n,1000*n/total,total/n,values[(n*50-1)/100],values[(n*95-1)/100],
            values[(n*99-1)/100],values[n-1],1000*a/worst1,1000*b/worst01);
    }
    static void Measure(){
        try{
            int frame=Time.frameCount;
            if(previous==frame)return;
            bool gap=previous!=frame-1;
            previous=frame;
            if(!live || !LPWorld() || Time.timeScale==0 || !Application.isFocused || gap){
                count=0;return;
            }
            if(sample==null)sample=new float[4096];
            if(count==0){gcBaseline=GC.CollectionCount(0);managedStart=GC.GetTotalMemory(false);}
            float dt=Time.unscaledDeltaTime*1000f;
            if(!(dt>0) || Single.IsInfinity(dt))return;
            sample[count++]=dt;
            if(count<sample.Length)return;
            profile=false;
            int gc=GC.CollectionCount(0)-gcBaseline;
            long mem=GC.GetTotalMemory(false);
            string report=Summary(sample);
            sample=null;
            string file=Path.Combine(Home,"JCBP-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss",CultureInfo.InvariantCulture)+".csv");
            File.WriteAllLines(file,new string[]{
                "frames,fps,mean_ms,p50_ms,p95_ms,p99_ms,max_ms,low1_fps,low01_fps,gc0,managed_start,managed_end,width,height,quality,water_reuse,code",
                report+","+gc+","+managedStart+","+mem+","+Screen.width+","+Screen.height+","+QualitySettings.GetQualityLevel()+","+experimental+","+BuildLabel(),
                "# "+SystemInfo.processorType+" | "+SystemInfo.processorCount+" CPUs | RAM MB "+SystemInfo.systemMemorySize,
                "# "+SystemInfo.graphicsDeviceName+" | "+SystemInfo.graphicsDeviceVersion+" | shader "+SystemInfo.graphicsShaderLevel+" | instancing "+SystemInfo.supportsInstancing+" | reported MB "+SystemInfo.graphicsMemorySize
            });
        }catch(Exception e){profile=false;sample=null;Debug.LogWarning("JCBP diagnostics "+e.GetType().Name);}
    }
    static bool LPWorld(){return TheForest.Utils.LocalPlayer.IsInWorld;}
    static string BuildLabel(){return typeof(AdvancedTerrainGrass.GrassManager).GetField("ListOfFreePoolItems",
        System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).FieldType.Name=="JCFreeSlots"?"2.4":"off";}
}
