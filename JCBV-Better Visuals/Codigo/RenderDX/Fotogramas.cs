using System;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows.Forms;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
[ComImport,InterfaceType(ComInterfaceType.InterfaceIsIUnknown),Guid("3628e81b-3cac-4c60-b7f4-23ce0e0c3356")]
interface ItemFactory {
 [PreserveSig] int CreateForWindow(IntPtr handle,ref Guid id,out IntPtr result);
}
class Fotogramas:Form {
 [DllImport("user32")] static extern bool SetProcessDPIAware();
 [DllImport("user32")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32")] static extern short GetAsyncKeyState(int key);
 [DllImport("user32")] static extern bool SetLayeredWindowAttributes(IntPtr h,int c,byte a,int f);
 [DllImport("JCRender.dll")] static extern IntPtr StartGen(IntPtr h,int w,int y);
 [DllImport("JCRender.dll")] static extern void CloseGen();
 [DllImport("JCRender.dll")] static extern int Interpolate(IntPtr frame,int ok);
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80800A0;return p;}}
 static object Unwrap(IntPtr ptr){
    if(ptr==IntPtr.Zero)throw new InvalidOperationException("Dispositivo DX11");
    try{return Marshal.GetObjectForIUnknown(ptr);}finally{Marshal.Release(ptr);}
 }
 static GraphicsCaptureItem Item(IntPtr hwnd){
    var factory=(ItemFactory)WindowsRuntimeMarshal.GetActivationFactory(typeof(GraphicsCaptureItem));
    Guid id=new Guid("79c3f95b-31f7-4ec2-a464-632ef5d30760");IntPtr p;
    Marshal.ThrowExceptionForHR(factory.CreateForWindow(hwnd,ref id,out p));
    return (GraphicsCaptureItem)Unwrap(p);
 }
 void Run(Process game){
    var hwnd=game.MainWindowHandle;
    if(hwnd==IntPtr.Zero||hwnd!=GetForegroundWindow()||!GraphicsCaptureSession.IsSupported())throw new Exception("Requiere The Forest en primer plano.");
    var cap=Item(hwnd);
    var rect=Screen.FromHandle(hwnd).Bounds;
    if(rect.Width!=cap.Size.Width||rect.Height!=cap.Size.Height)throw new Exception("Requiere ventana sin bordes a pantalla completa.");
    FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
    ShowInTaskbar=false;TopMost=true;Bounds=rect;
    SetLayeredWindowAttributes(Handle,0,255,2);
    using(var device=(IDirect3DDevice)Unwrap(StartGen(Handle,rect.Width,rect.Height)))
    using(var pool=Direct3D11CaptureFramePool.CreateFreeThreaded(device,DirectXPixelFormat.B8G8R8A8UIntNormalized,3,cap.Size))
    using(var session=pool.CreateCaptureSession(cap)){
      session.StartCapture();
      var clock=Stopwatch.StartNew();long last=-1;bool ready=false;
      while(!game.HasExited&&GetForegroundWindow()==hwnd&&!IsDisposed){
        Application.DoEvents();
        if(GetAsyncKeyState(0x79)>=0)ready=true;
        else if(ready)break;
        if(clock.ElapsedMilliseconds>(last<0?2400:last+380))break;
        var f=pool.TryGetNextFrame();
        if(f==null){Thread.Sleep(2);continue;}
        for(int j=0;j<2;j++){var next=pool.TryGetNextFrame();if(next==null)break;f.Dispose();f=next;}
        using(f){
          if(f.ContentSize.Width!=rect.Width||f.ContentSize.Height!=rect.Height)break;
          var now=clock.ElapsedMilliseconds;
          IntPtr s=Marshal.GetIUnknownForObject(f.Surface);
          try{if(Interpolate(s,last>=0&&now-last<80?1:0)==0)break;}
          finally{Marshal.Release(s);}
          if(last<0){if(GetForegroundWindow()!=hwnd)break;Show();}
          last=now;
        }
      }
      Hide();
    }
 }
 [STAThread] static int Main(string[] args){
    try{
      SetProcessDPIAware();
      if(args.Length==1&&args[0]=="test"){
         var fac=(ItemFactory)WindowsRuntimeMarshal.GetActivationFactory(typeof(GraphicsCaptureItem));
         Console.WriteLine("WGC "+GraphicsCaptureSession.IsSupported()+" factory "+(fac!=null));
         using(var sample=new Fotogramas())
         using(var output=new Fotogramas()){
           sample.FormBorderStyle=FormBorderStyle.None;
           sample.ClientSize=new System.Drawing.Size(640,360);
           sample.ShowInTaskbar=false;sample.StartPosition=FormStartPosition.Manual;
           sample.Location=new System.Drawing.Point(Screen.PrimaryScreen.Bounds.Right-1,Screen.PrimaryScreen.Bounds.Bottom-1);
           SetLayeredWindowAttributes(sample.Handle,0,254,2);
           sample.Show();Application.DoEvents();
           var item=Item(sample.Handle);
           try{
             using(var device=(IDirect3DDevice)Unwrap(StartGen(output.Handle,640,360)))
             using(var pool=Direct3D11CaptureFramePool.CreateFreeThreaded(device,DirectXPixelFormat.B8G8R8A8UIntNormalized,3,item.Size))
             using(var session=pool.CreateCaptureSession(item)){
               session.StartCapture();
               int got=0;
               for(int t=0;t<80&&got<2;t++){
                  sample.BackColor=t%2==0?System.Drawing.Color.Gray:System.Drawing.Color.SlateGray;
                  sample.Refresh();Application.DoEvents();Thread.Sleep(15);
                  using(var f=pool.TryGetNextFrame()){
                   if(f==null)continue;
                   var ptr=Marshal.GetIUnknownForObject(f.Surface);
                   try{if(Interpolate(ptr,got)==0)throw new Exception("Present");got++;}finally{Marshal.Release(ptr);}
                  }
               }
               Console.WriteLine("DXGI + WGC OK "+item.Size.Width+" frames "+got);
               if(got<2)return 4;
             }
           }finally{CloseGen();}
         }
         return 0;
      }
      if(args.Length!=1)return 1;
      using(var game=Process.GetProcessById(int.Parse(args[0])))
      using(var overlay=new Fotogramas()){
         if(game.ProcessName!="TheForest")return 2;
         try{overlay.Run(game);}finally{CloseGen();}
      }
      return 0;
    }catch(Exception e){Console.Error.WriteLine(e.Message);return 3;}
 }
}
