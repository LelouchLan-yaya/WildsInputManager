using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using WildsUI;
public sealed partial class Manager {
    void TestPageCache(){
        bool pending=dirty;
        var snapshot=json.Serialize(data);
        var all=visiblePage;
        rowViewport.ScrollToEnd();screen.UpdateLayout();
        if(!rows.Last().IsDescendantOf(screen)||rows.Last().ActualHeight<1)throw new Exception("last action missing");
        SelectPage("frequent");screen.UpdateLayout();
        var old=entries[0];
        var index=old.SelectedIndex;
        int next=index==6?4:6;
        old.SelectedIndex=next;
        SelectPage("all");screen.UpdateLayout();
        if(visiblePage!=all||entries[0].SelectedIndex!=next||
            rowViewport.VerticalOffset>.5||!entries[0].IsDescendantOf(screen))throw new Exception("stale action list");
        // A hidden selector must never change the active page.
        old.SelectedIndex=index;
        if(entries[0].SelectedIndex!=next||Effective(data,0,weapon)!=VisibleChoices(0)[next])throw new Exception("hidden selector changed layout");
        entries[0].SelectedIndex=index;
        SelectPage("frequent");screen.UpdateLayout();
        if(entries[0].SelectedIndex!=index)throw new Exception("stale favorite");
        data=json.Deserialize<Layout>(snapshot);dirty=pending;UpdateView("tip",false);SelectPage("all");
    }
    void TestBuffer(string dir){
        data=Preset("CREATE");weapon=-1;UpdateView("tip",false);
        if(chord.IsChecked==true||chordLine.Visibility!=Visibility.Collapsed||data.comboMs!=40)throw new Exception("default buffer");
        chord.IsChecked=true;chord.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        if(!data.comboBuffer||chordLine.Visibility!=Visibility.Visible||chordDelay.Value!=40)throw new Exception("buffer toggle");
        SelectPage("frequent");RenderTest(dir,"combo-"+edition);
        if(data.diveGrace||data.diveMs!=120||diveLine.Visibility!=Visibility.Collapsed)throw new Exception("default dive");
        dive.IsChecked=true;dive.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        if(!data.diveGrace||diveLine.Visibility!=Visibility.Visible||diveDelay.Value!=120)throw new Exception("dive toggle");
        diveDelay.Value=150;RenderTest(dir,"dive-"+edition);
        chordDelay.Value=65;UseSlot(0);UseSlot(1);
        string path=Path.Combine(dir,"buffer-"+edition+".json");
        Save(path,data);var saved=Read(path);
        if(!saved.diveGrace||saved.diveMs!=150||!saved.comboBuffer||saved.comboMs!=65)throw new Exception("buffer scope");
        File.WriteAllText(path,File.ReadAllText(path).Replace("\"comboMs\":65","\"comboMs\":101"));
        try{Read(path);throw new Exception("invalid buffer accepted");}catch(IOException){}
        File.WriteAllText(path,json.Serialize(saved).Replace("\"diveMs\":150","\"diveMs\":260"));
        try{Read(path);throw new Exception("invalid dive accepted");}catch(IOException){}
        File.WriteAllText(path,json.Serialize(saved).Replace("\"diveGrace\":true,","").Replace("\"diveMs\":150,","").Replace("\"comboBuffer\":true,","").Replace("\"comboMs\":65,",""));
        var legacy=Read(path);
        if(legacy.diveGrace||legacy.diveMs!=120||legacy.comboBuffer||legacy.comboMs!=40)throw new Exception("legacy buffer");
        data.enabled=false;UpdateView("tip",false);
        if(dive.IsEnabled||diveLine.Visibility!=Visibility.Collapsed||chord.IsEnabled||chordLine.Visibility!=Visibility.Collapsed)throw new Exception("inactive buffer");
        data=legacy;UpdateView("tip",false);
    }
    void TestSharing(){
        if((locale=="zh-hans"||locale=="zh-hant")&&(EditionLabel(0)!="荒野"||EditionLabel(1)!="凌越"))throw new Exception("edition names");
        if(RowLabel(29,"combat")!=T("n14")||NameOf(32)!=T("cancelAction"))throw new Exception("drawn labels");
        if(!SectionIds("all").OrderBy(i=>i).SequenceEqual(Enumerable.Range(0,RowCount))||
           SectionIds("frequent").Contains(50)||!SectionIds("pet").Contains(50)||
           SectionIds("pet").Contains(77)!=(edition==1)||sections.Contains("boost")!=(edition==1))
            throw new Exception("category coverage");
        data=Preset(null);data.style=0;UpdateView("tip",false);
        if(problems.Count!=0||conditional.Count!=0)throw new Exception("default sharing flagged");
        foreach(int a in RealActions().Where(Writable))foreach(int b in RealActions().Where(Writable)){
            if(a>=b||!Overlap(native[a],native[b]))continue;
            if(CompareUsage(a,b,"L2","L2")!=Usage.Native)throw new Exception("moved native pair "+a+"/"+b);
        }
        if(CompareUsage(0,1,"L2","L2")!=Usage.Conflict||CompareUsage(0,20,"L2","L2")!=Usage.Separate||
           CompareUsage(34,14,"BOTH","CREATE")!=Usage.Conflict||CompareUsage(34,14,"TOUCH","CREATE")!=Usage.None)
           throw new Exception("shared button classification");
        if(edition==1){
            data=Preset("CREATE");UpdateView("tip",false);
            if(problems.Count!=0||conditional.Count!=2||issues.ContainsKey(0)||!ApproveChanges())throw new Exception("Boost should be advisory");
            if(!sharedNotes[0].Any(s=>s.Contains(T("sameButton")))||CompareUsage(78,82,"N","N")!=Usage.Native||
               CompareUsage(80,81,"E","E")!=Usage.Conflict)throw new Exception("Boost pairs");
            Assign(data,1,"R1",1);
            var notes=new System.Collections.Generic.List<string>();
            DetectProblems(1,notes,false);
            if(!notes.Any(s=>s.Contains(names[0])&&s.Contains(names[1])))throw new Exception("weapon conflict missed");
            Assign(data,1,Effective(data,1),1);notes.Clear();DetectProblems(1,notes,false);
            if(notes.Count!=0)throw new Exception("weapon inheritance conflict");
        }
    }
    void TestPresetPair(string dir){
        if(!sandbox)throw new Exception("test only");
        languages.SelectedIndex=1;
        if(presets.Length!=2)throw new Exception("unexpected presets");
        for(int g=0;g<2;g++){
            ChangeEdition(g);weapon=-1;TestSharing();TestBuffer(dir);
            string saved=File.ReadAllText(file);
            var lib=folder;
            foreach(var s in byType){
                data=Preset(null);data.style=s;UpdateView("tip",false);
                if(slots.Any(x=>x.map!=null||x.name!=null))throw new Exception("slot leak");
                UseSlot(1);
                if(Effective(data,14)!=(HasTouch(s)?"CREATE":"E")||
                   Effective(data,34)!=(HasTouch(s)?"TOUCH":"BOTH")||Effective(data,10)!="L3"||
                   Effective(data,0)!="R1"||Effective(data,1)!="L1"||Effective(data,7)!="W"||Effective(data,31)!="S"||
                   !Safe(data)||!ValidExtras(data)||data.turns!=null)throw new Exception("new layout "+s+" "+json.Serialize(data));
                if(!HasTouch(s)&&(!issues.ContainsKey(14)||NeedsConversion(data)))throw new Exception("wheel warning");
                Save(Path.Combine(dir,"new-"+g+"-"+IconType(s)+".json"),data);
                if(s==4&&g==0){RenderTest(dir,"xbox");EditSlot(1);RenderTest(dir,"slot");HidePanel();}
                SetTurn("wp03.cMikiriSlash",42);Assign(data,7,"L2",1);
                Assign(data,7,"R2",-1);WriteSlot(1,"Custom "+s,true,false);WriteSlot(1,"Custom B",false,false);
                UseSlot(0);
                if(!MatchButtons(data,Preset(null),-1)||TurnValue("wp03.cMikiriSlash")!=42||Effective(data,7,1)!="L2")throw new Exception("original scope");
                WriteSlot(0,"Custom A",true,false);
                UseSlot(1);if(Effective(data,7)!="R2"||SlotName(1)!="Custom B")throw new Exception("rename/update");
                if(folder!=lib||File.ReadAllText(file)!=saved)throw new Exception("slot mutated user library");
            }
            foreach(var s in byType){
                data=Preset(null);data.style=s;UpdateView("tip",false);
                if(SlotName(0)!="Custom A"||SlotName(1)!="Custom B")throw new Exception("slot names");
                WriteSlot(0,"",false,true);WriteSlot(1,"",false,true);
                if(!MatchButtons(templates[1],NewButtons(s),-1)||!MatchButtons(templates[0],Preset(null),-1))throw new Exception("restore slot");
            }
        }
        ChangeEdition(0);ReloadTarget();
        DirectionPage();RenderTest(dir,"recommend");
        if(ControlsOf<CheckBox>(overlay).Any(b=>b.Tag is string&&b.IsChecked==true))throw new Exception("recommendations mutated settings");
        HidePanel();
    }
    void TestSetupActions(int game){
        if(!sandbox||game!=edition||File.Exists(file))throw new Exception("setup fixture");
        string dll=FrameworkPath(root),first=ScriptPath(root,scripts[0]),second=ScriptPath(root,scripts[1]);
        if(File.ReadAllText(dll)!="keep")throw new Exception("unexpected framework");
        File.Delete(dll);
        RefreshInstallation();
        if(installState!="missingRE"||message.Text!=T("missingRE")||!setupAction.Content.ToString().Contains(T("installRE")))throw new Exception("framework action");
        setupAction.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        RenderTest(home,"setup-framework-"+game);
        if(ControlsOf<CheckBox>(overlay).Single(b=>b.Name=="WithScripts").IsChecked!=true)throw new Exception("missing bundle");
        HidePanel();
        Directory.CreateDirectory(second);
        try{SetupComponents(root,game,"",null,true);throw new Exception("broken install accepted");}
        catch(IOException){}catch(UnauthorizedAccessException){}
        if(File.Exists(first)||File.Exists(dll)||File.Exists(file))throw new Exception("failed setup left partial install");
        Directory.Delete(second);
        dirty=true;
        var pending=json.Serialize(data);
        SetupComponents(root,game,"",null,true);
        FinishSetup();
        if(!Linked()||!dirty||pending!=json.Serialize(data)||File.Exists(file)||HashFile(dll)!=FixedHash)throw new Exception("dirty bundle");
        File.WriteAllText(dll,"keep");
        File.Delete(second);
        RefreshInstallation();
        if(installState!="partialScripts"||!setupAction.Content.ToString().Contains(T("updateLua")))throw new Exception("partial action");
        File.WriteAllBytes(second,Embedded(scripts[1]));
        File.WriteAllText(first,"old script");
        UpdateView("tip",false);
        RefreshInstallation();
        if(installState!="otherScripts"||message.Text!=T("otherScripts")||setupAction.Visibility!=Visibility.Visible)throw new Exception("wrong version note");
        SetNote(()=>T("offline"));
        if(!message.Text.Contains(T("otherScripts"))||message.Text.Contains(T("noScripts")))throw new Exception("misleading offline note");
        RenderTest(home,"setup-update-"+game);
        setupAction.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        RenderTest(home,"setup-panel-"+game);
        var update=ControlsOf<Button>(overlay).Single(b=>b.Name=="InstallScripts");
        if(!update.IsEnabled||update.Content.ToString()!=T("updateLua"))throw new Exception("update not available");
        update.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!Linked()||!dirty||pending!=json.Serialize(data)||File.Exists(file)||File.ReadAllText(dll)!="keep"||
           setupAction.Visibility!=Visibility.Collapsed||!message.Text.Contains(T("unsaved")))throw new Exception("update changed settings");
        File.Delete(first);File.Delete(second);
        dirty=false;ReloadTarget();
        if(installState!="noScripts"||message.Text!=T("noScripts")||!setupAction.Content.ToString().Contains(T("installLua")))throw new Exception("install action");
    }
    void TestGameHub(){
        if(!sandbox)throw new Exception("test only");
        var path=Path.Combine(home,"Libraries-"+Guid.NewGuid().ToString("N").Substring(0,6));
        var libs=new[]{Path.Combine(path,"Steam"),Path.Combine(path,"第二个库")};
        for(int i=0;i<2;i++){
            string dir=Path.Combine(libs[i],"steamapps","common",gameDirs[i]);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir,gameExe),"stand-in");
            File.WriteAllText(Manifest(dir,i),"\"appid\" \""+appIds[i]+"\"\n\"installdir\" \""+gameDirs[i]+"\"");
            if(!SteamMatch(dir,i)||SteamMatch(dir,1-i)||IsGame(dir,1-i)||InspectGame(dir,i)!="missingRE")throw new Exception("ID guard");
            File.WriteAllText(Path.Combine(dir,"dinput8.dll"),"keep");
        }
        File.WriteAllText(Path.Combine(libs[0],"steamapps","libraryfolders.vdf"),"\"path\"  \""+libs[1].Replace(@"\",@"\\")+"\"");
        var paths=SteamLibraries(libs[0]);
        if(paths.Count!=2)throw new Exception("libraries");
        for(int i=0;i<2;i++){
            targets[i]=FindGame(i,home,paths);
            if(!SteamMatch(targets[i],i))throw new Exception("auto-detect "+i);
        }
        languages.SelectedIndex=1;
        for(int i=0;i<2;i++){
            if(i!=edition)editionButtons[i].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            else ReloadTarget();
            if(installState!="noScripts"||edition!=i||data.edition!=EditionName||!data.enabled)throw new Exception("switch");
            TestFramework();TestSetupActions(i);GamePanel();RenderTest(home,"install"+i);HidePanel();
            InstallFiles(root,i,data);ReloadTarget();
            if(!Linked()||!ConfigMatches(Read(file)))throw new Exception("install");
            var rev=Save(file,data);
            var probe=Path.Combine(home,"export-no-revision.json");
            if(Save(probe,data)!=null||File.ReadAllText(probe).Contains("revision"))throw new Exception("library save emitted live event");
            string padStatus=Path.ChangeExtension(file,"status.json"),turnStatus=Path.ChangeExtension(file,"turns.status.json");
            if(!PathReserved(turnStatus)||!PathReserved(padStatus)||!File.ReadAllText(file).Contains(rev))throw new Exception("live tracking");
            var receipt=new Receipt{edition=EditionName,revision=rev,state="active"};
            File.WriteAllText(padStatus,json.Serialize(receipt));
            File.WriteAllText(turnStatus,"{");
            if(LiveResult(file,EditionName,rev)!=null)throw new Exception("premature success");
            File.WriteAllText(turnStatus,json.Serialize(receipt));
            if(LiveResult(file,EditionName,rev)!="hotOK"||LiveResult(file,EditionName,"old")!=null||LiveResult(file,"wrong",rev)!=null)throw new Exception("ack");
            if(LiveResult(file,EditionName,rev,40)!="hotBuffer")throw new Exception("old script reported buffer");
            receipt.comboMs=40;File.WriteAllText(padStatus,json.Serialize(receipt));
            if(LiveResult(file,EditionName,rev,40)!="hotOK"||LiveResult(file,EditionName,rev,65)!="hotBuffer")throw new Exception("buffer ack");
            if(LiveResult(file,EditionName,rev,40,120)!="hotBuffer")throw new Exception("missing dive ack");
            receipt.diveMs=120;File.WriteAllText(padStatus,json.Serialize(receipt));
            if(LiveResult(file,EditionName,rev,40,120)!="hotOK")throw new Exception("dive ack");
            receipt.diveMs=0;receipt.bufferError="timer";File.WriteAllText(padStatus,json.Serialize(receipt));
            if(LiveResult(file,EditionName,rev,40)!="hotBuffer")throw new Exception("missed buffer failure");
            receipt.state="error";File.WriteAllText(turnStatus,json.Serialize(receipt));
            if(LiveResult(file,EditionName,rev)!="hotTurns")throw new Exception("missed turn failure");
            receipt.rejectedRevision="rejected";File.WriteAllText(padStatus,json.Serialize(receipt));
            if(LiveResult(file,EditionName,"rejected")!="hotFailed"||LiveResult(file,EditionName,rev)!="hotFailed")throw new Exception("missed rejection");
            var prev=File.ReadAllBytes(file);
            string first=ScriptPath(root,scripts[0]),second=ScriptPath(root,scripts[1]);
            File.WriteAllText(first,"old");File.Delete(second);Directory.CreateDirectory(second);
            try{InstallFiles(root,i,data);throw new Exception("rollback not triggered");}catch(IOException){}catch(UnauthorizedAccessException){}
            if(File.ReadAllText(first)!="old"||!prev.SequenceEqual(File.ReadAllBytes(file)))throw new Exception("rollback");
            Directory.Delete(second);
            InstallFiles(root,i,Preset(null));InstallFiles(root,i,Preset(null));
            if(!prev.SequenceEqual(File.ReadAllBytes(file))||File.ReadAllText(Path.Combine(root,"dinput8.dll"))!="keep")throw new Exception("overwrite");
            if(!Directory.GetFiles(Path.Combine(root,@"reframework\data\WildsInputManager.backups"),scripts[0],SearchOption.AllDirectories).Any(f=>File.ReadAllText(f)=="old"))throw new Exception("backup");
            try{InstallFiles(targets[1-i],1-i,data);throw new Exception("cross-write");}catch(IOException){}
            ReloadTarget();GamePanel();RenderTest(home,"game"+i);HidePanel();
            DevicePanel(true);
            RenderTest(home,"devices"+i);
            var choices=ControlsOf<Button>(overlay).Where(b=>b.Name.StartsWith("Device")).ToList();
            if(choices.Count!=5)throw new Exception("device count");
            choices[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(initialDevice||data.style!=0||dirty||!data.share)throw new Exception("PS5");
            foreach(int s in byType){
                data=Preset("CREATE");Assign(data,1,"TOUCH",1);
                if(!Adapt(data,s)||data.style!=s||!ValidExtras(data)||!Safe(data))throw new Exception("adapt");
                UpdateView("tip",false);
                if(HasTouch(s)!=VisibleChoices(0).Contains("TOUCH")||KeyLabel("CREATE")!=(HasTouch(s)?"SHARE":auxNames[s])||
                    Effective(data,34)!=(HasTouch(s)?"TOUCH":"BOTH")||Effective(data,14)!=(HasTouch(s)?"CREATE":"E")||
                    (!HasTouch(s)&&NeedsConversion(data)))throw new Exception("touch");
                var profile=Path.Combine(home,"pad"+i+"-"+IconType(s)+".json");Save(profile,data);
                if(Read(profile).style!=s||!ConfigMatches(Read(profile)))throw new Exception("device export");
                RenderTest(home,"pad"+i+"-"+IconType(s));
                if(s==3&&i==1)RenderOptions(home,entries[0],"pad-choices");
                foreach(int id in RealActions().Where(Writable)){
                    if(!VisibleChoices(id).Contains(ViewBinding(id,Effective(data,id))))throw new Exception("button missing "+s+"/"+id);
                }
                if(!PadSymbol(s,0).IsFrozen||entries[0].SelectedItem.ToString()!=Label("R1")||
                    entries[1].SelectedItem.ToString()!=Label("L1")||entries[34].SelectedItem.ToString()!=(HasTouch(s)?T("pad"):auxNames[s]))throw new Exception("legend "+s);
            }
            if(!prev.SequenceEqual(File.ReadAllBytes(file)))throw new Exception("silent write");
        }
        ChangeEdition(0);RenderTest(home,"unified");
        ChangeEdition(1);RenderTest(home,"unified-beta");
        SelectPage("all");RenderTest(home,"all-asc");
        if(entries.Count!=82||!entries.ContainsKey(85))throw new Exception("Ascendance action catalog");
        TestPageCache();SelectPage("frequent");
    }
}
