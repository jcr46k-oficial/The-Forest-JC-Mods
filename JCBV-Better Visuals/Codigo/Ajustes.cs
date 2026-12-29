using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;

namespace JCBV {
 internal sealed class Ajustes {
    internal float mix, sky, light, sun, temp, ev, tone, color, fog, air, clouds, leaves, reflections, night;
    internal float fill, direct, contrast, saturation, mist, transmission, reflect, moon, bias;
    internal string profile, home;
    internal bool experimental, log;
    internal UnityEngine.KeyCode debugKey=UnityEngine.KeyCode.F8;
    static float Read(Dictionary<string,string> d,string key,float start,float low,float high) {
        string v; float f;
        if(!d.TryGetValue(key,out v)||!float.TryParse(v,NumberStyles.Float,CultureInfo.InvariantCulture,out f)
              ||float.IsNaN(f)||float.IsInfinity(f)) return start;
        return Math.Max(low,Math.Min(high,f));
    }
    internal static Ajustes Load() {
        var p=new Ajustes();
        try {
            string path=Path.GetDirectoryName(typeof(Ajustes).Assembly.Location);
            p.home=Path.GetFullPath(Path.Combine(path,@"..\..\JCBV-Better Visuals"));
            string file=Path.Combine(p.home,"JCBV.ini");
            var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(string line in File.ReadAllLines(file)) {
                int at=line.IndexOf('=');
                if(at<=0||line.TrimStart().StartsWith("#"))continue;
                d[line.Substring(0,at).Trim()]=line.Substring(at+1).Trim();
            }
            string key;
            if(d.TryGetValue("TeclaDebug",out key)) {
                switch(key.ToUpperInvariant()){
                    case "0":p.debugKey=UnityEngine.KeyCode.None;break;
                    case "F5":p.debugKey=UnityEngine.KeyCode.F5;break;
                    case "F7":p.debugKey=UnityEngine.KeyCode.F7;break;
                }
            }
            string name;
            if(!d.TryGetValue("Perfil",out name))name="Vanilla";
            switch(name.Replace(" ","").ToLowerInvariant()) {
               case "naturallite":p.profile="NaturalLite";p.mix=.72f;break;
               case "naturalenhanced":p.profile="NaturalEnhanced";p.mix=1;break;
               case "experimental":p.profile="Experimental";p.mix=1;p.experimental=true;break;
               default:p.profile="Vanilla";break;
            }
            p.mix*=Read(d,"Mezcla",1,0,1);
            p.sky=Read(d,"Cielo",1,0,1);
            p.light=Read(d,"Ambiente",1,0,1);
            p.sun=Read(d,"Sol",1,0,1);
            p.temp=Read(d,"Temperatura",1,0,1);
            p.ev=Read(d,"Exposicion",1,0,1);
            p.tone=Read(d,"Tonemapping",1,0,1);
            p.color=Read(d,"Color",1,0,1);
            p.fog=Read(d,"Niebla",1,0,1);
            p.air=Read(d,"ColorAire",1,0,1);
            p.clouds=Read(d,"Nubes",1,0,1);
            p.leaves=Read(d,"Vegetacion",1,0,1);
            p.reflections=Read(d,"Reflejos",1,0,1);
            p.night=Read(d,"Noche",1,0,1);
            p.fill=Read(d,"IntensidadAmbiente",1,.90f,1.08f);
            p.direct=Read(d,"IntensidadSolar",1,.90f,1.06f);
            p.contrast=Read(d,"Contraste",1,.96f,1.04f);
            p.saturation=Read(d,"Saturacion",1,.91f,1.07f);
            p.mist=Read(d,"IntensidadNiebla",1,.94f,1.10f);
            p.transmission=Read(d,"Transmision",1,.85f,1.15f);
            p.reflect=Read(d,"IntensidadReflejos",1,.80f,1.08f);
            p.moon=Read(d,"IntensidadNocturna",1,.9f,1);
            p.bias=Read(d,"AjusteEV",0,-.18f,.12f);
            p.log=Read(d,"Diagnostico",0,0,1)==1;
        } catch(Exception) {p.mix=0;p.profile="Vanilla";p.log=false;}
        return p;
    }
 }
}
