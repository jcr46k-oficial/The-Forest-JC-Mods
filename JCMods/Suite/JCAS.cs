using System;
using System.IO;
using UnityEngine;
using LP=TheForest.Utils.LocalPlayer;
using Slots=TheForest.Utils.SaveSlotUtils;
public static partial class JCPlay {
    // Only the duration of the synchronous checkpoint runs with a local target.
    public static string Stage;
    static float nextCopy;
    static string SlotKey(){
        string s=Slots.GetLocalSlotPath();
        if(String.IsNullOrEmpty(s))throw new IOException("Sin ranura");
        var slot=new DirectoryInfo(s);
        string key=slot.Parent.Parent.Name+"_"+slot.Parent.Name+"_"+slot.Name;
        foreach(char c in Path.GetInvalidFileNameChars())key=key.Replace(c,'_');
        return key;
    }

    static void ResetSave(){nextCopy=Time.realtimeSinceStartup+60*flags[4];}
    static bool Available(){
        return solo && !BoltNetwork.isRunning && LP.IsInWorld && !LP.IsInOverlookArea &&
            !LP.IsInEndgame && LP.Stats && !LP.Stats.Dead && LP.Stats.Health>0 &&
            LP.Inventory && LP.Inventory.ItemFilter==null &&
            !LevelSerializer.IsSuspended && Time.timeScale>.95f &&
            (!LP.Create || !LP.Create.CurrentGhost) && !StageActive();
    }
    static bool StageActive(){return Stage!=null;}
    static void AutoTick(){
        bool requested=UnityEngine.Input.GetKeyDown(KeyCode.F9);
        if(!requested && (flags[4]==0||now<nextCopy))return;
        if(!Available())return;
        ResetSave();
        string id=SlotKey();
        string parent=Path.Combine(Path.Combine(Home,"Guardados"),id);
        Directory.CreateDirectory(parent);
        string folder=Path.Combine(parent,"Pendiente-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try{
            Stage=folder+Path.DirectorySeparatorChar;
            if(!String.Equals(Slots.GetLocalSlotPath(),Stage,StringComparison.Ordinal) || LevelSerializer.IsSuspended)
                throw new IOException("Destino no aislado");
            LevelSerializer.Checkpoint();
            Slots.SaveGameDifficulty();
        }finally{Stage=null;}
        Publish(parent,folder);
    }
    static void Publish(string parent,string folder){
        string[] files={"__RESUME__","info","difficulty"};
        foreach(var name in files){
            var f=new FileInfo(Path.Combine(folder,name));
            if(!f.Exists||f.Length<(name=="__RESUME__"?128:1))throw new IOException("Copia incompleta. Se conservan las anteriores.");
        }
        string chosen=null;
        DateTime oldest=DateTime.MaxValue;
        for(int j=1;j<=3;j++){
            string path=Path.Combine(parent,"Copia"+j);
            if(!Directory.Exists(path)){chosen=path;break;}
            var stamp=File.GetLastWriteTimeUtc(Path.Combine(path,"__RESUME__"));
            if(stamp<oldest){chosen=path;oldest=stamp;}
        }
        if(chosen==null)throw new IOException("Sin destino");
        string backup=folder+"-prev";
        if(Directory.Exists(chosen))Directory.Move(chosen,backup);
        try{Directory.Move(folder,chosen);}
        catch{if(Directory.Exists(backup)&&!Directory.Exists(chosen))Directory.Move(backup,chosen);throw;}
        if(Directory.Exists(backup)){
            foreach(string name in files)File.Delete(Path.Combine(backup,name));
            if(Directory.GetFileSystemEntries(backup).Length==0)Directory.Delete(backup);
        }
    }
}
