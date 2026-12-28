using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using WildsUI;

public sealed partial class Manager {
    public sealed class Route {
        public string title{get;set;}
        public bool on{get;set;}
        public bool keep{get;set;}
        public string scope{get;set;}
        public string phase{get;set;}
        public string[] input{get;set;}
        public string[] output{get;set;}
    }
    const int TriggerLimit=3,OutputLimit=5;
    static readonly int[] routeIds={0,1,2,3,4,5,6,7,8,9,10,11,12,18,25,28,29,31,32,40,42,43,48,78,79,80,81,82};

    static readonly string[] phases={"drawn","free","both"};
    static readonly string[] comboOutput={"ATTACK_00","ATTACK_01"};
    static int ActiveRoutes(Layout l){return !l.enabled||l.routes==null?0:l.routes.Count(r=>r.on);}
    static bool ValidRoutes(List<Route> list){
        if(list==null)return true;
        if(list.Count>64)return false;
        var signatures=new HashSet<string>();
        foreach(var r in list){
            if(r==null||r.title==null||r.title.Length>36||r.title.Any(Char.IsControl)||!phases.Contains(r.phase)||
              r.scope!="all"&&!Enumerable.Range(0,14).Any(i=>Wp(i)==r.scope))return false;
            if(r.input==null||r.output==null||r.input.Length<1||r.input.Length>TriggerLimit||
                r.output.Length<1||r.output.Length>OutputLimit||r.input.Distinct().Count()!=r.input.Length||
                r.output.Distinct().Count()!=r.output.Length)return false;
            if(r.output.Contains(actionIds[14])&&r.output.Length!=1)return false;
            if(!r.input.All(k=>routeKeys.Contains(k)||ExtraCode(k))||!r.output.All(code=>code!=null&&(code.StartsWith("@",StringComparison.Ordinal)?
                routeKeys.Contains(code.Substring(1)):code==actionIds[14]||routeIds.Any(i=>i<RowCount&&actionIds[i]==code))))return false;
            if(r.on&&!signatures.Add(Signature(r)))return false;
        }
        return true;
    }
    static string Signature(Route r){return r.scope+"/"+r.phase+"/"+String.Join("+",r.input.OrderBy(x=>x,StringComparer.Ordinal));}
    static string ScopeKey(int n){return n<0?"all":Wp(n);}
    static int RouteScope(Route r){return r.scope=="all"?-1:Array.IndexOf(weaponOrder,Int32.Parse(r.scope.Substring(2)));}
    static string PhaseName(string phase){return T(phase=="drawn"?"tab_combat":phase=="free"?"putAway":"bothModes");}
    string InputText(Route r){return String.Join(" + ",r.input.Select(k=>KeyLabel(k)));}
    string OutputText(Route r){return String.Join(" + ",r.output.Select(k=>k.StartsWith("@")?KeyLabel(k.Substring(1)):NameOf(Array.IndexOf(actionIds,k))));}
    IEnumerable<Route> ComboRules(){
        return (data.routes??Enumerable.Empty<Route>()).Where(r=>r.scope==ScopeKey(weapon)
            &&r.output.Length==2&&comboOutput.All(r.output.Contains));
    }
    Route QuickRoute(){return ComboRules().FirstOrDefault();}
    string AttackPair(){return KeyText(KeyLabel(Effective(data,0,weapon))+" + "+KeyLabel(Effective(data,1,weapon)));}
    string ComboHelp(){return T("combo")+"   "+AttackPair()+"\n"+T("tip");}
    void OpenCombo(){
        if(ComboRules().Skip(1).Any())Studio(false,null,null,true);
        else Studio(true);
    }
    string ShortcutCaption(){
        var rules=ComboRules().ToList();
        if(rules.Count==0)return T("setShortcut");
        if(rules.Count>1)return T("manageMaps")+"  ("+rules.Count+")";
        return rules[0].on?T("shortcut")+"   "+KeyText(InputText(rules[0])):T("mapOff");
    }
    int[] Sources(string code,int scope,Layout plan=null){
        return RealActions().Where(i=>Writable(i)&&Overlap(Effective(plan??data,i,scope),code)).ToArray();
    }
    string Impact(Route r,int scope){
        var names=r.input.SelectMany(k=>Sources(k,scope)).Where(i=>routeIds.Contains(i)||i==14||i==34)
            .Where(i=>!r.output.Contains(actionIds[i])).Distinct().Select(NameOf).Distinct().ToArray();
        if(names.Length==0)return T(r.keep?"keepSource":"replaceSource");
        return T(r.keep?"keepSource":"replaceSource")+"   "+String.Join("  /  ",names);
    }
    bool ReadyForRoute(string key,int w,bool output,Layout plan){
        if(!output&&ExtraCode(key))return true;
        return Sources(key,w,plan).Any(id=>routeIds.Contains(id)||!output&&(id==14||id==34&&
            (!HasTouch(plan.style)||Effective(plan,34,w)!="BOTH")));
    }
    IEnumerable<string> Missing(Route r,int w,Layout plan=null){
        plan=plan??data;
        return r.input.Where(k=>!ReadyForRoute(k,w,false,plan)).Concat(r.output.Where(x=>x.StartsWith("@"))
            .Select(x=>x.Substring(1)).Where(k=>!ReadyForRoute(k,w,true,plan))).Distinct();
    }
    void RouteWarnings(List<string> notes,Layout plan=null){
        plan=plan??data;
        if(plan.routes==null)return;
        var active=plan.routes.Where(r=>r.on).ToList();
        for(int i=0;i<active.Count;i++){
            var a=active[i];int w=RouteScope(a);
            var unavailable=Missing(a,w,plan).ToArray();
            if(unavailable.Length>0)notes.Add(a.title+"  ·  "+T("mapFailed")+"  "+String.Join(" + ",unavailable.Select(KeyLabel)));
            if(a.input.Any(k=>Effective(plan,14,w)==k))notes.Add(InputText(a)+"  ·  "+T("wheelBlocked"));
            for(int j=i+1;j<active.Count;j++){
                var b=active[j];
                if(a.scope!="all"&&b.scope!="all"&&a.scope!=b.scope||a.phase!="both"&&b.phase!="both"&&a.phase!=b.phase)continue;
                if(a.input.Intersect(b.input).Any())notes.Add(a.title+"  "+InputText(a)+"  /  "+b.title+"  "+InputText(b)+"\n"+T("priority"));
            }
        }
    }
    Button studioButton;
    PadMonitor monitor;
    DispatcherTimer padClock;
    Action<int> padFrame;
    int previousMask=-2;
    void StopPad(){
        if(padClock!=null){padClock.Stop();padClock=null;}
        if(monitor!=null){monitor.Dispose();monitor=null;}
        padFrame=null;previousMask=-2;lastPort="";steamIdle=false;
    }
    void TickPad(){
        if(monitor==null||padFrame==null||WindowState==WindowState.Minimized)return;
        if(lastPort!=monitor.current||steamIdle!=monitor.waiting){
            lastPort=monitor.current;steamIdle=monitor.waiting;previousMask=-2;
        }
        DeliverPad(monitor.mask);
    }
    void DeliverPad(int mask){
        if(mask!=previousMask){previousMask=mask;padFrame(mask);}
    }
    ComboBox Selection(string[] options,int initial){
        var box=new ComboBox{ItemsSource=options,SelectedIndex=initial,Height=36,FontSize=16,
            MaxDropDownHeight=290,Margin=new Thickness(1,2,3,3),HorizontalContentAlignment=HorizontalAlignment.Center};
        box.PreviewMouseWheel+=(s,e)=>{if(!box.IsDropDownOpen)e.Handled=true;};
        box.SetResourceReference(ComboBox.ForegroundProperty,"Glow");return box;
    }
    Button SmallButton(string id,Action click,bool hot=false){
        var b=Btn(id,click,hot,false);b.FontSize=16;b.Margin=new Thickness(3,2,3,3);b.MinHeight=36;b.Padding=new Thickness(7,3,7,4);return b;
    }
    static GameLabel Caption(string title,string brush="Title",int size=16){
        var t=Tone(title,size,brush);t.Margin=new Thickness(3,5,3,5);return t;
    }
    FrameworkElement PadGraphic(Dictionary<string,PadGlyph> glyphs,Action<string> pick,Action<string> hover=null){
        bool x360=data.style==4,ps=HasTouch(data.style);
        var geom=new PadLayout(data.style);
        var c=new Canvas{Width=520,Height=410,FlowDirection=FlowDirection.LeftToRight};
        c.Children.Add(new Image{Source=Housing(data.style,blue),Width=520,Height=410,IsHitTestVisible=false,Stretch=Stretch.Uniform});
        Action<string,int,int,int,int> put=(code,x,y,w,h)=>{
            bool share=code=="CREATE"&&ps;
            var label=Tone(share?"":ChoiceName(code,true),code.Length==1?22:code=="CREATE"?15:18,"Rim");
            label.TextAlignment=TextAlignment.Center;label.FitWidth=true;label.TextWrapping=TextWrapping.NoWrap;
            label.FontFamily=LegendFace();label.Margin=new Thickness(2,0,2,0);
            var item=new PadGlyph{Child=label,Width=w,Height=h,CornerRadius=new CornerRadius(w<30?5:w==h?w/2:9),
                Cursor=System.Windows.Input.Cursors.Hand,ToolTip=Tip(KeyLabel(code)),Focusable=true};
            if(code.Length==1&&(data.style==1||data.style==3)){
                string[] colours=data.style==1?new[]{"#FBE375","#FF8275","#74C5FF","#92D86F"}:new[]{"#75E5BD","#FF878C","#FF9CD9","#96CFFF"};
                item.ink=ColorOf(colours["NEWS".IndexOf(code)]);
            }
            item.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;pick(code);};
            item.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter||e.Key==System.Windows.Input.Key.Space){pick(code);e.Handled=true;}};
            item.MouseEnter+=(s,e)=>{item.Hover(true);if(hover!=null)hover(code);};
            item.MouseLeave+=(s,e)=>{item.Hover(false);if(hover!=null)hover(null);};
            item.motion=()=>animate;item.glow=blue?C("#91F9FF"):C("#DBFF51");
            if(share){
                var legend=Tone(PsShare,13,"Rim");
                legend.Width=54;legend.FitWidth=true;legend.TextWrapping=TextWrapping.NoWrap;
                legend.TextAlignment=TextAlignment.Center;legend.Foreground=Brushes.White;legend.Cursor=item.Cursor;
                legend.MouseLeftButtonDown+=(o,e)=>{e.Handled=true;pick(code);};
                legend.MouseEnter+=(o,e)=>{item.Hover(true);if(hover!=null)hover(code);};
                legend.MouseLeave+=(o,e)=>{item.Hover(false);if(hover!=null)hover(null);};
                Canvas.SetLeft(legend,x-42);Canvas.SetTop(legend,y-31);c.Children.Add(legend);
            }
            System.Windows.Automation.AutomationProperties.SetName(item,KeyLabel(code));
            Canvas.SetLeft(item,x-w/2);Canvas.SetTop(item,y-h/2);c.Children.Add(item);glyphs[code]=item;
        };
        put("L2",PadLayout.Outer,PadLayout.ShoulderY,58,32);
        put("R2",520-PadLayout.Outer,PadLayout.ShoulderY,58,32);
        put("L1",PadLayout.Inner,PadLayout.ShoulderY,58,32);
        put("R1",520-PadLayout.Inner,PadLayout.ShoulderY,58,32);
        put("CREATE",geom.shareX,geom.shareY,ps?22:x360?46:52,ps?30:24);
        if(ps)put("TOUCH",260,125,144,78);
        if(x360){
            var start=Tone("Start",14,"Rim");start.Width=44;start.TextAlignment=TextAlignment.Center;start.FitWidth=true;
            Canvas.SetLeft(start,293);Canvas.SetTop(start,131);c.Children.Add(start);
        }
        put("R3",geom.rightX,geom.rightY-5,54,54);put("L3",geom.leftX,geom.leftY-5,54,54);
        foreach(string b in new[]{"UP","LEFT","RIGHT","DOWN","N","E","W","S"}){
            bool pad=b.Length>1;
            int step=pad?geom.crossPitch:geom.buttonPitch;
            int x=(pad?geom.crossX:geom.buttonsX)+(b=="LEFT"||b=="W"?-step:b=="RIGHT"||b=="E"?step:0);
            int y=(pad?geom.crossY:geom.buttonsY)+(b=="UP"||b=="N"?-step:b=="DOWN"||b=="S"?step:0);
            int diameter=pad?step:geom.radius*2;
            put(b,x,y,diameter,diameter);
        }
        return new Viewbox{Child=c,Stretch=Stretch.Uniform,MaxHeight=hover==null?340:476,Margin=new Thickness(0,4,0,0)};
    }
    void Studio(bool quick,string[] trigger=null,Route existing=null,bool listFirst=false,string initialKey=null,bool wheelPreset=false){
        StopPad();
        bool fromEditor=quick||trigger!=null;
        var body=new DockPanel{Margin=new Thickness(30,20,30,24)};
        var head=new DockPanel();
        var close=SmallButton("close",HidePanel);Right(head,close);
        var save=SmallButton("save",()=>{Store();if(!dirty)HidePanel();},true);Right(head,save);
        var picker=Selection(Enumerable.Range(-1,15).Select(ScopeName).ToArray(),weapon+1);
        picker.Width=160;Right(head,picker);
        head.Children.Add(Sigil(blue,animate));head.Children.Add(Caption(T("studio")+"   /   "+deviceNames[data.style],"Title",22));
        DockTop(body,head);DockTop(body,Filigree());
        var left=new DockPanel{Width=438,Margin=new Thickness(1,7,16,4)};
        body.Children.Add(left);
        var view=new DockPanel{Margin=new Thickness(8,8,0,0)};body.Children.Add(view);
        var tabs=new UniformGrid{Columns=2};DockTop(view,tabs);
        var content=new StackPanel{Margin=new Thickness(2,2,8,3)};
        var scroll=ScrollingList(content);view.Children.Add(scroll);
        var glyphs=new Dictionary<string,PadGlyph>();
        var signal=Caption("","Gold",16);
        signal.TextAlignment=TextAlignment.Center;signal.MinHeight=27;
        var hint=Caption(T("padHint"),"Title",15);hint.TextAlignment=TextAlignment.Center;
        signal.TextWrapping=TextWrapping.NoWrap;signal.FitWidth=true;
        var status=Caption("","Glow");status.TextAlignment=TextAlignment.Center;
        var preview=Caption("","Rim",15);preview.TextAlignment=TextAlignment.Center;
        var lower=new StackPanel();
        lower.Children.Add(signal);lower.Children.Add(Filigree());lower.Children.Add(status);lower.Children.Add(preview);
        lower.Children.Add(hint);
        var heading=Caption(T("button"),"Gold",17);heading.TextAlignment=TextAlignment.Center;
        DockTop(left,heading);
        string selected=initialKey??(useDiagram?KeysDown(focusMask).First():"N");
        int live=-1;
        string[] marked=null;
        Action repaint=()=>{
            foreach(var q in glyphs)q.Value.Paint(marked==null?selected==q.Key:marked.Contains(q.Key),live>=0&&(live&(1<<Array.IndexOf(routeKeys,q.Key)))!=0);
        };
        Action showKeys=null,showList=null;
        Action<string> capture=null;
        Action<Route,bool> edit=null;
        Action startLearning=null;
        var tabA=SmallButton("button",()=>showKeys());
        var tabB=SmallButton("shortcuts",()=>showList());
        tabs.Children.Add(tabA);tabs.Children.Add(tabB);
        Action<bool> reset=rules=>{
            learnExtra=null;save.IsEnabled=picker.IsEnabled=tabs.IsEnabled=true;capture=null;marked=null;content.Children.Clear();scroll.ScrollToTop();
            tabA.SetResourceReference(Button.BorderBrushProperty,rules?"Line":"Glow");
            tabB.SetResourceReference(Button.BorderBrushProperty,rules?"Glow":"Line");
            hint.Text=T("padHint");status.Text=KeyLabel(selected);preview.Text="";padFrame(live);
        };
        var graphic=PadGraphic(glyphs,k=>{
            selected=k;repaint();
            if(capture!=null)capture(k);else showKeys();
        });
        var notes=ScrollingList(lower);notes.MaxHeight=215;notes.Margin=new Thickness(0,4,0,5);
        DockPanel.SetDock(notes,Dock.Bottom);left.Children.Add(notes);left.Children.Add(graphic);
        padFrame=mask=>{
            live=mask;repaint();
            if(mask>0&&data.enabled&&data.routes!=null){
                Route best=null;int rank=-1;
                foreach(var r in data.routes){
                    if(!r.on||r.scope!="all"&&r.scope!=ScopeKey(weapon))continue;
                    int n=r.input.Length*4+(r.scope=="all"?0:2)+(r.phase=="both"?0:1);
                    if(n>rank&&r.input.All(k=>(mask&BitOf(k))!=0)){rank=n;best=r;}
                }
                if(best!=null){signal.Text=PhaseName(best.phase)+"   ·   "+InputText(best)+"  →  "+OutputText(best);return;}
            }
            if(mask<=0&&marked!=null&&marked.Any(ExtraCode)){
                signal.Text=T("trigger")+"   ·   "+String.Join(" + ",marked.Where(ExtraCode).Select(ExtraLabel));
                return;
            }
            signal.Text=mask<=0?PadState(mask):String.Join("  +  ",routeKeys.Where((k,i)=>(mask&(1<<i))!=0).Select(KeyLabel));
        };
        padFrame(-1);
        showKeys=()=>{
            reset(false);
            var ids=Sources(selected,weapon);
            status.Text=KeyLabel(selected)+"    ·    "+T("action")+"  "+ids.Length;
            preview.Text=ScopeName(weapon);
            content.Children.Add(Caption(KeyLabel(selected)+"    /    "+T("action"),"Gold",18));
            if(ids.Length==0)content.Children.Add(Caption("—","Rim"));
            foreach(int id in ids){
                var line=new DockPanel{Margin=new Thickness(1,2,0,2)};
                var opts=VisibleChoices(id);
                var choose=Selection(opts.Select(x=>ChoiceName(x,false)).ToArray(),Array.IndexOf(opts,ViewBinding(id,Effective(data,id,weapon))));
                choose.Width=126;choose.Name="Rebind"+id;Right(line,choose);
                choose.SelectionChanged+=(o,e)=>{
                    if(choose.SelectedIndex<0||!choose.IsDescendantOf(content))return;
                    var target=opts[choose.SelectedIndex];
                    if(target==ViewBinding(id,Effective(data,id,weapon)))return;
                    if(target!="NONE")selected=target=="BOTH"?"CREATE":target;
                    var offer=RebindOne(id,target,selected);showKeys();
                    if(offer!=null)content.Children.Insert(0,offer);
                };
                line.Children.Add(ActionWithOriginal(id));
                content.Children.Add(line);
            }
            if(data.routes!=null)foreach(var r in data.routes.Where(r=>r.input.Contains(selected)&&(r.scope=="all"||r.scope==ScopeKey(weapon)))){
                var item=SmallButton("shortcut",()=>edit(r,false));
                item.Content=(r.on?"◆  ":"◇  ")+InputText(r)+"  →  "+OutputText(r);content.Children.Add(item);
            }
            content.Children.Add(Filigree());content.Children.Add(SmallButton("newMap",()=>edit(null,false),true));
        };
        Action<Route,Route> commit=(old,r)=>{
            var list=new List<Route>(data.routes??new List<Route>());
            if(old==null)list.Add(r);else if(r==null)list.Remove(old);else list[list.IndexOf(old)]=r;
            if(!ValidRoutes(list))throw new IOException(T("duplicateMap"));
            data.routes=list.Count>0?list:null;
            if(fromEditor&&useDiagram&&r!=null){
                int maskNow=r.input.Aggregate(0,(mask,k)=>mask|BitOf(k));
                if(maskNow!=0){fixedChoice=true;focusMask=maskNow;}
            }
            UpdateView("changed");
            if(fromEditor)HidePanel();else showList();
        };
        showList=()=>{
            reset(true);
            var tools=new UniformGrid{Columns=3};
            tools.Children.Add(SmallButton("newMap",()=>{trigger=new string[0];edit(null,false);},true));
            tools.Children.Add(SmallButton("wheelChord",()=>{trigger=new string[0];wheelPreset=true;edit(null,false);}));
            tools.Children.Add(SmallButton("paddles",()=>{
                trigger=new string[0];edit(null,false);
                startLearning();
            }));
            content.Children.Add(tools);
            status.Text=T("shortcuts")+"    ·    "+ActiveRoutes(data);
            preview.Text=T("priority");
            if(data.routes==null){content.Children.Add(Caption(T("noMap"),"Rim"));return;}
            foreach(var r in data.routes){
                var row=new DockPanel{Margin=new Thickness(2,6,2,2)};
                var on=new CheckBox{IsChecked=r.on,VerticalAlignment=VerticalAlignment.Center,ToolTip=Tip(T("enable"))};
                on.Click+=(o,e)=>{
                    r.on=on.IsChecked==true;
                    if(r.on&&!HasTouch(data.style)&&UsesTouch(r)){r.on=false;on.IsChecked=false;preview.Text=T("mapFailed")+"   ·   "+T("pad");return;}
                    if(!ValidRoutes(data.routes)){r.on=false;on.IsChecked=false;preview.Text=T("duplicateMap");return;}
                    UpdateView("changed");showList();
                };
                row.Children.Add(on);
                var button=SmallButton("shortcut",()=>edit(r,false));
                button.Content=r.title+"   ·   "+ScopeName(RouteScope(r));button.ToolTip=Tip(T("editMap"));
                row.Children.Add(button);content.Children.Add(row);
                content.Children.Add(Caption(InputText(r)+"  →  "+OutputText(r),"Title"));
                content.Children.Add(Caption(PhaseName(r.phase)+"   ·   "+T(r.keep?"keepSource":"replaceSource"),"Rim",14));
                content.Children.Add(Filigree());
            }
        };
        edit=(original,isCombo)=>{
            reset(true);
            var r=original==null?new Route{title=isCombo?T("combo"):T("shortcut")+" "+(1+(data.routes==null?0:data.routes.Count)),
                scope=ScopeKey(weapon),phase="drawn",on=true,keep=false,input=isCombo?new[]{"L3"}:trigger??new[]{selected},output=isCombo?comboOutput:new string[0]}:
                json.Deserialize<Route>(json.Serialize(original));
            save.IsEnabled=picker.IsEnabled=tabs.IsEnabled=false;hint.Text=isCombo?T("tip"):T("mapHelp");
            if(wheelPreset){
                r.title=T("wheelChord");r.phase="both";r.output=new[]{actionIds[14]};
                wheelPreset=false;
            }
            trigger=null;
            var title=new TextBox{Text=r.title,FontSize=17,MaxLength=36,Padding=new Thickness(8,5,8,5),Margin=new Thickness(3,7,3,5),
                Foreground=Brushes.White,CaretBrush=Brushes.White,ToolTip=Tip(T("rename"))};
            title.SetResourceReference(Control.BackgroundProperty,"Slot");title.SetResourceReference(Control.BorderBrushProperty,"Line");
            content.Children.Add(title);
            var context=new UniformGrid{Columns=2};
            var scope=Selection(Enumerable.Range(-1,15).Select(ScopeName).ToArray(),RouteScope(r)+1);
            var phase=Selection(phases.Select(PhaseName).ToArray(),Array.IndexOf(phases,r.phase));
            context.Children.Add(scope);context.Children.Add(phase);content.Children.Add(context);
            var inputsHead=new DockPanel();content.Children.Add(inputsHead);
            Button learn=null;
            startLearning=()=>{
                if(learnExtra!=null){learnExtra=null;learn.Content=T("paddles");hint.Text=T("mapHelp");return;}
                hint.Text=T("paddleHelp");
                learnExtra=code=>capture(code);
                if(inputRegistered||sandbox){learn.Content=T("cancel")+"  ·  "+T("paddles");hint.BringIntoView();}
                else {learnExtra=null;hint.Text=T("failed")+"  ·  "+hint.Text;}
            };
            learn=SmallButton("paddles",startLearning);
            learn.Name="LearnExtra";learn.MaxWidth=260;learn.ToolTip=Tip(T("paddleHelp"));
            Right(inputsHead,learn);inputsHead.Children.Add(Caption(T("trigger")+"   ·   1–"+TriggerLimit,"Gold"));
            var inputs=new UniformGrid{Columns=TriggerLimit};content.Children.Add(inputs);
            var outputHeading=Caption(T("output")+"   ·   1–"+OutputLimit,"Gold");content.Children.Add(outputHeading);
            var outputs=new StackPanel();content.Children.Add(outputs);
            var buttons=routeKeys.Where(k=>k!="TOUCH"||HasTouch(data.style)||UsesTouch(r)).ToArray();
            var choices=routeIds.Where(x=>x<RowCount).Select(i=>actionIds[i]).Concat(new[]{actionIds[14]}).Concat(buttons.Select(k=>"@"+k)).ToArray();
            buttons=buttons.Concat(builtInExtras).Concat(r.input.Where(ExtraCode))
                .Concat((data.routes??new List<Route>()).SelectMany(x=>x.input).Where(ExtraCode)).Distinct().ToArray();
            var inBoxes=new List<ComboBox>();var outBoxes=new List<ComboBox>();
            for(int j=0;j<TriggerLimit;j++){
                var input=Selection(new[]{j==0?T("pickTrigger"):"—"}.Concat(buttons.Select(k=>ChoiceName(k,true))).ToArray(),j<r.input.Length?Array.IndexOf(buttons,r.input[j])+1:0);
                input.Name="Trigger"+j;inBoxes.Add(input);inputs.Children.Add(input);
            }
            for(int j=0;j<OutputLimit;j++){
                var output=Selection(new[]{j==0?T("pickOutput"):"—"}.Concat(choices.Select(x=>x.StartsWith("@")?T("button")+"   ·   "+KeyLabel(x.Substring(1)):NameOf(Array.IndexOf(actionIds,x)))).ToArray(),j<r.output.Length?Array.IndexOf(choices,r.output[j])+1:0);
                output.Name="Output"+j;outBoxes.Add(output);outputs.Children.Add(output);
            }
            var keep=new CheckBox{Content=T("keepSource"),IsChecked=r.keep,FontSize=16,Margin=new Thickness(3,6,3,6)};
            content.Children.Add(keep);
            var warn=Caption("","Alert",15);content.Children.Add(warn);
            var bar=new UniformGrid{Columns=original==null?2:3};
            var ok=SmallButton("applyMap",()=>{r.title=title.Text.Trim();commit(original,r);},true);
            ok.Name="ApplyMap";bar.Children.Add(ok);
            bar.Children.Add(SmallButton("cancel",()=>{if(fromEditor)HidePanel();else showList();}));
            if(original!=null)bar.Children.Add(SmallButton("removeMap",()=>commit(original,null)));
            content.Children.Add(bar);
            Action refresh=()=>{
                r.input=inBoxes.Where(b=>b.SelectedIndex>0).Select(b=>buttons[b.SelectedIndex-1]).ToArray();
                r.output=outBoxes.Where(b=>b.SelectedIndex>0).Select(b=>choices[b.SelectedIndex-1]).ToArray();
                r.keep=keep.IsChecked==true;r.phase=phases[phase.SelectedIndex];r.scope=ScopeKey(scope.SelectedIndex-1);
                marked=r.input;padFrame(live);
                bool empty=r.input.Length==0||r.output.Length==0;
                bool wheelOut=r.output.Contains(actionIds[14]);
                bool simple=outBoxes[0].SelectedIndex==Array.IndexOf(choices,actionIds[14])+1&&r.output.Length==1;
                outputHeading.Text=simple?T("output"):T("output")+"   ·   1–"+OutputLimit;
                for(int i=1;i<outBoxes.Count;i++)outBoxes[i].Visibility=simple?Visibility.Collapsed:Visibility.Visible;
                if(learnExtra==null)hint.Text=r.input.Any(ExtraCode)?T("paddleHelp"):wheelOut?T("wheelChordHelp"):isCombo?T("tip"):T("mapHelp");
                status.Text=r.input.Length==0?T("pickTrigger"):InputText(r)+"  →  "+(r.output.Length==0?T("pickOutput"):OutputText(r));
                int w=RouteScope(r);
                preview.Text=r.input.Length==0?"":Impact(r,w);
                var list=(data.routes??new List<Route>()).Where(x=>x!=original).Concat(new[]{r}).ToList();
                bool duplicate=list.Any(x=>x!=r&&x.on&&r.on&&Signature(x)==Signature(r));
                var bad=Missing(r,w).ToArray();
                bool wheel=r.input.Contains(Effective(data,14,w));
                ok.IsEnabled=!(wheelOut&&wheel)&&!String.IsNullOrWhiteSpace(title.Text)&&ValidRoutes(list)&&(HasTouch(data.style)||!UsesTouch(r));
                warn.Text=wheelOut&&r.output.Length>1?T("wheelChordHelp"):empty?"":!HasTouch(data.style)&&UsesTouch(r)?T("mapFailed")+"   ·   "+T("pad"):duplicate?T("duplicateMap"):wheel?T("wheelBlocked"):!ok.IsEnabled?T("invalid"):
                    bad.Length>0?T("mapFailed")+" "+String.Join("+",bad.Select(KeyLabel)):"";
            };
            foreach(var b in inBoxes.Concat(outBoxes).Concat(new[]{scope,phase}))b.SelectionChanged+=(o,e)=>refresh();
            keep.Click+=(o,e)=>refresh();title.TextChanged+=(o,e)=>refresh();
            capture=code=>{
                learnExtra=null;learn.Content=T("paddles");
                if(ExtraCode(code)&&!buttons.Contains(code)){
                    buttons=buttons.Concat(new[]{code}).ToArray();
                    for(int i=0;i<inBoxes.Count;i++){
                        var box=inBoxes[i];int old=box.SelectedIndex;
                        box.ItemsSource=new[]{i==0?T("pickTrigger"):"—"}.Concat(buttons.Select(k=>ChoiceName(k,true))).ToArray();
                        box.SelectedIndex=old;
                    }
                }
                int n=Array.IndexOf(buttons,code)+1;
                var same=inBoxes.FirstOrDefault(b=>b.SelectedIndex==n);
                if(same!=null)same.SelectedIndex=0;
                else (inBoxes.FirstOrDefault(b=>b.SelectedIndex==0)??inBoxes[0]).SelectedIndex=n;
            };
            refresh();
        };
        picker.SelectionChanged+=(o,e)=>{weapon=picker.SelectedIndex-1;UpdateView("tip",false);showKeys();};
        light.Stop();shell.IsEnabled=false;guideOpen=false;overlay.Children.Clear();overlay.Visibility=Visibility.Visible;
        var frame=Frame(body,true);frame.MaxWidth=1080;frame.MaxHeight=736;frame.Margin=new Thickness(15);
        overlay.Children.Add(frame);
        if(quick)edit(QuickRoute(),true);else if(trigger!=null)edit(existing,false);else if(listFirst)showList();else showKeys();
        if(!sandbox){
            monitor=NewMonitor();
            padClock=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(16)};
            padClock.Tick+=(o,e)=>TickPad();padClock.Start();
        }
        close.Focus();
    }
    void TestStudio(string dir){
        var old=data;bool pending=dirty;int prev=weapon;int lng=languages.SelectedIndex;
        languages.SelectedIndex=1;weapon=-1;data=Preset("CREATE");UpdateView("tip",false);
        string a=Effective(data,0),b=Effective(data,1);
        if(!PadMonitor.Check())throw new Exception("pad lookup");
        Studio(false);RenderTest(dir,"controller");
        padFrame(1|2);RenderTest(dir,"monitor");
        HidePanel();
        foreach(var style in new[]{1,2,3,4}){
            data=NewButtons(style);UpdateView("tip",false);Studio(false);
            RenderTest(dir,"pad-"+style);HidePanel();
        }
        data=Preset("CREATE");UpdateView("tip",false);Studio(true);RenderTest(dir,"shortcut");
        ControlsOf<Button>(overlay).Single(t=>t.Name=="ApplyMap").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(overlay.Visibility==Visibility.Visible)throw new Exception("direct editor did not close");
        Studio(false,null,null,true);RenderTest(dir,"routes");
        if(Effective(data,0)!=a||Effective(data,1)!=b||QuickRoute()==null||!ShortcutCaption().Contains(KeyLabel("L3")))throw new Exception("independent combo");
        var f=Path.Combine(dir,"shortcuts.json");Save(f,data);
        var copy=Read(f);if(ActiveRoutes(copy)!=1)throw new Exception("shortcut save");
        copy.routes.Add(copy.routes[0]);if(ValidRoutes(copy.routes))throw new Exception("duplicate shortcut");
        HidePanel();Diagnostics();RenderTest(dir,"diagnose");
        var trace=ControlsOf<CheckBox>(overlay).Single(c=>c.Name=="TrainingTrace");
        bool initial=data.learnTurns;
        trace.IsChecked=!initial;trace.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        if(data.learnTurns==initial)throw new Exception("training switch");
        trace.IsChecked=initial;trace.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));HidePanel();
        data.routes[0].input=new[]{"TOUCH"};
        if(!Adapt(data,2)||data.routes[0].on)throw new Exception("incompatible touch binding");
        data=NewButtons(2);UpdateView("tip",false);
        Studio(false);screen.UpdateLayout();
        var rebind=ControlsOf<ComboBox>(overlay).Single(t=>t.Name=="Rebind1");
        rebind.SelectedIndex=Array.IndexOf(VisibleChoices(1),"L2");
        if(Effective(data,1)!="L2")throw new Exception("diagram rebind");
        screen.UpdateLayout();
        ControlsOf<Button>(overlay).Single(t=>t.Name=="ReviewPeers").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        screen.UpdateLayout();
        ControlsOf<Button>(overlay).Single(t=>t.Name=="KeepOne").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        screen.UpdateLayout();
        if(!ControlsOf<ComboBox>(overlay).Any(t=>t.Name=="Rebind1"))throw new Exception("studio return");
        HidePanel();
        data=Preset(null);data.style=4;data.enabled=true;UpdateView("tip",false);
        Studio(false,new[]{"L3"});screen.UpdateLayout();
        var chord=new[]{"@R1","@N","@E","@R2","@L2"};
        var outputs=ControlsOf<ComboBox>(overlay).Where(c=>c.Name.StartsWith("Output")).OrderBy(c=>c.Name).ToArray();
        var buttons=routeKeys.Where(k=>k!="TOUCH").ToArray();
        if(outputs.Length!=5)throw new Exception("five output selectors");
        for(int j=0;j<outputs.Length;j++)
            outputs[j].SelectedIndex=outputs[j].Items.Count-buttons.Length+Array.IndexOf(buttons,chord[j].Substring(1));
        RenderTest(dir,"five");
        var commit=ControlsOf<Button>(overlay).Single(t=>t.Name=="ApplyMap");
        if(!commit.IsEnabled)throw new Exception("five outputs rejected");
        commit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var path=Path.Combine(dir,"five.json");Save(path,data);
        var five=Read(path).routes.Single();
        if(!five.output.SequenceEqual(chord)||!five.input.SequenceEqual(new[]{"L3"}))throw new Exception("five outputs changed on save");
        five.output=chord.Concat(new[]{"@S"}).ToArray();
        if(ValidRoutes(new List<Route>{five}))throw new Exception("six outputs accepted");
        five.output=chord;five.input=new[]{"L3","R3","R1","R2"};
        if(ValidRoutes(new List<Route>{five}))throw new Exception("four triggers accepted");
        data=old;dirty=pending;weapon=prev;languages.SelectedIndex=lng;UpdateView("tip",false);
    }
}
