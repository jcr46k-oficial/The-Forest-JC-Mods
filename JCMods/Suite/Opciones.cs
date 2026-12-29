using System;
using System.IO;
using UnityEngine;
using TheForest.Items.Inventory;
using LP=TheForest.Utils.LocalPlayer;

public static partial class JCPlay {
    static string ModDirectory(){
        string location=typeof(JCPlay).Assembly.Location;
        string folder=String.IsNullOrEmpty(location)?Environment.CurrentDirectory:
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(location),@"..\.."));
        return Path.Combine(folder,"JCMods");
    }
    public static readonly string Home=ModDirectory();
    static readonly string[] keys={"JCBH","JCSM","JCL","JCRR","JCAS","JCMIC","JCQOL","JCBP","JCCR"};
    static readonly int[][] opts={new[]{0,1},new[]{0,1},new[]{0,1,2},new[]{0,1,2,3},new[]{0,10,15,30},new[]{1,2,3,5},new[]{0,1},new[]{0,1},new[]{0,1}};
    static readonly int[] flags={1,1,1,1,0,5,1,1,1};
    public static readonly bool Fast, QoL;
    static bool solo,live;
    static float now;
    static PlayerInventory owner;
    static JCPlay(){
        try {
            string file=Path.Combine(Home,"Opciones.ini");
            if(File.Exists(file))foreach(string line in File.ReadAllLines(file)){
                var pair=line.Split('=');
                if(pair.Length!=2)continue;
                int index=Array.IndexOf(keys,pair[0].Trim()), value;
                if(index>=0 && Int32.TryParse(pair[1],out value) && Array.IndexOf(opts[index],value)>=0)
                    flags[index]=value;
            }
        } catch(IOException){}
        catch(UnauthorizedAccessException){}
        LoadPerfConfig(); Fast=flags[7]!=0;
        QoL=flags[6]!=0;
    }
    public static void Tick(PlayerInventory player){
        if(!System.Object.ReferenceEquals(player,LP.Inventory))return;
        live=LP.Stats&&LP.Transform&&!LP.Stats.Dead;
        if(profile)Measure(); if(!live)return;
        solo=!BoltNetwork.isRunning;
        now=Time.realtimeSinceStartup; RestoreSupplies();
        if(!System.Object.ReferenceEquals(owner,player)){owner=player;ResetSave();}
        if(solo && LP.IsInWorld) {
            try{AutoTick();}
            catch(Exception e){ResetSave();Debug.LogWarning("JCAS "+e.Message);}
        }
    }
}
