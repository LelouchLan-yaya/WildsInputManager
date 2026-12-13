using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using WildsUI;

public sealed partial class Manager {
    readonly Button[] editionButtons=new Button[2];
    Button manageGame,setupAction;
    static string SetupLabel(string state){
        switch(state){
            case "missingGame":return "locateShort";
            case "missingRE":return "installRE";
            case "noScripts":return "installLua";
            case "partialScripts":case "otherScripts":return "updateLua";
            default:return "gameManage";
        }
    }
    void RefreshInstallation(){
        installState=InspectGame(root,edition);
        RefreshHeader();
        if(currentNote!=null){
            if(Linked()&&currentNote()==T("offline"))SetNote(()=>T("tip"));
            else SetNote(currentNote);
        }
    }
    GameLabel connection;
    string installState;
    static string EditionLabel(int i){
        if(locale=="zh-hans"||locale=="zh-hant")return i==0?"荒野":"凌越";
        return i==0?"Wilds":"Ascendance";
    }
    void EditionControls(Grid parent){
        var tabs=Line();
        for(int i=0;i<2;i++){
            int n=i;
            var b=Btn("gameVersion",()=>ChangeEdition(n),false,false);
            b.Name=n==0?"WildsTab":"AscendanceTab";
            b.Padding=new Thickness(6,1,6,2);b.Width=132;b.Height=HeaderHeight;
            b.Margin=new Thickness(0,0,n==0?5:0,0);b.FontSize=17;
            editionButtons[n]=b;tabs.Children.Add(b);
        }
        HeaderColumn(parent,LabelText("gameVersion",16),tabs,269);
        connection=Text("",16,"#FFFFFF");
        manageGame=Btn("gameManage",GamePanel);
        manageGame.FontSize=17;manageGame.Padding=new Thickness(3,1,3,2);
        HeaderColumn(parent,connection,manageGame,154);
    }
    string headerLocale,headerState,wildsPath,ascPath;
    int headerGame=-1;
    void RefreshHeader(){
        if(headerGame==edition&&headerLocale==locale&&headerState==installState&&wildsPath==targets[0]&&ascPath==targets[1])return;
        headerGame=edition;headerLocale=locale;headerState=installState;
        wildsPath=targets[0];ascPath=targets[1];
        for(int i=0;i<2;i++){
            bool active=i==edition;var b=editionButtons[i];
            b.Content=EditionLabel(i);
            b.SetResourceReference(Button.BackgroundProperty,active?"Hot":"Btn");
            b.SetResourceReference(Button.BorderBrushProperty,active?"Glow":"Rim");
            b.SetResourceReference(Button.ForegroundProperty,active?"Glow":"Rim");
            b.ToolTip=Tip(EditionLabel(i)+"\n"+ConfigPath(targets[i]));
        }
        setupAction.Visibility=Linked()?Visibility.Collapsed:Visibility.Visible;
        setupAction.Content=T(SetupLabel(installState))+"…";
        setupAction.ToolTip=Tip(T("gameManage")+"  ·  "+EditionLabel(edition)+"\n"+T(installState));
        connection.Text=T(installState);
        connection.SetResourceReference(Control.ForegroundProperty,Linked()?"Glow":"Gold");
        connection.ToolTip=Tip(connection.Text+"\n"+root);
        manageGame.ToolTip=Tip(T("gameManage")+"  ·  "+EditionLabel(edition)+"\n"+root);
        apply.ToolTip=Tip(EditionLabel(edition)+"\n"+file);
    }
    void PickGame(){
        var dialog=new OpenFileDialog{Title=EditionLabel(edition)+" / "+gameDirs[edition],FileName=gameExe,
            Filter=gameExe+"|"+gameExe,CheckFileExists=true};
        if(Directory.Exists(root))dialog.InitialDirectory=root;
        if(dialog.ShowDialog(this)!=true)return;
        var candidate=Path.GetDirectoryName(dialog.FileName);
        if(!IsGame(candidate,edition)||!SamePath(dialog.FileName,Path.Combine(candidate,gameExe)))
            throw new IOException(T("wrongFolder")+"\n"+gameDirs[edition]+"\\"+gameExe);
        if(dirty&&!ConfirmClose())return;
        HidePanel();
        targets[edition]=candidate;
        Remember(PinKey(edition),candidate);
        ReloadTarget();
        DeviceFirst(false);
    }
    static bool GameOpen(bool selectedOnly){
        if(SteamRunning(edition)||!selectedOnly&&SteamRunning(1-edition))return true;
        bool busy=false;
        foreach(var p in Process.GetProcessesByName("MonsterHunterWilds")){
            using(p)try{
                if(!selectedOnly||SamePath(p.MainModule.FileName,Path.Combine(root,gameExe)))busy=true;
            }catch(Exception){busy=true;}
        }
        return busy;
    }
    void InstallSelected(){
        if(!sandbox&&GameOpen(true))throw new IOException(T("exitGame"));
        InstallFiles(root,edition,dirty?null:data);
        FinishSetup();
    }
    void FinishSetup(){
        StopWatching();
        HidePanel();
        RefreshInstallation();
        UpdateView(()=>T(installState)+(dirty?"  ·  "+T("unsaved"):""),false);
    }
    void StartSelected(){
        if(sandbox||GameOpen(false))throw new IOException(T("exitGame"));
        if(dirty)throw new IOException(T("unsaved"));
        if(!IsGame(root,edition)||!SteamMatch(root,edition))throw new IOException(T("wrongFolder"));
        Process.Start(new ProcessStartInfo("steam://rungameid/"+appIds[edition]){UseShellExecute=true});
        HidePanel();
    }
    void GamePanel(){
        RefreshInstallation();
        var p=PanelBase("gameManage");
        var title=Text(EditionLabel(edition)+"     ·     "+T(installState),20,"#FFECB2",true);
        title.SetResourceReference(Control.ForegroundProperty,"Gold");p.Children.Add(title);
        var path=Text(root,16,"#FFFFFF");path.Margin=new Thickness(0,6,0,13);
        path.FlowDirection=FlowDirection.LeftToRight;path.ToolTip=Tip(file);p.Children.Add(path);
        var tools=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,0,0,9)};
        tools.Children.Add(SmallButton("gameLocate",PickGame,installState=="missingGame"));
        tools.Children.Add(SmallButton("diagnose",()=>{HidePanel();Diagnostics();}));
        p.Children.Add(tools);
        bool busy=!sandbox&&GameOpen(true);
        bool launchBusy=!sandbox&&GameOpen(false);
        bool canInstall=installState=="noScripts"||installState=="otherScripts"||installState=="partialScripts";
        bool hasSteam=SteamMatch(root,edition);
        string help=installState=="missingGame"?T("wrongFolder")+"\n"+gameDirs[edition]+"\\"+gameExe:
            busy?T("exitGame"):installState=="missingRE"?T("needFramework"):
            canInstall?T("installNote"):!Linked()?T(installState):dirty||!File.Exists(file)?T("save"):launchBusy?T("exitGame"):T("gameNote");
        var note=Text(help,16,"#FFF6DA");note.Margin=new Thickness(0,4,0,14);p.Children.Add(note);
        if(IsGame(root,edition)){
            var scriptState=installState=="missingRE"?ScriptState(root):installState;
            var state=Caption("Lua   ·   "+T(scriptState),scriptState=="scriptsReady"?"Glow":"Gold",17);
            state.ToolTip=Tip(String.Join("\n",scripts));p.Children.Add(state);
        }
        if(canInstall){
            var install=Btn(SetupLabel(installState),InstallSelected,true,false);
            install.Name="InstallScripts";
            install.Margin=new Thickness(0,0,0,12);install.IsEnabled=!busy;
            p.Children.Add(install);
        }
        FrameworkSection(p,busy);
        p.Children.Add(Filigree());
        var actions=new DockPanel{Margin=new Thickness(0,9,0,0)};
        var close=Btn("close",HidePanel,false,false);close.Margin=new Thickness(9,0,0,0);Right(actions,close);
        if(hasSteam){
            var play=Btn("gameLaunch",StartSelected,true,false);
            play.IsEnabled=!dirty&&Linked()&&File.Exists(file)&&!launchBusy;
            play.ToolTip=Tip(EditionLabel(edition)+"  ·  Steam "+appIds[edition]);
            play.Margin=new Thickness(0);actions.Children.Add(play);
        }
        p.Children.Add(actions);
        PanelFor(p,false,close,true);
        // Poll only while waiting for a game to close. Recheck at write time.
        if(!sandbox&&launchBusy){
            var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
            p.Unloaded+=(s,e)=>timer.Stop();
            timer.Tick+=(s,e)=>{
                if(!p.IsVisible){timer.Stop();return;}
                if(!GameOpen(false)||busy!=GameOpen(true)){timer.Stop();GamePanel();}
            };
            timer.Start();
        }
    }
}
