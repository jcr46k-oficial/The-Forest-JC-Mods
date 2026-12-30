// A separate executable links the production Render.cs and Mundo.cs against these
// small doubles. It never loads Unity, creates a window or opens the game.
using System;
using UnityEngine;
using LP=TheForest.Utils.LocalPlayer;
namespace UnityEngine {
 public class Object {
    public int id=1;
    public static implicit operator bool(Object o){return o!=null&&o.id!=0;}
    public int GetInstanceID(){return id;}
 }
 public class Material:Object{}
 public class Component:Object{public Transform transform=new Transform();}
 public class Renderer:Component{}
 public class Rigidbody:Object{ public bool asleep;public bool IsSleeping(){return asleep;} }
 public class Light:Component{}
 public struct Plane{public float x;}
 public class GeometryUtility{
    public static bool fail;
    static void Internal_ExtractPlanes(Plane[] p,Matrix4x4 m){if(fail)throw new Exception();p[0].x=m.tx;}
    public static Plane[] CalculateFrustumPlanes(Camera cam){return new Plane[6];}
 }
 public static class Application{public static bool isFocused=true;}
 public class Camera:Object{
    public int cullingMask=3;
    public float farClipPlane=650;
    public Matrix4x4 projectionMatrix,worldToCameraMatrix;
    public Vector3 WorldToViewportPoint(Vector3 v){return v;}
    public Transform transform=new Transform();
    public int pixelWidth=1600,pixelHeight=900;
    public float nearClipPlane=.1f,aspect=1.77778f;
    public bool stereoEnabled=false;
    public float fieldOfView=70;
 }
 public class Transform{
    public Vector3 position;
    public Quaternion rotation=new Quaternion{w=1};
 }
 public struct Vector3{
    public float x,y,z;
    public static Vector3 operator -(Vector3 a,Vector3 b){return new Vector3{x=a.x-b.x};}
    public float sqrMagnitude{get{return x*x;}}
 }
 public struct Quaternion{
    public float w;
    public static float Dot(Quaternion a,Quaternion b){return a.w*b.w;}
 }
 public struct Matrix4x4{
    public float tx;
    public static Matrix4x4 operator *(Matrix4x4 a,Matrix4x4 b){return a;}
    public float this[int i]{get{return i==12?tx:0;}}
 }
 public class RenderTexture:Object{
    public bool ready=true;
    public bool IsCreated(){return ready;}
 }
 public static class Time{
    public static int frameCount=0;
    public static float unscaledDeltaTime=.025f;
 }
}
namespace UnityEngine.PostProcessing {
 public class PostProcessingContext{public Camera camera;}
 public class PostProcessingComponentBase{public PostProcessingContext context;}
 public class FogComponent:PostProcessingComponentBase{}
 public class BloomComponent:PostProcessingComponentBase{}
 public class MotionBlurComponent:PostProcessingComponentBase{}
}
namespace TheForest.Utils{public static class LocalPlayer{public static Camera MainCam;
 public static bool IsInPauseMenu=false,IsInClosedArea=false;
 public static int CurrentView=2;
 public static Area ActiveAreaInfo=new Area();
 public class Area:UnityEngine.Object{public bool IsLeavingCaves;}}}
public enum SunshineDebugViews{None,Cascades}
public class LOD_Settings{public float[] BaseRanges={30,70,120};}
public class LOD_Manager{static LOD_Manager instance=new LOD_Manager();public static int reads;public static LOD_Manager Instance{get{reads++;return instance;}}public LOD_Settings Trees=new LOD_Settings(),Bush,Plant,SmallBush;}
public static class RendererExtensions{public static bool IsVisibleFrom(Renderer r,Camera c){return true;}}
public class Sunshine:UnityEngine.Object{
 public bool Ready=true;public int UpdateInterval=0;public TransformObject CustomLightBoundsOrigin;
 public class TransformObject:UnityEngine.Object{}
 public RenderTexture Lightmap=new RenderTexture();public Light SunLight=new Light();
 public static Sunshine Instance=new Sunshine(); public SunshineDebugViews DebugView;}
