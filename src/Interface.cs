using WildsUI;
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.IO;
using System.Linq;

public sealed partial class Manager{
    readonly CheckBox chord=new CheckBox(),comboTrace=new CheckBox();
    readonly GameLabel comboTraceHint=Caption("","Rim",15),diveTraceHint=Caption("","Rim",15);
    readonly DockPanel chordLine=new DockPanel{Margin=new Thickness(12,0,2,0)};
    readonly Slider chordDelay=new Slider{Minimum=10,Maximum=100,SmallChange=5,LargeChange=10,TickFrequency=5,
        IsSnapToTickEnabled=true,Height=33,IsMoveToPointEnabled=true,FlowDirection=FlowDirection.LeftToRight};
    readonly GameLabel chordValue=Tone("",17,"Glow");
    readonly CheckBox holdAttack=new CheckBox(),holdItem=new CheckBox(),holdGather=new CheckBox();
    readonly GameLabel holdHint=Caption("","Rim",15);
    void BuildChord(){
        translations.Add(()=>{
            holdAttack.Content=T("holdLabel")+" · "+T("attack");
            holdItem.Content=T("holdLabel")+" · "+T("item");
            holdGather.Content=T("holdLabel")+" · "+T("n6");
            holdHint.Text=T("holdHelp");
        });
        foreach(var box in new[]{holdAttack,holdItem,holdGather}){
            box.Margin=new Thickness(7,5,0,1);box.FontSize=16;
            box.Click+=(s,e)=>{
                data.holdAttack=holdAttack.IsChecked==true;
                data.holdItem=holdItem.IsChecked==true;
                data.holdGather=holdGather.IsChecked==true;
                UpdateView("changed");
            };
        }
        chordValue.Width=79;chordValue.TextAlignment=TextAlignment.Right;
        chordValue.FlowDirection=FlowDirection.LeftToRight;
        Right(chordLine,chordValue);
        chordDelay.Template=(ControlTemplate)Resources["TurnSlider"];
        chordLine.Children.Add(chordDelay);
        translations.Add(()=>{
            comboTrace.Content=T("comboTrace");
            comboTraceHint.Text=ComboTraceHelp();
            comboTrace.ToolTip=Tip(ComboTraceHelp());
            chord.Content=T("chord");
            chord.ToolTip=Tip(T("chordHelp"));chordLine.ToolTip=Tip(T("chordHelp"));
            System.Windows.Automation.AutomationProperties.SetName(chordDelay,T("chord")+" (ms)");
        });
        comboTrace.Click+=(s,e)=>{
            data.comboTrace=comboTrace.IsChecked==true;
            UpdateView("changed");
            if(data.comboTrace)comboTraceHint.BringIntoView();
        };
        chord.Click+=(s,e)=>{
            data.comboBuffer=chord.IsChecked==true;
            UpdateView("changed");
            if(data.comboBuffer)chordLine.BringIntoView();
        };
        chordDelay.ValueChanged+=(s,e)=>{
            if(locked||data==null||!data.enabled||!data.comboBuffer)return;
            int ms=(int)Math.Round(chordDelay.Value/5)*5;
            if(ms==data.comboMs)return;
            data.comboMs=ms;chordValue.Text="+"+ms+" ms";
            dirty=true;Title=WindowTitle();SetNote(()=>T("changed"));
        };
    }
    string ComboTraceHelp(){return T("comboTraceHelp")+(edition==1?"\n"+T("guideTraceHelp"):"");}
    void SyncChord(){
        comboTraceHint.Text=ComboTraceHelp();comboTrace.ToolTip=Tip(comboTraceHint.Text);
        SyncDive();
        holdAttack.IsEnabled=holdItem.IsEnabled=holdGather.IsEnabled=data.enabled;
        holdAttack.IsChecked=data.holdAttack;
        holdItem.IsChecked=data.holdItem;
        holdGather.IsChecked=data.holdGather;
        comboTrace.IsEnabled=data.enabled;comboTrace.IsChecked=data.comboTrace;
        comboTrace.Opacity=data.enabled?1:.52;
        comboTraceHint.Visibility=data.enabled&&data.comboTrace?Visibility.Visible:Visibility.Collapsed;
        chord.IsEnabled=data.enabled;
        chord.IsChecked=data.comboBuffer;
        chord.Opacity=data.enabled?1:.52;
        chordLine.Visibility=data.enabled&&data.comboBuffer?Visibility.Visible:Visibility.Collapsed;
        chordDelay.Value=data.comboMs;chordValue.Text="+"+data.comboMs+" ms";
    }
    readonly CheckBox dive=new CheckBox(),diveTrace=new CheckBox();
    readonly DockPanel diveLine=new DockPanel{Margin=new Thickness(12,0,2,0)};
    readonly Slider diveDelay=new Slider{Minimum=30,Maximum=Layout.MaxDiveMs,SmallChange=10,LargeChange=30,TickFrequency=10,
        IsSnapToTickEnabled=true,Height=33,IsMoveToPointEnabled=true,FlowDirection=FlowDirection.LeftToRight};
    readonly GameLabel diveValue=Tone("",17,"Glow");
    void BuildDive(){
        diveValue.Width=79;diveValue.TextAlignment=TextAlignment.Right;
        diveValue.FlowDirection=FlowDirection.LeftToRight;
        Right(diveLine,diveValue);
        diveDelay.Template=(ControlTemplate)Resources["TurnSlider"];
        diveLine.Children.Add(diveDelay);
        translations.Add(()=>{
            diveTrace.Content=T("diveTrace");diveTraceHint.Text=T("traceHelp");
            diveTrace.ToolTip=Tip(T("traceHelp"));
            dive.Content=T("dive");
            dive.ToolTip=Tip(T("diveHelp"));diveLine.ToolTip=Tip(T("diveHelp"));
            System.Windows.Automation.AutomationProperties.SetName(diveDelay,T("dive")+" (ms)");
        });
        diveTrace.Click+=(s,e)=>{
            data.diveTrace=diveTrace.IsChecked==true;
            UpdateView("changed");
        };
        dive.Click+=(s,e)=>{
            data.diveGrace=dive.IsChecked==true;
            UpdateView("changed");
            if(data.diveGrace)diveLine.BringIntoView();
        };
        diveDelay.ValueChanged+=(s,e)=>{
            if(locked||data==null||!data.enabled||!data.diveGrace)return;
            int ms=(int)Math.Round(diveDelay.Value/10)*10;
            if(ms==data.diveMs)return;
            data.diveMs=ms;diveValue.Text=ms+" ms";
            dirty=true;Title=WindowTitle();SetNote(()=>T("changed"));
        };
    }
    void SyncDive(){
        diveTraceHint.Visibility=data.enabled&&data.diveTrace?Visibility.Visible:Visibility.Collapsed;
        diveTrace.IsEnabled=data.enabled;
        diveTrace.IsChecked=data.diveTrace;
        diveTrace.Opacity=data.enabled?1:.52;
        dive.IsEnabled=data.enabled;
        dive.IsChecked=data.diveGrace;
        dive.Opacity=data.enabled?1:.52;
        diveLine.Visibility=data.enabled&&data.diveGrace?Visibility.Visible:Visibility.Collapsed;
        diveDelay.Value=data.diveMs;diveValue.Text=data.diveMs+" ms";
    }
    Button wheelSettings;
    static readonly string[] WheelModes={"hold","toggle","split","tapWheel"};
    static bool SharesWheelKey(string mode){return mode=="split"||mode=="tapWheel";}
    static int WheelThreshold(Layout layout){return layout.wheelMode=="tapWheel"?layout.mapHoldMs:layout.wheelMs;}
    static string WheelModeLabel(string mode){return T("wheel_"+mode);}
    string WheelHelp(string mode,string keyCode){
        return T("wheelHelp_"+mode).Replace("{0}",KeyLabel(keyCode));
    }
    void OpenWheel(){
        var p=PanelBase("wheelSettings");
        var itemBar=SmallButton("itemBar",OpenBar,true);itemBar.Name="ItemBar";p.Children.Add(itemBar);
        p.Children.Add(SmallButton("wheelChord",()=>{HidePanel();Studio(false,new string[0],null,false,null,true);}));
        p.Children.Add(Caption(T("wheelChordHelp"),"Rim",15));
        p.Children.Add(Filigree());
        var current=Effective(data,14,weapon);
        var keys=VisibleChoices(14).Where(x=>routeKeys.Contains(x)||x==current).ToArray();
        var mode=Selection(WheelModes.Select(WheelModeLabel).ToArray(),Array.IndexOf(WheelModes,data.wheelMode));
        var trigger=Selection(keys.Select(KeyLabel).ToArray(),Array.IndexOf(keys,current));
        mode.Name="WheelMode";trigger.Name="WheelKey";
        p.Children.Add(Caption(deviceNames[data.style]+"   ·   "+T("trigger")+"   ·   "+ScopeName(weapon),"Gold"));
        p.Children.Add(trigger);
        p.Children.Add(Caption(T("wheelScope"),"Gold"));
        p.Children.Add(mode);
        var timing=new StackPanel();
        var label=Caption("","Glow");
        var slider=new Slider{Name="WheelDelay",Minimum=100,Maximum=500,SmallChange=10,LargeChange=50,
            TickFrequency=10,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Value=data.wheelMs,Height=36,
            Template=(ControlTemplate)Resources["TurnSlider"],FlowDirection=FlowDirection.LeftToRight};
        var mapDelay=new Slider{Name="MapDelay",Minimum=500,Maximum=1500,SmallChange=50,LargeChange=100,
            TickFrequency=50,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Value=data.mapHoldMs,Height=36,
            Template=(ControlTemplate)Resources["TurnSlider"],FlowDirection=FlowDirection.LeftToRight};
        timing.Children.Add(label);timing.Children.Add(slider);timing.Children.Add(mapDelay);p.Children.Add(timing);
        var help=Caption("","Rim");p.Children.Add(help);
        p.Children.Add(Filigree());
        var map=Effective(data,34,weapon);
        var call=Effective(data,40,weapon);
        var preview=Caption("","Glow");p.Children.Add(preview);
        var warning=Text("",16,"#FFB979");p.Children.Add(warning);
        var plan=NewButtons(data.style);
        string planKey=Effective(plan,14),planMap=Effective(plan,34),planCall=Effective(plan,40);
        var suggestion=new DockPanel{Name="WheelSuggestion",Margin=new Thickness(0,7,0,0)};
        var changes=Caption("","Gold");changes.Name="WheelChanges";
        var recommend=SmallButton("wheelRecommend",()=>{
            map=planMap;call=planCall;
            trigger.SelectedIndex=Array.IndexOf(keys,planKey);
            mode.SelectedIndex=Array.IndexOf(WheelModes,plan.wheelMode);
        });
        recommend.Name="WheelRecommend";recommend.MaxWidth=200;
        recommend.VerticalAlignment=VerticalAlignment.Center;
        Right(suggestion,recommend);suggestion.Children.Add(changes);p.Children.Add(suggestion);
        var bar=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,10,0,0)};
        var ok=SmallButton("applyMap",()=>{
            data.wheelMode=WheelModes[mode.SelectedIndex];data.wheelMs=(int)slider.Value;data.mapHoldMs=(int)mapDelay.Value;
            Assign(data,14,keys[trigger.SelectedIndex],weapon);
            if(map!=Effective(data,34,weapon))Assign(data,34,map,weapon);
            if(call!=Effective(data,40,weapon))Assign(data,40,call,weapon);
            HidePanel();UpdateView("changed");
        },true);
        ok.Name="WheelApply";
        var cancel=SmallButton("cancel",HidePanel);
        bar.Children.Add(ok);bar.Children.Add(cancel);p.Children.Add(bar);
        Action refresh=()=>{
            var code=keys[trigger.SelectedIndex];
            var kind=WheelModes[mode.SelectedIndex];
            bool timed=SharesWheelKey(kind),longMap=kind=="tapWheel";
            timing.Visibility=timed?Visibility.Visible:Visibility.Collapsed;
            slider.Visibility=longMap?Visibility.Collapsed:Visibility.Visible;
            mapDelay.Visibility=longMap?Visibility.Visible:Visibility.Collapsed;
            label.Text=T("hold")+"   "+(int)(longMap?mapDelay.Value:slider.Value)+" ms   ·   "+T(longMap?"map":"wheel");
            help.Text=WheelHelp(kind,code);
            preview.Text=(timed&&Overlap(code,map)?"":T("map")+"   "+KeyLabel(map)+"        ")+T("wheelCall")+"   "+KeyLabel(call);
            var diff=new System.Collections.Generic.List<string>();
            Action<string,string,string> change=(title,from,to)=>{
                if(from!=to)diff.Add(T(title)+"    "+KeyLabel(from)+" → "+KeyLabel(to));
            };
            change("wheel",code,planKey);change("map",map,planMap);change("wheelCall",call,planCall);
            // Keep timing and intentional mode changes. Only suggest a new layout
            // for different buttons or a map collision that needs tap / hold.
            bool offer=diff.Count>0||(Overlap(code,map)&&!timed);
            if(offer&&kind!=plan.wheelMode)diff.Add(WheelModeLabel(kind)+" → "+WheelModeLabel(plan.wheelMode));
            changes.Text=String.Join("\n",diff);
            suggestion.Visibility=offer?Visibility.Visible:Visibility.Collapsed;
            ok.IsEnabled=timed||!Overlap(code,map);
            warning.Text=!ok.IsEnabled?T("map")+" + "+T("wheel")+"   →   "+WheelModeLabel("tapWheel"):
                WheelMayBlock(code)?WheelWarning(code):"";
            warning.Visibility=warning.Text==""?Visibility.Collapsed:Visibility.Visible;
        };
        recommend.Click+=(s,e)=>{refresh();ok.Focus();};
        trigger.SelectionChanged+=(s,e)=>refresh();mode.SelectionChanged+=(s,e)=>refresh();
        slider.ValueChanged+=(s,e)=>refresh();mapDelay.ValueChanged+=(s,e)=>refresh();
        refresh();PanelFor(p,false,cancel,true);
    }
    readonly Button[] presets=new Button[2];
    Button apply,potion;
    ScrollViewer rowViewport;
    readonly Border gutter=new Border{Width=0};
    void AlignRows(){
        if(rowViewport.ViewportWidth>0){
            double width=Math.Max(0,rowViewport.ActualWidth-rowViewport.ViewportWidth);
            if(Math.Abs(gutter.Width-width)>.01)gutter.Width=width;
        }
    }
    static void DockTop(DockPanel p,UIElement child){DockPanel.SetDock(child,Dock.Top);p.Children.Add(child);}
    static void Bottom(DockPanel p,UIElement child){DockPanel.SetDock(child,Dock.Bottom);p.Children.Add(child);}
    ToolTip Tip(string content){
        return new ToolTip{
            Content=Text(content,16,"#FFFCE9"),MaxWidth=500,Padding=new Thickness(10,5,10,6),
            Language=Language,FontFamily=FontFamily,FlowDirection=FlowDirection,
            Background=(Brush)Resources["Solid"],BorderBrush=(Brush)Resources["Rim"]
        };
    }
    GameLabel LabelText(string id,int size=15,string brush="Gold"){
        var t=new GameLabel{FontSize=size,TextWrapping=TextWrapping.Wrap};translations.Add(()=>t.Text=T(id));
        t.SetResourceReference(Control.ForegroundProperty,brush);return t;
    }
    const double HeaderHeight=36;
    static void HeaderColumn(Grid header,GameLabel title,FrameworkElement control,double width){
        int col=header.ColumnDefinitions.Count;
        header.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(width+10)});
        if(title!=null){
            title.FontSize=16;title.Margin=new Thickness(7,0,5,5);
            title.TextWrapping=TextWrapping.NoWrap;title.FitWidth=true;
            Grid.SetColumn(title,col);header.Children.Add(title);
        }
        control.Height=HeaderHeight;control.Width=width;control.Margin=new Thickness(5,0,5,0);
        Grid.SetColumn(control,col);Grid.SetRow(control,1);header.Children.Add(control);
    }
    void MakeWindow(string testDirectory){
        using(var input=typeof(Manager).Assembly.GetManifestResourceStream("Skin.xaml"))Resources=(ResourceDictionary)XamlReader.Load(input);
        FontSize=17; UseLayoutRounding=true;SnapsToDevicePixels=true;
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
        TextOptions.SetTextRenderingMode(this,TextRenderingMode.Grayscale);
        var area=SystemParameters.WorkArea;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Width=Math.Min(1280,area.Width);Height=Math.Min(870,area.Height);MinWidth=Math.Min(928,area.Width);MinHeight=Math.Min(620,area.Height);
        home=Path.GetDirectoryName(preference);
        animate=Option("motion","1")!="0";
        motion.IsChecked=animate;never.IsChecked=Option("skip","0")=="1";
        Palette(edition==1);
        motion.Click+=(o,e)=>{animate=motion.IsChecked==true;light.Stop();sparks.Clear();UpdatePointer();RefreshCrest();RefreshGlass();Remember("motion",animate?"1":"0");};
        Content=screen;Backdrop();
        var outer=new DockPanel{Margin=new Thickness(23,5,23,6)};shell.Children.Add(outer);
        var header=new DockPanel{MinHeight=100,Margin=new Thickness(12,0,12,1)};
        DockTop(outer,header);
        var controls=new Grid{VerticalAlignment=VerticalAlignment.Center};
        controls.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        controls.RowDefinitions.Add(new RowDefinition{Height=new GridLength(HeaderHeight)});
        EditionControls(controls);
        languages.FontSize=17;languages.HorizontalContentAlignment=HorizontalAlignment.Left;Shine(languages);
        HeaderColumn(controls,LabelText("language",16),languages,200);
        var help=Btn("?",()=>Guide());help.Name="HelpButton";help.FontSize=20;help.Padding=new Thickness(0);
        translations.Add(()=>help.ToolTip=Tip(T("tutorial")));HeaderColumn(controls,null,help,38);Right(header,controls);
        logo.MaxWidth=202;logo.Height=99;logo.Stretch=Stretch.Uniform;logo.HorizontalAlignment=HorizontalAlignment.Left;
        logo.Effect=new DropShadowEffect{BlurRadius=6,ShadowDepth=2};
        header.Children.Add(logo);
        // No separate command bar. Each action belongs to its panel.
        var main=new DockPanel();outer.Children.Add(main);
        var settings=new DockPanel();
        var side=new StackPanel{Margin=new Thickness(24,13,24,6)};
        var commands=new StackPanel{Margin=new Thickness(24,4,24,19)};
        commands.Children.Add(Filigree());
        apply=Btn("save",Store,true);
        apply.MinHeight=44;apply.Padding=new Thickness(14,4,14,4);apply.Margin=new Thickness(0,5,0,2);apply.FontSize=19;
        apply.SetResourceReference(Button.BorderBrushProperty,"Rim");
        commands.Children.Add(apply);Bottom(settings,commands);
        sideViewport=ScrollingList(side);settings.Children.Add(sideViewport);
        var left=Frame(settings);
        left.Width=304;main.Children.Add(left);
        screen.SizeChanged+=(o,e)=>{left.Width=screen.ActualWidth<1060?260:screen.ActualWidth<1200?279:304;};
        var padTitle=LabelText("device",19,"Title");padTitle.Margin=new Thickness(6,0,0,4);var padHead=new DockPanel();
        padHead.Children.Add(padTitle);side.Children.Add(padHead);
        device=Btn("device",()=>DevicePanel(),false,false);
        device.MinHeight=40;device.Margin=new Thickness(0,0,0,6);device.Padding=new Thickness(5,2,5,3);
        device.SetResourceReference(Button.BorderBrushProperty,"Rim");side.Children.Add(device);
        var label=LabelText("presets",19,"Title");label.Margin=new Thickness(6,3,0,6);side.Children.Add(label);
        for(int i=0;i<2;i++){
            int index=i;var rail=new DockPanel{Margin=new Thickness(0,0,0,7)};
            var more=Btn("rename",()=>EditSlot(index),false,false);
            more.Content="…";more.Width=40;more.Padding=new Thickness(0,0,0,5);more.FontSize=20;more.Margin=new Thickness(6,0,0,0);
            translations.Add(()=>more.ToolTip=Tip(T("rename")+"   /   "+T("putSlot")));
            Right(rail,more);
            var b=Btn("presets",()=>UseSlot(index),false,false);
            presets[i]=b;b.MinHeight=43;b.FontSize=18;b.Padding=new Thickness(9,4,9,5);b.Margin=new Thickness(0);
            rail.Children.Add(b);side.Children.Add(rail);
        }
        var rule=Filigree();rule.Margin=new Thickness(6,4,6,4);side.Children.Add(rule);
        var weaponLabel=LabelText("weapon",16);weaponLabel.Margin=new Thickness(5,0,0,4);
        side.Children.Add(weaponLabel);
        selectWeapon=Btn("common",WeaponPanel);selectWeapon.Name="chooseWeapon";selectWeapon.MinHeight=41;selectWeapon.Margin=new Thickness(4,0,4,4);
        selectWeapon.Template=(ControlTemplate)Resources["WeaponAction"];side.Children.Add(selectWeapon);
        turnButton=Btn("direction",DirectionPage);turnButton.MinHeight=39;turnButton.Margin=new Thickness(4,1,4,8);
        turnButton.Padding=new Thickness(7,3,7,3);turnButton.SetResourceReference(Button.ForegroundProperty,"Title");side.Children.Add(turnButton);
        var optionsRule=Filigree();optionsRule.Margin=new Thickness(6,2,6,2);side.Children.Add(optionsRule);
        BuildChord();BuildDive();
        assistance=Btn("assistance",OpenAssistance);
        assistance.MinHeight=41;assistance.Margin=new Thickness(4,1,4,7);
        assistance.SetResourceReference(Button.ForegroundProperty,"Title");
        assistHost=side;
        wheelSettings=Btn("wheelSettings",OpenWheel);
        wheelSettings.Margin=new Thickness(4,2,4,4);wheelSettings.MinHeight=38;
        wheelSettings.Padding=new Thickness(6,3,6,3);
        wheelSettings.SetResourceReference(Button.ForegroundProperty,"Title");
        assistContent.Children.Add(wheelSettings);
        dashSettings=Btn("tapDash",OpenDash);
        dashSettings.Margin=wheelSettings.Margin;dashSettings.MinHeight=38;dashSettings.Padding=wheelSettings.Padding;
        dashSettings.SetResourceReference(Button.ForegroundProperty,"Title");
        assistContent.Children.Add(dashSettings);
        assistContent.Children.Add(holdAttack);
        assistContent.Children.Add(holdItem);
        assistContent.Children.Add(holdGather);
        holdHint.Margin=new Thickness(12,4,4,6);
        assistContent.Children.Add(holdHint);
        foreach(var cb in new[]{enable,chord,dive,motion}){
            cb.Margin=new Thickness(7,5,0,1);cb.FontSize=17;
            if(cb==enable){side.Children.Add(assistance);side.Children.Add(cb);side.Children.Add(assistContent);}
            else if(cb==motion)side.Children.Add(cb);
            else {
                assistContent.Children.Add(cb);assistContent.Children.Add(cb==chord?chordLine:diveLine);
                if(cb==chord){
                    comboTrace.Margin=new Thickness(7,5,0,1);comboTrace.FontSize=16;
                    comboTraceHint.Margin=new Thickness(12,4,4,6);
                    assistContent.Children.Add(comboTrace);assistContent.Children.Add(comboTraceHint);
                }
            }
        }
        diveTrace.Margin=new Thickness(7,5,0,1);diveTrace.FontSize=16;
        assistContent.Children.Add(diveTrace);
        diveTraceHint.Margin=new Thickness(12,4,4,6);assistContent.Children.Add(diveTraceHint);
        translations.Add(()=>{enable.Content=T("enable");motion.Content=T("motion");});
        translations.Add(()=>selectWeapon.ToolTip=Tip(T("hint")));
        Resources["Alert"]=ColorOf("#FFB06F");
        var surface=new DockPanel{Margin=new Thickness(23,12,19,12)};main.Children.Add(Frame(surface));
        var table=listArea;
        DockTop(table,tabs);
        var band=Grad("#220B0C0E","#140B0C0E",0);band.GradientStops.Add(new GradientStop(C("#740D0B08"),.14));band.GradientStops.Add(new GradientStop(C("#790D0B08"),.93));
        var head=new DockPanel{Background=band,Margin=new Thickness(0,0,0,2),MinHeight=32};
        Right(head,gutter);Right(head,new Border{Width=7});
        foreach(string field in new[]{"button","original"}){
            var tx=LabelText(field,17,"Rim");tx.Name=field+"Heading";tx.TextAlignment=TextAlignment.Center;var divider=Grad("#00B6B2A1","#00B6B2A1");
            divider.GradientStops.Add(new GradientStop(C("#92D4C8A4"),.5));
            Right(head,new Border{Width=field=="button"?186:130,Padding=new Thickness(0,0,1,0),BorderThickness=new Thickness(1,0,0,0),BorderBrush=divider,Child=tx});
        }
        actionHeading.SetResourceReference(Control.ForegroundProperty,"Title");
        actionHeading.Margin=new Thickness(34,0,0,0);head.Children.Add(actionHeading);DockTop(table,head);
        var info=new StackPanel{Margin=new Thickness(0,0,0,7)};
        Bottom(surface,info);
        info.Children.Add(Filigree());
        var status=new DockPanel{Margin=new Thickness(9,2,11,0),MinHeight=48};
        potion=Btn("profiles",()=>Library());
        potion.Template=(ControlTemplate)Resources["LibraryAction"];
        potion.Padding=new Thickness(8,2,7,2);potion.Margin=new Thickness(14,0,0,0);
        potion.FontSize=17;potion.SetResourceReference(Button.ForegroundProperty,"Rim");
        translations.Add(()=>System.Windows.Automation.AutomationProperties.SetName(potion,T("profiles")));
        potion.Tag=crest;Right(status,potion);
        conflict=Btn("detected",()=>ConflictWindow(problems,false));conflict.Foreground=ColorOf("#FFB979");
        conflict.Padding=new Thickness(9,4,9,4);conflict.MaxWidth=188;conflict.Margin=new Thickness(4,0,0,0);
        Right(status,conflict);
        setupAction=SmallButton("gameManage",GamePanel,true);
        setupAction.Name="SetupAction";setupAction.MaxWidth=170;
        setupAction.VerticalAlignment=VerticalAlignment.Center;
        Right(normalStatus,setupAction);
        message.MaxLines=3;
        message.Foreground=Brushes.White;message.FontSize=16;message.Margin=new Thickness(3,1,0,1);
        normalStatus.Children.Add(message);status.Children.Add(normalStatus);status.Children.Add(peerOffer);info.Children.Add(status);
        table.Children.Add(rowHost);MakeHome(surface);
        enable.Click+=(o,e)=>{data.enabled=enable.IsChecked==true;UpdateView("changed");};
        PreviewKeyDown+=(o,e)=>{
            if(e.Key==System.Windows.Input.Key.Escape&&overlay.IsVisible&&!libraryList.IsDropDownOpen&&(tourIndex==null||!tourIndex.IsDropDownOpen)&&(practice==null||!practice.IsDropDownOpen)){if(!initialDevice)HidePanel();e.Handled=true;}
        };
        if(testDirectory==null)Loaded+=(s,e)=>{DeviceFirst(true);ResumeHome();};
    }

    static ScrollViewer ScrollingList(Panel content){
        var list=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        EdgeFade(list);
        return list;
    }
    // Keep the original pixel scrollbar. WPF only instantiates templates for
    // the viewport and a small margin, while all bindings stay addressable.
    ItemsControl LongList(out ScrollViewer viewport){
        var list=new ItemsControl{
            Name="Catalog",Template=(ControlTemplate)Resources["LongList"],
            ItemsPanel=(ItemsPanelTemplate)Resources["LongRows"],Focusable=false
        };
        VirtualizingPanel.SetIsVirtualizing(list,true);
        VirtualizingPanel.SetScrollUnit(list,ScrollUnit.Pixel);
        VirtualizingPanel.SetCacheLength(list,new VirtualizationCacheLength(.35));
        VirtualizingPanel.SetCacheLengthUnit(list,VirtualizationCacheLengthUnit.Page);
        list.ApplyTemplate();
        viewport=(ScrollViewer)list.Template.FindName("ListViewport",list);
        EdgeFade(viewport);
        return list;
    }
    static void EdgeFade(ScrollViewer list){
        Action shadeEdge=()=>{
            // Fade only the clipped edge of the viewport, never the scrollbar.
            if(list.Template==null||VisualTreeHelper.GetChildrenCount(list)==0)return;
            var presenter=list.Template.FindName("PART_ScrollContentPresenter",list) as ScrollContentPresenter;
            if(presenter==null)return;
            bool top=list.VerticalOffset>.5,bottom=list.ScrollableHeight-list.VerticalOffset>.5;
            if(!top&&!bottom){presenter.OpacityMask=null;return;}
            var fade=Grad(top?"#00FFFFFF":"#FFFFFFFF",bottom?"#00FFFFFF":"#FFFFFFFF");
            double part=Math.Min(.25,22/Math.Max(1,list.ViewportHeight));
            fade.GradientStops.Add(new GradientStop(Colors.White,part));
            fade.GradientStops.Add(new GradientStop(Colors.White,1-part));fade.Freeze();
            presenter.OpacityMask=fade;
        };
        list.ScrollChanged+=(s,e)=>shadeEdge();
        list.SizeChanged+=(s,e)=>shadeEdge();
    }
    static Grid Filigree(){
        var g=new Grid{Height=14,IsHitTestVisible=false};
        var half=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        foreach(double shift in new double[]{0,22}){
            var stroke=new Border{Height=1,Margin=new Thickness(shift,0,shift,1),Opacity=shift==0?.82:.35};
            stroke.SetResourceReference(Border.BackgroundProperty,"InkLine");
            half.Children.Add(stroke);
        }
        g.Children.Add(half);
        foreach(var dir in new[]{HorizontalAlignment.Left,HorizontalAlignment.Right}){
            var end=Shape("M0 7 L5 2 10 7 5 12Z M3 7 L5 5 7 7 5 9Z M11 7 L21 3 18 7 21 11Z M24 5 L28 2 46 2 42 5Z M49 2 H63 L60 4 H46Z","InkLine");
            end.HorizontalAlignment=dir;end.RenderTransformOrigin=new Point(.5,.5);
            if(dir==HorizontalAlignment.Right)end.RenderTransform=new ScaleTransform(-1,1);
            g.Children.Add(end);
        }
        var emblem=Shape("M0 7 L15 5 20 7 15 9Z M15 7 L24 0 20 5 18 7 20 9 24 14Z M21 7 L29 0 37 7 29 14Z M24 7 L29 3 34 7 29 11Z M38 7 L43 5 58 7 43 9Z M43 7 L34 0 38 5 40 7 38 9 34 14Z","InkLine");
        emblem.HorizontalAlignment=HorizontalAlignment.Center;
        g.Children.Add(emblem);
        var seed=Shape("M0 7 L3 4 6 7 3 10Z","Gold");
        seed.HorizontalAlignment=HorizontalAlignment.Center;g.Children.Add(seed);
        return g;
    }
    void FitRows(){
        if(rowViewport==null||rows==null||rows.Count==0)return;
        double dpi=VisualTreeHelper.GetDpi(screen).DpiScaleY;
        double fit=Math.Max(39,Math.Min(54,Math.Floor((rowViewport.ActualHeight-3)*dpi/rows.Count)/dpi));
        foreach(Border row in rows)if(row.Tag is int&&row.MinHeight!=fit)row.MinHeight=fit;
    }
}
