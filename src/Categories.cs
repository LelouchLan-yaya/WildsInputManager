using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Automation;
using WildsUI;

public sealed partial class Manager {
    // The catalogue contains stable editor IDs. Frequent is a view of the same
    // actions. Only All also includes the game's read-only placeholder slots.
    static readonly Dictionary<string,int[]> scenes=new Dictionary<string,int[]>{
        {"frequent", new[]{0,1,76,2,18,3,7,9,31,14,34}},
        {"combat",   new[]{0,1,76,2,18,3,29,32,4,5,6}},
        {"axes",     new[]{7,8,9,10,15,16,11,12,68,69,70,71,72,73,74,75}},
        {"items",    new[]{31,14,25,28,26,27}},
        {"field",    new[]{17,20,19,21,22,33,51,52,84,85}},
        {"pet",      new[]{40,41,48,42,43,44,45,46,47,49,77,50}},
        {"mount",    new[]{35,37,38,39,36}},
        {"grouped",  new[]{34,23,24,13,86}},
        {"extra",    new[]{53,54,55,56,57,58,59,60,61,62,63,64,65}},
        {"boost",    new[]{80,81,82,78,79}},
        {"readonly", new[]{30,66,67,83}}
    };
    static readonly string[] baseSections={"frequent","combat","axes","items","field","pet","mount","grouped","extra","all"};
    static readonly string[] betaSections={"frequent","combat","boost","axes","items","field","pet","mount","grouped","extra","all"};
    static string[] sections{get{return edition==1?betaSections:baseSections;}}
    static IEnumerable<string> CatalogGroups(){
        return sections.Where(x=>x!="frequent"&&x!="all").Concat(new[]{"readonly"});
    }
    static IEnumerable<int> SectionIds(string key){
        if(key=="all")return CatalogGroups().SelectMany(SectionIds);
        return scenes[key].Where(i=>i<RowCount);
    }
    static readonly Dictionary<string,string> glyphs=new Dictionary<string,string>{
        {"frequent","M14 1 L17 10 26 14 17 17 14 27 11 17 2 14 11 10Z M14 9 L16 14 14 18 12 14Z M3 7L7 3 M21 3L25 7 M3 21L7 25 M21 25L25 21"},
        {"combat","M3 2 L9 4 21 17 17 21 4 8Z M18 21 L23 26 26 23 21 18 M14 23L23 14 M25 2L19 4 16 8 20 12 24 8Z M8 15L2 22 6 26 13 19 M5 14L14 23 M7 6L18 17"},
        {"axes","M14 1 L19 7 16 7 16 11 12 11 12 7 9 7Z M14 27 L9 21 12 21 12 17 16 17 16 21 19 21Z M1 14L7 9 7 12 10 12 10 16 7 16 7 19Z M27 14L21 9 21 12 18 12 18 16 21 16 21 19Z"},
        {"items","M9 2H19V6H9Z M11 6V10L5 14 4 20 8 25H20L24 20 23 14 17 10V6 M6 15Q10 13 14 15T22 15 M11 19H17 M14 16V22"},
        {"field","M24 3 Q11 1 6 11 L6 19 13 21 Q23 17 24 3Z M3 26L18 10 M11 18L17 16 M9 19L11 12 M4 2V8 M1 5H7 M22 20V26 M19 23H25"},
        {"pet","M1 16 L7 10 12 9 7 4 16 7 14 2 23 7 20 9 27 10 20 14 24 17 18 17 20 22 15 20 11 26 6 23 12 16 7 14Z M9 11L14 11 12 13Z M15 15L18 11 M19 9L16 8"},
        {"mount","M2 2L9 8 14 6 19 8 26 2 24 13 21 11 23 17 18 24 14 26 10 24 5 17 7 11 4 13Z M7 12L12 14 11 17 8 15Z M21 12L16 14 17 17 20 15Z M10 21L14 18 18 21 14 23Z M12 9L14 12 16 9"},
        {"grouped","M2 5L10 2 18 6 26 3V22L18 25 10 21 2 24Z M10 2V21 M18 6V25 M5 10L7 9 M13 14L15 15 M21 11L24 9"},
        {"extra","M10 19V7L24 3V18 M10 11L24 7 M10 19C10 16 2 17 2 22C2 26 10 25 10 19Z M24 17C24 14 16 15 16 20C16 24 24 23 24 17Z M3 2V8 M0 5H6"},
        {"boost","M15 1L4 16H12L9 27 24 10H15L19 1Z M6 6L2 11 M22 22L26 17 M6 20L4 24 M22 7L24 3"},
        {"all","M2 6L5 3 8 6 5 9Z M2 14L5 11 8 14 5 17Z M2 22L5 19 8 22 5 25Z M12 6H26 M12 14H26 M12 22H26"}
    };
    string page="frequent";
    readonly Grid tabs=new Grid{Margin=new Thickness(1,4,1,7)};
    readonly Dictionary<string,Button> tabButtons=new Dictionary<string,Button>();
    readonly GameLabel actionHeading=Text("",17);
    string markedTab;
    void PageBar(){
        markedTab=null;pages.Clear();rowHost.Children.Clear();rows=null;visiblePage=null;rowViewport=null;
        names=BaseNames().Concat(Enumerable.Range(77,RowCount-77).Select(NameOf)).ToArray();
        if(!sections.Contains(page))page="frequent";
        tabs.Children.Clear();tabs.ColumnDefinitions.Clear();tabButtons.Clear();
        foreach(var key in sections){
            var btn=Btn("tab_"+key,()=>SelectPage(key),false,false);
            btn.Template=(ControlTemplate)Resources["ActionTab"];
            btn.Margin=new Thickness(1,0,1,0);btn.Padding=new Thickness(0);
            btn.Height=61;btn.FontSize=16;
            var icon=Geometry.Parse(glyphs[key]);icon.Freeze();btn.Tag=icon;
            var desc=T(key)+"\n"+String.Join("  ·  ",SectionIds(key).Take(5).Select(i=>names[i]))+(SectionIds(key).Count()>5?" …":"");
            btn.ToolTip=Tip(desc);
            AutomationProperties.SetName(btn,T(key));
            btn.PreviewKeyDown+=(o,e)=>{
                int delta=e.Key==Key.Left?-1:e.Key==Key.Right?1:0;
                if(delta==0)return;
                if(FlowDirection==FlowDirection.RightToLeft)delta=-delta;
                int pos=(Array.IndexOf(sections,key)+sections.Length+delta)%sections.Length;
                SelectPage(sections[pos]);tabButtons[page].Focus();e.Handled=true;
            };
            var measure=Text(T("tab_"+key),16);measure.FontFamily=FontFamily;
            measure.Language=Language;measure.TextWrapping=TextWrapping.NoWrap;
            measure.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            double weight=Math.Max(48,measure.DesiredSize.Width+7);
            Grid.SetColumn(btn,tabs.ColumnDefinitions.Count);
            tabs.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(weight,GridUnitType.Star)});
            tabs.Children.Add(btn);tabButtons.Add(key,btn);
        }
    }
    void SelectPage(string key){
        if(!sections.Contains(key)||key==page)return;
        page=key;BuildList(true);
        if(currentNote!=null&&currentNote()==T("tip"))SetNote(currentNote);
    }
    void MarkTab(){
        actionHeading.Text=T(page);
        foreach(var kv in tabButtons){
            bool chosen=kv.Key==page;
            if(markedTab!=null&&!chosen&&kv.Key!=markedTab)continue;
            var btn=kv.Value;
            btn.SetResourceReference(Button.ForegroundProperty,chosen?"Glow":"Rim");
            btn.Background=chosen?(Brush)Grad(blue?"#13156390":"#103B4219",blue?"#9527729B":"#935D681C"):Brushes.Transparent;
            if(chosen)btn.SetResourceReference(Button.BorderBrushProperty,"Glow");else btn.BorderBrush=Brushes.Transparent;
            AutomationProperties.SetItemStatus(btn,chosen?T(page):"");
        }
        markedTab=page;
    }
    void SetNote(Func<string> note){
        currentNote=note;
        string text=note();
        if(!Linked()){
            if(text==T("tip"))text=T(installState);
            else if(text==T("offline")||text==T("changed"))text=(text==T("offline")?T("offline"):T("unsaved"))+"  ·  "+T(installState);
        }else if(text==T("tip")){
            if(useDiagram)text=T(fixedChoice?"releaseKey":"listenHelp");
            else if(page!="frequent"&&page!="combat"&&page!="all")text=T("step2");
        }
        message.Text=text;message.ToolTip=text.Length>75?Tip(text):null;
    }
    string RowLabel(int id,string group){
        string name=names[id];
        if(group=="combat"||group=="pet"||group=="mount"||group=="grouped"||group=="boost"){
            string prefix=T(group)+" · ";
            if(name.StartsWith(prefix,StringComparison.Ordinal))return name.Substring(prefix.Length);
        }
        return name;
    }
    void GroupBand(string key){
        var line=new DockPanel{Margin=new Thickness(9,5,8,2)};
        var label=Tone(T(key),16,"Gold");label.Margin=new Thickness(5,0,10,0);
        line.Children.Add(label);
        var rule=new Border{Height=1,VerticalAlignment=VerticalAlignment.Center};
        rule.SetResourceReference(Border.BackgroundProperty,"InkLine");line.Children.Add(rule);
        rows.Add(new Border{Tag=key,Child=line,Background=ColorOf("#48080B09")});
    }
}
