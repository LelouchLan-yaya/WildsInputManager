using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WildsUI;
public sealed partial class Manager {
    // Reports left by another process or another saved profile do not
    // prove the currently running game accepted these settings.
    string CheckLive(Layout l){
        if(sandbox)return T("notRunning");
        DateTime start=DateTime.MaxValue;
        foreach(var proc in Process.GetProcessesByName("MonsterHunterWilds")){
            using(proc)try{
                if(SamePath(proc.MainModule.FileName,Path.Combine(root,gameExe)))start=proc.StartTime.ToUniversalTime();
            }catch(Exception){}
        }
        if(start==DateTime.MaxValue)return T("notRunning");
        if(l==null)return T("unsaved");
        string pad=Path.ChangeExtension(file,"status.json"),turn=Path.ChangeExtension(file,"turns.status.json");
        if(File.GetLastWriteTimeUtc(pad)<start||File.GetLastWriteTimeUtc(turn)<start)return T("hotTimeout");
        var config=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
        object id;if(!config.TryGetValue("revision",out id)||String.IsNullOrEmpty(id as string))return T("hotTimeout");
        string result=LiveResult(file,EditionName,(string)id,l.enabled&&l.comboBuffer?l.comboMs:0,l.enabled&&l.diveGrace?l.diveMs:0,ActiveRoutes(l),l.enabled?l.wheelMode:"hold",WheelThreshold(l),l.enabled&&l.diveTrace,l.enabled&&l.comboTrace,l);
        var report=ReceiptAt(pad);
        if(result=="mapFailed"&&report!=null&&report.routeMissing!=null&&l.routes!=null){
            var affected=report.routeMissing.Where(i=>i>0&&i<=l.routes.Count).Select(i=>l.routes[i-1].title);
            return T(result)+" "+String.Join(", ",affected);
        }
        return T(result??"hotTimeout");
    }
    void Diagnostics(){
        RefreshInstallation();
        var p=PanelBase("diagnose");
        Action<string,string,int> line=(title,value,status)=>{
            var box=new DockPanel{Margin=new Thickness(8,3,8,3)};
            var name=Caption((status==1?"◆  ":status==0?"◇  ":"!  ")+title,status<0?"Alert":status==0?"Title":"Glow");
            name.Width=192;box.Children.Add(name);
            box.Children.Add(Caption(value,"Rim",15));
            var row=new Border{Child=box,Margin=new Thickness(0,2,0,2),CornerRadius=new CornerRadius(5)};
            row.SetResourceReference(Border.BackgroundProperty,"Slot");p.Children.Add(row);
        };
        if(data.routes!=null){
            var raw=data.routes.Where(r=>r.on).SelectMany(r=>r.input).Where(k=>ExtraCode(k)&&k[0]!='F').Distinct().ToArray();
            if(raw.Length>0){
                bool ready=relayPath!=null&&raw.All(wanted.Contains)&&!relayFailed&&inputRegistered;
                line(T("paddles"),String.Join(" / ",raw.Select(ExtraLabel))+"   ·   "+T(ready?"paddleHelp":dirty?"unsaved":"failed"),ready?0:-1);
            }
        }
        p.Children.Add(SmallButton("source",InputSource));
        bool found=IsGame(root,edition);
        line(EditionLabel(edition),found?root:T("wrongFolder"),found?1:-1);
        try{
            string hash=HashFile(FrameworkPath(root));
            line("REFramework",T(hash==""?"missingRE":hash==FixedHash?"reReady":"reOther"),hash==""?-1:hash==FixedHash?1:0);
        }catch(Exception){line("REFramework",T("failed"),-1);}
        foreach(var script in scripts){
            var path=ScriptPath(root,script);
            string state;
            try{state=!File.Exists(path)?"noScripts":CurrentScript(path,script)?"scriptsReady":"otherScripts";}catch(Exception){state="failed";}
            line(Path.GetFileNameWithoutExtension(script),T(state),state=="scriptsReady"?1:-1);
        }
        Layout disk=null;
        try{
            if(File.Exists(file)){disk=Read(file);if(!ConfigMatches(disk))throw new IOException(T("otherEdition"));}
            line(T("save"),disk==null?T("unsaved"):dirty?T("unsaved"):disk.enabled?T("enable"):T("disabledMap"),disk==null||dirty||!disk.enabled?0:1);
        }catch(Exception ex){disk=null;line(T("save"),ex.Message,-1);}
        string live;
        try{live=CheckLive(disk);}catch(Exception){live=T("hotTimeout");}
        line(T("liveStatus"),live,live==T("hotOK")?1:live==T("notRunning")?0:-1);
        var warnings=new List<string>();DetectProblems(weapon,warnings,false);RouteWarnings(warnings);
        line(T("tourCheck"),ScopeName(weapon)+"   ·   "+warnings.Count,warnings.Count>0?-1:1);
        if(warnings.Count>0)p.Children.Add(SmallButton("tourCheck",()=>ConflictWindow(warnings,false,true)));
        var capture=new CheckBox{Name="TrainingTrace",Content=T("learnTurns"),FontSize=16,
            IsChecked=data.learnTurns,ToolTip=Tip(T("tourLearn")),Margin=new Thickness(9,6,8,2)};
        capture.Click+=(o,e)=>{data.learnTurns=capture.IsChecked==true;dirty=true;Title=WindowTitle();};
        p.Children.Add(capture);
        var bar=new UniformGrid{Columns=3,Margin=new Thickness(0,8,0,0)};
        bar.Children.Add(SmallButton(SetupLabel(installState),()=>{HidePanel();GamePanel();},true));
        bar.Children.Add(SmallButton("diagnose",()=>{HidePanel();Diagnostics();}));
        bar.Children.Add(SmallButton("close",HidePanel));
        p.Children.Add(bar);PanelFor(p,false,(Button)bar.Children[2],true);
    }
}
