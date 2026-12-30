#define COBJMACROS
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <d3d11_4.h>
#include <dxgi1_2.h>
#include <stdio.h>
#include "shaders.h"
#define API __declspec(dllexport)
#define drop(t) do{if(t){IUnknown_Release((IUnknown*)(t));(t)=NULL;}}while(0)
#define TRY(x) do{if(FAILED(x)) goto fail;}while(0)
#define RES(t) ((ID3D11Resource*)(t))
#define RGBA DXGI_FORMAT_R8G8B8A8_UNORM
#define BGRA DXGI_FORMAT_B8G8R8A8_UNORM
typedef struct { ID3D11Texture2D *t; ID3D11ShaderResourceView *s; ID3D11UnorderedAccessView *u; } Tex;
typedef struct {ID3D11Device *d; ID3D11DeviceContext *ctx; ID3D11Buffer *cb; ID3D11SamplerState *ss;
 ID3D11ComputeShader *a,*b,*c;Tex in,other,aux,out;UINT w,h;} Pipe;
static void clearTex(Tex *t){drop(t->u);drop(t->s);drop(t->t);}
static void clearPipe(Pipe *p){
 clearTex(&p->in);clearTex(&p->other);clearTex(&p->aux);clearTex(&p->out);
 drop(p->cb);drop(p->ss);drop(p->a);drop(p->b);drop(p->c);drop(p->ctx);drop(p->d);
}
static HRESULT texture(Pipe *p,Tex *t,int w,int h,DXGI_FORMAT fmt,int write){
 D3D11_TEXTURE2D_DESC desc={0};desc.Width=w;desc.Height=h;desc.Format=fmt;desc.MipLevels=desc.ArraySize=desc.SampleDesc.Count=1;
 desc.BindFlags=D3D11_BIND_SHADER_RESOURCE|(write?D3D11_BIND_UNORDERED_ACCESS:0);
 TRY(ID3D11Device_CreateTexture2D(p->d,&desc,NULL,&t->t));
 TRY(ID3D11Device_CreateShaderResourceView(p->d,RES(t->t),NULL,&t->s));
 if(write)TRY(ID3D11Device_CreateUnorderedAccessView(p->d,RES(t->t),NULL,&t->u));
 return S_OK;
 fail:return E_FAIL;
}
#define SHADER(n,k) TRY(ID3D11Device_CreateComputeShader(p->d,n##Code,sizeof(n##Code),NULL,&p->k))
static HRESULT setup(Pipe *p,int iw,int ih,int w,int h,int fg){
 float dims[4]={(float)iw,(float)ih,(float)w,(float)h};p->w=w;p->h=h;
 D3D11_BUFFER_DESC bd={0};bd.ByteWidth=16;bd.Usage=D3D11_USAGE_IMMUTABLE;bd.BindFlags=D3D11_BIND_CONSTANT_BUFFER;
 D3D11_SUBRESOURCE_DATA init={dims,0,0};
 TRY(ID3D11Device_CreateBuffer(p->d,&bd,&init,&p->cb));
 D3D11_SAMPLER_DESC sd={0};sd.Filter=D3D11_FILTER_MIN_MAG_MIP_LINEAR;
 sd.AddressU=sd.AddressV=sd.AddressW=D3D11_TEXTURE_ADDRESS_CLAMP;sd.ComparisonFunc=D3D11_COMPARISON_NEVER;sd.MaxLOD=1;sd.MaxAnisotropy=1;
 TRY(ID3D11Device_CreateSamplerState(p->d,&sd,&p->ss));
 TRY(texture(p,&p->out,w,h,RGBA,1));
 if(fg){
   TRY(texture(p,&p->in,w,h,BGRA,0));TRY(texture(p,&p->other,w,h,BGRA,0));
   TRY(texture(p,&p->aux,(w+7)/8,(h+7)/8,DXGI_FORMAT_R16G16B16A16_FLOAT,1));
   SHADER(flow,a);SHADER(mid,b);SHADER(realFrame,c);
 }else{
   TRY(texture(p,&p->in,iw,ih,RGBA,0));TRY(texture(p,&p->aux,w,h,RGBA,1));
   SHADER(easu,a);SHADER(rcas,b);
 }
 return S_OK;
 fail:return E_FAIL;
}
static void run(Pipe *p,ID3D11ComputeShader *s,Tex *a,Tex *b,Tex *v,Tex *out,int step){
 ID3D11DeviceContext *c=p->ctx;
 ID3D11ShaderResourceView *srvs[3]={a->s,b?b->s:NULL,v?v->s:NULL},*empty[3]={0};
 ID3D11UnorderedAccessView *none=NULL;
 ID3D11DeviceContext_CSSetShader(c,s,NULL,0);
 ID3D11DeviceContext_CSSetConstantBuffers(c,0,1,&p->cb);
 ID3D11DeviceContext_CSSetSamplers(c,0,1,&p->ss);
 ID3D11DeviceContext_CSSetShaderResources(c,0,3,srvs);
 ID3D11DeviceContext_CSSetUnorderedAccessViews(c,0,1,&out->u,NULL);
 ID3D11DeviceContext_Dispatch(c,(p->w+step-1)/step,(p->h+step-1)/step,1);
 ID3D11DeviceContext_CSSetUnorderedAccessViews(c,0,1,&none,NULL);
 ID3D11DeviceContext_CSSetShaderResources(c,0,3,empty);
}
// A recorded list owns the surfaces until its render-thread retirement.
typedef struct {ID3D11DeviceContext *ctx;ID3D11CommandList *list;int key;} Batch;
static Batch active;
static SRWLOCK mutex=SRWLOCK_INIT;
static int colorOK(D3D11_TEXTURE2D_DESC *d){
 return d->SampleDesc.Count==1&&d->MipLevels==1&&d->ArraySize==1&&
 (d->Format==RGBA||d->Format==DXGI_FORMAT_R8G8B8A8_TYPELESS||d->Format==DXGI_FORMAT_R8G8B8A8_UNORM_SRGB);
}
API int Configure(ID3D11Texture2D *src,ID3D11Texture2D *dst,int key){
 D3D11_TEXTURE2D_DESC s,t;Pipe storage={0},*p=&storage;Batch result={0};
 if(!src||!dst||src==dst)return 0;
 ID3D11Texture2D_GetDesc(src,&s);ID3D11Texture2D_GetDesc(dst,&t);
 if(!colorOK(&s)||!colorOK(&t)||s.Width>=t.Width||s.Height>=t.Height||t.Width>8192||t.Height>8192)return 0;
 ID3D11Texture2D_GetDevice(src,&p->d);
 ID3D11Device_GetImmediateContext(p->d,&result.ctx);
 TRY(ID3D11Device_CreateDeferredContext(p->d,0,&p->ctx));
 TRY(setup(p,s.Width,s.Height,t.Width,t.Height,0));
 ID3D11DeviceContext_CopyResource(p->ctx,RES(p->in.t),RES(src));
 run(p,p->a,&p->in,NULL,NULL,&p->aux,8);run(p,p->b,&p->aux,NULL,NULL,&p->out,8);
 ID3D11DeviceContext_CopyResource(p->ctx,RES(dst),RES(p->out.t));
 TRY(ID3D11DeviceContext_FinishCommandList(p->ctx,FALSE,&result.list));
 result.key=key;
 AcquireSRWLockExclusive(&mutex);drop(active.ctx);drop(active.list);active=result;ReleaseSRWLockExclusive(&mutex);
 clearPipe(p);return 1;
 fail:drop(result.ctx);drop(result.list);clearPipe(p);return 0;
}
API void __stdcall Draw(int key){
 AcquireSRWLockExclusive(&mutex);
 if(key==0){drop(active.ctx);drop(active.list);}
 else if(active.key==key&&active.list)ID3D11DeviceContext_ExecuteCommandList(active.ctx,active.list,TRUE);
 ReleaseSRWLockExclusive(&mutex);
}
static Pipe gen;
static IDXGISwapChain *swap;
static int valid;
typedef HRESULT (WINAPI *WrapFn)(IDXGIDevice*,void**);
API void CloseGen(void){drop(swap);clearPipe(&gen);valid=0;}
API void* StartGen(HWND hwnd,int w,int h){
 if(!hwnd||w<320||h<200||w>4096||h>2400||gen.d)return NULL;
 Pipe *p=&gen;IDXGIDevice1 *dx=NULL;void *rt=NULL;
 DXGI_SWAP_CHAIN_DESC sc={0};
 sc.BufferDesc.Width=w;sc.BufferDesc.Height=h;sc.BufferDesc.Format=RGBA;
 sc.BufferCount=2;sc.BufferUsage=DXGI_USAGE_RENDER_TARGET_OUTPUT;sc.OutputWindow=hwnd;
 sc.SampleDesc.Count=1;sc.Windowed=TRUE;sc.SwapEffect=DXGI_SWAP_EFFECT_FLIP_DISCARD;
 TRY(D3D11CreateDeviceAndSwapChain(NULL,D3D_DRIVER_TYPE_HARDWARE,NULL,D3D11_CREATE_DEVICE_BGRA_SUPPORT,NULL,0,D3D11_SDK_VERSION,&sc,&swap,&p->d,NULL,&p->ctx));
 TRY(ID3D11Device_QueryInterface(p->d,&IID_IDXGIDevice1,(void**)&dx));
 ID3D11Multithread *guard=NULL;
 if(SUCCEEDED(ID3D11DeviceContext_QueryInterface(p->ctx,&IID_ID3D11Multithread,(void**)&guard))){
   ID3D11Multithread_SetMultithreadProtected(guard,TRUE);drop(guard);
 }
 IDXGIDevice1_SetMaximumFrameLatency(dx,1);
 TRY(setup(p,w,h,w,h,1));
 WrapFn wrap=(WrapFn)GetProcAddress(GetModuleHandleW(L"d3d11.dll"),"CreateDirect3D11DeviceFromDXGIDevice");
 if(!wrap)goto fail;
 TRY(wrap((IDXGIDevice*)dx,&rt));drop(dx);return rt;
 fail:drop(dx);CloseGen();return NULL;
}
static int display(Pipe *p){
 ID3D11Texture2D *back=NULL;
 if(FAILED(IDXGISwapChain_GetBuffer(swap,0,&IID_ID3D11Texture2D,(void**)&back)))return 0;
 ID3D11DeviceContext_CopyResource(p->ctx,RES(back),RES(p->out.t));drop(back);
 return SUCCEEDED(IDXGISwapChain_Present(swap,1,0));
}
typedef HRESULT (WINAPI *GetDX)(void*,REFIID,void**);
API int Interpolate(IUnknown *surface,int continuous){
 static const GUID access={0xa9b3d012,0x3df2,0x4ee3,{0xb8,0xd1,0x86,0x95,0xf4,0x57,0xd3,0xc1}};
 IUnknown *a=NULL;ID3D11Texture2D *t=NULL;D3D11_TEXTURE2D_DESC info;Pipe *p=&gen;
 if(!surface||!swap)return 0;
 TRY(IUnknown_QueryInterface(surface,&access,(void**)&a));
 GetDX get=(GetDX)((void**)a->lpVtbl)[3];
 TRY(get(a,&IID_ID3D11Texture2D,(void**)&t));drop(a);
 ID3D11Texture2D_GetDesc(t,&info);
 if(info.Width!=p->w||info.Height!=p->h||info.Format!=BGRA)goto fail;
 ID3D11DeviceContext_CopyResource(p->ctx,RES(p->in.t),RES(t));drop(t);
 if(valid&&continuous){
   run(p,p->a,&p->in,&p->other,NULL,&p->aux,64);
   run(p,p->b,&p->in,&p->other,&p->aux,&p->out,8);
   if(!display(p))goto fail;
 }
 run(p,p->c,&p->in,NULL,NULL,&p->out,8);
 if(!display(p))goto fail;
 Tex tmp=p->other;p->other=p->in;p->in=tmp;valid=1;return 1;
 fail:drop(t);drop(a);return 0;
}
