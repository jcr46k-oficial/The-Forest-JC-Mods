using System;
using TheForest.Items;
public static partial class JCPlay {
    static readonly int[] extended={29,31,37,41,43,49,53,54,56,57,67,68,71,82,89,92,94,97,98,99,100,109,112,113,114,115,116,126,129,131,132,137,144,175,178,204,206,211,212,213,262,275,276,277,278,292,293,301,307};
    static readonly bool[] allowed=Whitelist();
    static bool[] Whitelist(){bool[] a=new bool[308];foreach(int id in extended)a[id]=true;return a;}
    static int Cap(int raw,int id,int factor){
        if(id<0||id>=allowed.Length||!allowed[id]||raw<2||raw>Int32.MaxValue/factor)return raw;
        if(id==57)raw=Math.Max(10,raw);
        return raw*factor;
    }
    public static int Scale(int raw,int id){return Cap(raw,id,flags[5]);}
    // A stale or unscaled limit must not override the actual base definition.
    // Only normalize upwards to the configured minimum, never scale the result twice.
    public static int Effective(int current,int id){
        if(id<0||id>=allowed.Length||!allowed[id]||current==Int32.MaxValue||current<0)return current;
        int raw=id==57?10:ItemDatabase.ItemById(id)._maxAmount;
        return Math.Max(current,Scale(raw,id));
    }
}