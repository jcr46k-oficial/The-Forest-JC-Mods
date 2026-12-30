using System;
using System.Globalization;
using UnityEngine;
using LP=TheForest.Utils.LocalPlayer;
using Keys=UnityEngine.Input;
using Stats=UnityEngine.Profiling.Profiler;
namespace JCBV {
    // No permanent object, no keyboard focus, no controls, no camera or Canvas.
    public sealed class DebugPanel : MonoBehaviour {
        static DebugPanel live;
        static int switched=-1;
        static bool failed;
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        static readonly Color Ink=new Color(.059f,.106f,.09f,.95f);
        static readonly Color Muted=new Color(.645f,.733f,.68f,1);
        static readonly Color Text=new Color(.956f,.945f,.875f,1);
        static readonly Color Mint=new Color(.72f,.862f,.605f,1);
        static readonly Color Rule=new Color(1,1,1,.15f);
        static readonly Color Warn=new Color(1,.743f,.357f,1);
        static readonly Color Hot=new Color(1,.43f,.37f,1);
        static readonly string[] labels={"Cámara (px)","Renderizado","Memoria Unity","GPU","Mods","Entorno","Posición XYZ","Cámara","Luz exterior","Reutilizadas","Escalado","P95 / cámara","Sol / agua","Hierba / fuego","Terreno / GC"};
        readonly string[] values=new string[labels.Length];
        readonly FrameWindow window=new FrameWindow();
        readonly Color32[] pixels=new Color32[FrameWindow.Bars*24];
        Texture2D history;
        GUIStyle body,small,bold,large;
        string hint,title,device,mods;
        string fps="--",ms="--",low="--";
        bool compact;
        int lifetime,collections,passes,renderFrame=-1;
        long begin,ticks;
        void BeginView(Camera cam){
            if(compact||!object.ReferenceEquals(cam,LP.MainCam))return;
            renderFrame=Time.frameCount;begin=System.Diagnostics.Stopwatch.GetTimestamp();
        }
        void EndView(Camera cam){
            if(renderFrame<0||!object.ReferenceEquals(cam,LP.MainCam))return;
            if(renderFrame==Time.frameCount){ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-begin;passes++;}
            renderFrame=-1;
        }
        static bool HasPlayer(){return LP.MainCam&&LP.Transform;}
        static int menuFrame=-1;
        internal static void Poll() {
            if(Application.isFocused&&Keys.GetKeyDown(KeyCode.F6)&&menuFrame!=Time.frameCount){
                menuFrame=Time.frameCount;
                try{
                    string root=System.IO.Path.GetDirectoryName(Luz.p.home);
                    string dir=System.IO.Path.Combine(root,"JCMods");
                    var info=new System.Diagnostics.ProcessStartInfo(System.IO.Path.Combine(dir,"PanelJC.exe"));
                    info.UseShellExecute=false;info.WorkingDirectory=dir;
                    using(var process=System.Diagnostics.Process.Start(info)){}
                }catch(Exception ex){Debug.LogWarning("JC Panel: "+ex.Message);}
            }
            if(failed||Luz.p.debugKey==KeyCode.None||!object.ReferenceEquals(live,null))return;
            try {
                if(!Keys.GetKeyDown(Luz.p.debugKey)||switched==Time.frameCount||!HasPlayer())return;
                switched=Time.frameCount;
                var node=new GameObject("JC Debug");
                node.hideFlags=HideFlags.DontSave;
                try {
                    live=node.AddComponent<DebugPanel>();
                    live.Setup(Shift());
                }catch{Destroy(node);throw;}
            }catch(Exception ex){Stop(ex);}
        }
        static bool Shift(){return Keys.GetKey(KeyCode.LeftShift)||Keys.GetKey(KeyCode.RightShift);}
        static void Stop(Exception ex){
            failed=true;
            Close();
            Debug.LogWarning("JCBV debug suspendido. "+ex.GetType().Name+" "+ex.Message);
        }
        internal static void Close(){
            var panel=live;
            live=null;
            if(!object.ReferenceEquals(panel,null)&&panel){panel.enabled=false;Destroy(panel.gameObject);}
        }
        void Setup(bool mini) {
            useGUILayout=false;
            compact=mini;
            collections=GC.CollectionCount(0);
            Camera.onPreCull+=BeginView;
            Camera.onPostRender+=EndView;
            var key=Luz.p.debugKey.ToString();
            hint=key+"  Cerrar";
            title="Mayús + "+key+"   Cambiar vista";
            device=SystemInfo.graphicsDeviceName??"—";
            if(device.Length>29)device=device.Substring(0,28)+"…";
            bool bp=typeof(TheForestAtmosphere).Assembly.GetType("LocalMods.JCBPShaderIds")!=null;
            string profile=Luz.p.profile;
            if(profile=="NaturalLite")profile="Natural Lite";
            if(profile=="NaturalEnhanced")profile="Natural Enhanced";
            mods=(bp?"JCBP "+new[]{"Base","Equil.","FPS","Máx."}[Luz.p.motor]+" · ":"")+"JCBV "+profile;
            history=new Texture2D(FrameWindow.Bars,24,TextureFormat.RGBA32,false);
            history.hideFlags=HideFlags.HideAndDontSave;
            history.filterMode=FilterMode.Point;
            history.wrapMode=TextureWrapMode.Clamp;
            UpdateGraph();
            if(!mini)ReadWorld();
        }
        void OnDestroy(){
            Camera.onPreCull-=BeginView;
            Camera.onPostRender-=EndView;
            if(object.ReferenceEquals(live,this))live=null;
            if(history)Destroy(history);
        }
        void Update(){
            try{
                if(!HasPlayer()){Close();return;}
                if(Keys.GetKeyDown(Luz.p.debugKey)&&switched!=Time.frameCount){
                    switched=Time.frameCount;
                    if(!Shift()){Close();return;}
                    compact=!compact;passes=0;ticks=0;renderFrame=-1;
                    if(!compact)ReadWorld();
                }
                if(!window.Add(Time.unscaledDeltaTime))return;
                fps=window.fps.ToString("0",Inv);
                ms=window.ms.ToString("0.0",Inv);
                if(window.count>=100)low=window.low.ToString("0.0",Inv);
                UpdateGraph();
                lifetime++;
                if(!compact&&(lifetime%2==0))ReadWorld();
            }catch(Exception ex){Stop(ex);}
        }
        static string Route(RenderingPath path) {
            switch(path){
                case RenderingPath.DeferredShading:case RenderingPath.DeferredLighting:return "Diferido";
                case RenderingPath.Forward:return "Forward";
                default:return path.ToString();
            }
        }
        void ReadWorld(){
            var cam=LP.MainCam;
            var pos=LP.Transform.position;
            var w=TheForest.Utils.Scene.WeatherSystem;
            values[0]=Proyeccion.Resolution(cam);
            values[1]=Route(cam.actualRenderingPath)+(cam.allowHDR?"   HDR":"   SDR")+
                (QualitySettings.activeColorSpace==ColorSpace.Linear?"   Lineal":"   Gamma");
            long mem=Stats.GetTotalAllocatedMemoryLong();
            values[2]=mem>0?(mem/1048576.0).ToString("0",Inv)+" MiB":"Mono  "+(GC.GetTotalMemory(false)/1048576.0).ToString("0",Inv)+" MiB";
            values[2]+=Luz.MemoryStatus();
            values[3]=device;
            values[4]=Proyeccion.Interpolating?"JCBV   ·   FG experimental":mods;
            string sky=LP.IsInClosedArea?"Cueva":(!w?"Exterior":(w.Raining?"Lluvia":"Nubes "+(Mathf.Clamp01(w.CloudCovergage)*100).ToString("0",Inv)+" %"));
            values[5]="Día "+Clock.Day+"   "+sky;
            values[6]=String.Format(Inv,"{0:0.0}   {1:0.0}   {2:0.0}",pos.x,pos.y,pos.z);
            values[7]=String.Format(Inv,"Rumbo {0:0}°   FOV {1:0}°",cam.transform.eulerAngles.y,cam.fieldOfView);
            values[8]=Luz.RenderStatus();
            values[9]="LUT "+Luz.kept+"   Sombra "+Luz.farHits;
            values[10]=Proyeccion.ModeStatus();
            string renderTime=passes==0?"—":(1000.0*ticks/passes/System.Diagnostics.Stopwatch.Frequency).ToString("0.0",Inv);
            values[11]=(window.count<100?"—":window.p95.ToString("0.0",Inv))+" / "+renderTime+" ms";
            passes=0;ticks=0;
            values[12]=Luz.sunSaved+" / "+Luz.waterSaved;
            values[13]=Luz.grassSaved+" / "+Luz.lightsSaved;
            values[14]=Luz.terrainSaved+" / "+(GC.CollectionCount(0)-collections);
        }
        void UpdateGraph(){
            for(int x=0;x<FrameWindow.Bars;x++){
                float peak=window.peaks[x];
                int n=peak>0?Mathf.Clamp(Mathf.CeilToInt(peak*.48f),1,24):0;
                Color32 shade=peak>50f?Hot:peak>33.34f?Warn:Mint;
                for(int y=0;y<24;y++)pixels[y*FrameWindow.Bars+x]=y<n?shade:
                    new Color32(255,255,255,(byte)(y==15?58:6));
            }
            history.SetPixels32(pixels);
            history.Apply(false,false);
        }
        static GUIStyle Style(int size,bool strong) {
            var s=new GUIStyle();
            s.font=GUI.skin.font;
            s.fontStyle=strong?FontStyle.Bold:FontStyle.Normal;
            s.fontSize=size;
            s.alignment=TextAnchor.MiddleLeft;
            s.clipping=TextClipping.Clip;
            s.wordWrap=false;
            s.richText=false;
            s.normal.textColor=Color.white;
            return s;
        }
        static void Box(int x,int y,int width,int height,Color c){
            GUI.color=c;
            GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
        }
        static void Print(GUIStyle font,int x,int y,int width,int h,string value,Color color,bool right=false){
            GUI.color=color;
            font.alignment=right?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
            font.Draw(new Rect(x,y,width,h),value,false,false,false,false);
        }
        void Paint(){
            if(body==null){body=Style(13,false);bold=Style(13,true);small=Style(12,false);large=Style(25,true);}
            const int width=348;
            int height=compact?165:165+16+24*labels.Length;
            float scale=Mathf.Clamp(Screen.height/960f,.90f,2.2f);
            scale=Mathf.Min(scale,Mathf.Min((Screen.width-12f)/(width+20),(Screen.height-12f)/(height+20)));
            if(scale<.1f)return;
            float margin=Mathf.Round(18*scale);
            GUI.matrix=Matrix4x4.TRS(new Vector3(margin,margin,0),Quaternion.identity,new Vector3(scale,scale,1));
            GUI.depth=-1500;
            GUI.contentColor=Color.white;
            Box(2,3,width,height,new Color(0,0,0,.24f));
            Box(0,0,width,height,Ink);
            Box(0,0,3,32,Mint);
            Print(bold,16,5,216,24,"JC    /    DIAGNÓSTICO",Mint);
            Print(small,233,5,99,24,hint,Muted,true);
            Box(16,34,316,1,Rule);
            Print(small,16,40,100,17,"FPS",Muted);
            Print(small,124,40,104,17,"ms / cuadro",Muted);
            Print(small,236,40,96,17,"1 % bajo",Muted);
            Print(large,15,56,101,30,fps,Text);
            Print(large,123,56,108,30,ms,window.ms>50?Hot:window.ms>33.34f?Warn:Text);
            Print(large,235,56,97,30,low,Text);
            GUI.color=Color.white;
            GUI.DrawTexture(new Rect(16,96,316,36),history);
            if(!compact){
                for(int i=0;i<labels.Length;i++){
                    int y=145+i*24;
                    Print(body,16,y,112,22,labels[i],Muted);
                    Print(i==3||i==2?small:body,128,y,204,22,values[i],i==4?Mint:Text,true);
                }
                Box(16,height-33,316,1,Rule);
            }
            Print(small,16,height-28,202,22,title,Muted);
            Print(small,212,height-28,120,22,"F6   Mods",Muted,true);
        }
        void OnGUI(){
            if(Event.current.type!=EventType.Repaint||!history||!object.ReferenceEquals(live,this))return;
            var matrix=GUI.matrix;var tint=GUI.color;var color=GUI.contentColor;int depth=GUI.depth;
            try{Paint();}
            catch(Exception ex){Stop(ex);}
            finally{GUI.matrix=matrix;GUI.color=tint;GUI.contentColor=color;GUI.depth=depth;}
        }
    }
}
