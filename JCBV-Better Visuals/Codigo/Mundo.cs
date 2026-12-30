using System;
using UnityEngine;
using LP=TheForest.Utils.LocalPlayer;
namespace JCBV {
 public static partial class Luz {
    internal static int sunSaved, waterSaved, grassSaved, lightsSaved, terrainSaved;
    static bool deepCave,worldView;
    static Vector3 observer;
    static int lodStamp=int.MinValue;
    static LOD_Manager lod;
    static readonly History shadows=new History(), water=new History();
    static void ReleaseWorld(){
        worldView=deepCave=false;
        shadows.last=water.last=-1;
        lod=null;lodStamp=int.MinValue;
        sunSaved=waterSaved=grassSaved=lightsSaved=terrainSaved=0;
    }
    static void Observe(float cave){
        worldView=p.motor!=0 && p.world!=0 && !LP.IsInPauseMenu && (int)LP.CurrentView==2 &&
            !LP.MainCam.stereoEnabled && Application.isFocused;
        deepCave=worldView && cave>.98f && LP.IsInClosedArea && LP.ActiveAreaInfo && !LP.ActiveAreaInfo.IsLeavingCaves;
        if(worldView)observer=LP.MainCam.transform.position;
    }
    // A complete draw must precede every reuse. Never cache a skipped frame.
    sealed class History {
        internal int last=-1;
        int camera,texture,width,height,mask,source;
        Vector3 position;
        Quaternion rotation,light;
        float angle,clip,near,aspect;
        bool wet;
        internal bool Take(Camera cam,RenderTexture rt,Light sun,bool solar){
            int frame=last;last=-1;
            if(frame<0||frame+1!=Time.frameCount||!Eligible(cam,rt)||cam.GetInstanceID()!=camera||
                texture!=rt.GetInstanceID()||width!=cam.pixelWidth||height!=cam.pixelHeight||
                mask!=cam.cullingMask||clip!=cam.farClipPlane||near!=cam.nearClipPlane||aspect!=cam.aspect||wet!=(rain>.1f))return false;
            if(solar&&(!sun||source!=sun.GetInstanceID()||Math.Abs(Quaternion.Dot(sun.transform.rotation,light))<.9999995f))return false;
            Transform tr=cam.transform;
            return Quiet(solar,Time.unscaledDeltaTime,(tr.position-position).sqrMagnitude,
                Quaternion.Dot(rotation,tr.rotation),cam.fieldOfView-angle);
        }
        internal void Save(Camera cam,RenderTexture rt,Light sun,bool solar){
            last=-1;
            if(!Eligible(cam,rt)||(solar&&!sun))return;
            if(solar){source=sun.GetInstanceID();light=sun.transform.rotation;}
            Transform tr=cam.transform;
            position=tr.position;rotation=tr.rotation;angle=cam.fieldOfView;
            camera=cam.GetInstanceID();texture=rt.GetInstanceID();
            width=cam.pixelWidth;height=cam.pixelHeight;mask=cam.cullingMask;clip=cam.farClipPlane;near=cam.nearClipPlane;aspect=cam.aspect;
            wet=rain>.1f;last=Time.frameCount;
        }
    }
    internal static bool Quiet(bool solar,float dt,float travel,float dot,float zoom){
        return dt>.016f&&dt<=.05f&&travel<(solar?.0121f:.0025f)&&Math.Abs(dot)>(solar?.999996f:.999999f)&&Math.Abs(zoom)<.02f;
    }
    static bool SolarReady(Sunshine s){
        return worldView&&p.sunCache&&exterior&&s&&s.Ready&&(int)s.UpdateInterval==0&&
            (int)s.DebugView==0&&!s.CustomLightBoundsOrigin;
    }
    public static bool SkipSun(bool requested,Camera eye){
        Sunshine s=Sunshine.Instance;
        if(requested||!SolarReady(s)){shadows.last=-1;return false;}
        if(!shadows.Take(eye,s.Lightmap,s.SunLight,true))return false;
        sunSaved++;return true;
    }
    public static void FinishSun(Camera eye){
        Sunshine s=Sunshine.Instance;
        if(SolarReady(s))shadows.Save(eye,s.Lightmap,s.SunLight,true);
        else shadows.last=-1;
    }
    public static bool SkipWater(Camera eye,RenderTexture tex){
        if(!worldView||!p.waterCache||!exterior){water.last=-1;return false;}
        if(!water.Take(eye,tex,null,false))return false;
        waterSaved++;return true;
    }
    public static void FinishWater(Camera eye,RenderTexture tex){
        if(worldView&&p.waterCache&&exterior)water.Save(eye,tex,null,false);
        else water.last=-1;
    }
    // Touch only intermediate transitions. Keep each last range and native stipple computation.
    internal static float Middle(float range,float previous,float factor){
        if(!(range>previous+12f&&previous>=0&&range>28&&range<=375))return range;
        return Math.Max(previous+10f,range-(range-previous)*factor);
    }
    public static float Foliage(float range,LOD_Settings group,int index,float[] distances){
        if(p.world==0||p.motor==0||p.mix==0||!p.detail||index<1||index>=group.BaseRanges.Length-1||index>=distances.Length)return range;
        if(stamp<0||lodStamp!=stamp||object.ReferenceEquals(lod,null)){
            lod=LOD_Manager.Instance;lodStamp=stamp;
        }
        if(object.ReferenceEquals(lod,null))return range;
        if(object.ReferenceEquals(group,lod.Trees)||object.ReferenceEquals(group,lod.Bush)||
           object.ReferenceEquals(group,lod.Plant)||object.ReferenceEquals(group,lod.SmallBush))
            return Middle(range,distances[index-1],p.motor==3?.32f:p.motor==2?.22f:.12f);
        return range;
    }
    public static float WallRange(float distance){
        if(p.world==0||p.motor==0||p.mix==0||!p.detail||distance<=45f)return distance;
        return Math.Max(45f,distance*(p.motor==3?.8f:p.motor==2?.88f:.94f));
    }
    public static bool SkipGrass(Camera cam){
        if(!deepCave||!p.grass||!object.ReferenceEquals(cam,LP.MainCam)||!LP.IsInClosedArea||
           !LP.ActiveAreaInfo||LP.ActiveAreaInfo.IsLeavingCaves)return false;
        grassSaved++;return true;
    }
    public static bool IgnoreVisibility(bool original,Camera cam){
        return original&&!(worldView&&p.grass&&object.ReferenceEquals(cam,LP.MainCam));
    }
    public static bool ReceiveGrass(bool original,Vector3 center){
        if(!original||!worldView||!p.grass||p.motor<2)return original;
        float x=center.x-observer.x,z=center.z-observer.z;
        float limit=p.motor==3?46f:64f;
        return !(x*x+z*z>limit*limit);
    }
    // Unity 5.6 allocates Plane[6] on every public call. Refill the component's own
    // array using the same engine wrapper. On incompatible runtimes stay on the public API.
    delegate void Extract(Plane[] planes,Matrix4x4 matrix);
    static bool checkedPlanes;
    static Extract extract;
    public static Plane[] TerrainPlanes(Camera cam,Plane[] current){
        if(!worldView||!p.grass||!object.ReferenceEquals(cam,LP.MainCam)||current==null||current.Length!=6)
            return GeometryUtility.CalculateFrustumPlanes(cam);
        if(!checkedPlanes){
            checkedPlanes=true;
            try{
                var fn=typeof(GeometryUtility).GetMethod("Internal_ExtractPlanes",
                    System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static,
                    null,new Type[]{typeof(Plane[]),typeof(Matrix4x4)},null);
                if(fn!=null)extract=(Extract)Delegate.CreateDelegate(typeof(Extract),fn);
            }catch(Exception){extract=null;}
        }
        if(extract!=null){
            try{
                extract(current,cam.projectionMatrix*cam.worldToCameraMatrix);
                terrainSaved++;return current;
            }catch(Exception){extract=null;}
        }
        return GeometryUtility.CalculateFrustumPlanes(cam);
    }
    // Visual updates only. No change to AI, colliders, damage, ragdolls or network state.
    public static bool EnemyVisible(Renderer renderer,Camera eye,float distance){
        if(!worldView||!p.actors||!(distance>35)||!object.ReferenceEquals(eye,LP.MainCam)||!renderer||!eye)
            return RendererExtensions.IsVisibleFrom(renderer,eye);
        Vector3 v=eye.WorldToViewportPoint(renderer.transform.position);
        return InView(v.x,v.y,v.z,eye.farClipPlane);
    }
    internal static bool InView(float x,float y,float z,float clip){
        return z>0&&z<clip&&x>-.08f&&x<1.08f&&y>-.08f&&y<1.08f;
    }
    public static float AnimalRate(float seconds,Component owner){
        if(!worldView||!p.actors||seconds<0||seconds>=.25f)return seconds;
        return (owner.transform.position-observer).sqrMagnitude>2500f?Math.Min(.25f,seconds*1.5f+.025f):seconds;
    }
    public static bool DeferFlicker(Component owner){
        if(!worldView||!p.lights||Time.unscaledDeltaTime>.05f)return false;
        if(((owner.GetInstanceID()>>1 ^ stamp)&1)==0)return false;
        if((owner.transform.position-observer).sqrMagnitude<=1600f)return false;
        lightsSaved++;return true;
    }
    public static bool Resting(Rigidbody body){
        return p.motor>0&&p.world!=0&&p.actors&&body.IsSleeping();
    }
 }
}
