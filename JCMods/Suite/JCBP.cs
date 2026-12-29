using UnityEngine;
public static partial class JCPlay {
    // One cache per invocation, not shared between frames, cameras or actors.
    public static float Delta(ref float cached){
        if(!Fast || cached<0f)cached=Time.deltaTime;
        return cached;
    }
    public static float ClockTime(ref float cached){
        if(!Fast || cached<0f)cached=Time.time;
        return cached;
    }
    public static float Tooltip(float seconds){return QoL?seconds:.2f;}
}
