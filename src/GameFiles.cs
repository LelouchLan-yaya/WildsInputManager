using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using Microsoft.Win32;

public sealed partial class Manager {
    static readonly string[] appIds={"2246340","3065170"};
    static readonly string[] gameDirs={baseDir,betaDir};
    static string PinKey(int i){return "game-"+appIds[i];}
    static string VdfField(string s,string key){
        var m=Regex.Match(s,"\""+key+"\"\\s+\"([^\"]+)\"",RegexOptions.IgnoreCase);
        return m.Success?m.Groups[1].Value.Replace(@"\\",@"\"):null;
    }
    static string SmallText(string path){
        try{if(File.Exists(path)&&new FileInfo(path).Length<4194304)return File.ReadAllText(path);}
        catch(Exception){}
        return "";
    }
    static string Manifest(string path,int i){
        return Path.GetFullPath(Path.Combine(path,@"..\..","appmanifest_"+appIds[i]+".acf"));
    }
    static bool SteamMatch(string path,int i){
        try{
            string text=SmallText(Manifest(path,i));
            var folder=VdfField(text,"installdir");
            return VdfField(text,"appid")==appIds[i] && !String.IsNullOrEmpty(folder) &&
                String.Equals(folder,gameDirs[i],StringComparison.OrdinalIgnoreCase) &&
                SamePath(path,Path.Combine(Path.GetDirectoryName(Manifest(path,i)),"common",folder));
        }catch(Exception){return false;}
    }
    // Both games use the same EXE name. Never infer the edition from that alone.
    static bool IsGame(string path,int i){
        try{
            if(String.IsNullOrWhiteSpace(path)||!Path.IsPathRooted(path))return false;
            var dir=new DirectoryInfo(path.TrimEnd('\\','/'));
            return dir.Name.Equals(gameDirs[i],StringComparison.OrdinalIgnoreCase)
                && File.Exists(Path.Combine(dir.FullName,gameExe));
        }catch(Exception){return false;}
    }
    static bool SteamRunning(int i){
        try{
            var state=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\Apps\"+appIds[i],"Running",0);
            return Convert.ToInt32(state)==1;
        }catch(Exception){return false;}
    }
    static string SteamHome(){
        try{return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;}
        catch(Exception){return null;}
    }
    static List<string> SteamLibraries(string steam){
        var libs=new List<string>();
        if(String.IsNullOrEmpty(steam))return libs;
        try{
            libs.Add(Path.GetFullPath(steam));
            var text=SmallText(Path.Combine(steam,@"steamapps\libraryfolders.vdf"));
            foreach(Match entry in Regex.Matches(text,"\"path\"\\s+\"([^\"]+)\"",RegexOptions.IgnoreCase)){
                string path=entry.Groups[1].Value.Replace(@"\\",@"\");
                if(Path.IsPathRooted(path)&&!libs.Contains(path,StringComparer.OrdinalIgnoreCase))libs.Add(path);
            }
        }catch(Exception){}
        return libs;
    }
    string OfflineDir(int i){return Path.Combine(home,"Offline",gameDirs[i]);}
    string FindGame(int i,string exeDir,List<string> libraries){
        string pin=Option(PinKey(i),"");
        if(IsGame(pin,i))return Path.GetFullPath(pin);
        var candidates=new List<string>();
        foreach(var lib in libraries){
            try{
                string dir=Path.GetFullPath(Path.Combine(lib,"steamapps","common",gameDirs[i]));
                if(IsGame(dir,i)&&SteamMatch(dir,i))return dir;
                candidates.Add(dir);
            }catch(Exception){}
        }
        if(IsGame(exeDir,i))return exeDir;
        if(IsGame(exeDir,1-i))candidates.Insert(0,Path.GetFullPath(Path.Combine(exeDir,"..",gameDirs[i])));
        return candidates.FirstOrDefault(path=>IsGame(path,i))??OfflineDir(i);
    }
    static readonly string[] scripts={"WildsInputManager.lua","WildsDirection.lua"};
    static string ScriptPath(string dir,string name){return Path.Combine(dir,@"reframework\autorun",name);}
    static byte[] Embedded(string name){
        using(var source=typeof(Manager).Assembly.GetManifestResourceStream(name))
        using(var mem=new MemoryStream()){
            if(source==null)throw new FileNotFoundException(name);
            source.CopyTo(mem);return mem.ToArray();
        }
    }
    static bool CurrentScript(string path,string name){
        if(!File.Exists(path))return false;
        var b=Embedded(name);
        return new FileInfo(path).Length==b.Length && File.ReadAllBytes(path).SequenceEqual(b);
    }
    static string ScriptState(string dir){
        try{
            int missing=scripts.Count(n=>!File.Exists(ScriptPath(dir,n)));
            if(missing>0)return missing==scripts.Length?"noScripts":"partialScripts";
            return scripts.All(n=>CurrentScript(ScriptPath(dir,n),n))?"scriptsReady":"otherScripts";
        }catch(IOException){return "failed";}catch(UnauthorizedAccessException){return "failed";}
    }
    static string InspectGame(string dir,int i){
        if(!IsGame(dir,i))return "missingGame";
        if(!File.Exists(Path.Combine(dir,"dinput8.dll")))return "missingRE";
        return ScriptState(dir);
    }
    // Stage both resources first, retain replaced Lua files outside autorun and
    // roll back a partial update. Existing settings and framework are never replaced.
    static void InstallFiles(string dir,int i,Layout initial){
        if(i!=edition||!IsGame(dir,i)||!SamePath(root,dir))throw new IOException(T("wrongFolder"));
        string state=InspectGame(dir,i);
        if(state!="noScripts"&&state!="partialScripts"&&state!="otherScripts"&&state!="scriptsReady")throw new IOException(T(state));
        var cfg=ConfigPath(dir);
        if(File.Exists(cfg)&&!ConfigMatches(Read(cfg)))throw new IOException(T("otherEdition"));
        string token=Guid.NewGuid().ToString("N");
        string backup=Path.Combine(dir,@"reframework\data\WildsInputManager.backups",DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+token.Substring(0,6));
        var pending=scripts.Where(n=>!CurrentScript(ScriptPath(dir,n),n)).ToArray();
        var done=new List<string>();
        Directory.CreateDirectory(Path.GetDirectoryName(ScriptPath(dir,scripts[0])));
        try{
            foreach(var n in pending){
                var dest=ScriptPath(dir,n);
                if(File.Exists(dest))Directory.CreateDirectory(backup);
                File.WriteAllBytes(dest+"."+token+".tmp",Embedded(n));
            }
            foreach(var n in pending){
                var dest=ScriptPath(dir,n);string tmp=dest+"."+token+".tmp";
                if(File.Exists(dest))File.Replace(tmp,dest,Path.Combine(backup,n));
                else File.Move(tmp,dest);
                done.Add(n);
            }
            if(InspectGame(dir,i)!="scriptsReady")throw new IOException(T("failed"));
            if(initial!=null&&!File.Exists(cfg)){
                // New installs only. Never replace settings supplied by the player.
                var temp=cfg+"."+token+".tmp";
                try{Save(temp,initial);File.Move(temp,cfg);}
                finally{if(File.Exists(temp))File.Delete(temp);}
            }
        }catch{
            foreach(var n in done){
                string dest=ScriptPath(dir,n),old=Path.Combine(backup,n);
                if(File.Exists(old))File.Copy(old,dest,true);
                else if(CurrentScript(dest,n))File.Delete(dest);
            }
            throw;
        }finally{
            foreach(var n in pending){
                var tmp=ScriptPath(dir,n)+"."+token+".tmp";
                if(File.Exists(tmp))File.Delete(tmp);
            }
        }
    }
}
