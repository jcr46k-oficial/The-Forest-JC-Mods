using UnityEngine;
using System;
using LP=TheForest.Utils.LocalPlayer;
using K=UnityEngine.Input;
using GameInput=TheForest.Utils.Input;

public static partial class JCPlay {
    static float nextBuild,nextTransfer,placeEnd;
    static Vector3 adjustment;
    static int placerId,ghostId;
    static bool Active(int i){return flags[i]!=0&&live&&solo&&LP.IsInWorld;}
    public static bool BuildButton(bool pressed){
        if(!Active(0))return pressed;
        float t=Time.time;
        if(pressed){nextBuild=t+.32f;return true;}
        if(t>=nextBuild&&GameInput.GetButton("Build")){nextBuild=t+.145f;return true;}
        return false;
    }
    public static float Turn(float turn){
        if(!Active(0))return turn;
        if(K.GetKeyDown(KeyCode.LeftBracket)||K.GetKeyDown(KeyCode.Keypad4))return -1f;
        if(K.GetKeyDown(KeyCode.RightBracket)||K.GetKeyDown(KeyCode.Keypad6))return 1f;
        return K.GetKey(KeyCode.LeftShift)?turn*.2f:turn;
    }
    public static Vector3 Precise(Vector3 start,KeepAboveTerrain placer){
        if(!Active(0)||!LP.Create||!LP.Create.CurrentGhost)return start;
        int id=placer.GetInstanceID(),ghost=LP.Create.CurrentGhost.GetInstanceID();
        if(id!=placerId||ghostId!=ghost||now>placeEnd){
            adjustment=Vector3.zero;placerId=id;ghostId=ghost;
        }
        placeEnd=now+.25f;
        if(K.GetKey(KeyCode.LeftAlt)){
            if(K.GetKeyDown(KeyCode.LeftArrow))adjustment.x-=.05f;
            if(K.GetKeyDown(KeyCode.RightArrow))adjustment.x+=.05f;
            if(K.GetKeyDown(KeyCode.UpArrow))adjustment.z+=.05f;
            if(K.GetKeyDown(KeyCode.DownArrow))adjustment.z-=.05f;
            if(K.GetKeyDown(KeyCode.Home))adjustment=Vector3.zero;
            adjustment.x=Mathf.Clamp(adjustment.x,-1,1);adjustment.z=Mathf.Clamp(adjustment.z,-1,1);
        }
        return start+adjustment;
    }
    public static bool Transfer(string action){
        bool down=GameInput.GetButtonDown(action);
        if(!Active(1)||!(K.GetKey(KeyCode.LeftControl)||K.GetKey(KeyCode.RightControl)))return down;
        float t=Time.time;
        if(down){nextTransfer=t+.27f;return true;}
        if(t>=nextTransfer && GameInput.GetButton(action)){nextTransfer=t+.13f;return true;}
        return false;
    }
    public static float Power(float cost){return flags[2]>0&&solo?cost*.75f:cost;}
    public static float Beam(float intensity){
        return flags[2]>0&&live&&LP.IsInCaves?intensity*(flags[2]==1?1.2f:1.4f):intensity;
    }
    public static Color Ambient(Color c){
        if(flags[2]>0&&live&&LP.IsInCaves){
            float extra=flags[2]==1?.026f:.05f;
            c.r+=extra;c.g+=extra;c.b+=extra;
        }
        return c;
    }
    public static bool Regrow(bool option){return solo&&flags[3]>0?true:option;}
    public static int TreeDivisor(int old){return !solo||flags[3]<2?old:(flags[3]==2?5:3);}
    public static float Gather(float n){return solo&&flags[3]>1?n*flags[3]:n;}
}
