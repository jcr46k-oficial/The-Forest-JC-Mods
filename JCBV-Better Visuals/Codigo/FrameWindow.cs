using System;
namespace JCBV {
    // 300 frame interval window and 60 short peak buckets, allocated only on demand.
    internal sealed class FrameWindow {
        internal const int N=300, Bars=60;
        readonly float[] samples=new float[N], scratch=new float[N];
        internal readonly float[] peaks=new float[Bars];
        int cursor, batch;
        float seconds,peak;
        internal int count;
        internal float fps, ms, low,p95;
        internal bool Add(float dt) {
            if(!(dt>0)||float.IsInfinity(dt))return false;
            float val=dt*1000f;
            samples[cursor]=val;
            cursor=(cursor+1)%N;
            if(count<N)count++;
            if(val>peak)peak=val;
            seconds+=dt;
            batch++;
            if(seconds<.25f)return false;
            fps=batch/seconds;
            ms=1000f*seconds/batch;
            Array.Copy(peaks,1,peaks,0,Bars-1);
            peaks[Bars-1]=peak;
            if(count>=100){
                Array.Copy(samples,scratch,count);
                Array.Sort(scratch,0,count);
                p95=scratch[(count*95+99)/100-1];
                int tail=(count+99)/100;
                float total=0f;
                for(int i=0;i<tail;i++)total+=scratch[count-1-i];
                low=1000f*tail/total;
            }
            seconds=0;peak=0;batch=0;
            return true;
        }
    }
}
