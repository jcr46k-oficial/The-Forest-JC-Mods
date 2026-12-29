using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Globalization;

// Read-only comparison of equally sized, SDR, sRGB screenshots.
class Histograma {
    static readonly double[] linear=new double[256];
    static int Percent(int[] h,long pixels,double ratio){
        long n=0;
        for(int i=0;i<256;i++){n+=h[i];if(n>=pixels*ratio)return i;}
        return 255;
    }
    static int[] ReadImage(Bitmap b,string label){
        int w=b.Width,h=b.Height;
        long n=(long)w*h;
        var hist=new int[256];
        double sum=0;
        long black=0,white=0,saturated=0;
        BitmapData data=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try{
            byte[] row=new byte[w*4];
            for(int y=0;y<h;y++){
                Marshal.Copy(IntPtr.Add(data.Scan0,data.Stride*y),row,0,row.Length);
                for(int x=0;x<row.Length;x+=4){
                    int r=row[x+2],g=row[x+1],blue=row[x];
                    double l=.2126*linear[r]+.7152*linear[g]+.0722*linear[blue];
                    sum+=l;
                    double encoded=l<=.0031308?12.92*l:1.055*Math.Pow(l,1/2.4)-.055;
                    hist[Math.Min(255,Math.Max(0,(int)(encoded*255+.5)))]++;
                    if(r<=3&&g<=3&&blue<=3)black++;
                    if(r>=252&&g>=252&&blue>=252)white++;
                    if(r==255||g==255||blue==255)saturated++;
                }
            }
        }finally{b.UnlockBits(data);}
        Console.WriteLine("{0} Y media {1:F5} | P01/P50/P99 sRGB {2}/{3}/{4} | negros {5:F3}% blancos {6:F3}% canal a 255 {7:F3}%",
            label,sum/n,Percent(hist,n,.01),Percent(hist,n,.50),Percent(hist,n,.99),100.0*black/n,100.0*white/n,100.0*saturated/n);
        return hist;
    }
    static int Main(string[] args){
        try{
            for(int i=0;i<256;i++){double v=i/255.0;linear[i]=v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);}
            using(var a=new Bitmap(args[0]))
            using(var b=new Bitmap(args[1])){
                if(a.Size!=b.Size)throw new Exception("Las capturas deben tener la misma resolucion.");
                var before=ReadImage(a,"Antes");
                var after=ReadImage(b,"Despues");
                using(var s=new StreamWriter(new FileStream(args[2],FileMode.CreateNew,FileAccess.Write))){
                    s.WriteLine("nivel,antes,despues");
                    for(int i=0;i<256;i++)s.WriteLine(i+","+before[i]+","+after[i]);
                }
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }
}
