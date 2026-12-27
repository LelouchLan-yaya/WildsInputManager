using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;

public sealed partial class Manager {
    const string baseDir="MonsterHunterWilds", betaDir="MonsterHunterWildsBetatest";
    const string gameExe="MonsterHunterWilds.exe";
    static readonly string[] targets=new string[2];
    static int edition;
    static string EditionName{get{return edition==0?"Wilds":"Ascendance";}}
    static string root{get{return targets[edition];}}
    static string file{get{return ConfigPath(root);}}
    static string ConfigPath(string path){return Path.Combine(path,@"reframework\data\WildsInputManager.json");}
    static bool SamePath(string a,string b){return String.Equals(Path.GetFullPath(a),Path.GetFullPath(b),StringComparison.OrdinalIgnoreCase);}
    bool changingEdition,sandbox;
    string autoCode;
    string LibraryKey{get{return edition==0?"library":"library-beta";}}
    static int RunningEdition(){
        int found=-1;
        foreach(var p in Process.GetProcessesByName("MonsterHunterWilds")){
            using(p)try{
                string exe=p.MainModule.FileName;
                for(int i=0;i<2;i++)if(SamePath(exe,Path.Combine(targets[i],gameExe))){
                    if(found>=0&&found!=i)return -1;
                    found=i;
                }
            }catch(Exception){}
        }
        if(found<0){
            bool wilds=SteamRunning(0),asc=SteamRunning(1);
            if(wilds!=asc)return wilds?0:1;
        }
        return found;
    }
    static bool ConfigMatches(Layout l){
        return String.IsNullOrEmpty(l.edition)?edition==0:l.edition==EditionName;
    }
    static bool PathReserved(string path){
        return targets.Any(r=>new[]{ConfigPath(r),ConfigPath(r)+".bak",Path.ChangeExtension(ConfigPath(r),"status.json"),
            Path.ChangeExtension(ConfigPath(r),"paddles.json"),Path.ChangeExtension(ConfigPath(r),"combo.json"),Path.ChangeExtension(ConfigPath(r),"dive.json"),Path.ChangeExtension(ConfigPath(r),"turns.status.json"),Path.ChangeExtension(ConfigPath(r),"moves.json")}.Any(x=>SamePath(x,path)));
    }
    void InitEditions(string test){
        sandbox=test!=null;
        if(sandbox){
            targets[0]=Path.Combine(test,baseDir);targets[1]=Path.Combine(test,betaDir);edition=0;
            return;
        }
        var libraries=SteamLibraries(SteamHome());
        string here=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory).FullName.TrimEnd(Path.DirectorySeparatorChar);
        for(int i=0;i<2;i++)targets[i]=FindGame(i,here,libraries);
        int running=RunningEdition();
        int last=Option("edition",IsGame(here,1)?"1":"0")=="1"?1:0;
        if(!IsGame(targets[last],last)&&IsGame(targets[1-last],1-last))last=1-last;
        edition=running>=0?running:last;
    }
    string ReadEdition(){
        installState=InspectGame(root,edition);
        autoCode=Detect(Manifest(root,edition),CultureInfo.CurrentUICulture.Name);
        var d=sandbox?home:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Wilds Input Manager");
        folder=Option(LibraryKey,Path.Combine(d,edition==0?"Profiles":"Ascendance"));
        selectedFile=null;
        try{
            bool exists=File.Exists(file);
            data=exists?Read(file):NewButtons(0);
            if(!exists){data.edition=EditionName;if(edition==1&&installState=="missingGame")data.enabled=false;}
            if(!ConfigMatches(data))throw new IOException(T("otherEdition"));
        }catch(Exception){data=Preset(null);data.enabled=false;return "disabled";}
        return "tip";
    }
    bool Linked(){return installState=="scriptsReady";}
    void ReloadTarget(){
        light.Stop();weapon=-1;dirty=false;
        string note=ReadEdition();ConfigureExtras();
        Palette(edition==1);
        displayCode=null;
        Localize(languages.SelectedIndex);
        UpdateView(note,false);
    }
    void ChangeEdition(int next){
        if(changingEdition||next<0||next>1||next==edition)return;
        changingEdition=true;
        try{
            if(dirty&&!sandbox&&!ConfirmClose())return;
            edition=next;
            ReloadTarget();
            Remember("edition",edition.ToString(CultureInfo.InvariantCulture));
            if(!sandbox&&IsLoaded)DeviceFirst(false);
        }finally{changingEdition=false;}
    }
    void TestEditions(){
        if(!sandbox)throw new Exception("test only");
        ChangeEdition(0);
        var old=data;var scope=weapon;bool pending=dirty;
        try{
            data=Preset("CREATE");SetTurn("wp03.cMikiriSlash",97);
            Save(file,data);string firstPath=file;
            var a=File.ReadAllText(file);
            string lib=folder;
            ChangeEdition(1);
            if(!blue||edition!=1||SamePath(firstPath,file)||folder==lib||!Reserved(firstPath)||ConfigMatches(Read(firstPath))||!ConfigMatches(data)||!File.Exists(file)&&(!data.share||data.enabled))throw new Exception("edition isolation");
            data=Preset(null);data.style=1;data.enabled=false;
            Save(file,data);string secondPath=file;
            if(Read(secondPath).edition!="Ascendance"||File.ReadAllText(firstPath)!=a||Read(secondPath).turns!=null)throw new Exception("beta save");
            ChangeEdition(0);
            if(blue||edition!=0||file!=firstPath||data.style!=0||TurnValue("wp03.cMikiriSlash")!=97||!Reserved(secondPath))throw new Exception("base restore");
            ChangeEdition(1);
            if(!blue||file!=secondPath||data.style!=1||data.enabled||TurnValue("wp03.cMikiriSlash")!=-100)throw new Exception("beta restore");
            var path=Path.ChangeExtension(file,"moves.json");
            SelectPage("all");
            if(entries.Count!=82||EditorIndex(51)!=77||EditorIndex(59)!=83||EditorIndex(85)!=75)throw new Exception("beta mapping");
            SelectPage("boost");
            if(entries.Count!=5||!entries.ContainsKey(82)||entries.ContainsKey(83))throw new Exception("boost actions");
            int lang=languages.SelectedIndex;languages.SelectedIndex=1;
            RenderTest(home,"boost");languages.SelectedIndex=lang;
            SelectPage("frequent");
            data=Preset("CREATE");
            foreach(var item in RealActions().Where(Writable))Assign(data,item,"L1",1);
            if(!ValidExtras(data)||data.weapons["wp03"].Count<70)throw new Exception("beta actions");
            data=Read(file);BuildList();
            var cache=new Catalog{schema=1,edition="Wilds",weapons=new Dictionary<string,Record>{{"wp03",new Record()}}};
            File.WriteAllText(path,json.Serialize(cache));
            if(MoveCatalog().weapons.Count!=0)throw new Exception("base data leaked into beta");
            cache.edition="Ascendance";
            var legacy=json.Serialize(new {schema=1,edition=cache.edition,weapons=new {wp03=new {actors=new Dictionary<string,MoveInfo>{{"wp03.cTestMove",new MoveInfo{id=123,mode=2,cat=2,idx=0,deg=60}}}}}});
            File.WriteAllText(path,legacy);
            if(MoveCatalog().weapons.Count!=1)throw new Exception("local cache lost");
            weapon=1;DirectionPage();screen.UpdateLayout();
            ControlsOf<System.Windows.Controls.Button>(overlay).Single(b=>b.Name=="AdvancedFilter").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));screen.UpdateLayout();
            if(CatalogTimings().Any(t=>t.Tag as string=="wp03.cTestMove"))throw new Exception("cache expanded the catalog");
            HidePanel();File.Delete(path);
            ChangeEdition(0);
        }finally{
            data=old;weapon=scope;dirty=pending;UpdateView("tip",false);
        }
    }
}
