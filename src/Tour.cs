using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using WildsUI;

public sealed partial class Manager {
    Button turnButton;
    ComboBox tourIndex;
    ScrollViewer sideViewport;
    double savedSideOffset,savedRowOffset;
    string savedPage;
    // Keep the target, language key and instruction together. A jump from
    // the contents menu must behave like advancing one page at a time.
    sealed class Lesson {
        public readonly string phase,title,body;
        public readonly FrameworkElement target;
        public Lesson(string group,string label,FrameworkElement control,string copy){
            phase=group;title=label;target=control;body=copy;
        }
    }
    ComboBox practice;
    Lesson[] Lessons(){
        var check=conflict.Visibility==Visibility.Visible?(FrameworkElement)conflict:entries[0];
        string setup=Linked()?T("scriptsReady")+"   ·   "+T("diagnose"):
            T(installState)+"\n"+T("gameManage")+" → "+T(installState=="failed"?"diagnose":SetupLabel(installState))+"\n"+T("guidePick");
        return new[]{
            new Lesson("tourPrep","gameVersion",(FrameworkElement)editionButtons[0].Parent,T("tourIntro")+"\n"+T("tourGame")),
            new Lesson("tourPrep","device",device,T("iconTip")+" "+T("step1")),
            new Lesson("tourPrep","gameManage",manageGame,setup),
            new Lesson("tourBasic","button",entries[0],T("tourTry")),
            new Lesson("tourBasic","save",apply,T("tourSave")+"\n"+(Linked()?T("save")+" → "+T("hotOK"):T("gameManage")+" → "+T(installState=="failed"?"diagnose":SetupLabel(installState)))),
            new Lesson("tourMore","presets",(FrameworkElement)presets[1].Parent,T("tourPreset")+"\n"+ExampleHint()),
            new Lesson("tourMore","tourCheck",check,T("tourConflict")+" "+T("shared")+"\n"+T("peerHelp")),
            new Lesson("tourMore","advanced",tabButtons["combat"],T("tourAdvanced")),
            new Lesson("tourMore","weapon",selectWeapon,T("tourWeapon")),
            new Lesson("tourMore","combo",comboStrip,T("tip")+"\n"+T("shortcutDemo").Replace("{0}",KeyLabel("L3"))),
            new Lesson("tourMore","studio",studioButton,T("listenHelp")+" "+T("mapHelp")+"\n"+T("source")+"   ·   "+T("steamHelp")),
            new Lesson("tourMore","paddles",manageRoutes,T("start")+" → "+T("manageMaps")+" → "+T("paddles")+"\n"+T("paddleHelp")),
            new Lesson("tourMore","holdLabel",holdAttack,T("holdHelp")+"\n"+T("mouseHelp")),
            new Lesson("tourMore","chord",chord,T("chordHelp")+"\n"+T("demoNote")),
            new Lesson("tourMore","dive",dive,T("diveHelp")),
            new Lesson("tourMore","wheelSettings",wheelSettings,T("wheelSettings")+" → "+T("wheelChord")+"\n"+T("wheelChordHelp")+"\n"+WheelModeLabel(data.wheelMode)+"   ·   "+WheelHelp(data.wheelMode,Effective(data,14,weapon))),
            new Lesson("tourMore","itemBar",wheelSettings,T("wheelSettings")+" → "+T("itemBar")+"\n"+T("barHelp")+"\n"+T("freeRight")+" → "+T("applyMap")+" → "+T("save")),
            new Lesson("tourMore","tapDash",dashSettings,T("assistance")+" → "+T("tapDash")+"\n"+T("tourDash").Replace("{0}",data.dashMs.ToString())+"\n"+T("demoNote")),
            new Lesson("tourMore","direction",turnButton,T("dirHelp")+"\n"+T("reviewHelp")),
            new Lesson("tourMore","turnReview",turnButton,T("tryTurn")+" "+T("demoNote")),
            new Lesson("tourMore","resume",turnButton,T("tourDemo")+" "+T("pctHelp")),
            new Lesson("tourManage","profiles",potion,T("shelf")),
            new Lesson("tourManage","rename",potion,T("tourFiles")),
            new Lesson("tourManage","enable",enable,T("tourToggle")),
            new Lesson("tourManage","language",languages,T("tourLang")),
            new Lesson("tourManage","motion",motion,T("tourMotion"))
        };
    }
    // These controls have no binding to the user's data, including unsaved edits.
    DockPanel DemoSlider(bool buffer){
        var demo=new DockPanel{Margin=new Thickness(17,7,17,7),VerticalAlignment=VerticalAlignment.Center};
        var readout=Tone(buffer?"40 ms":"100%",18,"Glow");
        readout.Width=84;readout.TextAlignment=TextAlignment.Right;readout.FlowDirection=FlowDirection.LeftToRight;Right(demo,readout);
        var sample=new Slider{Name=buffer?"BufferDemo":"TourDemo",Minimum=buffer?10:1,Maximum=100,Value=buffer?40:100,
            TickFrequency=buffer?5:1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,SmallChange=buffer?5:1,Height=42,
            Template=(ControlTemplate)Resources["TurnSlider"],FlowDirection=FlowDirection.LeftToRight};
        sample.ValueChanged+=(o,e)=>readout.Text=Math.Round(sample.Value)+(buffer?" ms":"%");
        demo.Children.Add(sample);return demo;
    }
    DockPanel PracticeDash(){
        var panel=new DockPanel{Margin=new Thickness(16,5,16,5),VerticalAlignment=VerticalAlignment.Center};
        var result=Tone("",17,"Glow");result.Name="DashResult";result.FitWidth=true;
        result.TextWrapping=TextWrapping.NoWrap;result.TextAlignment=TextAlignment.Center;
        DockTop(panel,result);
        var sample=new Slider{Name="DashDemo",Minimum=10,Maximum=500,Value=80,SmallChange=10,LargeChange=50,
            TickFrequency=10,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Height=37,
            Template=(ControlTemplate)Resources["TurnSlider"],FlowDirection=FlowDirection.LeftToRight};
        Action show=()=>result.Text=(int)sample.Value+" ms   →   "+
            (sample.Value<data.dashMs?T("evade")+" / "+T("crouch"):T("dash"));
        sample.ValueChanged+=(o,e)=>show();show();panel.Children.Add(sample);return panel;
    }
    string PracticeResult(){
        if(practice.SelectedIndex<0)return "";
        var code=VisibleChoices(0)[practice.SelectedIndex];
        if(code=="NONE")return T("unbindHelp");
        // Use the same checks as Save on an isolated, unsaved copy.
        var plan=json.Deserialize<Layout>(json.Serialize(data));
        Assign(plan,0,code,weapon);
        var conflicts=new System.Collections.Generic.List<int>();
        DetectProblems(weapon,new System.Collections.Generic.List<string>(),false,plan,conflicts);
        if(conflicts.Count>0)return T("detected")+"   ·   "+String.Join(" / ",conflicts.Select(NameOf))+"\n"+T("tourConflict");
        return T("tourClear");
    }
    FrameworkElement PracticeButton(){
        var box=new DockPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(14,0,14,0)};
        var keys=VisibleChoices(0);
        practice=new ComboBox{Name="PracticeButton",Width=142,Height=40,FontSize=19,FontFamily=LegendFace(),
            HorizontalContentAlignment=HorizontalAlignment.Center,FlowDirection=FlowDirection.LeftToRight,MaxDropDownHeight=230,
            ItemsSource=keys.Select(k=>ChoiceName(k,false)).ToArray(),SelectedIndex=Array.IndexOf(keys,ViewBinding(0,Effective(data,0,weapon)))};
        practice.PreviewMouseWheel+=(o,e)=>{if(!practice.IsDropDownOpen)e.Handled=true;};
        practice.SetResourceReference(ComboBox.ForegroundProperty,"Glow");
        System.Windows.Automation.AutomationProperties.SetName(practice,T("demoNote"));
        Right(box,practice);
        var name=Tone(NameOf(0),18,"Title");name.Margin=new Thickness(4,0,7,0);
        name.TextWrapping=TextWrapping.NoWrap;name.FitWidth=true;box.Children.Add(name);return box;
    }
    // Magnify a single control once per step. A live VisualBrush otherwise
    // invalidates the entire source tree on each animated frame.
    static Brush TourSnapshot(FrameworkElement target){
        var w=target.ActualWidth;var h=target.ActualHeight;
        if(w<1||h<1)return null;
        double ratio=Math.Min(380.0/w,72.0/h)*VisualTreeHelper.GetDpi(target).DpiScaleX*2;
        int width=Math.Max(1,(int)Math.Round(w*ratio)),height=Math.Max(1,(int)Math.Round(h*ratio));
        var shot=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();
        try{
            target.SetValue(GameLabel.ZoomSourceProperty,true);
            target.UpdateLayout();
            var source=new VisualBrush(target){Stretch=Stretch.Fill,AutoLayoutContent=false};
            using(var dc=visual.RenderOpen())dc.DrawRectangle(source,null,new Rect(0,0,width,height));
            shot.Render(visual);shot.Freeze();
        }finally{target.ClearValue(GameLabel.ZoomSourceProperty);}
        var image=new ImageBrush(shot){Stretch=Stretch.Uniform};
        image.Freeze();return image;
    }
    bool returnDiagram;
    void StopGuide(){
        Remember("skip",never.IsChecked==true?"1":"0");
        guideOpen=false;shell.IsHitTestVisible=true;shell.CacheMode=null;RefreshCrest();
        SelectPage(savedPage);
        sideViewport.ScrollToVerticalOffset(savedSideOffset);rowViewport.ScrollToVerticalOffset(savedRowOffset);
        tourIndex=null;practice=null;SwitchHome(returnDiagram,false);
    }
    void Guide(){
        if(guideOpen)return;
        savedSideOffset=sideViewport.VerticalOffset;savedRowOffset=rowViewport.VerticalOffset;
        returnDiagram=useDiagram;savedPage=page;SelectPage("frequent");
        light.Stop();guideOpen=true;RefreshCrest();
        if(!sandbox)shell.CacheMode=new BitmapCache(1);
        overlay.Children.Clear();shell.IsHitTestVisible=false;overlay.Visibility=Visibility.Visible;
        KeyboardNavigation.SetTabNavigation(overlay,KeyboardNavigationMode.Cycle);
        var field=new Canvas{IsHitTestVisible=false};
        var mark=new Border{BorderThickness=new Thickness(1.5),CornerRadius=new CornerRadius(10),Background=ColorOf("#163FB791")};
        mark.SetResourceReference(Border.BorderBrushProperty,"Glow");field.Children.Add(mark);overlay.Children.Add(field);
        var p=new StackPanel{Margin=new Thickness(27,18,27,22)};
        var head=new DockPanel();var close=Btn("close",HidePanel,false,false);close.FontSize=15;close.Padding=new Thickness(10,3,10,3);
        var diagnose=SmallButton("diagnose",()=>{HidePanel();Diagnostics();});
        foreach(var b in new[]{close,diagnose}){
            b.VerticalAlignment=VerticalAlignment.Center;b.Height=38;b.Margin=new Thickness(3,2,2,2);
        }
        Right(head,close);Right(head,diagnose);head.Children.Add(Sigil(blue,animate));head.Children.Add(Tone(T("tutorial"),22,"Title"));p.Children.Add(head);
        var lessons=Lessons();
        int basic=Array.FindIndex(lessons,s=>s.title=="save")+1;
        var step=Tone("",16,"Gold");step.Margin=new Thickness(3,4,3,0);p.Children.Add(step);
        var progress=new Grid{Height=3,Margin=new Thickness(1,6,1,11)};
        progress.SetResourceReference(Panel.BackgroundProperty,"Slot");
        var fill=new Border{RenderTransformOrigin=new Point(0,.5)};
        fill.SetResourceReference(Border.BackgroundProperty,"Glow");progress.Children.Add(fill);p.Children.Add(progress);
        tourIndex=new ComboBox{Name="TourIndex",ItemsSource=lessons.Select((s,i)=>(i<basic?"◆  ":"◇  ")+T(s.title)).ToArray(),
            Height=39,MaxDropDownHeight=330,FontSize=17,HorizontalContentAlignment=HorizontalAlignment.Left};
        tourIndex.PreviewMouseWheel+=(o,e)=>{if(!tourIndex.IsDropDownOpen)e.Handled=true;};
        p.Children.Add(tourIndex);
        var glass=new Grid{Height=86,Margin=new Thickness(1,12,1,11),ClipToBounds=true};
        var rim=new Border{BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(4)};
        rim.SetResourceReference(Border.BorderBrushProperty,"Line");rim.SetResourceReference(Border.BackgroundProperty,"Slot");
        glass.Children.Add(rim);
        var zoom=new Border{Margin=new Thickness(11,7,11,7),IsHitTestVisible=false};glass.Children.Add(zoom);
        System.Windows.Media.RenderOptions.SetBitmapScalingMode(zoom,BitmapScalingMode.HighQuality);
        var preview=TurnTiming(100);preview.Name="TurnDemo";var buffer=DemoSlider(true);var tryKey=PracticeButton();
        var dashDemo=PracticeDash();glass.Children.Add(dashDemo);
        var tryTurn=new DockPanel{Margin=new Thickness(14,0,14,0),VerticalAlignment=VerticalAlignment.Center};
        var turnCheck=new CheckBox{Name="PracticeTurn",Content=T("specialSheathe"),IsChecked=false,FontSize=17,VerticalAlignment=VerticalAlignment.Center};
        var effect=Tone(T("aimFirst"),16,"Rim");effect.TextAlignment=TextAlignment.Center;effect.FitWidth=true;
        effect.VerticalAlignment=VerticalAlignment.Center;effect.TextWrapping=TextWrapping.NoWrap;
        turnCheck.Click+=(o,e)=>effect.Text=T(FocusLabel(turnCheck.IsChecked==true));
        tryTurn.Children.Add(turnCheck);tryTurn.Children.Add(effect);glass.Children.Add(tryTurn);
        glass.Children.Add(preview);glass.Children.Add(buffer);glass.Children.Add(tryKey);p.Children.Add(glass);
        var info=Text("",17,"#FFFBEA");info.Margin=new Thickness(2,3,2,7);
        var note=new ScrollViewer{Content=info,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=155,MinHeight=78};
        p.Children.Add(note);
        var shortcuts=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,1,0,6)};
        int jump=-1;
        Action<string,string> shortcut=(label,topic)=>{
            var button=SmallButton(label=="unbound"?"tourUnbind":label,()=>{
                int destination=Array.FindIndex(lessons,s=>s.title==topic);
                tourIndex.SelectedIndex=destination;
                jump=destination;
                if(label=="unbound")practice.SelectedIndex=Array.IndexOf(VisibleChoices(0),"NONE");
            });
            button.Name="Learn_"+label;
            shortcuts.Children.Add(button);
        };
        shortcut("unbound","button");shortcut("paddles","paddles");
        shortcut("wheelChord","wheelSettings");shortcut("tapDash","tapDash");
        var quickHeading=Tone(T("tourJump"),15,"Gold");
        quickHeading.Margin=new Thickness(3,2,2,1);
        p.Children.Add(quickHeading);p.Children.Add(shortcuts);p.Children.Add(Filigree());
        Action demoFeedback=()=>{
            if(tourIndex==null||tourIndex.SelectedIndex<0||lessons[tourIndex.SelectedIndex].title!="button")return;
            info.Text=lessons[tourIndex.SelectedIndex].body+"\n"+PracticeResult();note.ScrollToTop();
        };
        practice.SelectionChanged+=(o,e)=>demoFeedback();
        Unparent(never);never.Content=T("skip");never.FontSize=15;never.Margin=new Thickness(0,6,0,10);p.Children.Add(never);
        var buttons=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        var back=Btn("prev",()=>{
            if(tourIndex.SelectedIndex==jump)tourIndex.SelectedIndex=0;
            else if(tourIndex.SelectedIndex>0)tourIndex.SelectedIndex--;
        },false,false);
        back.Name="TourBack";
        var next=Btn("next",()=>{if(tourIndex.SelectedIndex==lessons.Length-1)HidePanel();else tourIndex.SelectedIndex++;},true,false);
        foreach(var b in new[]{back,next}){b.MinHeight=37;b.Padding=new Thickness(5,4,5,4);buttons.Children.Add(b);}
        p.Children.Add(buttons);
        var begin=Btn("start",HidePanel,true,false);begin.Name="FinishBasics";begin.MinHeight=37;begin.Padding=new Thickness(5,4,5,4);p.Children.Add(begin);
        var panel=Frame(new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},true);
        panel.Width=464;panel.Margin=new Thickness(24,12,24,12);panel.VerticalAlignment=VerticalAlignment.Center;
        overlay.Children.Add(panel);
        FrameworkElement target=null;
        Action position=()=>{
            if(!guideOpen||target==null||overlay.ActualWidth<20||target.ActualWidth<1||!target.IsDescendantOf(screen))return;
            var a=target.TranslatePoint(new Point(0,0),field);
            var b=target.TranslatePoint(new Point(target.ActualWidth,target.ActualHeight),field);
            double x=Math.Min(a.X,b.X),y=Math.Min(a.Y,b.Y);
            double width=Math.Abs(b.X-a.X),height=Math.Abs(b.Y-a.Y);
            Canvas.SetLeft(mark,Math.Round(x)-4);Canvas.SetTop(mark,Math.Round(y)-4);
            mark.Width=Math.Round(width)+8;mark.Height=Math.Round(height)+8;
            panel.HorizontalAlignment=x+width*.5<overlay.ActualWidth*.5?HorizontalAlignment.Right:HorizontalAlignment.Left;
        };
        Action refresh=()=>{
            if(!guideOpen||target==null)return;
            position();
            zoom.Background=zoom.Visibility==Visibility.Visible?TourSnapshot(target):null;
        };
        field.SizeChanged+=(o,e)=>refresh();
        tourIndex.SelectionChanged+=(o,e)=>{
            int i=tourIndex.SelectedIndex;if(i<0)return;
            var lesson=lessons[i];var title=lesson.title;
            jump=-1;
            quickHeading.Visibility=shortcuts.Visibility=i==0?Visibility.Visible:Visibility.Collapsed;
            note.MinHeight=i==0?48:78;
            SwitchHome((returnDiagram&&i<basic&&title!="button")||title=="studio"||title=="combo"||title=="paddles",false);
            target=lesson.target;target.BringIntoView();
            int number=i<basic?i+1:i-basic+1,total=i<basic?basic:lessons.Length-basic;
            step.Text=T(lesson.phase)+"   ·   "+number+" / "+total;
            info.Text=lesson.body;note.ScrollToTop();demoFeedback();
            back.IsEnabled=i>0;
            next.Content=T(title=="save"?"tourMore":i==lessons.Length-1?"start":"next");
            begin.Visibility=title=="save"?Visibility.Visible:Visibility.Collapsed;
            fill.RenderTransform=new ScaleTransform((double)number/total,1);
            dashDemo.Visibility=title=="tapDash"?Visibility.Visible:Visibility.Collapsed;
            preview.Visibility=title=="resume"?Visibility.Visible:Visibility.Collapsed;
            buffer.Visibility=title=="chord"?Visibility.Visible:Visibility.Collapsed;
            tryKey.Visibility=title=="button"?Visibility.Visible:Visibility.Collapsed;
            tryTurn.Visibility=title=="turnReview"?Visibility.Visible:Visibility.Collapsed;
            zoom.Visibility=title=="tapDash"||title=="turnReview"||title=="resume"||title=="button"||title=="chord"?Visibility.Collapsed:Visibility.Visible;
            screen.UpdateLayout();
            refresh();
            // BringIntoView scrolls asynchronously when the list is clipped.
            if(IsLoaded)Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,position);
            if(animate&&IsLoaded)glass.BeginAnimation(OpacityProperty,new DoubleAnimation(.48,1,TimeSpan.FromMilliseconds(140)));
        };
        tourIndex.SelectedIndex=0;next.Focus();
    }
    void TestTour(string dir){
        languages.SelectedIndex=1;
        var before=json.Serialize(data);bool pending=dirty;
        Guide();
        var lessons=Lessons();
        if(lessons[3].title!="button"||lessons[4].title!="save"||lessons.Length!=26||lessons.Any(x=>x.target==null||x.target.Visibility!=Visibility.Visible))throw new Exception("guide targets");
        Action<string> click=name=>ControlsOf<Button>(overlay).Single(c=>c.Name==name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        RenderTest(dir,"tour-start");
        foreach(string label in new[]{"unbound","paddles","wheelChord","tapDash"}){
            click("Learn_"+label);screen.UpdateLayout();
            string target=label=="unbound"?"button":label=="wheelChord"?"wheelSettings":label;
            if(lessons[tourIndex.SelectedIndex].title!=target)throw new Exception("guide shortcut "+label);
            if(label=="unbound"&&PracticeResult()!=T("unbindHelp"))throw new Exception("guide clear");
            if(label=="tapDash"){
                var slider=ControlsOf<Slider>(overlay).Single(s=>s.Name=="DashDemo");
                var caption=ControlsOf<GameLabel>(overlay).Single(s=>s.Name=="DashResult");
                slider.Value=data.dashMs-10;if(!caption.Text.Contains(T("evade")))throw new Exception("practice evade");
                slider.Value=data.dashMs;if(!caption.Text.Contains(T("dash")))throw new Exception("practice sprint");
            }
            click("TourBack");if(tourIndex.SelectedIndex!=0)throw new Exception("guide back");
        }
        for(int i=0;i<lessons.Length;i++){
            tourIndex.SelectedIndex=i;screen.UpdateLayout();
            string title=lessons[i].title;
            if(title=="turnReview"){
                var demo=ControlsOf<CheckBox>(overlay).Single(b=>b.Name=="PracticeTurn");
                demo.IsChecked=true;demo.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                RenderTest(dir,"tour-stick");
            }
            if(title=="button"){
                string occupied=ViewBinding(1,Effective(data,1,weapon));
                practice.SelectedIndex=Array.IndexOf(VisibleChoices(0),occupied);
                if(occupied!="NONE"&&!PracticeResult().Contains(NameOf(1)))throw new Exception("practice conflict");
            }
            if(title=="resume")ControlsOf<ComboBox>(overlay).Single(s=>s.Name=="TurnDemo").SelectedIndex=1;
            if(title=="chord")ControlsOf<Slider>(overlay).Single(s=>s.Name=="BufferDemo").Value=85;
            if(title=="paddles"&&(!useDiagram||lessons[i].target!=manageRoutes||manageRoutes.ActualWidth<1))throw new Exception("paddle guide target");
            if(new[]{"holdLabel","button","save","chord","resume","gameVersion","presets","paddles","tapDash","wheelSettings","itemBar"}.Contains(title))RenderTest(dir,"tour-"+title);
        }
        tourIndex.SelectedIndex=4;
        ControlsOf<Button>(overlay).Single(b=>b.Name=="FinishBasics").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(guideOpen||!shell.IsHitTestVisible||pending!=dirty||json.Serialize(data)!=before)throw new Exception("guide changed bindings");
        SelectPage("combat");RenderTest(dir,"drawn");SelectPage("frequent");
    }
}
