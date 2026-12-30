Texture2D<float4> src:register(t0);
Texture2D<float4> prev:register(t1);
Texture2D<float4> field:register(t2);
RWTexture2D<float4> target:register(u0);
SamplerState samp:register(s0);
cbuffer Size:register(b0){float2 inputSize;float2 outputSize;};
#define A_GPU 1
#define A_HLSL 1
#include "ffx_a.h"
#define FSR_EASU_F 1
#define FSR_RCAS_F 1
AF4 FsrEasuRF(AF2 p){return src.GatherRed(samp,p);}
AF4 FsrEasuGF(AF2 p){return src.GatherGreen(samp,p);}
AF4 FsrEasuBF(AF2 p){return src.GatherBlue(samp,p);}
AF4 FsrRcasLoadF(ASU2 p){return src.Load(int3(clamp(p,0,int2(outputSize)-1),0));}
void FsrRcasInputF(inout AF1 r,inout AF1 g,inout AF1 b){}
#include "ffx_fsr1.h"
[numthreads(8,8,1)] void easu(uint3 tid:SV_DispatchThreadID){
 if(any(tid.xy>=outputSize))return;
 uint4 a,b,c,d;float3 rgb;
 FsrEasuCon(a,b,c,d,inputSize.x,inputSize.y,inputSize.x,inputSize.y,outputSize.x,outputSize.y);
 FsrEasuF(rgb,tid.xy,a,b,c,d);
 target[tid.xy]=float4(saturate(rgb),1);
}
[numthreads(8,8,1)] void rcas(uint3 tid:SV_DispatchThreadID){
 if(any(tid.xy>=outputSize))return;
 uint4 a;FsrRcasCon(a,1.1);
 float r,g,b;FsrRcasF(r,g,b,tid.xy,a);
 target[tid.xy]=float4(saturate(float3(r,g,b)),1);
}
// Local backward block motion in display pixels. Prefer zero at static edges.
float loss(int2 p,int2 delta){
 float l=0;
 [unroll]for(int i=-1;i<=1;i++)[unroll]for(int j=-1;j<=1;j++){
  int2 a=clamp(p+int2(i,j)*3,0,int2(inputSize)-1);
  int2 b=clamp(a+delta,0,int2(inputSize)-1);
  l+=abs(dot(src.Load(int3(a,0)).rgb-prev.Load(int3(b,0)).rgb,float3(.25,.6,.15)));
 }
 return l/9;
}
[numthreads(8,8,1)] void flow(uint3 tid:SV_DispatchThreadID){
 int2 p=tid.xy*8+4;
 if(any(tid.xy>=ceil(inputSize/8)))return;
 int2 v=0;float best=loss(p,v),base=best;
 if(best>.012){
  [loop]for(int s=8;s>0;s/=2){
   int2 old=v;
   [loop]for(int k=0;k<4;k++){
    int2 z=old+int2(k==0?-s:k==1?s:0,k==2?-s:k==3?s:0);
    float e=loss(p,z)+.00065*length(float2(z));
    if(e<best){best=e;v=z;}
   }
  }
 }
 // Penalize displacement when choosing vectors, never when scoring a perfect match.
 float residual=max(0,best-.00065*length(float2(v)));
 target[tid.xy]=float4(float2(v),saturate((base-residual)*24)*saturate(1-residual*8),base);
}
[numthreads(8,8,1)] void mid(uint3 tid:SV_DispatchThreadID){
 if(any(tid.xy>=inputSize))return;
 float2 uv=(tid.xy+.5)/inputSize;
 float4 mv=field.SampleLevel(samp,(tid.xy+.5)/(ceil(inputSize/8)*8),0);
 float2 d=.5*mv.xy/inputSize;
 float3 a=src.SampleLevel(samp,uv-d,0).rgb;
 float3 b=prev.SampleLevel(samp,uv+d,0).rgb;
 float3 now=src.Load(int3(tid.xy,0)).rgb,old=prev.Load(int3(tid.xy,0)).rgb;
 float diff=length(now-old);
 float confidence=mv.z*saturate(1-length(a-b)*3)*saturate(diff*30);
 float3 safe=lerp(.5*(old+now),now,saturate((diff-.10)*5));
 target[tid.xy]=float4(lerp(safe,.5*(a+b),confidence),1);
}
[numthreads(8,8,1)] void realFrame(uint3 tid:SV_DispatchThreadID){
 if(any(tid.xy>=inputSize))return;
 target[tid.xy]=float4(src.Load(int3(tid.xy,0)).rgb,1);
}
