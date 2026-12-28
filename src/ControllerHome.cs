using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using WildsUI;

public sealed partial class Manager {
    // Keep the latest two surfaces decoded, regardless of how many layouts are visited.
    static readonly Dictionary<int,BitmapImage> shells=new Dictionary<int,BitmapImage>();
    static BitmapImage Housing(int style,bool ice){
        var id=style+(ice?5:0);
        BitmapImage bmp;
        if(!shells.TryGetValue(id,out bmp)){
            bmp=Artwork("Pad"+id+".png");
            if(shells.Count>=2)shells.Remove(shells.Keys.First());
            shells[id]=bmp;
        }
        return bmp;
    }
    sealed class PadGlyph:Border{
        internal Brush ink;
        internal Color glow;
        internal Func<bool> motion;
        int paint=-1;
        bool pointed,active,held;
        readonly TranslateTransform slide=new TranslateTransform();
        internal PadGlyph(){
            BorderThickness=new Thickness(1.8);Background=Brushes.Transparent;RenderTransform=slide;
        }
        internal void Hover(bool hit){pointed=hit;Paint(active,held);}
        internal void Paint(bool selected,bool down){
            active=selected;held=down;
            int state=down?3:pointed?2:selected?1:0;
            if(paint==state)return;
            bool move=paint>=0&&motion!=null&&motion();paint=state;
            if(move&&state>1){
                var aura=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=11,ShadowDepth=0,Opacity=.88,Color=glow};
                aura.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.BlurRadiusProperty,new DoubleAnimation(3,13,TimeSpan.FromMilliseconds(125)));
                Effect=aura;
            }else Effect=null;
            double next=down?1.4:pointed?-1.8:0;
            if(move)slide.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(slide.Y,next,TimeSpan.FromMilliseconds(down?55:110)));
            else {slide.BeginAnimation(TranslateTransform.YProperty,null);slide.Y=next;}
            if(state==0){
                BorderBrush=Brushes.Transparent;Background=Brushes.Transparent;
                ((GameLabel)Child).Foreground=ink??Brushes.White;
            }else{
                SetResourceReference(BorderBrushProperty,state>1?"Glow":"Gold");
                ((GameLabel)Child).SetResourceReference(Control.ForegroundProperty,state>1?"Glow":"Gold");
                Background=state==3?ColorOf("#7F376267"):ColorOf("#2F00000C");
            }
        }
    }
    readonly Grid padHome=new Grid();
    readonly StackPanel assistContent=new StackPanel();
    StackPanel assistHost;
    Button assistance;
    void OpenAssistance(){
        var p=PanelBase("assistance");
        var turns=SmallButton("direction",()=>{HidePanel();DirectionPage();});
        p.Children.Add(turns);
        Unparent(assistContent);assistContent.Visibility=Visibility.Visible;
        p.Children.Add(assistContent);
        p.Children.Add(Filigree());
        p.Children.Add(Caption(T("chordHelp"),"Rim"));
        p.Children.Add(Caption(T("diveHelp"),"Rim"));
        var done=SmallButton("close",HidePanel,true);
        p.Children.Add(done);
        PanelFor(p,false,done,true);
    }
    void RestoreAssist(){
        if(assistContent.Parent!=assistHost){
            Unparent(assistContent);assistHost.Children.Insert(assistHost.Children.IndexOf(enable)+1,assistContent);
            assistContent.Visibility=useDiagram?Visibility.Collapsed:Visibility.Visible;
        }
    }
    readonly DockPanel listArea=new DockPanel();
    readonly DispatcherTimer settle=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(75)};
    Button listButton,followButton,addRoute,manageRoutes,comboKey;
    Grid comboStrip;
    GameLabel comboTitle,comboPair;
    GameLabel liveLine,deviceLine,choiceLine;
    readonly StackPanel inspected=new StackPanel();
    ScrollViewer inspectedList;
    readonly Dictionary<string,PadGlyph> padSpots=new Dictionary<string,PadGlyph>();
    readonly Dictionary<int,StackPanel> lookupPages=new Dictionary<int,StackPanel>();
    bool useDiagram,fixedChoice;
    int artworkId=-1,focusMask=16,queuedMask,litMask;
    string homeLocale;
    Grid model;
    static int BitOf(string keyName){int n=Array.IndexOf(routeKeys,keyName);return n<0?0:1<<n;}
    static string[] KeysDown(int mask){return routeKeys.Where((k,i)=>(mask&(1<<i))!=0).ToArray();}
    static int KeyCount(int mask){int n=0;while(mask>0){n++;mask&=mask-1;}return n;}
    static GameLabel CenterLine(string text,int size,string brush){
        var t=Tone(text,size,brush);t.TextAlignment=TextAlignment.Center;t.FitWidth=true;
        t.TextWrapping=TextWrapping.NoWrap;t.Margin=new Thickness(3,3,3,3);
        return t;
    }
    void MakeHome(DockPanel host){
        var modes=new UniformGrid{Columns=2,Margin=new Thickness(4,1,4,7)};
        studioButton=Btn("studio",()=>SwitchHome(true,true));
        listButton=Btn("listMode",()=>SwitchHome(false,true));
        foreach(var b in new[]{studioButton,listButton}){
            b.Margin=new Thickness(4,1,4,1);b.Padding=new Thickness(6,2,6,3);
            b.Height=43;b.FontSize=19;modes.Children.Add(b);
        }
        DockTop(host,modes);
        padHome.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1.45,GridUnitType.Star)});
        padHome.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star),MinWidth=260});
        var stage=new DockPanel{Margin=new Thickness(0,6,12,6)};padHome.Children.Add(stage);
        var deviceRow=new DockPanel();
        var source=SmallButton("source",InputSource);
        source.Name="InputSource";source.Width=126;source.FontSize=14;source.MinHeight=31;
        Right(deviceRow,source);deviceLine=CenterLine("",20,"Title");
        deviceLine.VerticalAlignment=VerticalAlignment.Center;deviceRow.Children.Add(deviceLine);DockTop(stage,deviceRow);
        liveLine=CenterLine("",15,"Glow");liveLine.TextWrapping=TextWrapping.Wrap;liveLine.MaxLines=2;DockTop(stage,liveLine);
        var spacer=Filigree();spacer.Margin=new Thickness(9,5,9,1);DockTop(stage,spacer);
        // The combo belongs to the layout, never to the inspected button.
        comboStrip=new Grid{Margin=new Thickness(8,4,8,2),MinHeight=52};
        comboStrip.ColumnDefinitions.Add(new ColumnDefinition());
        comboStrip.ColumnDefinitions.Add(new ColumnDefinition());
        var comboInfo=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        comboTitle=CenterLine("",16,"Title");comboPair=CenterLine("",17,"Gold");
        comboTitle.Margin=comboPair.Margin=new Thickness(2,0,2,1);
        comboInfo.Children.Add(comboTitle);comboInfo.Children.Add(comboPair);
        comboStrip.Children.Add(comboInfo);
        comboKey=SmallButton("setShortcut",OpenCombo);
        comboKey.Name="HomeCombo";comboKey.MinHeight=40;comboKey.VerticalAlignment=VerticalAlignment.Center;
        Grid.SetColumn(comboKey,1);comboStrip.Children.Add(comboKey);
        Bottom(stage,comboStrip);
        model=new Grid();stage.Children.Add(model);
        var rail=new DockPanel{Margin=new Thickness(10,12,10,10)};
        var casework=new Border{Child=rail,CornerRadius=new CornerRadius(12),Margin=new Thickness(0,4,0,10),BorderThickness=new Thickness(1)};
        casework.SetResourceReference(Border.BorderBrushProperty,"Line");
        casework.SetResourceReference(Border.BackgroundProperty,"Slot");
        Grid.SetColumn(casework,1);padHome.Children.Add(casework);
        var line=new DockPanel{Margin=new Thickness(0,0,0,3)};
        followButton=SmallButton("follow",()=>{settle.Stop();fixedChoice=!fixedChoice;SyncChoice();});
        followButton.Width=109;followButton.FontSize=14;Right(line,followButton);
        choiceLine=CenterLine("",19,"Gold");line.Children.Add(choiceLine);DockTop(rail,line);
        DockTop(rail,Filigree());
        var actions=new StackPanel{Margin=new Thickness(0,4,0,0)};
        addRoute=SmallButton("newMap",()=>OpenRoute(focusMask),true);
        manageRoutes=SmallButton("manageMaps",()=>Studio(false,null,null,true));
        foreach(var b in new[]{addRoute,manageRoutes}){
            b.Margin=new Thickness(2,2,2,2);b.MinHeight=36;b.Padding=new Thickness(5,2,5,3);b.FontSize=16;actions.Children.Add(b);
        }
        Bottom(rail,actions);
        inspectedList=ScrollingList(inspected);rail.Children.Add(inspectedList);
        settle.Tick+=(o,e)=>{settle.Stop();if(!fixedChoice&&useDiagram&&overlay.Visibility!=Visibility.Visible)ChooseMask(queuedMask);};
        overlay.IsVisibleChanged+=(o,e)=>{
            if(!useDiagram||sandbox)return;
            if(overlay.IsVisible){settle.Stop();if(padFrame==ObservePad)StopPad();}
            else Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(ResumeHome));
        };
        StateChanged+=(o,e)=>{if(WindowState==WindowState.Minimized&&padFrame==ObservePad)StopPad();else ResumeHome();};
        useDiagram=!sandbox&&Option("editor-view","pad")!="list";
        var content=new Grid();content.Children.Add(listArea);content.Children.Add(padHome);
        host.Children.Add(content);
        ToggleMode();
    }
    void ToggleMode(){
        assistance.Visibility=useDiagram?Visibility.Visible:Visibility.Collapsed;
        turnButton.Visibility=assistContent.Visibility=useDiagram?Visibility.Collapsed:Visibility.Visible;
        listArea.Visibility=useDiagram?Visibility.Collapsed:Visibility.Visible;
        padHome.Visibility=useDiagram?Visibility.Visible:Visibility.Collapsed;
        foreach(var b in new[]{studioButton,listButton}){
            bool hot=(b==studioButton)==useDiagram;
            b.SetResourceReference(Button.ForegroundProperty,hot?"Glow":"Rim");
            b.SetResourceReference(Button.BackgroundProperty,hot?"Hot":"Btn");
            b.SetResourceReference(Button.BorderBrushProperty,hot?"Glow":"Line");
        }
    }
    void SwitchHome(bool on,bool remember){
        if(useDiagram==on)return;
        useDiagram=on;settle.Stop();ToggleMode();
        if(on)RefreshHome();else {StopPad();FitRows();}
        if(remember)Remember("editor-view",on?"pad":"list");
        if(currentNote!=null)SetNote(currentNote);
    }
    void ResumeHome(){
        if(!useDiagram||sandbox||!IsLoaded||WindowState==WindowState.Minimized||overlay.Visibility==Visibility.Visible||monitor!=null)return;
        padFrame=ObservePad;monitor=NewMonitor();
        padClock=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(16)};
        padClock.Tick+=(o,e)=>TickPad();padClock.Start();
    }
    void RefreshHome(){
        if(!useDiagram)return;
        int id=data.style+(blue?5:0);
        if(id!=artworkId||homeLocale!=locale){
            if(padFrame==ObservePad)StopPad();
            homeLocale=locale;artworkId=id;
            padSpots.Clear();model.Children.Clear();settle.Stop();
            fixedChoice=false;focusMask=BitOf("R1");litMask=0;
            var tint=blue?C("#5550ACF8"):C("#3DF0BC53");
            model.Background=new RadialGradientBrush(tint,Colors.Transparent){RadiusX=.54,RadiusY=.5};
            model.Children.Add(PadGraphic(padSpots,k=>{
                settle.Stop();int mask=BitOf(k);
                fixedChoice=!(fixedChoice&&mask==focusMask);ChooseMask(mask);
            },k=>{
                if(k==null){settle.Stop();return;}
                if(!fixedChoice&&litMask==0)QueueMask(BitOf(k));
            }));
            liveLine.Text=T("noPad");
        }
        deviceLine.Text=deviceNames[data.style]+"   ·   "+ScopeName(weapon);
        comboTitle.Text=T("combo");comboPair.Text=AttackPair();
        comboKey.Content=ShortcutCaption();comboKey.ToolTip=Tip(ComboHelp());
        manageRoutes.Content=T("manageMaps")+"  ("+(data.routes==null?0:data.routes.Count)+")";
        lookupPages.Clear();ChooseMask(focusMask);ResumeHome();
    }
    void QueueMask(int value){
        settle.Stop();queuedMask=value;
        if(!fixedChoice&&value!=focusMask&&KeyCount(value)<=3)settle.Start();
    }
    void ObservePad(int mask){
        int was=litMask;litMask=Math.Max(0,mask);Illuminate();
        liveLine.Text=mask<=0?PadState(mask):KeyText(String.Join(" + ",KeysDown(mask).Select(KeyLabel)));
        if(mask>0&&(mask&~was)!=0&&!fixedChoice&&!inspectedList.IsMouseOver)
            QueueMask(mask);
    }
    void Illuminate(){
        foreach(var pair in padSpots){
            int bit=BitOf(pair.Key);pair.Value.Paint((focusMask&bit)!=0,(litMask&bit)!=0);
        }
    }
    void SyncChoice(){
        followButton.Content=T(fixedChoice?"pinKey":"follow");
        followButton.SetResourceReference(Button.ForegroundProperty,fixedChoice?"Gold":"Glow");
        followButton.ToolTip=Tip(T(fixedChoice?"releaseKey":"listenHelp"));
        if(currentNote!=null&&currentNote()==T("tip"))SetNote(currentNote);
    }
    void TestHome(string dir){
        var baseline=json.Serialize(data);var prev=weapon;bool pending=dirty;
        languages.SelectedIndex=1;weapon=-1;
        for(int style=0;style<5;style++){
            data=NewButtons(style);UpdateView("tip",false);SwitchHome(true,true);
            RenderTest(dir,"home"+style);
            if(Option("editor-view","")!="pad")throw new Exception("mode memory");
            ObservePad(BitOf("L1")|BitOf("R1"));ChooseMask(queuedMask);
            if(KeyCount(focusMask)!=2)throw new Exception("chord");
            fixedChoice=true;ObservePad(BitOf("R2"));
            if(KeyCount(focusMask)!=2||settle.IsEnabled)throw new Exception("pin");
            if(style==0){
                if(!comboStrip.IsDescendantOf(padHome)||comboKey.IsDescendantOf(inspected)||comboKey.Content.ToString()!=T("setShortcut"))throw new Exception("combo ownership");
                RenderTest(dir,"chord-home");
                ChooseMask(BitOf("W"));
                if(!addRoute.Content.ToString().Contains(KeyLabel("W")))throw new Exception("trigger caption");
                OpenRoute(focusMask);RenderTest(dir,"new-mapping");
                var accept=ControlsOf<Button>(overlay).Single(k=>k.Name=="ApplyMap");
                var output=ControlsOf<ComboBox>(overlay).Single(k=>k.Name=="Output0");
                if(accept.IsEnabled||output.SelectedIndex!=0)throw new Exception("unexpected output");
                output.SelectedIndex=1;
                if(!accept.IsEnabled)throw new Exception("explicit output");
                HidePanel();
                OpenCombo();RenderTest(dir,"combo-home-edit");
                ControlsOf<Button>(overlay).Single(k=>k.Name=="ApplyMap").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(overlay.Visibility==Visibility.Visible||focusMask!=BitOf("L3")||!fixedChoice||!dirty)throw new Exception("direct apply");
                RenderTest(dir,"home-after");
                var mapping=QuickRoute();mapping.on=false;
                if(ShortcutCaption()!=T("mapOff"))throw new Exception("disabled shown as active");
                Array.Reverse(mapping.output);
                if(QuickRoute()!=mapping)throw new Exception("reversed combo not found");
                data=NewButtons(style);fixedChoice=false;UpdateView("tip",false);
                ChooseMask(BitOf("L1"));RenderTest(dir,"home-left");
                OpenAssistance();RenderTest(dir,"assistance");HidePanel();
                if(assistContent.Parent!=assistHost)throw new Exception("lost assistance");
            }
            fixedChoice=false;ObservePad(0);ChooseMask(BitOf("R1"));
            if(style==2)RenderTest(dir,"small");
        }
        screen.UpdateLayout();
        var b=ControlsOf<ComboBox>(inspected).Single(t=>t.Name=="Inspect0");
        b.SelectedIndex=Array.IndexOf(VisibleChoices(0),"R2");
        if(Effective(data,0)!="R2")throw new Exception("home edit");
        Guide();HidePanel();
        if(!useDiagram)throw new Exception("view restore");
        SwitchHome(false,true);
        if(Option("editor-view","")!="list")throw new Exception("list memory");
        data=json.Deserialize<Layout>(baseline);weapon=prev;dirty=pending;UpdateView("tip",false);
    }
    void OpenRoute(int mask){
        var keys=KeysDown(mask);
        Studio(false,keys,null,false);
    }
    void ChooseMask(int mask){
        if(mask<=0||KeyCount(mask)>3)return;
        settle.Stop();focusMask=mask;Illuminate();SyncChoice();
        var keys=KeysDown(mask);
        choiceLine.Text=KeyText(String.Join(" + ",keys.Select(KeyLabel)));
        addRoute.Content=T("mapFrom").Replace("{0}",choiceLine.Text);
        addRoute.FontSize=addRoute.Content.ToString().Length>26?14:16;
        addRoute.ToolTip=Tip(T("trigger")+"   "+choiceLine.Text+"\n"+T("mapHelp"));
        inspected.Children.Clear();inspectedList.ScrollToTop();
        StackPanel list;
        if(!lookupPages.TryGetValue(mask,out list)){
            if(lookupPages.Count>=24)lookupPages.Clear();
            list=new StackPanel();lookupPages[mask]=list;
            var matches=(data.routes??new List<Route>()).Where(r=>(r.scope=="all"||r.scope==ScopeKey(weapon))&&
                (keys.Length==1?r.input.Contains(keys[0]):r.input.Length==keys.Length&&keys.All(r.input.Contains))).ToList();
            if(matches.Count>0){
                list.Children.Add(Caption(T("shortcuts"),"Gold",15));
                foreach(var r in matches){
                    var edit=SmallButton("editMap",()=>Studio(false,r.input,r));
                    edit.Content=(r.on?"◆ ":"◇ ")+r.title;
                    edit.ToolTip=Tip(InputText(r)+"  →  "+OutputText(r));list.Children.Add(edit);
                    list.Children.Add(Caption(PhaseName(r.phase)+"  ·  "+OutputText(r),"Title",14));
                }
            }
            if(keys.Length>1){
                if(matches.Count==0)list.Children.Add(Caption(T("noMap"),"Rim",16));
            }else{
                var ids=Sources(keys[0],weapon);
                list.Children.Add(Caption(T("action")+"   ·   "+ids.Length,"Title",16));
                foreach(int i in ids){
                    var line=new DockPanel{Margin=new Thickness(1,3,0,3)};
                    var opts=VisibleChoices(i);
                    var box=Selection(opts.Select(k=>ChoiceName(k,true)).ToArray(),Array.IndexOf(opts,ViewBinding(i,Effective(data,i,weapon))));
                    box.Name="Inspect"+i;box.Width=95;Right(line,box);
                    box.DropDownOpened+=(o,e)=>{settle.Stop();fixedChoice=true;SyncChoice();};
                    box.SelectionChanged+=(o,e)=>{
                        if(locked||box.SelectedIndex<0||!box.IsDescendantOf(inspected))return;
                        var code=opts[box.SelectedIndex];
                        if(code==ViewBinding(i,Effective(data,i,weapon)))return;
                        fixedChoice=true;focusMask=BitOf(code=="BOTH"?"CREATE":routeKeys.Contains(code)?code:keys[0]);
                        RebindOne(i,code);
                    };
                    line.Children.Add(ActionWithOriginal(i));list.Children.Add(line);
                }
                if(ids.Length==0)list.Children.Add(Caption("—","Rim"));
                if(HasBar(data))foreach(var pair in data.itemBar.Where(x=>x.Value==keys[0])){
                    var edit=SmallButton("itemBar",OpenBar);
                    edit.Content=BarName(Array.IndexOf(barIds,pair.Key));list.Children.Add(edit);
                }
                if(keys[0]==Effective(data,9,weapon)||keys[0]==Effective(data,14,weapon)||WheelMayBlock(keys[0]))
                    list.Children.Add(SmallButton("itemBar",OpenBar));
            }
        }
        inspected.Children.Add(list);
    }
}
