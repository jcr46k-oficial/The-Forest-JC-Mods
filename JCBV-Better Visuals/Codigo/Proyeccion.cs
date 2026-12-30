using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using UnityEngine;
using LP=TheForest.Utils.LocalPlayer;
using Proc=System.Diagnostics.Process;
namespace JCBV{
 public sealed class Proyeccion:MonoBehaviour{
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern IntPtr LoadLibraryW(string file);
    [DllImport("kernel32.dll",CharSet=CharSet.Ansi,ExactSpelling=true)] static extern IntPtr GetProcAddress(IntPtr h,string name);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Setup(IntPtr input,IntPtr output,int token);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate void Send(int token);
    static Setup prepare;
    static Send retire;
    static IntPtr draw;
    static Proyeccion live;
    static Proc fg;
    static int mode=-1,serial,pressed=-1;
    static bool failed;
    static float nextPoll;
    internal static bool Interpolating { get {return fg!=null;} }
    Camera source,present;
    RenderTexture input,output;
    Adaptive control;
    int issued=-1,finished=-1,key;
    static string Bin(string name){return Path.Combine(Path.Combine(Luz.p.home,"Bin"),name);}
    static string Check(string name,string sha){
        var file=Bin(name);
        using(var hash=SHA256.Create())using(var stream=File.OpenRead(file))
            if(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","")!=sha)throw new IOException(name);
        return file;
    }
    static void Ensure(){
        if(prepare!=null)return;
        var path=Check("JCRender.dll","A41816223C5BA6EDF3508C637C400576F3EA54C7BC3821740431297B67CB0478");
        var h=LoadLibraryW(path);
        if(h==IntPtr.Zero)throw new InvalidOperationException("Direct3D");
        draw=GetProcAddress(h,"Draw");
        retire=(Send)Marshal.GetDelegateForFunctionPointer(draw,typeof(Send));
        prepare=(Setup)Marshal.GetDelegateForFunctionPointer(GetProcAddress(h,"Configure"),typeof(Setup));
    }
    static void ToggleFG(){
        if(fg!=null)return; // Running overlay handles F10 itself.
        Ensure();
        string path=Check("Fotogramas.exe","9D05B1AACBF83AEE239FCCC7EC338B127CCEB3297526312E8EE9A41704CD6177");
        int id;using(var process=Proc.GetCurrentProcess())id=process.Id;
        var start=new System.Diagnostics.ProcessStartInfo(path,id.ToString());
        start.UseShellExecute=false;start.CreateNoWindow=true;start.WorkingDirectory=Path.GetDirectoryName(path);
        fg=Proc.Start(start);
    }
    internal static bool Active{get{return live&&live.input&&live.present&&live.present.enabled;}}
    internal static string ModeStatus(){
        if(failed)return "Nativa · suspendido";
        if(!Active)return "Nativa";
        return (mode==4?(live.control.limited?"Pausa auto":"Auto"):"Fijo")+"  "+Adaptive.Percent(live.control.level)+" %";
    }
    internal static string Resolution(Camera cam){
        return Active?live.input.width+" × "+live.input.height+"  →  "+Screen.width+" × "+Screen.height:
            cam.pixelWidth+" × "+cam.pixelHeight+(failed?"   Nativa":(Screen.fullScreen?"   Completa":"   Ventana"));
    }
    internal static void Poll(){
        if(Luz.p.mix==0)return;
        try{
            if(mode<0)mode=Luz.p.scale;
            if(pressed!=Time.frameCount&&Application.isFocused){
                if(Input.GetKeyDown(KeyCode.F9)){
                    pressed=Time.frameCount;
                    mode=mode==0?(Luz.p.scale==0?4:Luz.p.scale):0;failed=false;Stop();
                }else if(Luz.p.fg&&Input.GetKeyDown(KeyCode.F10)){
                    pressed=Time.frameCount;
                    try{ToggleFG();}catch(Exception e){Debug.LogWarning("JC FG "+e.Message);}
                }
            }
            if(fg!=null&&Time.realtimeSinceStartup>=nextPoll){
                nextPoll=Time.realtimeSinceStartup+.25f;
                if(fg.HasExited){
                    if(fg.ExitCode!=0)Debug.LogWarning("JC FG suspendido "+fg.ExitCode);
                    fg.Dispose();fg=null;
                }
            }
            if(mode==0||failed||live||!LP.MainCam||LP.MainCam.stereoEnabled||
                SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Direct3D11||
                !SystemInfo.supportsComputeShaders||!Application.isPlaying)return;
            Ensure();
            var node=new GameObject("JCBV FSR");node.hideFlags=HideFlags.HideAndDontSave;
            live=node.AddComponent<Proyeccion>();live.source=LP.MainCam;
            live.control=new Adaptive(mode);
            var c=live.present=node.AddComponent<Camera>();c.enabled=false;
            c.clearFlags=CameraClearFlags.Nothing;c.cullingMask=0;c.eventMask=0;c.allowHDR=false;
            c.useOcclusionCulling=false;c.renderingPath=RenderingPath.Forward;
            Camera.onPostRender+=live.AfterCamera;
        }catch(Exception e){Fail(e);}
    }
    static void Fail(Exception e){failed=true;Stop();Debug.LogWarning("JC FSR suspendido "+e.Message);}
    void Detach(){if(source&&input&&source.targetTexture==input)source.targetTexture=null;}
    void Release(bool keepOutput=false){
        Detach();
        if(key!=0&&retire!=null){retire(0);key=0;}
        if(input)Destroy(input);input=null;
        if(!keepOutput){if(output)Destroy(output);output=null;}
    }
    void Shutdown(){
        Camera.onPostRender-=AfterCamera;
        if(present)present.enabled=false;
        Release();
    }
    internal static void Stop(){
        if(!live)return;
        var obj=live;live=null;obj.enabled=false;obj.Shutdown();Destroy(obj.gameObject);
    }
    void OnDestroy(){if(object.ReferenceEquals(live,this)){live=null;Shutdown();}}
    static RenderTexture Make(int w,int h,int depth){
        var rt=new RenderTexture(w,h,depth,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default);
        rt.hideFlags=HideFlags.DontSave;rt.useMipMap=false;rt.filterMode=FilterMode.Bilinear;
        if(!rt.Create()){Destroy(rt);throw new InvalidOperationException("Textura");}
        return rt;
    }
    void LateUpdate(){
        try{
            if(!source||source!=LP.MainCam||LP.IsInEndgame){Stop();return;}
            bool missed=issued>=0&&finished!=issued;
            if(missed)Detach();
            issued=-1;
            int w=Screen.width,h=Screen.height;
            if(!source.isActiveAndEnabled||source.targetTexture||source.stereoEnabled||source.targetDisplay!=0||
               !Application.isFocused||LP.IsInPauseMenu||(int)LP.CurrentView!=2||w<960||h<540||
               source.pixelWidth!=w||source.pixelHeight!=h){
                if(present.enabled)present.enabled=false;
                control.Suspend();return;
            }
            if(missed){
                if(++misses>=3)throw new InvalidOperationException("Orden de camaras");
                if(present.enabled)present.enabled=false;
                control.Suspend();return;
            }
            bool rebuild=!output||output.width!=w||output.height!=h||!output.IsCreated();
            if(mode==4){
                if(rebuild)control.Suspend();
                else control.Add(Time.unscaledDeltaTime);
            }
            int pct=Adaptive.Percent(control.level);
            int iw=(w*pct+50)/100,ih=(h*pct+50)/100;
            if(rebuild||!input||input.width!=iw||input.height!=ih||!input.IsCreated()){
                Release(!rebuild);input=Make(iw,ih,24);
                if(rebuild)output=Make(w,h,0);
                key=++serial;
                if(prepare(input.GetNativeTexturePtr(),output.GetNativeTexturePtr(),key)==0)
                    throw new InvalidOperationException("Formato DX11");
            }
            float z=source.depth+.01f;
            if(present.depth!=z)present.depth=z;
            source.targetTexture=input;issued=Time.frameCount;
            if(!present.enabled)present.enabled=true;
        }catch(Exception e){Fail(e);}
    }
    int rendered=-1,misses;
    void AfterCamera(Camera cam){if(object.ReferenceEquals(cam,source)&&issued==Time.frameCount)rendered=issued;}
    void OnPostRender(){
        if(issued<0||finished==issued||!object.ReferenceEquals(this,live))return;
        try{
            if(rendered!=issued||!source||source.targetTexture!=input){
                if(!Application.isFocused||!source||!source.isActiveAndEnabled||LP.IsInPauseMenu){
                    Detach();issued=-1;present.enabled=false;control.Suspend();return;
                }
                throw new InvalidOperationException("Camara externa");
            }
            Detach();finished=issued;misses=0;
            GL.IssuePluginEvent(draw,key);
            bool gamma=GL.sRGBWrite;
            try{
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(output,(RenderTexture)null);
            }finally{GL.sRGBWrite=gamma;}
        }catch(Exception e){Fail(e);}
    }
 }
}
