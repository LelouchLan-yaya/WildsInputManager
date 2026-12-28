using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WildsUI;

public sealed partial class Manager {
    static readonly string[] barIds="ITEM_LEFT ITEM_RIGHT BULLET_ITEM_UP BULLET_ITEM_DOWN PALLET_LEFT PALLET_RIGHT PALLET_UP PALLET_DOWN".Split(' ');
    static readonly string[] barLabels="itemPrev itemNext ammoPrev ammoNext barPage barPage barPage barPage".Split(' ');
    static readonly string[] barTypeOne="W E N S LEFT RIGHT UP DOWN".Split(' ');
    static string[] BarKeys(){return new[]{""}.Concat(key).Concat(new[]{"NONE"}).ToArray();}
    static bool ValidBar(Dictionary<string,string> map){
        return map==null||map.All(k=>barIds.Contains(k.Key)&&!String.IsNullOrEmpty(k.Value)&&BarKeys().Contains(k.Value));
    }
    static bool BarMatches(Dictionary<string,string> a,Dictionary<string,string> b){
        return (a==null?0:a.Count)==(b==null?0:b.Count)&&(a==null||a.All(x=>b!=null&&b.ContainsKey(x.Key)&&b[x.Key]==x.Value));
    }
    static bool HasBar(Layout l){return l.itemBar!=null&&l.itemBar.Count>0;}
    string BarName(int i){return T(barLabels[i])+(i<4?"":"   "+KeyLabel(barTypeOne[i]));}
    string BarButton(string code){return code==""?T("barGame"):KeyLabel(code);}
    // Unspecified slots follow the game. Type 1 is only a guide and is
    // never serialized as a guessed binding for a different control type.
    IEnumerable<string> BarConflicts(Dictionary<string,string> map,Layout plan,int scope){
        if(map==null||map.Count==0)yield break;
        string dash=Effective(plan,9,scope),wheel=Effective(plan,14,scope);
        for(int i=0;i<barIds.Length;i++){
            string code;
            if(!map.TryGetValue(barIds[i],out code)||code=="NONE")continue;
            var others=new List<string>();
            if(code==dash)others.Add(T("dash"));
            if(code==wheel&&plan.wheelMode=="hold")others.Add(T("wheel"));
            if(plan.routes!=null)foreach(var route in plan.routes)
                if(route.on&&route.output.Contains(actionIds[14])&&route.input.Contains(code)&&
                   (route.scope=="all"||route.scope==ScopeKey(scope)))others.Add(route.title);
            for(int j=i+1;j<barIds.Length;j++)
                if(map.ContainsKey(barIds[j])&&map[barIds[j]]==code)others.Add(BarName(j));
            if(others.Count>0)yield return KeyLabel(code)+"   ·   "+BarName(i)+"  /  "+String.Join("  /  ",others.Distinct());
        }
    }
    string lastPort="",preferredPort;
    bool steamIdle;
    PadMonitor NewMonitor(){
        if(preferredPort==null)preferredPort=Option("input-source","");
        return new PadMonitor(data.style,preferredPort);
    }
    string PadState(int mask){
        if(mask<0)return steamIdle&&(lastPort==""||lastPort==PadMonitor.Steam)?T("steamIdle"):
            (lastPort==""?"":lastPort+"   ·   ")+T("noPad");
        return (lastPort==""?"":lastPort+"   ·   ")+T("padReady");
    }
    void InputSource(){
        StopPad();lastPort="";steamIdle=false;var panel=PanelBase("source");
        var info=Caption(T("steamHelp"),"Rim",16);
        panel.Children.Add(info);
        var choice=Selection(new[]{T("auto"),PadMonitor.Steam},0);choice.Name="PortChoice";
        panel.Children.Add(choice);panel.Children.Add(Filigree());
        var feedback=CenterLine("",17,"Glow");
        feedback.TextWrapping=TextWrapping.Wrap;feedback.MaxLines=3;
        panel.Children.Add(feedback);
        var state=Caption("","Gold",15);panel.Children.Add(state);
        var all=new System.Collections.Generic.List<string>{"",PadMonitor.Steam};
        string pref=preferredPort??Option("input-source","");
        if(!all.Contains(pref))all.Add(pref);
        bool filling=false;
        Action update=()=>{
            filling=true;
            var source=monitor==null?pref:monitor.preference;
            choice.ItemsSource=all.Select(x=>x==""?T("auto"):x).ToArray();
            choice.SelectedIndex=Math.Max(0,all.IndexOf(source));
            filling=false;
        };
        update();
        choice.SelectionChanged+=(o,e)=>{
            if(filling||choice.SelectedIndex<0)return;
            pref=all[choice.SelectedIndex];
            if(monitor!=null)monitor.preference=pref;
            previousMask=-2;
        };
        var line=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        var applySource=SmallButton("applyMap",()=>{
            preferredPort=pref;Remember("input-source",pref);HidePanel();
        },true);
        applySource.Name="ApplySource";line.Children.Add(applySource);
        var cancel=SmallButton("cancel",HidePanel);line.Children.Add(cancel);panel.Children.Add(line);
        PanelFor(panel,false,cancel,true);
        padFrame=mask=>{
            feedback.Text=mask<=0?PadState(mask):lastPort+"   ·   "+KeyText(String.Join(" + ",KeysDown(mask).Select(KeyLabel)));
            state.Text=steamIdle?T("steamIdle"):"";
            state.Visibility=steamIdle&&feedback.Text!=state.Text?Visibility.Visible:Visibility.Collapsed;
        };
        padFrame(-1);
        if(sandbox)return;
        monitor=NewMonitor();
        padClock=new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(25)};
        string[] seen=null;
        padClock.Tick+=(o,e)=>{
            TickPad();
            if(monitor==null||choice.IsDropDownOpen||seen==monitor.available)return;
            seen=monitor.available;
            var list=new[]{""}.Concat(seen).Concat(new[]{PadMonitor.Steam,pref}).Distinct().ToList();
            if(!all.SequenceEqual(list)){all=list;update();}
        };
        padClock.Start();
    }
    void OpenBar(){
        var barKeys=BarKeys();
        var panel=PanelBase("itemBar");
        panel.Children.Add(Caption(T("barHelp"),"Rim",16));
        var dash=Effective(data,9,weapon);
        panel.Children.Add(Caption(T("dash")+"   "+KeyLabel(dash)+"      ·      "+T("wheel")+"   "+KeyLabel(Effective(data,14,weapon))+"      ·      "+ScopeName(weapon),"Gold"));
        var boxes=new List<ComboBox>();
        var alerts=Caption("","Alert",15);alerts.Name="BarWarnings";
        Func<Dictionary<string,string>> draft=()=>{
            var result=new Dictionary<string,string>();
            for(int i=0;i<boxes.Count;i++)
                if(boxes[i].SelectedIndex>0)result[barIds[i]]=barKeys[boxes[i].SelectedIndex];
            return result;
        };
        Action refresh=()=>{
            var map=draft();
            var warnings=BarConflicts(map,data,weapon).ToList();
            for(int i=0;i<8;i++){
                string chosen;
                bool active=map.TryGetValue(barIds[i],out chosen);
                boxes[i].SetResourceReference(Control.ForegroundProperty,active?"Glow":"Rim");
                if(active&&chosen!="NONE")for(int j=0;j<8;j++){
                    if(!map.ContainsKey(barIds[j])&&chosen==barTypeOne[j])
                        warnings.Add(T("barType1")+"   ·   "+KeyLabel(chosen)+"   "+BarName(i)+"  /  "+BarName(j));
                }
            }
            alerts.Text=warnings.Count==0?"":T("tourCheck")+"\n"+String.Join("\n",warnings);
            alerts.Visibility=warnings.Count==0?Visibility.Collapsed:Visibility.Visible;
        };
        for(int i=0;i<8;i++){
            if(i==0||i==4)panel.Children.Add(Filigree());
            var row=new DockPanel();
            string code;
            if(data.itemBar==null||!data.itemBar.TryGetValue(barIds[i],out code))code="";
            var box=Selection(barKeys.Select(BarButton).ToArray(),Array.IndexOf(barKeys,code));
            box.Width=192;box.Name="Bar"+i;boxes.Add(box);
            System.Windows.Automation.AutomationProperties.SetName(box,BarName(i));
            Right(row,box);
            var title=Caption(BarName(i),"Rim",17);title.VerticalAlignment=VerticalAlignment.Center;
            row.Children.Add(title);panel.Children.Add(row);
        }
        foreach(var box in boxes)box.SelectionChanged+=(o,e)=>refresh();
        panel.Children.Add(alerts);
        var buttons=new UniformGrid{Columns=2,Margin=new Thickness(0,6,0,0)};
        var free=SmallButton("freeRight",()=>boxes[1].SelectedIndex=Array.IndexOf(barKeys,"NONE"));
        free.Name="BarFree";buttons.Children.Add(free);
        buttons.Children.Add(SmallButton("reset",()=>boxes.ForEach(b=>b.SelectedIndex=0)));
        var ok=SmallButton("applyMap",()=>{
            var map=draft();
            bool changed=!BarMatches(map,data.itemBar);
            if(changed)data.itemBar=map.Count==0?null:map;
            HidePanel();if(changed)UpdateView("changed");
        },true);
        ok.Name="BarApply";buttons.Children.Add(ok);
        var cancel=SmallButton("cancel",HidePanel);buttons.Children.Add(cancel);
        panel.Children.Add(buttons);
        refresh();PanelFor(panel,false,cancel,true);
    }
}
