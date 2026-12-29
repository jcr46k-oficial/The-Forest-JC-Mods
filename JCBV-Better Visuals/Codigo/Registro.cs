using System;
using System.IO;
using System.Globalization;
using UnityEngine;
namespace JCBV {
 // Optional one-shot sampler. No per-frame formatting or disk access.
 internal static class Registro {
    struct Row { public float ms,height,cave,cloud,wet,ev; }
    static Row[] data;
    static int count=-600;
    static string info="LUT Post_High no observada";
    static bool done;
    internal static void Grade(string name,bool hdr,bool linear,int mapper) {
        if(!done)info=name+" HDR="+hdr+" Linear="+linear+" Mapper="+mapper;
    }
    internal static void Sample(Ajustes p,float height,float cave,float cloud,float wet,float ev) {
        if(done)return;
        try {
            if(count<0){count++;return;}
            if(data==null)data=new Row[3600];
            data[count++]=new Row{ms=Time.unscaledDeltaTime*1000f,height=height,cave=cave,cloud=cloud,wet=wet,ev=ev};
            if(count<data.Length)return;
            done=true;
            var cam=TheForest.Utils.LocalPlayer.MainCam;
            string file=Path.Combine(p.home,"Muestra-"+p.profile+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".csv");
            using(var w=new StreamWriter(file,false)) {
                w.WriteLine("# "+p.profile+" | "+Application.unityVersion+" | "+SystemInfo.graphicsDeviceName+
                  " | "+cam.actualRenderingPath+" | "+QualitySettings.activeColorSpace+" | HDR cam="+cam.allowHDR+
                  " | "+Screen.width+"x"+Screen.height+" | "+info);
                w.WriteLine("ms,altura,cueva,cobertura,lluvia,ev");
                foreach(Row x in data)
                    w.WriteLine(String.Format(CultureInfo.InvariantCulture,"{0:F4},{1:F4},{2:F4},{3:F4},{4:F4},{5:F4}",x.ms,x.height,x.cave,x.cloud,x.wet,x.ev));
            }
            data=null;
        } catch(Exception){done=true;data=null;}
    }
 }
}
