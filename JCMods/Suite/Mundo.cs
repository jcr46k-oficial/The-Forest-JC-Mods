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
    public static float Power(float cost){return flags[2]>0&&solo?cost/3f:cost;}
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

public static partial class JCPlay {
    struct Supply {
        public TheForest.Items.World.PickUp item;
        public GameObject target;
        public float due;
    }
    static readonly System.Collections.Generic.List<Supply> supplies=new System.Collections.Generic.List<Supply>();
    static float nextSupply;
    // Unity invokes pickup selection on the main thread. Clear before any callbacks.
    static readonly System.Collections.Generic.List<TheForest.Items.World.PickUp> pickupBuffer =
        new System.Collections.Generic.List<TheForest.Items.World.PickUp>(4);
    static bool SinglePickup(GameObject target){
        try{
            target.GetComponentsInChildren<TheForest.Items.World.PickUp>(true,pickupBuffer);
            return pickupBuffer.Count==1;
        }finally{pickupBuffer.Clear();}
    }
    static bool CommonSupply(int id){
        switch(id){
            case 175: case 33: case 36: case 54: case 79: case 109:
            case 49: case 89: case 280: case 83: case 41: case 31:
            case 98: case 99: case 100:
                return true;
            default:return false;
        }
    }
    public static bool CavePickup(TheForest.Items.World.PickUp p){
        if(flags[8]==0 || BoltNetwork.isRunning || !LP.IsInCaves ||
           p.GetType()!=typeof(TheForest.Items.World.PickUp) || !CommonSupply(p._itemId) ||
           p._infinite || p._poolManagerDespawnCreature || p._useSkinAnimalRoutine ||
           p._spawnAfterPickupPrefab || p._spawnAfterPickupPrefab2 || p._fakeArrowPickup ||
           p._hideIfAlreadyOwned || p._destroyIfAlreadyOwned || p._bodyAutoCollect || p._unparentArrows)return false;
        var obj=p._destroyTarget;
        if(!obj || !obj.activeInHierarchy || !p.transform.IsChildOf(obj.transform))return false;
        var body=p.GetComponentInParent<Rigidbody>();
        if(body && !body.isKinematic)return false;
        if(!SinglePickup(obj))return false;
        p.GrabExit();
        p.Used=true;
        obj.SetActive(false);
        supplies.Add(new Supply{item=p,target=obj,due=Time.time+300f});
        return true;
    }
    static void RestoreSupplies(){
        if(supplies.Count==0)return;
        if(!solo){supplies.Clear();return;}
        float t=Time.time;
        if(t<nextSupply && nextSupply-t<=1f)return;
        nextSupply=t+1f;
        bool inside=LP.IsInCaves;
        for(int i=supplies.Count-1;i>=0;i--){
            Supply s=supplies[i];
            if(!s.target || !s.item){supplies.RemoveAt(i);continue;}
            if(inside && t<s.due && !s.target.activeSelf)continue;
            supplies.RemoveAt(i);
            s.item.Used=false;
            if(!s.target.activeSelf)s.target.SetActive(true);
        }
    }
}