namespace JCBV {
 public static partial class Luz{
    class TestConfig{
        public int world=1,motor=2;
        public bool sunCache=true,waterCache=true,detail=true,grass=true,actors=true,lights=true;
        public float mix=1;
        public bool noMotion=true,noBloom=true,reuseLut=true,farReuse=true;
    }
    static TestConfig p=new TestConfig();
    static bool exterior=true;
    static float clean=1,deltaEV=-.4f,gentle=1;
    static int stamp=0;
    static float rain=0;
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static void WorldTests(){
        ReleaseWorld();
        var c=LP.MainCam=new Camera();var t=new RenderTexture();
        var s=Sunshine.Instance;
        exterior=true;p.mix=1;Time.unscaledDeltaTime=.033f;
        Observe(0);
        for(int i=0;i<600;i++){
            Time.frameCount=i;
            bool reuse=i%2==1;
            bool a=SkipSun(false,c),b=SkipWater(c,t);
            Check(a==reuse&&b==reuse,"Intervalo "+i);
            if(!a)FinishSun(c);
            if(!b)FinishWater(c,t);
        }
        Check(sunSaved==300&&waterSaved==300,"Contadores");
        for(int i=0;i<15;i++){
            c=LP.MainCam=new Camera();t=new RenderTexture();s.Lightmap=new RenderTexture();
            Time.frameCount+=2;Time.unscaledDeltaTime=.033f;exterior=true;
            Observe(0);FinishSun(c);FinishWater(c,t);Time.frameCount++;
            switch(i){
                case 0:c.transform.position.x=.2f;break;
                case 1:c.transform.rotation.w=.95f;break;
                case 2:c.fieldOfView+=1;break;
                case 3:c.stereoEnabled=true;break;
                case 4:c.pixelWidth=1280;break;
                case 5:t.ready=s.Lightmap.ready=false;break;
                case 6:t.id++;s.Lightmap.id++;break;
                case 7:c.id++;break;
                case 8:Time.unscaledDeltaTime=.2f;break;
                case 9:c.cullingMask=70;break;
                case 10:Time.frameCount++;break;
                case 11:LP.MainCam=new Camera();break;
                case 12:exterior=false;break;
                case 13:c.nearClipPlane=.4f;break;
                case 14:c.aspect=1.25f;break;
            }
            Check(!SkipSun(false,c)&&!SkipWater(c,t),"Recalcular "+i);
        }
        exterior=true;FinishSun(c);Time.frameCount++;
        Check(!SkipSun(true,c),"Forzar");
        FinishSun(c);Time.frameCount++;s.SunLight.transform.rotation.w=.8f;
        Check(!SkipSun(false,c),"Sol");
        FinishSun(c);Time.frameCount++;s.UpdateInterval=1;
        Check(!SkipSun(false,c),"Intervalo nativo");
        Check(!SkipGrass(c)&&!IgnoreVisibility(true,c),"Exterior");
        LP.IsInClosedArea=true;Observe(.8f);Check(!SkipGrass(c),"Entrada");
        Observe(1);Check(SkipGrass(c)&&!SkipGrass(new Camera()),"Cueva");
        LP.ActiveAreaInfo.IsLeavingCaves=true;Check(!SkipGrass(c),"Salida");
        LP.IsInClosedArea=false;Observe(0);
        Check(ReceiveGrass(true,new Vector3{x=10})&&!ReceiveGrass(true,new Vector3{x=78}),"Sombras hierba");
        Check(WallRange(20)==20&&WallRange(200)==176,"Muros");
        float[] d={30,70,120};var trees=LOD_Manager.Instance.Trees;
        Check(Foliage(30,trees,0,d)==30&&Foliage(70,trees,1,d)<70&&Foliage(120,trees,2,d)==120&&Foliage(70,new LOD_Settings(),1,d)==70,"Arboles");
        int startReads=LOD_Manager.reads;
        for(int frame=1;frame<=300;frame++){
            stamp=frame;
            for(int group=0;group<11;group++)Foliage(70,trees,1,d);
        }
        Check(LOD_Manager.reads-startReads==300,"Consultas de LOD");
        Console.WriteLine("LOD OK | 3300 consultas, 300 accesos al gestor");
        Plane[] planes=TerrainPlanes(c,null);c.projectionMatrix.tx=11;
        Check(TerrainPlanes(c,planes)==planes&&planes[0].x==11,"Planos");
        GeometryUtility.fail=true;Check(TerrainPlanes(c,planes)!=planes,"Alternativa publica");
        var r=new Renderer();r.transform.position=new Vector3{x=1.5f,y=.5f,z=45};
        Check(!EnemyVisible(r,c,45)&&EnemyVisible(r,c,15),"Borde derecho");
        var body=new Rigidbody();Check(!Resting(body),"Activo");body.asleep=true;Check(Resting(body),"Dormido");
        p.world=0;Observe(0);Check(!Resting(body)&&WallRange(200)==200&&IgnoreVisibility(true,c),"Desactivado");
        Console.WriteLine("Mundo simulado OK | 300 de 600 reutilizaciones de sol y agua, invalidaciones, cuevas, LOD y planos");
    }
    public static void Main(){
        var c=LP.MainCam=new Camera();var t=new RenderTexture();
        var m=new Matrix4x4();int draws=0;
        for(int i=0;i<600;i++){
            Time.frameCount=i;m.tx=i*.00005f;
            c.transform.position.x=i*.01f;
            if(ReuseFar(c,t,ref m)){
                Check(i%2==1&&m.tx==(i-1)*.00005f,"Cadencia o matriz");
            }else{
                Check(i%2==0,"Dibujo esperado");
                draws++;
                RecordFar(c,t,ref m);
            }
        }
        Check(draws==300&&farHits==300,"Cuadros alternos");
        for(int i=0;i<15;i++){
            Time.frameCount+=2;
            c=LP.MainCam=new Camera();t=new RenderTexture();
            Time.unscaledDeltaTime=.025f;m.tx=0;
            exterior=true;p.farReuse=true;p.mix=1;
            Check(!ReuseFar(c,t,ref m),"Sin historial");
            RecordFar(c,t,ref m);Time.frameCount++;
            switch(i){
                case 0:c.transform.position.x=.42f;break;
                case 1:c.transform.rotation.w=.95f;break;
                case 2:c.fieldOfView+=1;break;
                case 3:c.stereoEnabled=true;break;
                case 4:c.pixelWidth=1280;break;
                case 5:t.ready=false;break;
                case 6:t.id++;break;
                case 7:c.id++;break;
                case 8:Time.unscaledDeltaTime=.2f;break;
                case 9:m.tx=.05f;break;
                case 10:Time.frameCount++;break;
                case 11:LP.MainCam=new Camera();break;
                case 12:exterior=false;break;
                case 13:p.mix=0;break;
                case 14:p.farReuse=false;break;
            }
            float before=m.tx;
            Check(!ReuseFar(c,t,ref m)&&before==m.tx,"Invalidacion "+i);
        }
        WorldTests();
        Console.WriteLine("Simulacion de sombra lejana OK. 300 dibujos y 300 reutilizaciones en 600 cuadros estables. 15 invalidaciones.");
    }
 }
}
