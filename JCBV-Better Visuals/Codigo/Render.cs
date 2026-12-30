using System;
using UnityEngine;
using UnityEngine.PostProcessing;
using LP=TheForest.Utils.LocalPlayer;
namespace JCBV {
 public static partial class Luz {
    internal static int farHits,kept;
    static int farFrame=-1,farCamera,farTexture,farWidth,farHeight;
    static Matrix4x4 previous;
    static Vector3 origin;
    static Quaternion view;
    static float fov;
    internal static bool ClearAir {get{return exterior&&clean>=.9999f;}}
    internal static string RenderStatus(){
        if(!exterior||p.mix==0)return "Original";
        return deltaEV.ToString("+0.00;-0.00;0.00",System.Globalization.CultureInfo.InvariantCulture)+" EV"+(ClearAir?"   Aire limpio":"");
    }
    public static float SunMist(float intensity){
        return exterior&&clean>0?intensity*(1-clean):intensity;
    }
    public static bool Scatter(bool active){return active&&!ClearAir;}
    // Keep the optimizer in agreement with SunshineCamera.Update and
    // guard the pre-cull path against a transition later in this frame.
    public static bool PostPass(bool active){
        return active&&(!ClearAir||(!object.ReferenceEquals(Sunshine.Instance,null)&&
            Sunshine.Instance.DebugView==SunshineDebugViews.Cascades));
    }
    public static bool ReadyMaterial(Material material){
        return p.mix>0&&material;
    }
    static bool MainView(PostProcessingComponentBase c){
        return c!=null&&c.context!=null&&!object.ReferenceEquals(c.context.camera,null)&&
            object.ReferenceEquals(c.context.camera,LP.MainCam);
    }
    public static bool FogPass(bool active,FogComponent c){
        return active&&!(ClearAir&&MainView(c));
    }
    public static bool BlurPass(bool active,MotionBlurComponent c){
        return active&&!(p.noMotion&&p.mix>0&&stamp>=0&&MainView(c));
    }
    public static bool BloomPass(bool active,BloomComponent c){
        return active&&!(p.noBloom&&p.mix>0&&stamp>=0&&MainView(c));
    }
    public static float Glare(float value,BloomComponent c){
        return gentle>0&&MainView(c)?value*(1-.58f*gentle):value;
    }
    // The only fields written at this site are postExposure (a separate
    // shader uniform) and contrast. Preserve pending invalidations.
    public static bool KeepLut(bool dirty,float before,float after){
        if(dirty||before!=after||p.mix==0||!p.reuseLut||float.IsInfinity(before))return false;
        kept++;return true;
    }
    static bool Similar(ref Matrix4x4 a,ref Matrix4x4 b){
        for(int i=0;i<16;i++){
            float limit=i<12?.0000025f:.00085f;
            if(!(Math.Abs(a[i]-b[i])<=limit))return false;
        }
        return true;
    }
    static bool Candidate(int frame,int last,float dt,float distance2,float dot,float change){
        return last>=0&&frame-last==1&&dt>0&&dt<=.05f&&distance2<.16f&&
            Math.Abs(dot)>.99985f&&Math.Abs(change)<.05f;
    }
    // The native far cascade uses a world-to-light matrix. Its texture and
    // matrix are a pair. Only the optional, distant pass can skip one draw.
    static bool Eligible(Camera eye,RenderTexture rt){
        return exterior&&p.mix>0&&object.ReferenceEquals(eye,LP.MainCam)&&eye&&
            !eye.stereoEnabled&&rt&&rt.IsCreated();
    }
    public static bool ReuseFar(Camera eye,RenderTexture rt,ref Matrix4x4 matrix){
        if(!p.farReuse)return false;
        int last=farFrame;
        farFrame=-1;
        if(last<0||!Eligible(eye,rt)||rt.GetInstanceID()!=farTexture||
           eye.GetInstanceID()!=farCamera||eye.pixelWidth!=farWidth||eye.pixelHeight!=farHeight)return false;
        var tr=eye.transform;
        if(!Candidate(Time.frameCount,last,Time.unscaledDeltaTime,(tr.position-origin).sqrMagnitude,
            Quaternion.Dot(view,tr.rotation),eye.fieldOfView-fov)||!Similar(ref matrix,ref previous))return false;
        matrix=previous;
        farHits++;
        return true;
    }
    public static void RecordFar(Camera eye,RenderTexture rt,ref Matrix4x4 matrix){
        if(!p.farReuse||!Eligible(eye,rt))return;
        var tr=eye.transform;
        origin=tr.position;view=tr.rotation;fov=eye.fieldOfView;
        farCamera=eye.GetInstanceID();farTexture=rt.GetInstanceID();
        farWidth=eye.pixelWidth;farHeight=eye.pixelHeight;
        previous=matrix;
        farFrame=Time.frameCount;
    }
 }
}
