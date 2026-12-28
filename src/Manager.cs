using WildsUI;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Diagnostics;

[assembly: System.Reflection.AssemblyVersion("0.23.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly: System.Reflection.AssemblyProduct("Wilds Input Manager")]

public sealed class Layout {
    public const int MaxDiveMs=500;
    public Layout(){comboMs=40;diveMs=120;dashMs=180;wheelMode="hold";wheelMs=180;mapHoldMs=1000;}
    public int mapHoldMs{get;set;}
    public string wheelMode{get;set;}
    public int wheelMs{get;set;}
    public Dictionary<string,string> itemBar{get;set;}
    public List<Manager.Route> routes{get;set;}
    public bool diveTrace{get;set;}
    public bool holdAttack{get;set;}
    public bool holdItem{get;set;}
    public bool holdGather{get;set;}
    public bool comboTrace{get;set;}
    public bool tapDash{get;set;}
    public int dashMs{get;set;}
    public bool diveGrace{get;set;}
    public int diveMs{get;set;}
    public bool comboBuffer{get;set;}
    public int comboMs{get;set;}
    public string edition{get;set;}
    public bool learnTurns{get;set;}
    public Dictionary<string,int> turns{get;set;}
    public Dictionary<string,string> actions{get;set;}
    public Dictionary<string,Dictionary<string,string>> weapons{get;set;}
    public int schema{get;set;}
    public bool share{get;set;}
    public int style{get;set;}
    public bool enabled{get;set;}
    public Dictionary<string,string> bindings{get;set;}
}
public sealed partial class Manager : Window {
    static readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=131072};
    static Layout Preset(string wheel) {
        var l=new Layout{schema=1,style=0,enabled=true,bindings=key.ToDictionary(s=>s,s=>s)};
        if(wheel!=null) { Swap(l,"N","R1");Swap(l,"E","L1");Swap(l,"W","S");if(wheel=="CREATE") l.share=true; else Swap(l,"L1",wheel); }
        return l;
    }
    static bool Safe(Layout l) {
        return key.Skip(10).All(k=>l.bindings[k]==k) && (l.share||new[]{"L1","R1","L2","R2","L3"}.Contains(l.bindings["L1"]));
    }
    static void Swap(Layout l,string row,string target) {
        string owner=l.bindings.First(x=>x.Value==target).Key,old=l.bindings[row];
        l.bindings[row]=target;l.bindings[owner]=old;
    }
    static Layout Read(string path) {
        if(new FileInfo(path).Length>131072)throw new IOException(T("tooBig"));
        string s=File.ReadAllText(path,Encoding.UTF8);
        Layout v;
        try{v=json.Deserialize<Layout>(s);}
        catch(Exception){throw new IOException(T("invalid"));}
        if(v==null||v.dashMs<100||v.dashMs>400||v.dashMs%10!=0||!WheelModes.Contains(v.wheelMode)||v.mapHoldMs<500||v.mapHoldMs>1500||v.mapHoldMs%50!=0||v.wheelMs<100||v.wheelMs>500||v.wheelMs%10!=0||v.diveMs<30||v.diveMs>Layout.MaxDiveMs||v.diveMs%10!=0||v.comboMs<10||v.comboMs>100||v.comboMs%5!=0||!ValidBar(v.itemBar)||!ValidRoutes(v.routes)||!ValidTurns(v.turns)||!ValidExtras(v)||v.style<0||v.style>=labels.Length||v.bindings==null||v.bindings.Count!=14||
           !key.All(k=>v.bindings.ContainsKey(k)&&v.bindings.ContainsValue(k))||
           !json.Deserialize<Dictionary<string,object>>(s).ContainsKey("enabled"))
            throw new IOException(T("invalid"));
        if(!Safe(v))throw new IOException(T("conflict"));
        return v;
    }
    static string Save(string path,Layout layout) {
        string revision=path==file?Guid.NewGuid().ToString("N"):null;
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        try {
            layout.edition=EditionName;
            var serialized=json.Serialize(layout);
            // Diagnostic opt-in is local. Never activate it via a shared preset.
            if(revision==null&&(layout.diveTrace||layout.comboTrace||layout.learnTurns)){
                var copy=json.Deserialize<Layout>(serialized);
                copy.diveTrace=copy.comboTrace=copy.learnTurns=false;serialized=json.Serialize(copy);
            }
            // Only the active game configuration can request a live update.
            if(revision!=null)serialized="{\"revision\":\""+revision+"\","+serialized.Substring(1);
            File.WriteAllText(temp,serialized,new UTF8Encoding(false));Read(temp);
            if(File.Exists(path))File.Replace(temp,path,path==file?path+".bak":null);
            else File.Move(temp,path);
            return revision;
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    string WindowTitle(){
        const string product="Wilds Input Manager";
        return product+(T("title")==product?"":"  ·  "+T("title"))+(dirty?"  •  "+T("unsaved"):"");
    }
    sealed class Receipt{
        public Dictionary<string,string> itemBar{get;set;}
        public string revision{get;set;} public string edition{get;set;} public string state{get;set;}
        public int? routeCount{get;set;}
        public int[] routeMissing{get;set;}
        public int? comboMs{get;set;}
        public string wheelMode{get;set;}
        public int? wheelMs{get;set;}
        public bool diveTrace{get;set;}
        public bool holdAttack{get;set;}
        public bool holdItem{get;set;}
        public bool holdGather{get;set;}
        public bool comboTrace{get;set;}
        public string profile{get;set;}
        public int? dashMs{get;set;}
        public int? diveMs{get;set;}
        public string bufferError{get;set;}
        public string rejectedRevision{get;set;}
    }
    static Receipt ReceiptAt(string path){
        try{
            if(!File.Exists(path)||new FileInfo(path).Length>131072)return null;
            using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            using(var reader=new StreamReader(stream,Encoding.UTF8))return json.Deserialize<Receipt>(reader.ReadToEnd());
        }catch(Exception){return null;} // May be between writes. Try again on the next tick.
    }
    static string LiveResult(string path,string game,string revision,int expectMs=0,int expectDive=0,int expectRoutes=0,string expectWheel="hold",int expectHold=180,bool expectTrace=false,bool expectComboTrace=false,Layout assists=null){
        var pad=ReceiptAt(Path.ChangeExtension(path,"status.json"));
        if(pad==null||pad.edition!=game)return null;
        if(pad.rejectedRevision==revision)return "hotFailed";
        if(pad.revision!=revision)return null;
        if(pad.state=="error")return "hotFailed";
        if(pad.state!="active"&&pad.state!="off"&&pad.state!="check_icons")return null;
        var turn=ReceiptAt(Path.ChangeExtension(path,"turns.status.json"));
        if(turn==null||turn.edition!=game||turn.revision!=revision)return null;
        if(turn.state=="error")return "hotTurns";
        if(turn.state!=(pad.state=="off"?"off":"active"))return null;
        if(assists!=null&&!BarMatches(assists.enabled?assists.itemBar:null,pad.itemBar))return "barFailed";
        if(assists!=null&&assists.enabled&&assists.tapDash){
            int scope=Enumerable.Range(0,14).Select(i=>Wp(i)).ToList().IndexOf(pad.profile);
            if((pad.dashMs??0)!=(SplitDash(assists,scope)?assists.dashMs:0))return "hotBuffer";
        }
        if(assists!=null&&(pad.holdAttack!=(assists.enabled&&assists.holdAttack)||pad.holdItem!=(assists.enabled&&assists.holdItem)||pad.holdGather!=(assists.enabled&&assists.holdGather)))return "hotBuffer";
        if(pad.comboTrace!=expectComboTrace||pad.diveTrace!=expectTrace||(pad.wheelMode??"hold")!=expectWheel||(SharesWheelKey(expectWheel)&&pad.wheelMs!=expectHold))return "hotBuffer";
        if(!String.IsNullOrEmpty(pad.bufferError)||(pad.comboMs??0)!=expectMs||(pad.diveMs??0)!=expectDive)return "hotBuffer";
        if((pad.routeCount??0)!=expectRoutes||pad.routeMissing!=null&&pad.routeMissing.Length>0)return "mapFailed";
        return pad.state=="check_icons"?"hotIcons":"hotOK";
    }
    System.Windows.Threading.DispatcherTimer watching;
    void StopWatching(){
        if(watching!=null){watching.Stop();watching=null;}
    }
    void WaitForGame(string revision){
        var path=file;var game=EditionName;var note=currentNote;
        int expectDive=data.enabled&&data.diveGrace?data.diveMs:0;
        int expectMs=data.enabled&&data.comboBuffer?data.comboMs:0;
        var elapsed=Stopwatch.StartNew();
        watching=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(420)};
        watching.Tick+=(o,e)=>{
            if(dirty||currentNote!=note||path!=file||game!=EditionName){StopWatching();return;}
            var result=LiveResult(path,game,revision,expectMs,expectDive,ActiveRoutes(data),data.enabled?data.wheelMode:"hold",WheelThreshold(data),data.enabled&&data.diveTrace,data.enabled&&data.comboTrace,data);
            if(result==null&&elapsed.Elapsed.TotalSeconds<60)return;
            StopWatching();
            currentNote=()=>T(result??"hotTimeout");
            message.Text=currentNote();message.ToolTip=Tip(message.Text);
        };
        watching.Start();
    }
    Layout data;
    bool locked,dirty;
    Func<string> currentNote;
    string displayCode;
    int displayStyle=-1;
    readonly CheckBox enable=new CheckBox();
    readonly GameLabel message=Text("");
    static readonly Dictionary<string,Brush> colors=new Dictionary<string,Brush>();
    static Brush ColorOf(string c){
        Brush b;
        if(!colors.TryGetValue(c,out b)){
            b=new SolidColorBrush(C(c));b.Freeze();colors[c]=b;
        }
        return b;
    }
    static GameLabel Text(string s,int size=14,string color="#182F35",bool bold=false){
        return new GameLabel{Text=s,TextWrapping=TextWrapping.Wrap,FontSize=size,Foreground=ColorOf(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
    }
    static StackPanel Line(){return new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};}
    Button Btn(string s,Action a,bool primary=false,bool refresh=true){
        var b=new Button{Padding=new Thickness(17,7,17,7),Margin=new Thickness(0,2,8,2),Foreground=Brushes.White};
        b.Style=(Style)Resources[typeof(Button)];
        
        if(primary)b.SetResourceReference(Button.BackgroundProperty,"Confirm");
        Shine(b);
        if(refresh)translations.Add(()=>b.Content=words[locale].ContainsKey(s)?T(s):s);
        else b.Content=T(s);
        b.Click+=(o,e)=>{try{a();}catch(Exception ex){if(sandbox)throw;MessageBox.Show(ex.Message,T("failed"));}};
        return b;
    }
    static void Right(DockPanel p,UIElement child){DockPanel.SetDock(child,Dock.Right);p.Children.Add(child);}
    string Label(string k){return labels[data.style][Array.IndexOf(key,k)];}
    readonly bool?[] matches=new bool?[2];
    void UpdateView(string id,bool edit=true){UpdateView(()=>T(id),edit);}
    void UpdateView(Func<string> note,bool edit=true){
        ClearPeerOffer();
        locked=true;
        try {
            DeviceCaption();
            enable.IsChecked=data.enabled;SyncChord();
            if(displayCode!=locale||displayStyle!=data.style){
                displayCode=locale;displayStyle=data.style;
                PageBar();
                BuildList();
            }else RefreshActions();
            for(int n=0;n<2;n++){
                bool match=MatchButtons(data,templates[n],weapon);
                if(matches[n]==match)continue;
                matches[n]=match;
                presets[n].SetResourceReference(Button.BackgroundProperty,match?"Hot":"Btn");
                presets[n].SetResourceReference(Button.BorderBrushProperty,match?"Glow":"Line");
            }
            RefreshHeader();RefreshHome();
            SetNote(note);
            if(edit)dirty=true;
            Title=WindowTitle();
        } finally {locked=false;}
    }
    void Choose(string wheel){
        int s=data.style;
        Layout next=Preset(wheel);
        if(weapon<0){
            next.weapons=data.weapons;next.enabled=data.enabled;
            next.holdAttack=data.holdAttack;next.holdItem=data.holdItem;next.holdGather=data.holdGather;
            next.tapDash=data.tapDash;next.dashMs=data.dashMs;
            next.comboBuffer=data.comboBuffer;next.comboMs=data.comboMs;next.diveTrace=data.diveTrace;next.comboTrace=data.comboTrace;next.diveGrace=data.diveGrace;next.diveMs=data.diveMs;next.wheelMs=data.wheelMs;next.mapHoldMs=data.mapHoldMs;
            next.itemBar=data.itemBar;next.routes=data.routes;next.turns=data.turns;next.learnTurns=data.learnTurns;
            if(next.weapons!=null&&next.weapons.Count>0){next.schema=2;next.actions=new Dictionary<string,string>();}
            data=next;data.style=s;
        }else{
            foreach(int i in RealActions())if(Writable(i))Assign(data,i,Effective(next,i),weapon);
        }
        UpdateView("changed");
    }
    void Store(){
        if(!ApproveChanges())return;
        if(!sandbox&&!IsGame(root,edition)&&!SamePath(root,OfflineDir(edition)))throw new IOException(T("missingGame"));
        installState=InspectGame(root,edition);
        if(data.enabled&&(RequiresNewInputs(data)||data.wheelMode!="hold"||data.diveTrace||data.comboTrace)&&(installState=="otherScripts"||installState=="partialScripts"))
            throw new IOException(T(installState)+" · "+T("gameManage")+" → "+T("updateLua"));
        var revision=Save(file,data);ConfigureExtras();dirty=false;StopWatching();if(animate)light.Track(apply,true);
        bool live=Linked()&&!sandbox&&RunningEdition()==edition;
        UpdateView(!Linked()?"offline":live?"hotPending":"saved",false);
        if(live)WaitForGame(revision);
    }
    void Import(){
        var d=new OpenFileDialog{Filter=T("title")+"|*.json;*.bak"};
        if(d.ShowDialog(this)==true)LoadLayout(d.FileName);
    }
    public Manager(string testDirectory=null){
        preference=Path.Combine(testDirectory??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WildsInputManager"),"language.txt");
        home=Path.GetDirectoryName(preference);
        InitEditions(testDirectory);
        string note=ReadEdition();
        SetupLanguages();
        MakeWindow(testDirectory);
        if(!sandbox)StartExtras();
        Localize(languages.SelectedIndex);
        UpdateView(note,false);
        Closed+=(o,e)=>{StopWatching();StopPad();};
        Closing+=(o,e)=>{if(guideOpen)Remember("skip",never.IsChecked==true?"1":"0");if(dirty&&!ConfirmClose())e.Cancel=true;};
    }
    void RenderTest(string dir,string id,double scale=1){
        VisualTreeHelper.SetRootDpi(screen,new DpiScale(scale,scale));
        int width=id=="small"?940:1160,height=id=="small"?590:820;
        screen.Measure(new Size(width,height));screen.Arrange(new Rect(0,0,width,height));screen.UpdateLayout();
        FitRows();
        screen.Measure(new Size(width,height));screen.Arrange(new Rect(0,0,width,height));screen.UpdateLayout();
        if(!useDiagram){
        var visited=new HashSet<ComboBox>();
        double start=rowViewport.VerticalOffset;
        for(int pass=0;pass<100;pass++){
            foreach(var box in entries.Values.Where(b=>b!=null&&b.IsDescendantOf(screen))){
                visited.Add(box);
                if(box.Foreground!=Resources["Glow"]||box.FontSize!=(box.Width<100&&box.SelectedItem.ToString().Length>4?14:18))throw new Exception("inconsistent key "+id+" "+box.SelectedItem);
            }
            var heading=ControlsOf<GameLabel>(shell).Single(t=>t.Name=="buttonHeading");
            var axis=heading.TranslatePoint(new Point(heading.ActualWidth*.5,0),screen).X;
            foreach(var box in entries.Values.Where(b=>b!=null&&b.IsDescendantOf(screen))){
                var legend=box.Template.FindName("value",box) as GameLabel;
                var pt=legend.TranslatePoint(new Point(legend.ActualWidth*.5,legend.ActualHeight*.5),box);
                var mid=box.TranslatePoint(new Point(box.ActualWidth*.5,0),screen);
                if(Math.Abs(pt.X-box.ActualWidth*.5)*scale>.55||Math.Abs(pt.Y-box.ActualHeight*.5)*scale>.55||
                   (box.Width>100&&Math.Abs(mid.X-axis)*scale>1.1))
                    throw new Exception("Off-centre binding "+id+" "+legend.Text+" "+pt+" vs "+box.RenderSize+" header "+(mid.X-axis));
            }
            foreach(var box in entries.Values.Concat(new[]{languages}).Where(b=>b.IsDescendantOf(screen))){
                var caption=box.Template.FindName("value",box) as GameLabel;
                var item=box.SelectedItem as ComboBoxItem;
                var expected=item!=null?item.Content:box.SelectedItem;
                if(caption==null||caption.Text!=Convert.ToString(expected)||caption.ActualHeight<=0)
                    throw new Exception("Missing selection "+id+" "+expected);
            }
            if(page!="all"||rowViewport.VerticalOffset>=rowViewport.ScrollableHeight-.5)break;
            rowViewport.ScrollToVerticalOffset(rowViewport.VerticalOffset+rowViewport.ViewportHeight*.8);
            screen.UpdateLayout();
        }
        if(visited.Count!=entries.Count)throw new Exception("unreachable action "+id+" "+visited.Count);
        if(page=="all"){rowViewport.ScrollToVerticalOffset(start);screen.UpdateLayout();}
        }else if(model.ActualWidth<230||inspectedList.ActualHeight<80||padSpots.Count!=(HasTouch(data.style)?16:15))throw new Exception("pad layout "+id+" "+model.RenderSize+" "+inspectedList.RenderSize);
        if(Math.Abs(VisualTreeHelper.GetDpi(message).DpiScaleX-scale)>.005)throw new Exception("test dpi "+VisualTreeHelper.GetDpi(message).DpiScaleX+" wanted "+scale);
        var headerControls=new FrameworkElement[]{editionButtons[0],editionButtons[1],manageGame,languages,ControlsOf<Button>(shell).Single(b=>b.Name=="HelpButton")};
        double headerY=headerControls[0].TranslatePoint(new Point(),screen).Y;
        if(headerControls.Any(e=>Math.Abs(e.TranslatePoint(new Point(),screen).Y-headerY)*scale>.51||Math.Abs(e.ActualHeight-headerControls[0].ActualHeight)*scale>.51))
            throw new Exception("Uneven header "+id);
        if(!useDiagram&&rowViewport.ActualHeight<85||apply.ActualWidth<40||potion.ActualHeight<35)
            throw new Exception("Layout too small "+id);
        var bitmap=new RenderTargetBitmap((int)(width*scale),(int)(height*scale),96*scale,96*scale,PixelFormats.Pbgra32);bitmap.Render(screen);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using(var stream=File.Create(Path.Combine(dir,"preview-"+id+".png")))encoder.Save(stream);
    }
    void RenderOptions(string dir,ComboBox box,string name){
        // Lay out the actual popup subtree without opening a system window.
        var list=((Popup)box.Template.FindName("PART_Popup",box)).Child;
        // Popup items inherit their scale from their logical ComboBox owner.
        double scale=VisualTreeHelper.GetDpi(box).DpiScaleX;
        // Generate item containers first. On a real popup WPF propagates its
        // monitor scale at presentation time, after the containers are attached.
        list.Measure(new Size(500,800));
        VisualTreeHelper.SetRootDpi(list,new DpiScale(scale,scale));
        list.Measure(new Size(500,800));
        var size=list.DesiredSize;
        list.Arrange(new Rect(size));list.UpdateLayout();
        if(ControlsOf<GameLabel>(list).Any(c=>Math.Abs(VisualTreeHelper.GetDpi(c).DpiScaleX-scale)>.005))throw new Exception("popup dpi "+name);
        var bitmap=new RenderTargetBitmap((int)Math.Ceiling(size.Width*scale),(int)Math.Ceiling(size.Height*scale),96*scale,96*scale,PixelFormats.Pbgra32);
        bitmap.Render(list);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using(var stream=File.Create(Path.Combine(dir,"preview-"+name+".png")))encoder.Save(stream);
    }
    void RenderMotion(string dir){
        languages.SelectedIndex=1;ChangeEdition(0);Choose("CREATE");UpdateView("tip",false);
        RenderTest(dir,"base",2.0);
        for(int j=0;j<50;j++){
            int n=j<26?0:1;
            double t=(j<26?j:j-26)*.05;

            presets[n].SetResourceReference(Button.BackgroundProperty,"Hot");
            light.SampleAt(presets[n],t);
            screen.UpdateLayout();
            var drawing=new DrawingVisual();
            using(var context=drawing.RenderOpen()){
                var brush=new VisualBrush(screen){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(15,99,327,249),Stretch=Stretch.Fill};
                context.DrawRectangle(brush,null,new Rect(0,0,654,498));
            }
            var bmp=new RenderTargetBitmap(654,498,96,96,PixelFormats.Pbgra32);bmp.Render(drawing);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
            using(var stream=File.Create(Path.Combine(dir,"frame"+j.ToString("D3")+".png")))png.Save(stream);
        }
    }
    void TestLibrary(string dir){
        languages.SelectedIndex=1;ChangeEdition(0);Guide();RenderTest(dir,"guide");never.IsChecked=true;HidePanel();
        if(Option("skip","0")!="1")throw new Exception("tutorial");
        string path=Path.Combine(dir,"Profiles","太刀 test.json");
        SaveCopy(path);Choose(null);
        string another=Path.Combine(dir,"Profiles","Default.json");
        SaveCopy(another);
        LoadLayout(path,()=>false);
        if(data.share||!dirty||Read(another).share||libraryList.Items.Count<2)throw new Exception("cancel/second profile");
        LoadLayout(path,()=>true);
        if(!data.share||data.bindings["W"]!="S"||!dirty)throw new Exception("profile");
        try{SaveCopy(file);throw new Exception("reserved");}catch(IOException){}
        string bad=Path.Combine(dir,"bad-layout.json");File.WriteAllText(bad,"{}");
        try{LoadLayout(bad);throw new Exception("invalid");}catch(IOException){}
        if(!data.share)throw new Exception("import");
        RenderTest(dir,"loaded");
        Library();RenderTest(dir,"profiles");HidePanel();
        Library();
        var layoutBytes=File.ReadAllBytes(path);
        try{RenameProfile(Path.GetFileName(path),"Default");throw new Exception("overwrote a profile");}catch(IOException){}
        try{RenameProfile(Path.GetFileName(path),@"..\bad");throw new Exception("unsafe rename");}catch(IOException){}
        string renamed=RenameProfile(Path.GetFileName(path),"太刀 · 配置2.json");
        if(!File.ReadAllBytes(renamed).SequenceEqual(layoutBytes)||File.Exists(path))throw new Exception("rename");
        EditName();RenderTest(dir,"rename");HidePanel();Guide();HidePanel();
        UpdateView("tip",false);light.Sample(entries[1]);RenderTest(dir,"wilds");light.Stop();
        ChangeEdition(1);RenderTest(dir,"small");RenderTest(dir,"ascendance");Guide();RenderTest(dir,"beta-guide");HidePanel();
        ChangeEdition(0);languages.SelectedIndex=0;never.IsChecked=false;Remember("skip","0");
    }
    [STAThread] public static int Main(string[] args){
        try{
            AppContext.SetSwitch("Switch.System.Windows.DoNotScaleForDpiChanges",false);
            if(args.Length==2&&args[0]=="--proof"){
                string dir=Path.GetFullPath(args[1]);Directory.CreateDirectory(dir);
                var wpf=new Manager(dir);
                wpf.languages.SelectedIndex=1;wpf.ChangeEdition(0);wpf.UseSlot(1);wpf.UpdateView("tip",false);
                foreach(int pct in new[]{100,125,150,200}){
                    wpf.RenderTest(dir,"dpi"+pct,pct/100.0);
                    wpf.SwitchHome(true,false);wpf.RenderTest(dir,"front"+pct,pct/100.0);wpf.SwitchHome(false,false);
                }
                wpf.light.Sample(wpf.presets[1]);wpf.RenderTest(dir,"hover",1.25);wpf.light.Stop();
                wpf.ChangeEdition(1);wpf.RenderTest(dir,"blue",1.25);
                wpf.SwitchHome(true,false);wpf.RenderTest(dir,"home-ice");
                wpf.SwitchHome(false,false);
                wpf.data=NewButtons(2);wpf.UpdateView("tip",false);wpf.Studio(false);
                wpf.padFrame(1|32);wpf.RenderTest(dir,"blue-switch",1.25);wpf.HidePanel();
                wpf.data=NewButtons(0);wpf.UpdateView("tip",false);
                wpf.RenderTest(dir,"small");wpf.RenderTest(dir,"menu",1.5);
                wpf.RenderOptions(dir,wpf.entries[0],"keydrop");wpf.RenderOptions(dir,wpf.languages,"langdrop");
                return 0;
            }
            if(args.Length==2&&args[0]=="--demo"){
                var folder=Path.GetFullPath(args[1]);Directory.CreateDirectory(folder);
                var demo=new Manager(folder);
                demo.RenderMotion(folder);return 0;
            }
            if(args.Length==2&&args[0]=="--devices"){
                var dir=Path.GetFullPath(args[1]);Directory.CreateDirectory(dir);
                var probe=new Manager(dir);probe.TestGameHub();probe.TestPresetPair(dir);probe.TestTour(dir);return 0;
            }
            bool testing=args.Length==2&&args[0]=="--test";
            if(testing)Directory.CreateDirectory(Path.GetFullPath(args[1]));
            var w=new Manager(testing?Path.GetFullPath(args[1]):null);
            if(testing){
                var dir=Path.GetFullPath(args[1]);Directory.CreateDirectory(dir);
                if(ForCulture("zh-HK")!="zh-hant"||ForCulture("es-AR")!="es419"||ForCulture("es-ES")!="es"||ForCulture("sv-SE")!="en")throw new Exception("culture");
                w.Choose("CREATE");w.entries[0].SelectedIndex=6;
                if(Effective(w.data,0)!="R2"||w.problems.Count==0)throw new Exception("combo or conflict");
                w.entries[1].SelectedIndex=4;
                if(Effective(w.data,1)!="R1"||w.entries[1].SelectedIndex!=4)throw new Exception("independent attack");
                w.weapon=1;w.UpdateView("tip",false);w.SelectPage("pet");w.entries[50].SelectedIndex=3;
                if(Effective(w.data,50,1)!="S"||Effective(w.data,50)!="W")throw new Exception("profile split");
                w.WeaponPanel();w.RenderTest(dir,"weapons");w.HidePanel();
                w.TestHome(dir);w.TestStudio(dir);w.TestExtras(dir);w.TestDirection(dir);
                w.SelectPage("all");
                if(w.entries.Count!=73)throw new Exception("advanced rows");
                w.entries[20].SelectedIndex=2;w.entries[34].SelectedIndex=14;
                w.RenderTest(dir,"advanced");
                w.TestPageCache();
                string detailed=Path.Combine(dir,"advanced.json");Save(detailed,w.data);
                var reread=Read(detailed);
                if(Effective(reread,20,1)!="W"||Effective(reread,34,1)!="CREATE"||Effective(reread,34)!="TOUCH")throw new Exception("advanced read");
                foreach(var section in sections)w.SelectPage(section);
                w.SelectPage("frequent");w.weapon=-1;w.data=Preset("CREATE");w.BuildList();
                w.data.style=0;w.Choose("CREATE");w.UpdateView("tip",false);
                var pane=w.screen;
                var pending=json.Deserialize<Layout>(json.Serialize(w.data));
                for(int i=1;i<codes.Length;i++){
                    w.languages.SelectedIndex=i;
                    if(locale!=codes[i]||ReadChoice(w.preference)!=i||!w.dirty||pending.schema!=w.data.schema||pending.style!=w.data.style||
                       pending.enabled!=w.data.enabled||pending.share!=w.data.share||key.Any(k=>pending.bindings[k]!=w.data.bindings[k]))throw new Exception("locale "+codes[i]);
                    if(words["en"].Keys.Any(k=>String.IsNullOrWhiteSpace(T(k)))||w.names[0]!=NameOf(0)||!w.Title.StartsWith("Wilds Input Manager",StringComparison.Ordinal)||!w.Title.EndsWith(T("title")+"  •  "+T("unsaved"),StringComparison.Ordinal))throw new Exception("translation "+locale);
                    string manifest=Path.Combine(dir,"manifest-test.acf");
                    File.WriteAllText(manifest,"\"language\"  \""+T("steam")+"\"");
                    if(Detect(manifest,"en")!=locale||ForCulture(T("tag"))!=locale)throw new Exception("manifest "+locale);
                    w.RenderTest(dir,locale);
                }
                w.dirty=false;w.languages.SelectedIndex=0;
                File.WriteAllText(Path.Combine(dir,"detected.txt"),w.autoCode);
                if(w.dirty||locale!=w.autoCode||ReadChoice(w.preference)!=0)throw new Exception("auto");
                File.Copy(Path.Combine(dir,"preview-zh-hans.png"),Path.Combine(dir,"preview.png"),true);
                var test=Preset("CREATE");
                foreach(var id in Enumerable.Range(0,76).Where(Writable))foreach(string b in Choices(id)){
                    Assign(test,id,b,-1);
                    if(!ValidExtras(test)||Effective(test,id)!=b)throw new Exception("action "+id);
                    if(b=="NONE")Assign(test,id,native[id],-1);
                }
                for(int wp=0;wp<14;wp++){
                    foreach(var id in Enumerable.Range(0,76).Where(Writable))Assign(test,id,physical[(wp+id)%physical.Length],wp);
                }
                string all=Path.Combine(dir,"all.json");Save(all,test);
                if(Read(all).weapons.Count!=14)throw new Exception("weapon export");
                string p=Path.Combine(dir,"roundtrip.json");w.Choose("CREATE");Save(p,w.data);Save(p,Read(p));
                if(!Read(p).share || Read(p).bindings["L1"]!="E")throw new Exception("roundtrip");
                w.TestLibrary(dir);
                w.TestEditions();
                w.TestGameHub();
                w.TestPresetPair(dir);
                w.TestTour(dir);
                return 0;
            }
            return new Application().Run(w);
        }catch(Exception e){if(args.Length>0){File.WriteAllText(Path.Combine(args.Last(),"failure.txt"),e.ToString());return 1;}MessageBox.Show(e.Message,T("title"));return 1;}
    }
}
