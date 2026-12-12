using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Text.RegularExpressions;

public sealed partial class Manager {
    const string FixedHash="45951EE649B42FF4FC0360CC113AA504FD68C34F5D7E028C133FDA267E4C4C02";
    const string FrameworkName="REFramework 01240";
    static string FrameworkPath(string dir){return Path.Combine(dir,"dinput8.dll");}
    static string RecoveryDir(string dir,int game){
        return Path.Combine(dir,@"reframework\data\WildsInputManager.backups","REFramework-"+appIds[game]);
    }
    static string HashFile(string path){
        if(!File.Exists(path))return "";
        using(var sha=SHA256.Create())
        using(var input=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
    }
    static string LatestFramework(string dir,int game){
        string folder=RecoveryDir(dir,game);
        if(!Directory.Exists(folder))return null;
        return Directory.EnumerateFiles(folder,"*.bak").Where(p=>Regex.IsMatch(Path.GetFileName(p),@"^\d{17}-[a-f0-9]{8}\.bak$"))
            .OrderByDescending(s=>s,StringComparer.Ordinal).FirstOrDefault();
    }
    void DeployFramework(string dir,int game,string expected,string restore){
        if(game!=edition||!SamePath(dir,root)||!IsGame(dir,game))throw new IOException(T("wrongFolder"));
        if(dirty)throw new IOException(T("unsaved"));
        if(!sandbox&&GameOpen(true))throw new IOException(T("exitGame"));
        string dest=FrameworkPath(dir),folder=RecoveryDir(dir,game);
        string old=HashFile(dest);
        if(old!=expected)throw new IOException(T("failed")+" · dinput8.dll");
        string wanted=FixedHash;
        if(restore==null&&old==FixedHash)return;
        if(restore!=null){
            if(old!=FixedHash||restore!=LatestFramework(dir,game))throw new IOException(T("failed"));
            wanted=File.ReadAllText(restore+".sha256").Trim();
            if(HashFile(restore)!=wanted)throw new IOException(T("failed")+" · SHA-256");
        }
        string token=Guid.NewGuid().ToString("N");
        string tmp=dest+"."+token+".tmp";
        string backup=Path.Combine(folder,DateTime.UtcNow.ToString("yyyyMMddHHmmssfff",System.Globalization.CultureInfo.InvariantCulture)+"-"+token.Substring(0,8)+".bak");
        bool replaced=false;
        try{
            using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                if(restore==null){
                    using(var payload=typeof(Manager).Assembly.GetManifestResourceStream("REFramework01240.gz"))
                    using(var reader=new GZipStream(payload,CompressionMode.Decompress))reader.CopyTo(output);
                }else using(var input=File.OpenRead(restore))input.CopyTo(output);
                output.Flush(true);
            }
            if(HashFile(tmp)!=wanted||HashFile(dest)!=old)throw new IOException(T("failed")+" · SHA-256");
            if(!sandbox&&GameOpen(true))throw new IOException(T("exitGame"));
            if(old.Length!=0){
                Directory.CreateDirectory(folder);
                File.WriteAllText(backup+".sha256",old);
                File.Replace(tmp,dest,backup);
            }else File.Move(tmp,dest);
            replaced=true;
            if(HashFile(dest)!=wanted||old.Length!=0&&HashFile(backup)!=old)throw new IOException(T("failed")+" · SHA-256");
        }catch{
            if(replaced){
                if(old.Length!=0&&File.Exists(backup))File.Replace(backup,dest,null);
                else if(old.Length==0&&HashFile(dest)==wanted)File.Delete(dest);
            }
            throw;
        }finally{
            if(File.Exists(tmp))File.Delete(tmp);
            if(!File.Exists(backup)&&File.Exists(backup+".sha256"))File.Delete(backup+".sha256");
        }
    }
    void FrameworkSection(StackPanel p,bool busy){
        if(!IsGame(root,edition))return;
        var dir=root;int game=edition;
        string current=HashFile(FrameworkPath(dir));
        bool ready=current==FixedHash;
        string previous=ready?LatestFramework(dir,game):null;
        var state=Text((ready?FrameworkName:"REFramework")+"    ·    "+T(ready?"reReady":current.Length==0?"missingRE":"reOther"),17,ready?"#DEFFA4":"#F8D994",true);
        state.ToolTip=Tip("SHA-256\n"+(current==""?FixedHash:current));
        state.Margin=new Thickness(0,1,0,6);p.Children.Add(state);
        if(ready&&previous==null)return;
        var action=ready?"reRestore":"reInstall";
        string path=previous??RecoveryDir(dir,game);
        var change=Btn(action,()=>{
            if(sandbox)return;
            string question=FrameworkName+"   ·   "+EditionLabel(game)+"\n"+FrameworkPath(dir)+"\n\n"+T("reNote")+"\n"+path+
                "\n\nSHA-256\n"+(previous==null?FixedHash:HashFile(previous));
            if(MessageBox.Show(this,question,T(action),MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return;
            DeployFramework(dir,game,current,previous);
            HidePanel();installState=InspectGame(root,edition);RefreshHeader();GamePanel();
        },!ready,false);
        if(!ready)change.Content=T(action)+"  01240";
        change.IsEnabled=!busy&&!dirty;
        change.ToolTip=Tip(T("reNote")+"\n"+path);
        change.Margin=new Thickness(0,0,0,10);p.Children.Add(change);
    }
    void TestFramework(){
        if(!sandbox)throw new InvalidOperationException();
        var dst=FrameworkPath(root);var old=HashFile(dst);
        if(File.ReadAllText(dst)!="keep")throw new Exception("unexpected framework fixture");
        try{DeployFramework(targets[1-edition],1-edition,old,null);throw new Exception("cross install");}catch(IOException){}
        try{DeployFramework(root,edition,"",null);throw new Exception("stale install");}catch(IOException){}
        DeployFramework(root,edition,old,null);
        string saved=LatestFramework(root,edition);
        if(HashFile(dst)!=FixedHash||saved==null||HashFile(saved)!=old)throw new Exception("backup");
        DeployFramework(root,edition,FixedHash,null);
        if(saved!=LatestFramework(root,edition))throw new Exception("idempotency");
        File.AppendAllText(saved,"x");
        try{DeployFramework(root,edition,FixedHash,saved);throw new Exception("bad backup");}catch(IOException){}
        if(HashFile(dst)!=FixedHash)throw new Exception("rollback");
        File.WriteAllText(saved,"keep");
        DeployFramework(root,edition,FixedHash,saved);
        if(HashFile(dst)!=old)throw new Exception("restore");
        File.Delete(dst);
        DeployFramework(root,edition,"",null);
        if(HashFile(dst)!=FixedHash)throw new Exception("new install");
        File.WriteAllText(dst,"keep");
    }
}
