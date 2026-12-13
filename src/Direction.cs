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
    // Positive values enable a move. A negative value remembers its last duration
    // position while unchecked, so switching a move off is reversible.
    static readonly Regex moveKey=new Regex(@"^wp(?:0[0-9]|1[0-3])\.c[A-Za-z0-9_]{1,90}(?:\.[1-9][0-9]?\.[0-9]{1,4})?\z",RegexOptions.CultureInvariant);
    static bool ValidTurns(Dictionary<string,int> turns){
        return turns==null||turns.Count<=2048&&turns.All(t=>moveKey.IsMatch(t.Key)&&t.Value!=0&&t.Value>=-100&&t.Value<=100);
    }
    public sealed class MoveInfo {
        public int id{get;set;} public int mode{get;set;} public int cat{get;set;} public int idx{get;set;}
        public int pick{get;set;} public string signal{get;set;} public string evidence{get;set;}
        public string phase{get;set;} public string steps{get;set;}
        public string field{get;set;} public double deg{get;set;} public bool custom{get;set;}
        public string zh{get;set;} public string chord{get;set;}
        public string variant{get;set;} public bool guide{get;set;}
    }
    public sealed class Catalog {
        public string edition{get;set;}
        public int schema{get;set;} public Dictionary<string,Record> weapons{get;set;}
    }
    public sealed class Record {
        public Dictionary<string,string> names{get;set;} public Dictionary<string,string> chords{get;set;}
        public Dictionary<string,Dictionary<string,int>> reach{get;set;} public Dictionary<string,double> stageDegrees{get;set;}
    }
    static Dictionary<string,MoveInfo> StockMoves(string resource){
        using(var stream=typeof(Manager).Assembly.GetManifestResourceStream(resource))
        using(var rd=new StreamReader(stream))return new JavaScriptSerializer().Deserialize<Dictionary<string,MoveInfo>>(rd.ReadToEnd());
    }
    static readonly Lazy<Dictionary<string,MoveInfo>> wildsMoves=new Lazy<Dictionary<string,MoveInfo>>(()=>StockMoves("Moves.json"));
    static readonly Lazy<Dictionary<string,MoveInfo>> ascMoves=new Lazy<Dictionary<string,MoveInfo>>(()=>StockMoves("MovesBeta.json"));
    static readonly Lazy<Dictionary<string,Dictionary<string,MoveInfo>>> stages=new Lazy<Dictionary<string,Dictionary<string,MoveInfo>>>(()=>{
        using(var stream=typeof(Manager).Assembly.GetManifestResourceStream("StageTurns.json"))
        using(var rd=new StreamReader(stream))return new JavaScriptSerializer().Deserialize<Dictionary<string,Dictionary<string,MoveInfo>>>(rd.ReadToEnd());
    });
    static Dictionary<string,MoveInfo> wildsStock{get{return wildsMoves.Value;}}
    static Dictionary<string,MoveInfo> ascStock{get{return ascMoves.Value;}}
    static Dictionary<string,MoveInfo> stageStock{get{return stages.Value[EditionName];}}
    static Dictionary<string,MoveInfo> stock{get{return edition==1?ascStock:wildsStock;}}
    static Catalog MoveCatalog(){
        string path=Path.Combine(root,@"reframework\data\WildsInputManager.moves.json");
        try{
            if(File.Exists(path)&&new FileInfo(path).Length<2097152){
                var c=new JavaScriptSerializer().Deserialize<Catalog>(File.ReadAllText(path));
                if(c!=null&&c.schema==1&&c.weapons!=null&&c.edition==EditionName)return c;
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
    static Dictionary<string,MoveInfo> combatStock{get{return stages.Value[EditionName+"Combat"];}}
    public sealed class TrialFile {
        public int schema{get;set;} public string edition{get;set;}
        public Dictionary<string,List<TurnTrial>> rows{get;set;}
    }
    public sealed class TurnTrial {
        public string mode{get;set;} public Response compare{get;set;}
    }
    public sealed class Response {
        public int? motion{get;set;} public int? phase{get;set;} public int? first{get;set;} public int? last{get;set;}
        public int? signed{get;set;} public int? response{get;set;}
        public bool Valid(){
            return motion>=0 && phase>=-1 && first>=0 && last>first && last<100000 &&
                signed.HasValue && Math.Abs((long)signed.Value)>=30 && Math.Abs((long)signed.Value)<=175 &&
                response>=-3 && response<=Math.Abs(signed.Value)+5;
        }
    }
    static Dictionary<string,List<TurnTrial>> TrainingTrials(){
        try{
            var path=Path.Combine(root,@"reframework\data\WildsInputManager.turn-samples.json");
            if(File.Exists(path)&&new FileInfo(path).Length<=8388608){
                var s=new JavaScriptSerializer{MaxJsonLength=8388608}.Deserialize<TrialFile>(File.ReadAllText(path));
                if(s!=null&&s.schema==1&&s.edition==EditionName&&s.rows!=null)return s.rows;
            }
        }catch(Exception){/* A partial training file is never a recommendation. */}
        return new Dictionary<string,List<TurnTrial>>();
    }
    // Compare responses after ten updates, within a single signed input
    // sector and motion segment. Never combine peaks or infer hard caps.
    static string ReviewSignal(MoveInfo rule,List<TurnTrial> trials){
        if(trials==null||trials.Count<4||trials.Count>24||rule.phase=="multi")return rule.signal;
        var valid=trials.Where(t=>t!=null&&t.compare!=null&&t.compare.Valid()&&
            (String.IsNullOrEmpty(rule.phase)?t.compare.phase==-1:t.compare.phase>=0));
        var results=new HashSet<string>();
        foreach(var group in valid.GroupBy(t=>new {t.compare.motion,t.compare.phase,sector=Math.Round(t.compare.signed.Value/10.0)})){
            if(group.Max(t=>t.compare.first)-group.Min(t=>t.compare.first)>2 ||
               group.Max(t=>t.compare.last)-group.Min(t=>t.compare.last)>2 ||
               group.Max(t=>t.compare.signed)-group.Min(t=>t.compare.signed)>5)continue;
            Func<string,int[]> values=m=>group.Where(t=>t.mode==m).Select(t=>t.compare.response.Value).ToArray();
            var free=values("free");var focus=values("focus");var assist=values("assist");
            if(free.Length<2||focus.Length<2||free.Min()<30||free.Max()-free.Min()>8||focus.Max()-focus.Min()>8)continue;
            if(focus.Min()>=free.Max()-5)results.Add("reviewNative");
            else if(free.Min()-focus.Max()>=15){
                if(assist.Length>=2&&assist.Max()-assist.Min()<=8&&assist.Min()>=free.Max()-8&&assist.Min()>=focus.Max()+15)
                    results.Add("reviewGain");
                else results.Add("reviewLoss");
            }
        }
        return results.Count==1?results.Single():rule.signal;
    }
    static readonly string[] signalOrder={"reviewGain","reviewLoss","reviewAim","reviewStick","reviewLimit","reviewControl","reviewStart","reviewNative","reviewOther"};
    static double DirectAngle(string key,Record live,out MoveInfo param){
        double v;
        if(!stages.Value[EditionName+"Fields"].TryGetValue(key,out param))return -1;
        if(live.stageDegrees!=null&&live.stageDegrees.TryGetValue(key,out v)&&v>=0&&v<=180)return v;
        return param.deg;
    }
    // Keep non-focus measurements separate from game fields.
    // A combo parameter never supplies an action's maximum.
    static int Reached(Record live,string key,string mode){
        Dictionary<string,int> row;int n;
        if(live.reach==null||!live.reach.TryGetValue(key,out row)||row==null||
           !row.TryGetValue(mode,out n)||n<1||n>180)return 0;
        return n;
    }
    // The same move can use the stick normally and consult the reticle
    // during Focus. Keep those facts independent of the user's choice.
    static string FreeLabel(MoveInfo move,MoveInfo rule){
        if(rule.signal=="reviewStick"||Regex.IsMatch(rule.evidence??"",@"checkTurn|turnInputDirection|getInputDir|LeverDeg|doUpdateNoAimTurn"))return "reviewStick";
        if(rule.signal=="reviewLimit")return "reviewLimit";
        return move.mode!=0?"reviewStart":"reviewOther";
    }
    static string FocusLabel(bool selected){return selected?"stickFirst":"aimFirst";}
    ComboBox TurnTiming(int stored){
        var names=new List<string>{T("turnShort"),T("turnHalf"),T("turnMost"),T("turnFull")};
        bool custom=stored%25!=0;
        if(custom)names.Add(T("turnCustom"));
        var choice=Selection(names.ToArray(),custom?4:stored/25-1);
        choice.Width=165;choice.Height=34;choice.FontSize=15;
        choice.VerticalAlignment=VerticalAlignment.Center;
        choice.ToolTip=Tip(T("pctHelp"));return choice;
    }
    static bool Recommend(MoveInfo rule,string signal){
        if(rule.pick<=0||signal=="reviewNative")return false;
        return rule.pick==2||signal=="reviewGain"||signal=="reviewLoss";
    }
    [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int LCMapStringW(uint locale,uint flags,string src,int length,System.Text.StringBuilder dest,int size);
    static string ChineseMove(string text){
        if(locale!="zh-hant"||String.IsNullOrEmpty(text))return text;
        var dst=new System.Text.StringBuilder(text.Length*2+2);
        return LCMapStringW(0x404,0x04000000,text,text.Length,dst,dst.Capacity)>0?dst.ToString():text;
    }
    static string ObservedLabel(Record live,string key,string phase,string mode){
        int n=Reached(live,key,phase+mode);
        return n>0?n+"°":"—";
    }
    static string ObservedLine(Record live,string key,string phase){
        return T("reachFree")+" "+ObservedLabel(live,key,phase,"free")+"   "+
               T("reachFocus")+" "+ObservedLabel(live,key,phase,"focus")+"   "+
               T("reachAssist")+" "+ObservedLabel(live,key,phase,"assist");
    }
    Border TurnLine(int i,string key,MoveInfo a,Record live,bool repeated,string signal){
        var line=new DockPanel{Margin=new Thickness(11,5,9,5)};
        int value=TurnValue(key);
        int duration=Math.Abs(value);
        var timing=TurnTiming(duration);timing.Tag=key;Right(line,timing);
        MoveInfo param;double direct=DirectAngle(key,live,out param);
        bool split=key=="wp03.cMikiriSlash";
        var rule=combatStock[key];
        var focusCell=Tone("",15,"Rim");
        var freeCell=Tone(T(FreeLabel(a,rule)),15,"Rim");
        foreach(var cell in new[]{focusCell,freeCell}){
            cell.Width=108;cell.TextAlignment=TextAlignment.Center;cell.VerticalAlignment=VerticalAlignment.Center;
            cell.FitWidth=true;cell.TextWrapping=TextWrapping.NoWrap;Right(line,cell);
        }
        var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center};line.Children.Add(text);
        string title=a.id==-1?null:Lookup(live.names,a.id);
        if(IsLSStart(key))title=T(key=="wp03.cMikiriSlash"?"foresight":"specialSheathe");
        else if(locale=="zh-hans"||locale=="zh-hant"){
            if(String.IsNullOrWhiteSpace(title)||!Regex.IsMatch(title,@"[一-鿿]")||a.mode==0)title=a.zh;
            if(String.IsNullOrWhiteSpace(title))title=T("action")+" #"+(a.id==-1?a.idx:a.id);
            title=ChineseMove(title);
        }
        string chord=ButtonChord((a.id==-1?null:Lookup(live.chords,a.id))??a.chord,i);
        string actor=ActorName(key);
        var toggle=new CheckBox{Tag=key,Content=String.IsNullOrWhiteSpace(title)?actor:title,IsChecked=value>0,FontSize=18,
            Margin=new Thickness(0,3,4,2),VerticalAlignment=VerticalAlignment.Center};
        text.Children.Add(toggle);
        var sub=new List<string>();
        if(a.mode==0)sub.Add(T("stageTrial"));
        if(chord.Length>0)sub.Add(chord);
        if((locale=="zh-hans"||locale=="zh-hant")&&!String.IsNullOrEmpty(a.variant))sub.Add(ChineseMove(a.variant));
        else if(repeated&&!String.IsNullOrWhiteSpace(title)&&locale!="zh-hans"&&locale!="zh-hant")sub.Add(actor);
        if(repeated&&a.variant==null&&a.id!=-1)sub.Add("#"+a.cat+"·"+a.idx);
        if(sub.Count>0){
            var what=Tone(String.Join("  ·  ",sub),15,"Title");what.Margin=new Thickness(28,0,0,2);text.Children.Add(what);
        }
        string details=key+(a.id==-1?"":"   ·   #"+a.id);
        if(a.deg>=0)details+="\n"+T("comboLimit")+"   "+Math.Round(a.deg)+"°";
        if(direct>=0)details+="\n"+param.field+"   "+Math.Round(direct,2)+"°";
        if(a.mode==0)details=T("stageHint")+"\n"+details;
        string observed=split?T("reachSlide")+"   "+ObservedLine(live,key,"slide")+"\n"+T("reachBack")+"   "+ObservedLine(live,key,"back"):ObservedLine(live,key,"");
        details=observed+"\n"+T("tourFilter")+"\n"+details;
        {
            if(!String.IsNullOrEmpty(rule.steps))details=rule.steps+"\n"+details;
            if(!String.IsNullOrEmpty(rule.evidence))details=rule.evidence+"\n"+details;
            details=T("dirHelp")+"\n"+details;
        }
        toggle.ToolTip=Tip(details);freeCell.ToolTip=Tip(details);focusCell.ToolTip=Tip(details);
        var row=new Border{BorderThickness=new Thickness(0,0,0,1),Child=line,MinHeight=55};
        row.SetResourceReference(Border.BorderBrushProperty,"Line");
        Action repaint=()=>{
            bool on=toggle.IsChecked==true;
            focusCell.Text=T(FocusLabel(on));
            focusCell.SetResourceReference(Control.ForegroundProperty,on?"Glow":"Rim");
            timing.IsEnabled=on;timing.Opacity=on?1:.52;
            row.SetResourceReference(Border.BackgroundProperty,on?"Row":"Slot");
        };
        repaint();
        Func<int> selectedDuration=()=>timing.SelectedIndex>=0&&timing.SelectedIndex<4?(timing.SelectedIndex+1)*25:duration;
        toggle.Click+=(s,e)=>{SetTurn(key,(toggle.IsChecked==true?1:-1)*selectedDuration());repaint();};
        timing.SelectionChanged+=(s,e)=>{
            if(timing.SelectedIndex>=0)SetTurn(key,(toggle.IsChecked==true?1:-1)*selectedDuration());
        };
        return row;
    }
    // A row keeps its actual controls once opened. Scrolling away and back
    // cannot reset the edit or attach a second handler to the same control.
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
        var help=Text(T("dirHelp")+"  "+T("pctHelp"),16,"#FFF2C0");help.Margin=new Thickness(5,3,0,0);help.TextAlignment=TextAlignment.Center;help.Text=T("dirHelp")+"\n"+T("pctHelp");foot.Children.Add(help);Bottom(page,foot);
        var side=new StackPanel();var sideList=ScrollingList(side);sideList.Width=212;sideList.Margin=new Thickness(0,0,15,0);page.Children.Add(sideList);
        var main=new DockPanel();page.Children.Add(main);
        var selected=Tone("",21,"Gold");
        bool expanded=false;
        var trials=TrainingTrials();
        var analysis=Btn("turnReview",()=>{},false,false);
        analysis.Name="TurnReview";analysis.ToolTip=Tip(T("reviewHelp"));
        var all=Btn("allMoves",()=>{},false,false);
        all.Name="AdvancedFilter";all.ToolTip=Tip(T("allMoves"));
        foreach(var b in new[]{analysis,all}){
            b.Padding=new Thickness(10,4,10,4);b.MinHeight=33;b.FontSize=16;
        }
        var boosted=new CheckBox{Name="BoostFilter",Content=T("boost"),FontSize=16,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,2,8,3)};
        var filters=new WrapPanel{Margin=new Thickness(4,0,4,4)};
        filters.Children.Add(analysis);filters.Children.Add(all);if(edition==1)filters.Children.Add(boosted);
        DockTop(main,filters);selected.Margin=new Thickness(5,0,3,5);selected.FontSize=17;DockTop(main,selected);
        var columns=new DockPanel{Margin=new Thickness(0,0,0,3),MinHeight=29};columns.SetResourceReference(Panel.BackgroundProperty,"Slot");
        var timing=Tone(T("resume"),15,"Rim");timing.TextAlignment=TextAlignment.Center;timing.Width=184;Right(columns,timing);
        foreach(var title in new[]{"reachFocus","reachFree"}){
            var cell=Tone(T(title),15,"Rim");cell.TextAlignment=TextAlignment.Center;cell.Width=108;Right(columns,cell);
        }
        var desc=Tone(T("action")+"   /   "+T("button"),15,"Rim");desc.Margin=new Thickness(14,0,0,0);columns.Children.Add(desc);DockTop(main,columns);
        ScrollViewer scroll;
        var list=LongList(out scroll);main.Children.Add(list);
        var tabs=new List<Button>();int current=weapon>=0?weapon:1;
        Action refresh=()=>{
            var s=Wp(current);Record live;
            if(!library.weapons.TryGetValue(s,out live)||live==null)live=new Record();
            var model=stock.Where(x=>x.Key.StartsWith(s+".",StringComparison.Ordinal)).ToDictionary(x=>x.Key,x=>x.Value);
            // Training data can annotate this edition, never add or replace its slots.
            foreach(var q in stageStock)if(q.Key.StartsWith(s+".",StringComparison.Ordinal))model[q.Key]=q.Value;
            bool boost=edition==1&&expanded&&boosted.IsChecked==true;
            bool hasBoost=edition==1&&model.Keys.Any(k=>k.Contains("Boost")&&combatStock.ContainsKey(k)&&combatStock[k].pick>0);
            boosted.Visibility=expanded&&hasBoost?Visibility.Visible:Visibility.Collapsed;
            if(!hasBoost){boosted.IsChecked=false;boost=false;}
            var signals=new Dictionary<string,string>();
            foreach(var q in model){
                MoveInfo rule;
                if(!combatStock.TryGetValue(q.Key,out rule)||rule.pick==0)continue;
                List<TurnTrial> rows;trials.TryGetValue(q.Key,out rows);
                signals[q.Key]=ReviewSignal(rule,rows);
            }
            foreach(var b in new[]{all,analysis}){
                bool active=b==(expanded?all:analysis);
                b.SetResourceReference(Button.BorderBrushProperty,active?"Glow":"Line");
                b.SetResourceReference(Button.BackgroundProperty,active?"Hot":"Btn");
                b.SetResourceReference(Button.ForegroundProperty,active?"Glow":"Rim");
            }
            var show=model.Where(x=>signals.ContainsKey(x.Key)&&(expanded?(!boost||x.Key.Contains("Boost")):Recommend(combatStock[x.Key],signals[x.Key])))
                .OrderBy(x=>expanded?0:Array.IndexOf(signalOrder,signals[x.Key])).ThenBy(x=>x.Value.mode==0).ThenByDescending(x=>x.Value.cat).ThenBy(x=>x.Value.idx).ToList();
            selected.Text=ScopeName(current)+"    "+show.Count;
            for(int j=0;j<tabs.Count;j++){
                tabs[j].SetResourceReference(Button.BorderBrushProperty,current==j?"Glow":"Line");
                tabs[j].SetResourceReference(Button.BackgroundProperty,current==j?"Hot":"Btn");
            }
            var lines=new List<FrameworkElement>(show.Count+1);
            var repeated=new HashSet<int>(show.Select(x=>x.Value).GroupBy(x=>x.id).Where(g=>g.Count()>1).Select(g=>g.Key));
            int owner=current;
            foreach(var x in show){
                string signal;signals.TryGetValue(x.Key,out signal);
                lines.Add(new MoveRow(()=>TurnLine(owner,x.Key,x.Value,live,repeated.Contains(x.Value.id),signal)));
            }
            if(show.Count==0){
                var none=Text(T(expanded?"noTurns":"noPicks"),17,"#E8DEB0");
                none.Margin=new Thickness(14,24,15,0);lines.Add(none);
            }
            help.Text=T("dirHelp")+"\n"+T("pctHelp");
            list.ItemsSource=lines;scroll.ScrollToTop();
        };
        for(int j=0;j<14;j++){
            int index=j;
            var tab=Btn("w"+j,()=>{current=index;refresh();},false,false);
            tab.Name=Wp(j);tab.Template=(ControlTemplate)Resources["WeaponAction"];tab.Tag=WeaponImage(j);
            tab.FontSize=16;tab.MinHeight=39;tab.Padding=new Thickness(9,1,4,1);tab.Margin=new Thickness(2,1,5,1);
            tabs.Add(tab);side.Children.Add(tab);
        }
        analysis.Click+=(o,e)=>{expanded=false;boosted.IsChecked=false;refresh();};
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
    IEnumerable<CheckBox> CatalogChecks(){
        var list=ControlsOf<ItemsControl>(overlay).Single(x=>x.Name=="Catalog");
        return list.Items.Cast<DependencyObject>().SelectMany(row=>ControlsOf<CheckBox>(row is MoveRow?((MoveRow)row).Content:row));
    }
    IEnumerable<ComboBox> CatalogTimings(){
        var list=ControlsOf<ItemsControl>(overlay).Single(x=>x.Name=="Catalog");
        return list.Items.Cast<DependencyObject>().SelectMany(row=>ControlsOf<ComboBox>(row is MoveRow?((MoveRow)row).Content:row));
    }
    static void TestReview(){
        var rule=new MoveInfo{signal="reviewStart"};
        var rows=new List<TurnTrial>();
        Action<string,int> twice=(mode,v)=>{
            for(int i=0;i<2;i++)rows.Add(new TurnTrial{mode=mode,compare=new Response{first=2,last=14,motion=7,phase=-1,signed=90,response=v+i}});
        };
        twice("free",85);twice("focus",20);
        if(ReviewSignal(rule,rows)!="reviewLoss")throw new Exception("loss");
        twice("assist",84);
        if(ReviewSignal(rule,rows)!="reviewGain")throw new Exception("gain");
        rows[4].compare.phase=0;
        if(ReviewSignal(rule,rows)!="reviewLoss")throw new Exception("phase isolation");
        rows[2].compare.signed=-90;
        if(ReviewSignal(rule,rows)!=rule.signal)throw new Exception("sector isolation");
        rows[2].compare.signed=90;rows[2].compare.response=84;rows[3].compare.response=88;
        if(ReviewSignal(rule,rows)!="reviewNative")throw new Exception("native");
        rows[3].compare.motion=9;
        if(ReviewSignal(rule,rows)!=rule.signal)throw new Exception("motion isolation");
        foreach(var name in new[]{"WildsCombat","AscendanceCombat"})
            if(stages.Value[name].Values.Any(v=>!signalOrder.Contains(v.signal)))throw new Exception("unknown signal");
    }
    void TestDirection(string dir){
        var previous=data;data=Preset("CREATE");UpdateView("tip",false);
        SetTurn("wp03.cMikiriSlash",100);SetTurn("wp03.cIaiWpOff",65);
        var path=Path.Combine(dir,"turns.json");Save(path,data);
        if(Read(path).turns["wp03.cIaiWpOff"]!=65||ValidTurns(new Dictionary<string,int>{{"wp14.cAim",1}})||ValidTurns(new Dictionary<string,int>{{"wp02.cAttack",101}}))throw new Exception("direction profile");
        if(stock.Count!=556||stock.Keys.Any(x=>!moveKey.IsMatch(x))||stock.Values.Any(x=>String.IsNullOrWhiteSpace(x.zh)||x.mode<1||x.mode>6))throw new Exception("bad move key");
        var fields=stages.Value["WildsFields"];
        if(fields["wp06.cStrongStab.2.69"].deg!=30||fields["wp06.cStrongStab.2.82"].deg!=180||stages.Value["AscendanceFields"].Values.Any(x=>x.deg<0&&x.deg!=-1||x.deg>180))throw new Exception("per-slot angles");
        var iai=combatStock["wp03.cIaiWpOff"];
        if(FreeLabel(stock["wp03.cIaiWpOff"],iai)!="reviewStick"||FocusLabel(false)!="aimFirst"||FocusLabel(true)!="stickFirst")throw new Exception("independent direction labels");
        if(combatStock["wp03.cIaiWpOff"].pick!=2||combatStock["wp03.cMikiriSlash"].pick!=2)throw new Exception("LS candidates");
        if(Recommend(new MoveInfo{pick=0},"reviewGain")||Recommend(new MoveInfo{pick=2},"reviewNative")||!Recommend(new MoveInfo{pick=1},"reviewGain"))throw new Exception("recommendation gating");
        TestReview();
        if(edition!=0||stock.Keys.Concat(stageStock.Keys).Any(k=>k.Contains("Boost"))||combatStock.Keys.Any(k=>k.Contains("Boost")))throw new Exception("foreign action in Wilds");
        if(stock.ContainsKey("wp03.cIaiMoveWpOffSlash")||!ascStock.ContainsKey("wp03.cIaiMoveWpOffSlash"))throw new Exception("edition-only action");
        if(stages.Value["WildsFields"].ContainsKey("wp03.cIaiKijinSlashRed.2.29")||
           !stages.Value["AscendanceFields"].ContainsKey("wp03.cIaiKijinSlashRed.2.29"))throw new Exception("foreign field");
        var original=weapon;weapon=1;int lng=languages.SelectedIndex;languages.SelectedIndex=1;
        SetTurn("wp03.cIaiWpOff",100);
        DirectionPage();RenderTest(dir,"turns");
        var slides=CatalogTimings().Where(x=>x.Tag as string=="wp03.cMikiriSlash").ToList();
        if(slides.Count!=1||!slides[0].IsEnabled)throw new Exception("turn duration missing");
        slides[0].SelectedIndex=1;
        if(TurnValue("wp03.cMikiriSlash")!=50||TurnValue("wp03.cIaiWpOff")!=100)throw new Exception("turn duration isolation");
        var check=CatalogChecks().First(x=>x.Tag as string=="wp03.cMikiriSlash");
        check.IsChecked=false;check.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        if(TurnValue("wp03.cMikiriSlash")!=-50||slides[0].IsEnabled)throw new Exception("turn off");
        var tabs=ControlsOf<Button>(overlay).Where(b=>b.Name.StartsWith("wp",StringComparison.Ordinal)).ToList();
        if(tabs.Count!=14||tabs.Select(t=>t.Name).Distinct().Count()!=14)throw new Exception("weapon tabs "+tabs.Count);
        foreach(var tab in tabs){
            tab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));screen.UpdateLayout();
            ControlsOf<Button>(overlay).Single(b=>b.Name=="TurnReview").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));screen.UpdateLayout();
            var picks=combatStock.Where(q=>q.Value.pick==2&&q.Key.StartsWith(tab.Name+".")).Select(q=>q.Key);
            if(!new HashSet<string>(CatalogTimings().Select(x=>(string)x.Tag)).SetEquals(picks))throw new Exception("recommendations "+tab.Name);
            ControlsOf<Button>(overlay).Single(b=>b.Name=="AdvancedFilter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));screen.UpdateLayout();
            var catalog=ControlsOf<ItemsControl>(overlay).Single(x=>x.Name=="Catalog");
            var viewport=(ScrollViewer)catalog.Template.FindName("ListViewport",catalog);
            if(viewport.ScrollableHeight>0){
                viewport.ScrollToEnd();screen.UpdateLayout();
                var last=catalog.Items[catalog.Items.Count-1] as FrameworkElement;
                if(last==null||!last.IsDescendantOf(catalog)||last.ActualHeight<=0)throw new Exception("inaccessible turn row "+tab.Name);
            }
            var keys=CatalogTimings().Select(b=>b.Tag as string).Where(k=>k!=null).ToArray();
            if(!new HashSet<string>(keys).SetEquals(combatStock.Keys.Where(k=>combatStock[k].pick>0&&k.StartsWith(tab.Name+".")))||keys.Distinct().Count()!=keys.Length)throw new Exception("all moves "+tab.Name);
        }
        SetTurn("wp03.cMikiriSlash",100);HidePanel();
        SetTurn("wp03.cIaiWpOff",65);
        ChangeEdition(1);data=Preset("CREATE");weapon=1;DirectionPage();
        if(CatalogChecks().Any(b=>b.IsChecked==true)||data.turns!=null)throw new Exception("preselected recommendation");
        RenderTest(dir,"turns-blue");
        ControlsOf<Button>(overlay).Single(b=>b.Name=="TurnReview").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        RenderTest(dir,"turns-analysis");
        var practiceTurn=CatalogChecks().Single(b=>b.Tag as string=="wp03.cIaiWpOff");
        practiceTurn.IsChecked=true;practiceTurn.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        var previewChoice=CatalogTimings().Single(b=>b.Tag as string=="wp03.cIaiWpOff");
        previewChoice.SelectedIndex=1;
        RenderTest(dir,"turns-selected");
        if(TurnValue("wp03.cIaiWpOff")!=50)throw new Exception("half duration");
        if(TurnTiming(65).SelectedIndex!=4||TurnTiming(100).SelectedIndex!=3)throw new Exception("timing conversion");
        if(!new HashSet<string>(CatalogTimings().Select(x=>(string)x.Tag)).SetEquals(combatStock.Keys.Where(k=>combatStock[k].pick==2&&k.StartsWith("wp03."))))throw new Exception("combat filter");
        ControlsOf<Button>(overlay).Single(b=>b.Name=="AdvancedFilter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));screen.UpdateLayout();
        var allRows=ControlsOf<ItemsControl>(overlay).Single(x=>x.Name=="Catalog");
        var scroller=(ScrollViewer)allRows.Template.FindName("ListViewport",allRows);
        var turns=CatalogChecks().ToList();
        int foresight=turns.FindIndex(x=>(string)x.Tag=="wp03.cMikiriSlash");
        if(foresight<0||turns.Any(x=>Regex.IsMatch(x.Content.ToString(),"[A-Za-z]{3}")))throw new Exception("translated LS");
        scroller.ScrollToVerticalOffset(Math.Max(0,foresight-2)*59);RenderTest(dir,"turns-foresight");
        ControlsOf<Button>(overlay).Single(b=>b.Name=="wp12").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        screen.UpdateLayout();turns=CatalogChecks().ToList();
        if(turns.Any(x=>Regex.IsMatch(x.Content.ToString(),"[A-Za-z]{3}")))throw new Exception("translated HBG");
        scroller.ScrollToVerticalOffset(63*Math.Max(0,turns.FindIndex(x=>(string)x.Tag=="wp12.cCreepShotStart.2.20")-1));RenderTest(dir,"turns-hbg");
        ControlsOf<Button>(overlay).Single(b=>b.Name=="wp03").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));screen.UpdateLayout();
        if(CatalogTimings().Count(b=>b.Tag is string)!=combatStock.Keys.Count(k=>combatStock[k].pick>0&&k.StartsWith("wp03.")))throw new Exception("default catalog");
        ControlsOf<Button>(overlay).Single(b=>b.Name=="AdvancedFilter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));screen.UpdateLayout();
        var boost=ControlsOf<CheckBox>(overlay).Single(x=>x.Name=="BoostFilter");boost.IsChecked=true;boost.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        RenderTest(dir,"turns-boost");
        var adjustable=CatalogTimings().Where(e=>e.Tag is string).ToList();
        const string extra="wp03.cBoostRenzokuSlash.2.50";
        var knob=adjustable.Single(e=>(string)e.Tag==extra);
        var box=CatalogChecks().Single(b=>b.Tag as string==extra);
        if(knob.IsEnabled||box.IsChecked==true)throw new Exception("extra stage must start off");
        box.IsChecked=true;box.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));knob.SelectedIndex=2;
        if(!knob.IsEnabled||TurnValue(extra)!=75)throw new Exception("extra stage setting");
        Save(path,data);if(Read(path).turns[extra]!=75)throw new Exception("extra stage round trip");
        var allBoost=ascStock.Keys.Concat(stageStock.Keys).Where(k=>k.Contains("Boost")).ToArray();
        if(allBoost.Length!=204||allBoost.Count(k=>k.StartsWith("wp07."))!=15)throw new Exception("boost totals");
        allBoost=allBoost.Where(k=>combatStock.ContainsKey(k)&&combatStock[k].pick>0).ToArray();
        var boostTabs=ControlsOf<Button>(overlay).Where(b=>b.Name.StartsWith("wp",StringComparison.Ordinal)).ToArray();
        if(boostTabs.Length!=14)throw new Exception("boost weapons");
        foreach(var tab in boostTabs){
            tab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));screen.UpdateLayout();
            var keys=CatalogTimings().Select(b=>b.Tag as string).Where(k=>k!=null).ToArray();
            var expected=allBoost.Where(k=>k.StartsWith(tab.Name+".")).ToArray();
            if(expected.Length==0){if(boost.Visibility!=Visibility.Collapsed)throw new Exception("empty boost control");continue;}
            boost.IsChecked=true;boost.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));screen.UpdateLayout();
            keys=CatalogTimings().Select(b=>b.Tag as string).Where(k=>k!=null).ToArray();
            if(!new HashSet<string>(keys).SetEquals(expected)||keys.Length!=keys.Distinct().Count())throw new Exception("boost filtering "+tab.Name);
            if(tab.Name=="wp07")RenderTest(dir,"turns-gunlance");
        }
        HidePanel();ChangeEdition(0);
        languages.SelectedIndex=lng;weapon=original;data=previous;UpdateView("tip",false);
    }
}
