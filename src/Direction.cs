using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WildsUI;

public sealed partial class Manager {
    // Positive values enable a move. A negative value remembers its last slider
    // position while unchecked, so switching a move off is reversible.
    static readonly Regex moveKey=new Regex(@"^wp(?:0[0-9]|1[0-3])\.c[A-Za-z0-9_]{1,90}(?:\.[1-9][0-9]?\.[0-9]{1,4})?\z",RegexOptions.CultureInvariant);
    static bool ValidTurns(Dictionary<string,int> turns){
        return turns==null||turns.Count<=1200&&turns.All(t=>moveKey.IsMatch(t.Key)&&t.Value!=0&&t.Value>=-100&&t.Value<=100);
    }
    public sealed class MoveInfo {
        public int id{get;set;} public int mode{get;set;} public int cat{get;set;} public int idx{get;set;}
        public double deg{get;set;} public bool custom{get;set;}
        public string zh{get;set;} public string chord{get;set;}
        public string variant{get;set;} public bool guide{get;set;}
    }
    public sealed class Catalog {
        public string edition{get;set;}
        public int schema{get;set;} public Dictionary<string,Record> weapons{get;set;}
    }
    public sealed class Record {
        public Dictionary<string,string> names{get;set;} public Dictionary<string,string> chords{get;set;}
        public Dictionary<string,int> peaks{get;set;} public Dictionary<string,MoveInfo> actors{get;set;}
    }
    static Dictionary<string,MoveInfo> StockMoves(string resource){
        using(var stream=typeof(Manager).Assembly.GetManifestResourceStream(resource))
        using(var rd=new StreamReader(stream))return new JavaScriptSerializer().Deserialize<Dictionary<string,MoveInfo>>(rd.ReadToEnd());
    }
    static readonly Lazy<Dictionary<string,MoveInfo>> wildsMoves=new Lazy<Dictionary<string,MoveInfo>>(()=>StockMoves("Moves.json"));
    static readonly Lazy<Dictionary<string,MoveInfo>> ascMoves=new Lazy<Dictionary<string,MoveInfo>>(()=>StockMoves("MovesBeta.json"));
    static readonly Lazy<Dictionary<string,MoveInfo>> stages=new Lazy<Dictionary<string,MoveInfo>>(()=>StockMoves("BoostStages.json"));
    static Dictionary<string,MoveInfo> wildsStock{get{return wildsMoves.Value;}}
    static Dictionary<string,MoveInfo> ascStock{get{return ascMoves.Value;}}
    static Dictionary<string,MoveInfo> ascStages{get{return stages.Value;}}
    static Dictionary<string,MoveInfo> stock{get{return edition==1?ascStock:wildsStock;}}
    static Catalog MoveCatalog(){
        string path=Path.Combine(root,@"reframework\data\WildsInputManager.moves.json");
        try{
            if(File.Exists(path)&&new FileInfo(path).Length<2097152){
                var c=new JavaScriptSerializer().Deserialize<Catalog>(File.ReadAllText(path));
                if(c!=null&&c.schema==1&&c.weapons!=null&&(c.edition==EditionName||edition==0&&String.IsNullOrEmpty(c.edition)))return c;
            }
        }catch(Exception){/* Ignore an absent or partially refreshed discovery cache. */}
        return new Catalog{weapons=new Dictionary<string,Record>()};
    }
    static string ActorName(string key){
        return Regex.Replace(key.Substring(6).Split('.')[0],@"(?<=[a-z0-9])(?=[A-Z])|(?<=[a-zA-Z])(?=[0-9])"," ");
    }
    string ButtonChord(string expr,int index){
        if(String.IsNullOrWhiteSpace(expr)||expr.Length>48)return "";
        var keys=new List<string>();
        foreach(var part in expr.Split('+')){
            if(Regex.IsMatch(part,"^L[0-4]$")){keys.Add(new[]{T("leftStick"),"L ↑","L ↓","L ←","L →"}[part[1]-'0']);continue;}
            int id;
            if(!Int32.TryParse(part.TrimStart('h'),out id)||id<0||id>=RowCount-1)return "";
            id=EditorIndex(id);
            keys.Add((part.StartsWith("h")?T("hold")+" ":"")+KeyLabel(Effective(data,id,index)));
        }
        return KeyText(String.Join(" + ",keys));
    }
    static string Lookup(Dictionary<string,string> values,int id){
        string s;
        return values!=null&&values.TryGetValue(id.ToString(System.Globalization.CultureInfo.InvariantCulture),out s)&&!String.IsNullOrWhiteSpace(s)&&s.Length<100?s:null;
    }
    static bool IsLSStart(string key){return key=="wp03.cMikiriSlash"||key=="wp03.cIaiWpOff";}
    static bool IsTested(string key){return edition==0&&IsLSStart(key);}
    int TurnValue(string key){
        int v;return data.turns!=null&&data.turns.TryGetValue(key,out v)?v:-100;
    }
    void SetTurn(string key,int value){
        if(data.turns==null)data.turns=new Dictionary<string,int>();
        if(value==-100)data.turns.Remove(key);else data.turns[key]=value;
        dirty=true;Title=WindowTitle();
    }
    static GameLabel Tone(string text,int size,string brush){
        var v=Text(text,size);v.SetResourceReference(Control.ForegroundProperty,brush);return v;
    }
    const int MinimumTurn=30;
    static bool RecommendedTurn(int peak){return peak>=MinimumTurn&&peak<=180;}
    static int TurnPeak(string key,Record live){
        int p;
        int observed=live.peaks!=null&&live.peaks.TryGetValue(key,out p)&&p>0&&p<=180?p:0;
        // The table's combo rotation limit is unrelated to the initial stick turn.
        if(edition==0&&key=="wp03.cMikiriSlash")observed=Math.Max(observed,177);
        if(edition==0&&key=="wp03.cIaiWpOff")observed=Math.Max(observed,151);
        return observed;
    }
    Border TurnLine(int i,string key,MoveInfo a,Record live,int peak,bool repeated){
        var line=new DockPanel{Margin=new Thickness(11,5,9,5)};
        int value=TurnValue(key);
        var percent=Tone(Math.Abs(value)+"%",17,"Glow");percent.TextAlignment=TextAlignment.Right;
        percent.Width=64;percent.FlowDirection=FlowDirection.LeftToRight;Right(line,percent);
        var slider=new Slider{Minimum=1,Maximum=100,SmallChange=1,LargeChange=10,IsSnapToTickEnabled=true,TickFrequency=1,
            Tag=key,Value=Math.Abs(value),Width=164,Height=35,IsMoveToPointEnabled=true,VerticalAlignment=VerticalAlignment.Center,
            FlowDirection=FlowDirection.LeftToRight,Template=(ControlTemplate)Resources["TurnSlider"],ToolTip=Tip(T("pctHelp"))};
        slider.Margin=new Thickness(10,0,0,0);Right(line,slider);
        var cap=new StackPanel{Width=111,VerticalAlignment=VerticalAlignment.Center};
        var angle=Tone(peak>0?"≥ "+peak+"°":a.deg>=0?Math.Round(a.deg)+"°":"—",17,peak>0?"Glow":"Gold");
        angle.TextAlignment=TextAlignment.Center;cap.Children.Add(angle);
        var label=Tone(peak>0?T("measured"):a.deg>=0?T("comboLimit"):T("unread"),13,"Rim");
        label.TextAlignment=TextAlignment.Center;cap.Children.Add(label);Right(line,cap);
        var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center};line.Children.Add(text);
        string title=Lookup(live.names,a.id);
        if(IsLSStart(key))title=T(key=="wp03.cMikiriSlash"?"foresight":"specialSheathe");
        else if(String.IsNullOrWhiteSpace(title)&&locale=="zh-hans")title=a.zh;
        string chord=ButtonChord(Lookup(live.chords,a.id)??a.chord,i);
        string actor=ActorName(key);
        var toggle=new CheckBox{Tag=key,Content=String.IsNullOrWhiteSpace(title)?actor:title,IsChecked=value>0,FontSize=18,
            Margin=new Thickness(0,3,4,2),VerticalAlignment=VerticalAlignment.Center};
        text.Children.Add(toggle);
        var sub=new List<string>();
        if(chord.Length>0)sub.Add(chord);
        if(locale=="zh-hans"&&!String.IsNullOrEmpty(a.variant))sub.Add(a.variant);
        else if(repeated&&!String.IsNullOrWhiteSpace(title)&&locale!="zh-hans")sub.Add(actor);
        if(key.Count(c=>c=='.')>1||repeated&&a.variant==null)sub.Add("#"+a.cat+"·"+a.idx);
        if(sub.Count>0){
            var what=Tone(String.Join("  ·  ",sub),15,"Title");what.Margin=new Thickness(28,0,0,2);text.Children.Add(what);
        }
        if(IsTested(key))toggle.SetResourceReference(Control.ForegroundProperty,"Glow");
        string details=key+"   ·   #"+a.id+"\n"+T("comboLimit")+"   "+Math.Round(a.deg)+"°    /    LV "+a.mode;
        if(peak>0)details+="\n"+T("measured")+"   ≥ "+peak+"°";
        toggle.ToolTip=Tip(details);cap.ToolTip=Tip(details);
        var row=new Border{BorderThickness=new Thickness(0,0,0,1),Child=line,MinHeight=55};
        row.SetResourceReference(Border.BorderBrushProperty,"Line");
        Action repaint=()=>{
            bool on=toggle.IsChecked==true;
            slider.IsEnabled=on;percent.SetResourceReference(Control.ForegroundProperty,on?"Glow":"Rim");
            row.SetResourceReference(Border.BackgroundProperty,on?"Row":"Slot");
        };
        repaint();
        toggle.Click+=(s,e)=>{SetTurn(key,(toggle.IsChecked==true?1:-1)*(int)slider.Value);repaint();};
        slider.ValueChanged+=(s,e)=>{
            int v=(int)Math.Round(slider.Value);percent.Text=v+"%";
            SetTurn(key,(toggle.IsChecked==true?1:-1)*v);
        };
        return row;
    }
    // A row keeps its actual controls once opened. Scrolling away and back
    // cannot reset the edit or attach a second handler to the same slider.
    sealed class MoveRow : Decorator {
        Func<Border> build;
        public MoveRow(Func<Border> factory){build=factory;}
        public UIElement Content{
            get{
                if(build!=null){Child=build();build=null;}
                return Child;
            }
        }
        protected override Size MeasureOverride(Size available){
            Content.Measure(available);
            return Child.DesiredSize;
        }
    }
    void DirectionPage(){
        var library=MoveCatalog();
        var page=new DockPanel{Margin=new Thickness(32,19,32,25)};
        var top=new DockPanel();var exit=Btn("close",HidePanel,false,false);exit.VerticalAlignment=VerticalAlignment.Center;Right(top,exit);var confirm=Btn("save",()=>{Store();if(!dirty)HidePanel();},true,false);confirm.VerticalAlignment=VerticalAlignment.Center;Right(top,confirm);
        var headline=new DockPanel();headline.Children.Add(Sigil(blue,animate));headline.Children.Add(Tone(T("focus")+"   /   "+T("direction"),24,"Title"));top.Children.Add(headline);
        DockTop(page,top);
        var foot=new StackPanel();foot.Children.Add(Filigree());
        var record=new CheckBox{Content=T("learnTurns"),FontSize=16,IsChecked=data.learnTurns,Margin=new Thickness(7,0,7,5),HorizontalAlignment=HorizontalAlignment.Center};
        record.Click+=(o,e)=>{data.learnTurns=record.IsChecked==true;dirty=true;Title=WindowTitle();};
        foot.Children.Add(record);
        var help=Text(T("dirHelp")+"  "+T("pctHelp"),16,"#FFF2C0");help.Margin=new Thickness(5,3,0,0);help.TextAlignment=TextAlignment.Center;help.Text=T("dirHelp")+"\n"+T("pctHelp");foot.Children.Add(help);Bottom(page,foot);
        var side=new StackPanel();var sideList=ScrollingList(side);sideList.Width=212;sideList.Margin=new Thickness(0,0,15,0);page.Children.Add(sideList);
        var main=new DockPanel();page.Children.Add(main);
        var selected=Tone("",21,"Gold");
        bool expanded=false;
        var recommended=Btn("likely",()=>{},false,false);
        var all=Btn("advancedFilter",()=>{},false,false);
        all.Name="AdvancedFilter";recommended.Name="Recommended";
        recommended.Content=T("likely")+"  "+KeyText("≥ "+MinimumTurn+"°");
        all.ToolTip=Tip(T("allMoves"));recommended.ToolTip=Tip(T("tourFilter"));
        foreach(var b in new[]{recommended,all}){
            b.Padding=new Thickness(10,4,10,4);b.MinHeight=33;b.FontSize=16;
        }
        var boosted=new CheckBox{Name="BoostFilter",Content=T("boost"),FontSize=16,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,2,8,3)};
        var filters=new WrapPanel{Margin=new Thickness(4,0,4,4)};
        filters.Children.Add(recommended);filters.Children.Add(all);if(edition==1)filters.Children.Add(boosted);
        DockTop(main,filters);selected.Margin=new Thickness(5,0,3,5);selected.FontSize=17;DockTop(main,selected);
        var columns=new DockPanel{Margin=new Thickness(0,0,0,3),MinHeight=29};columns.SetResourceReference(Panel.BackgroundProperty,"Slot");
        var timing=Tone(T("resume"),15,"Rim");timing.TextAlignment=TextAlignment.Center;timing.Width=250;Right(columns,timing);
        var left=Tone(T("leftStick"),15,"Rim");left.TextAlignment=TextAlignment.Center;left.Width=112;Right(columns,left);
        var desc=Tone(T("action")+"   /   "+T("button"),15,"Rim");desc.Margin=new Thickness(14,0,0,0);columns.Children.Add(desc);DockTop(main,columns);
        ScrollViewer scroll;
        var list=LongList(out scroll);main.Children.Add(list);
        var tabs=new List<Button>();int current=weapon>=0?weapon:1;
        Action refresh=()=>{
            var s=Wp(current);Record live;
            if(!library.weapons.TryGetValue(s,out live)||live==null)live=new Record();
            var model=stock.Where(x=>x.Key.StartsWith(s+".",StringComparison.Ordinal)).ToDictionary(x=>x.Key,x=>x.Value);
            if(live.actors!=null)foreach(var q in live.actors){
                if(q.Value==null||!moveKey.IsMatch(q.Key)||!q.Key.StartsWith(s+".",StringComparison.Ordinal)||q.Value.mode<1||q.Value.mode>6)continue;
                MoveInfo source;
                if(model.TryGetValue(q.Key,out source)&&source.id==q.Value.id){q.Value.zh=source.zh;q.Value.chord=source.chord;q.Value.variant=source.variant;q.Value.guide=source.guide;}
                model[q.Key]=q.Value;
            }
            Func<string,int> peak=k=>TurnPeak(k,live);
            bool boost=edition==1&&expanded&&boosted.IsChecked==true;
            boosted.Visibility=expanded?Visibility.Visible:Visibility.Collapsed;
            foreach(var b in new[]{recommended,all}){
                bool active=expanded==(b==all);
                b.SetResourceReference(Button.BorderBrushProperty,active?"Glow":"Line");
                b.SetResourceReference(Button.BackgroundProperty,active?"Hot":"Btn");
                b.SetResourceReference(Button.ForegroundProperty,active?"Glow":"Rim");
            }
            var show=model.Where(x=>expanded?(!boost||x.Key.Contains("Boost")):RecommendedTurn(peak(x.Key)))
                .OrderByDescending(x=>IsLSStart(x.Key)).ThenByDescending(x=>peak(x.Key))
                .ThenByDescending(x=>x.Key.Contains("Boost")).ThenByDescending(x=>x.Value.cat).ThenBy(x=>x.Value.idx).ToList();
            selected.Text=ScopeName(current)+"    "+show.Count+" / "+model.Count+(expanded?"     "+T("allMoves"):"");
            for(int j=0;j<tabs.Count;j++){
                tabs[j].SetResourceReference(Button.BorderBrushProperty,current==j?"Glow":"Line");
                tabs[j].SetResourceReference(Button.BackgroundProperty,current==j?"Hot":"Btn");
            }
            var lines=new List<FrameworkElement>(show.Count+1);
            var repeated=new HashSet<int>(model.Values.GroupBy(x=>x.id).Where(g=>g.Count()>1).Select(g=>g.Key));
            int owner=current;
            foreach(var x in show)lines.Add(new MoveRow(()=>TurnLine(owner,x.Key,x.Value,live,peak(x.Key),repeated.Contains(x.Value.id))));
            if(show.Count==0){var none=Text(EditionLabel(edition)+"   /   "+ScopeName(current)+"\n"+T(model.Count==0?"noTable":expanded?"noTurns":"tourFilter"),17,"#E8DEB0");none.Margin=new Thickness(14,22,15,0);lines.Add(none);}
            if(boost){
                var disabled=ascStages.Where(x=>x.Key.StartsWith(s+".",StringComparison.Ordinal)).OrderBy(x=>x.Value.cat).ThenBy(x=>x.Value.idx).ToArray();
                selected.Text=ScopeName(current)+"    "+show.Count+" / "+(show.Count+disabled.Length);
                foreach(var pair in disabled){
                    string label=locale=="zh-hans"&&!String.IsNullOrWhiteSpace(pair.Value.zh)?pair.Value.zh:ActorName(pair.Key);
                    var strip=new DockPanel{Margin=new Thickness(14,6,14,5),ToolTip=Tip(pair.Key+"\n"+T("noTurns"))};
                    Right(strip,Tone(T("readonly"),15,"Rim"));
                    strip.Children.Add(Tone(label+"   ·   #"+pair.Value.cat+"·"+pair.Value.idx,16,"Rim"));
                    var row=new Border{Child=strip,BorderThickness=new Thickness(0,0,0,1),MinHeight=39};
                    row.SetResourceReference(Border.BorderBrushProperty,"Line");lines.Add(row);
                }
            }
            list.ItemsSource=lines;scroll.ScrollToTop();
        };
        for(int j=0;j<14;j++){
            int index=j;
            var tab=Btn("w"+j,()=>{current=index;refresh();},false,false);
            tab.Name=Wp(j);tab.Template=(ControlTemplate)Resources["WeaponAction"];tab.Tag=WeaponImage(j);
            tab.FontSize=16;tab.MinHeight=39;tab.Padding=new Thickness(9,1,4,1);tab.Margin=new Thickness(2,1,5,1);
            tabs.Add(tab);side.Children.Add(tab);
        }
        recommended.Click+=(o,e)=>{expanded=false;boosted.IsChecked=false;refresh();};
        all.Click+=(o,e)=>{expanded=true;boosted.IsChecked=false;refresh();};
        boosted.Click+=(o,e)=>refresh();refresh();
        light.Stop();shell.IsEnabled=false;guideOpen=false;overlay.Children.Clear();overlay.Visibility=Visibility.Visible;
        var frame=Frame(page,true);frame.MaxWidth=1080;frame.MaxHeight=805;frame.Margin=new Thickness(19,10,19,10);overlay.Children.Add(frame);
        tabs[current].Focus();tabs[current].BringIntoView();
    }
    static IEnumerable<T> ControlsOf<T>(DependencyObject rootObject) where T:DependencyObject{
        for(int n=0;n<VisualTreeHelper.GetChildrenCount(rootObject);n++){
            var c=VisualTreeHelper.GetChild(rootObject,n);
            if(c is T)yield return (T)c;
            foreach(var found in ControlsOf<T>(c))yield return found;
        }
    }
    // Inspect the entire logical catalog, including items not yet scrolled into view.
    IEnumerable<Slider> CatalogSliders(){
        var list=ControlsOf<ItemsControl>(overlay).Single(x=>x.Name=="Catalog");
        return list.Items.Cast<DependencyObject>().SelectMany(row=>ControlsOf<Slider>(row is MoveRow?((MoveRow)row).Content:row));
    }
    void TestDirection(string dir){
        var previous=data;data=Preset("CREATE");UpdateView("tip",false);
        SetTurn("wp03.cMikiriSlash",100);SetTurn("wp03.cIaiWpOff",65);
        var path=Path.Combine(dir,"turns.json");Save(path,data);
        if(Read(path).turns["wp03.cIaiWpOff"]!=65||ValidTurns(new Dictionary<string,int>{{"wp14.cAim",1}})||ValidTurns(new Dictionary<string,int>{{"wp02.cAttack",101}}))throw new Exception("direction profile");
        if(stock.Count!=556||stock.Keys.Any(x=>!moveKey.IsMatch(x))||stock.Values.Any(x=>String.IsNullOrWhiteSpace(x.zh)||x.mode<1||x.mode>6))throw new Exception("bad move key");
        var boundary=new Record{peaks=new Dictionary<string,int>{{"wp00.cBelow",29},{"wp00.cExact",30},{"wp00.cAbove",31},{"wp00.cFull",180},{"wp00.cBad",181}}};
        var matches=boundary.peaks.Keys.Where(k=>RecommendedTurn(TurnPeak(k,boundary)));
        if(!new HashSet<string>(matches).SetEquals(new[]{"wp00.cExact","wp00.cAbove","wp00.cFull"})||RecommendedTurn(TurnPeak("wp00.cUnknown",boundary)))throw new Exception("inclusive 30 degree threshold");
        var original=weapon;weapon=1;int lng=languages.SelectedIndex;languages.SelectedIndex=1;
        SetTurn("wp03.cIaiWpOff",100);
        DirectionPage();RenderTest(dir,"turns");
        var slides=CatalogSliders().Where(x=>x.Tag as string=="wp03.cMikiriSlash").ToList();
        if(slides.Count!=1||!slides[0].IsEnabled)throw new Exception("turn slider missing");
        slides[0].Value=45;
        if(TurnValue("wp03.cMikiriSlash")!=45||TurnValue("wp03.cIaiWpOff")!=100)throw new Exception("turn slider isolation");
        var check=ControlsOf<CheckBox>(overlay).First(x=>x.Tag as string=="wp03.cMikiriSlash");
        check.IsChecked=false;check.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        if(TurnValue("wp03.cMikiriSlash")!=-45||slides[0].IsEnabled)throw new Exception("turn off");
        var tabs=ControlsOf<Button>(overlay).Where(b=>b.Name.StartsWith("wp",StringComparison.Ordinal)).ToList();
        if(tabs.Count!=14||tabs.Select(t=>t.Name).Distinct().Count()!=14)throw new Exception("weapon tabs "+tabs.Count);
        foreach(var tab in tabs){
            tab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));screen.UpdateLayout();
            ControlsOf<Button>(overlay).Single(b=>b.Name=="Recommended").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));screen.UpdateLayout();
            var current=CatalogSliders().Where(b=>b.Tag is string).ToList();
            if(current.Any(x=>!IsLSStart((string)x.Tag))||current.Count!=(tab.Name=="wp03"?2:0))throw new Exception("strict recommendations "+tab.Name);
            ControlsOf<Button>(overlay).Single(b=>b.Name=="AdvancedFilter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));screen.UpdateLayout();
            var catalog=ControlsOf<ItemsControl>(overlay).Single(x=>x.Name=="Catalog");
            var viewport=(ScrollViewer)catalog.Template.FindName("ListViewport",catalog);
            if(viewport.ScrollableHeight>0){
                viewport.ScrollToEnd();screen.UpdateLayout();
                var last=catalog.Items[catalog.Items.Count-1] as FrameworkElement;
                if(last==null||!last.IsDescendantOf(catalog)||last.ActualHeight<=0)throw new Exception("inaccessible turn row "+tab.Name);
            }
            var keys=CatalogSliders().Select(b=>b.Tag as string).Where(k=>k!=null).ToArray();
            if(!new HashSet<string>(keys).SetEquals(stock.Keys.Where(k=>k.StartsWith(tab.Name+".")))||keys.Distinct().Count()!=keys.Length)throw new Exception("all moves "+tab.Name);
        }
        SetTurn("wp03.cMikiriSlash",100);HidePanel();
        SetTurn("wp03.cIaiWpOff",65);
        ChangeEdition(1);weapon=1;DirectionPage();RenderTest(dir,"turns-blue");
        if(CatalogSliders().Any(b=>b.Tag is string))throw new Exception("unmeasured DLC actions recommended");
        ControlsOf<Button>(overlay).Single(b=>b.Name=="AdvancedFilter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));screen.UpdateLayout();
        var boost=ControlsOf<CheckBox>(overlay).Single(x=>x.Name=="BoostFilter");boost.IsChecked=true;boost.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        RenderTest(dir,"turns-boost");
        var adjustable=CatalogSliders().Where(e=>e.Tag is string).ToList();
        if(adjustable.Count!=ascStock.Keys.Count(k=>k.StartsWith("wp03.")&&k.Contains("Boost"))||adjustable.Any(e=>ascStages.ContainsKey((string)e.Tag)))throw new Exception("boost filtering");
        HidePanel();ChangeEdition(0);
        languages.SelectedIndex=lng;weapon=original;data=previous;UpdateView("tip",false);
    }
}
