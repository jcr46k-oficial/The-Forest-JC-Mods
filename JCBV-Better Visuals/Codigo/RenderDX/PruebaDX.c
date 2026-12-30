#include "Render.c"
static unsigned pixels[1600*900];
static int readBack(Pipe *p,ID3D11Texture2D *t,int verify){
 D3D11_TEXTURE2D_DESC d;ID3D11Texture2D *copy=NULL;ID3D11Texture2D_GetDesc(t,&d);
 d.Usage=D3D11_USAGE_STAGING;d.BindFlags=0;d.CPUAccessFlags=D3D11_CPU_ACCESS_READ;
 TRY(ID3D11Device_CreateTexture2D(p->d,&d,NULL,&copy));
 ID3D11DeviceContext_CopyResource(p->ctx,RES(copy),RES(t));
 D3D11_MAPPED_SUBRESOURCE data;
 TRY(ID3D11DeviceContext_Map(p->ctx,RES(copy),0,D3D11_MAP_READ,0,&data));
 int bad=0;
 for(UINT y=0;y<d.Height;y++)for(UINT x=0;x<d.Width;x++){
  unsigned c=((unsigned*)((char*)data.pData+data.RowPitch*y))[x];
  int expected=verify>=0?verify:(int)((x+4)%32)*6+30;
  if(verify<0&&(x<32||x>=d.Width-32||y<16||y>=d.Height-16))continue;
  if(abs((int)(c&255)-expected)>2||(c>>24)!=255)bad++;
 }
 ID3D11DeviceContext_Unmap(p->ctx,RES(copy),0);drop(copy);
 if(verify<0)printf("GPU %ux%u desplazamiento 8 px, punto medio 4 px, errores %d\n",d.Width,d.Height,bad);else printf("GPU %ux%u expected %d invalid %d\n",d.Width,d.Height,verify,bad);return !bad;
 fail:drop(copy);return 0;
}
int main(int argc,char**argv){
 Pipe p={0};Tex src={0},dst={0};
 TRY(D3D11CreateDevice(NULL,argc>1?D3D_DRIVER_TYPE_WARP:D3D_DRIVER_TYPE_HARDWARE,NULL,0,NULL,0,D3D11_SDK_VERSION,&p.d,NULL,&p.ctx));
 int sizes[3]={85,80,70};
 for(int scale=0;scale<3;scale++){
 int iw=16*sizes[scale],ih=9*sizes[scale];printf("FSR %dx%d -> 1600x900\n",iw,ih);
 TRY(texture(&p,&src,iw,ih,RGBA,0));TRY(texture(&p,&dst,1600,900,RGBA,0));
 if(!Configure(src.t,dst.t,5))goto fail;
 for(int n=0;n<2;n++){
   int value=80+40*n;
   for(int i=0;i<1600*900;i++)pixels[i]=0xff000000|value*0x010101;
   ID3D11DeviceContext_UpdateSubresource(p.ctx,RES(src.t),0,NULL,pixels,iw*4,0);Draw(5);
   if(!readBack(&p,dst.t,value))goto fail;
 }
 Draw(0);clearTex(&src);clearTex(&dst);
 }
 TRY(setup(&p,1600,900,1600,900,1));
 for(int i=0;i<1600*900;i++)pixels[i]=0xff606060;
 ID3D11DeviceContext_UpdateSubresource(p.ctx,RES(p.in.t),0,NULL,pixels,1600*4,0);
 for(int i=0;i<1600*900;i++)pixels[i]=0xff545454;
 ID3D11DeviceContext_UpdateSubresource(p.ctx,RES(p.other.t),0,NULL,pixels,1600*4,0);
 run(&p,p.a,&p.in,&p.other,NULL,&p.aux,64);run(&p,p.b,&p.in,&p.other,&p.aux,&p.out,8);
 if(!readBack(&p,p.out.t,90))goto fail;
 run(&p,p.c,&p.in,NULL,NULL,&p.out,8);
 if(!readBack(&p,p.out.t,96))goto fail;
 // Eight pixel horizontal displacement, with a four pixel midpoint.
 for(int n=0;n<2;n++){
   for(int i=0;i<1600*900;i++) pixels[i]=0xff000000|(((i+8*n)%32)*6+30)*0x010101;
   ID3D11DeviceContext_UpdateSubresource(p.ctx,RES(n==0?p.in.t:p.other.t),0,NULL,pixels,1600*4,0);
 }
 run(&p,p.a,&p.in,&p.other,NULL,&p.aux,64);run(&p,p.b,&p.in,&p.other,&p.aux,&p.out,8);
 if(!readBack(&p,p.out.t,-1))goto fail;
 clearPipe(&p);return 0;
 fail:fprintf(stderr,"DX11 validation failed\n");return 1;
}
