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
            if(new[]{r.input,r.output}.Any(a=>a==null||a.Length<1||a.Length>3||a.Distinct().Count()!=a.Length))return false;
            if(!r.input.All(routeKeys.Contains)||!r.output.All(code=>code!=null&&(code.StartsWith("@",StringComparison.Ordinal)?
                routeKeys.Contains(code.Substring(1)):routeIds.Any(i=>i<RowCount&&actionIds[i]==code))))return false;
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
    Route QuickRoute(){
        if(data.routes==null)return null;
        return data.routes.FirstOrDefault(r=>r.scope==ScopeKey(weapon)&&r.output.SequenceEqual(comboOutput));
    }
    string ShortcutCaption(){
        var r=QuickRoute();
        if(r==null)return "＋  "+T("shortcut");
        return (r.on?"":"◇  ")+InputText(r);
    }
    int[] Sources(string code,int scope){
        return RealActions().Where(i=>Writable(i)&&Overlap(Effective(data,i,scope),code)).ToArray();
    }
    string Impact(Route r,int scope){
        var names=r.input.SelectMany(k=>Sources(k,scope)).Where(i=>routeIds.Contains(i)||i==14||i==34)
            .Where(i=>!r.output.Contains(actionIds[i])).Distinct().Select(NameOf).Distinct().ToArray();
        if(names.Length==0)return T(r.keep?"keepSource":"replaceSource");
        return T(r.keep?"keepSource":"replaceSource")+"   "+String.Join("  /  ",names);
    }
    bool ReadyForRoute(string key,int w,bool output){
        return Sources(key,w).Any(id=>routeIds.Contains(id)||!output&&(id==14||id==34&&
            (!HasTouch(data.style)||Effective(data,34,w)!="BOTH")));
    }
    IEnumerable<string> Missing(Route r,int w){
        return r.input.Where(k=>!ReadyForRoute(k,w,false)).Concat(r.output.Where(x=>x.StartsWith("@"))
            .Select(x=>x.Substring(1)).Where(k=>!ReadyForRoute(k,w,true))).Distinct();
    }
    void RouteWarnings(List<string> notes){
        if(data.routes==null)return;
        var active=data.routes.Where(r=>r.on).ToList();
        for(int i=0;i<active.Count;i++){
            var a=active[i];int w=RouteScope(a);
            var unavailable=Missing(a,w).ToArray();
            if(unavailable.Length>0)notes.Add(a.title+"  ·  "+T("mapFailed")+"  "+String.Join(" + ",unavailable.Select(KeyLabel)));
            if(a.input.Any(k=>Effective(data,14,w)==k))notes.Add(InputText(a)+"  ·  "+T("wheelBlocked"));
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
        padFrame=null;previousMask=-2;
    }
    void TickPad(){
        if(monitor==null||padFrame==null)return;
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
    sealed class PadGlyph : Border {
        static readonly Brush normal=Grad("#FF343439","#FF101116");
        static readonly Brush chosen=Grad("#FF30688A","#FF142638");
        internal Brush finish,ink;
        int paint=-1;
        internal void Paint(bool selected,bool down){
            int state=down?2:selected?1:0;
            if(paint==state)return;
            paint=state;
            SetResourceReference(BorderBrushProperty,down?"Glow":selected?"Title":"Rim");
            if(down)SetResourceReference(BackgroundProperty,"Hot");else Background=finish??(selected?chosen:normal);
            if(down)((GameLabel)Child).SetResourceReference(Control.ForegroundProperty,"Glow");else ((GameLabel)Child).Foreground=ink??Brushes.White;
            BorderThickness=new Thickness(down||selected?2:1);
        }
    }
    // Each shell is a frozen vector drawing. Only the hit pads change during input.
    static readonly Dictionary<int,DrawingImage> shells=new Dictionary<int,DrawingImage>();
    static DrawingImage Housing(int style,bool ice){
        int slot=style+(ice?5:0);
        DrawingImage cached;
        if(shells.TryGetValue(slot,out cached))return cached;
        bool ps=HasTouch(style),ds=style==0,ns=style==2,x360=style==4;
        var group=new DrawingGroup();
        var deep=ColorOf("#121419");
        var trim=Grad(ice?"#D3F4FF":"#FFF0BC",ice?"#587799":"#907449",65);
        var plate=Grad(ice?"#BDD9E8":"#F1E8C9",ice?"#475973":"#776956",82);
        plate.GradientStops.Add(new GradientStop(C(ice?"#859FB8":"#B7AC90"),.28));
        plate.GradientStops.Add(new GradientStop(C(ice?"#435875":"#726A5C"),.92));
        var graphite=Grad(ice?"#526881":"#575447","#101117",85);
        graphite.GradientStops.Add(new GradientStop(C(ice?"#293649":"#302F29"),.32));
        var shade=ColorOf("#8C090D13");
        var gleam=ColorOf("#65FFFFFF");
        using(var g=group.Open()){
            g.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,520,410));
            Action<string,Brush,Brush,double> path=(s,fill,outline,n)=>g.DrawGeometry(fill,outline==null?null:IconPen(outline,n),Geometry.Parse(s));
            Action<double,double,double,Brush,Brush,double> ring=(x,y,r,fill,outline,n)=>g.DrawEllipse(fill,outline==null?null:IconPen(outline,n),new Point(x,y),r,r);
            for(int flip=0;flip<2;flip++){
                if(flip!=0)g.PushTransform(new ScaleTransform(-1,1,260,0));
                path("M89 59 Q88 21 112 11 Q139 2 163 10 Q176 22 179 59 Z",graphite,trim,1.5);
                path("M76 128 Q74 63 97 48 C112 38 154 36 177 41 L188 103 Z",graphite,trim,1.8);
                path("M90 66 Q104 45 167 48",null,gleam,1);
                if(flip!=0)g.Pop();
            }
            string casing=ds?
                "M260 64 Q367 63 428 82 C469 96 518 306 488 362 Q474 394 435 394 Q425 395 419 380 C397 322 378 286 352 286 H168 C142 286 123 322 101 380 Q95 395 85 394 Q46 394 32 362 C2 306 51 96 92 82 Q153 63 260 64Z":
                ps?"M260 76 H410 Q441 75 455 118 C480 191 523 340 472 376 C429 405 389 382 367 291 Q361 258 340 265 Q300 279 286 258 H234 Q220 279 180 265 Q159 258 153 291 C131 382 91 405 48 376 C-3 340 40 191 65 118 Q79 75 110 76Z":
                ns?"M260 68 C343 68 423 67 457 110 C477 141 507 304 501 348 C497 397 446 415 418 375 L375 303 Q367 291 354 291 H166 Q153 291 145 303 L102 375 C74 415 23 397 19 348 C13 304 43 141 63 110 C97 67 177 68 260 68 Z":
                x360?"M260 93 C203 93 204 92 175 76 C144 54 92 59 72 105 C36 183 5 319 31 374 Q47 409 91 380 C145 345 159 297 214 293 Q260 289 306 293 C361 297 375 345 429 380 Q473 409 489 374 C515 319 484 183 448 105 C428 59 376 54 345 76 C316 92 317 93 260 93Z":
                "M260 68 C336 68 412 68 444 110 C473 154 511 291 493 354 Q481 389 451 393 C434 395 384 282 354 282 H166 C136 282 86 395 69 393 Q39 389 27 354 C9 291 47 154 76 110 C108 68 184 68 260 68Z";
            var shape=Geometry.Parse(casing);
            g.PushTransform(new TranslateTransform(0,5));g.DrawGeometry(shade,IconPen(shade,6),shape);g.Pop();
            var carbon=Grad("#484850","#19191E",90);
            carbon.GradientStops.Add(new GradientStop(C("#24242A"),.51));
            g.DrawGeometry(ds?plate:x360?carbon:graphite,IconPen(deep,6),shape);
            g.PushClip(shape);
            for(int flip=0;flip<2;flip++){
                if(flip!=0)g.PushTransform(new ScaleTransform(-1,1,260,0));
                var side=Grad("#20000000","#A4000000",0);
                side.GradientStops.Add(new GradientStop(C("#29FFFFFF"),.17));
                side.GradientStops.Add(new GradientStop(C("#10000000"),.49));
                path("M0 390V60H104 C47 150 59 277 114 297 L103 415 H0Z",side,null,0);
                if(ds){
                    path("M74 407 Q109 288 158 211 Q184 176 167 96 L169 59 H260 V408Z",graphite,deep,3);
                    path("M79 392 Q116 276 166 207 Q181 183 179 151",null,trim,2);
                    path("M41 316 L54 284 66 277 58 293 M46 324 L57 302 62 302 51 328 55 339 M64 283 L72 269 85 263 79 277",null,shade,1.3);
                }else if(ps){
                    path("M7 273 Q32 369 135 345 L100 409 H0Z",shade,trim,1.6);
                    ring(120,166,62,graphite,trim,1.5);
                }else if(ns){
                    path("M49 99 C42 142 70 275 138 279 H260 V65 H50Z",graphite,null,0);
                    path("M55 115 C40 150 78 277 138 279 H260",null,deep,2);
                    path("M55 119 C44 153 80 279 138 281 H260",null,gleam,.9);
                    for(int y=320;y<390;y+=7)for(int x=20;x<120;x+=8)
                        ring(x+(y%2)*4,y,.95,shade,null,0);
                }else{
                    if(x360){
                        path("M49 397 Q94 361 138 320 Q173 273 260 280 V402H49Z",deep,shade,2);
                        path("M59 394 Q111 347 142 321 Q178 275 260 282",null,gleam,1);
                        path("M80 102 Q111 36 185 87 Q200 99 260 99",null,gleam,1.2);
                    }else path("M44 201 Q25 343 65 381 Q90 359 125 310 L168 283",null,shade,3);
                    if(!x360)path("M51 202 Q31 343 65 378",null,gleam,1);
                }
                if(flip!=0)g.Pop();
            }
            g.Pop();g.DrawGeometry(null,IconPen(trim,2),shape);
            if(ps){
                string touch=ds?"M167 74 Q260 61 353 74 L335 162 Q332 177 319 177 H201 Q188 177 185 162Z":"M178 80 H342 V161 Q342 172 331 172 H189 Q178 172 178 161Z";
                path(touch,graphite,deep,5);
                path(touch,null,trim,1.6);
                g.PushClip(Geometry.Parse(touch));
                for(int y=79;y<176;y+=6)for(int x=169;x<349;x+=7)ring(x+(y%4),y,.8,gleam,null,0);
                g.Pop();
                for(int j=0;j<3;j++)for(int x=0;x<6-j;x++)ring(240+x*8+4*j,188+6*j,1.75,deep,gleam,.7);
                ring(260,221,11,deep,trim,1);
                path("M260 213 L266 221 260 229 254 221Z M252 221 H268",null,trim,1.2);
                if(ds)g.DrawRoundedRectangle(deep,IconPen(trim,1),new Rect(248,242,24,6),3,3);
                g.DrawRoundedRectangle(graphite,IconPen(trim,1),new Rect(363,94,12,26),6,6);
                path("M357 87H378 M357 90H378",null,shade,1.4);
            }else{
                if(x360){
                    g.DrawRoundedRectangle(deep,IconPen(gleam,1),new Rect(175,126,170,29),13,13);
                    ring(260,141,30,deep,shade,2);
                    ring(260,141,25,Grad("#DCE7D2","#8C9794"),ColorOf(ice?"#92E6F7":"#CEB638"),4);
                    for(int i=0;i<4;i++){
                        g.PushTransform(new RotateTransform(i*90,260,141));
                        path("M260 111V119",null,deep,2.4);g.Pop();
                    }
                    path("M244 125 Q259 128 276 157 Q263 139 244 125 M276 125 Q261 128 244 157 Q257 139 276 125",deep,deep,2);
                    LegendText(g,"Start",Brushes.White,36,13,314,141);
                }else{
                ring(260,106,20,graphite,trim,1.4);
                path("M260 91 L271 106 260 121 249 106 Z M260 98 L266 106 260 114 254 106 Z M239 106 H249 M271 106 H281",null,trim,1.4);
                ring(315,131,15,graphite,trim,1);
                path(ns?"M306 131H324 M315 122V140":"M308 126H322 M308 131H322 M308 136H322",null,trim,2.6);
                if(ns){
                    g.DrawRoundedRectangle(deep,IconPen(trim,1),new Rect(217,162,21,21),4,4);
                    ring(227.5,172.5,6,graphite,null,0);ring(293,172,12,deep,trim,1);
                    path("M286 172 L293 166 300 172 H298 V178 H288 V172Z",trim,null,0);
                }else g.DrawRoundedRectangle(deep,IconPen(trim,1),new Rect(246,154,28,13),6,6);
                path("M246 204 L260 186 274 204 M244 209 L260 229 276 209 M250 211 L260 222 270 211 M260 199 L266 206 260 214 254 206Z",null,trim,1.2);
            }
            }
            Action<int,int> stick=(x,y)=>{
                ring(x,y+3,46,shade,null,0);ring(x,y,44,graphite,trim,1.5);
                ring(x,y,37,deep,gleam,1);ring(x,y-2,32,graphite,trim,2);
                for(int n=0;n<32;n++){
                    double a=n*Math.PI/16;
                    g.DrawLine(IconPen(gleam,.85),new Point(x+Math.Cos(a)*29,y-2+Math.Sin(a)*29),new Point(x+Math.Cos(a)*32,y-2+Math.Sin(a)*32));
                }
            };
            stick(ps?181:x360?126:114,ps?231:x360?139:167);stick(ps?339:x360?326:322,ps?231:x360?221:227);
            g.PushTransform(new TranslateTransform(ps?120:x360?192:186,ps?166:222));
            if(x360)ring(0,0,55,deep,gleam,1.4);
            if(!ps&&!ns)ring(0,0,51,graphite,trim,1.3);
            path("M-16 -48H16V-16H48V16H16V48H-16V16H-48V-16H-16Z",deep,shade,3);
            ring(0,0,4,trim,null,0);g.Pop();
            int gap=x360?36:40;
            for(int i=0;i<4;i++)ring((x360?393:400)+(i==1?-gap:i==2?gap:0),(x360?141:166)+(i==0?-gap:i==3?gap:0),x360?19:21,deep,gleam,1.3);
        }
        cached=new DrawingImage(group);cached.Freeze();shells[slot]=cached;return cached;
    }
    FrameworkElement PadGraphic(Dictionary<string,PadGlyph> glyphs,Action<string> pick){
        bool x360=data.style==4;
        var c=new Canvas{Width=520,Height=410,FlowDirection=FlowDirection.LeftToRight};
        c.Children.Add(new Image{Source=Housing(data.style,blue),Width=520,Height=410,IsHitTestVisible=false});
        Action<string,int,int,int,int> put=(code,x,y,w,h)=>{
            var label=Tone(ChoiceName(code,true),w==38||w==34?22:w==30?19:17,"Rim");
            label.TextAlignment=TextAlignment.Center;label.FitWidth=true;label.TextWrapping=TextWrapping.NoWrap;
            label.FontFamily=LegendFace();label.Margin=new Thickness(2,0,2,0);
            var item=new PadGlyph{Child=label,Width=w,Height=h,CornerRadius=new CornerRadius(w==30?5:w==h?w/2:9),
                Cursor=System.Windows.Input.Cursors.Hand,ToolTip=Tip(KeyLabel(code)),Focusable=true};
            if(code.Length==1&&(data.style==1||data.style==3)){
                string[] colours=data.style==1?new[]{"#FBE375","#FF8275","#74C5FF","#92D86F"}:new[]{"#75E5BD","#FF878C","#FF9CD9","#96CFFF"};
                item.ink=ColorOf(colours["NEWS".IndexOf(code)]);
            }
            if(x360&&code.Length==1){
                int n="NEWS".IndexOf(code);
                var glaze=Grad(new[]{"#FFFF95","#FF9075","#ABDFFF","#D0FF89"}[n],new[]{"#8C4600","#8F140B","#122784","#316607"}[n],80);
                glaze.GradientStops.Add(new GradientStop(C(new[]{"#EAA212","#EF4734","#3774F2","#7AB62C"}[n]),.39));
                glaze.Freeze();item.finish=glaze;
            }
            item.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;pick(code);};
            item.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter||e.Key==System.Windows.Input.Key.Space){pick(code);e.Handled=true;}};
            item.MouseEnter+=(s,e)=>item.Opacity=.78;item.MouseLeave+=(s,e)=>item.Opacity=1;
            Canvas.SetLeft(item,x-w/2);Canvas.SetTop(item,y-h/2);c.Children.Add(item);glyphs[code]=item;
        };
        bool ps=HasTouch(data.style);
        put("L2",134,25,65,26);put("R2",386,25,65,26);
        put("L1",134,58,78,26);put("R1",386,58,78,26);
        put("CREATE",ps?151:x360?206:205,ps?101:x360?141:131,ps?56:x360?48:62,26);
        if(ps)put("TOUCH",260,125,118,56);
        put("R3",ps?339:x360?326:322,ps?229:x360?219:225,54,54);put("L3",ps?181:x360?126:114,ps?229:x360?137:165,54,54);
        foreach(string b in new[]{"UP","LEFT","RIGHT","DOWN","N","E","W","S"}){
            bool pad=b.Length>1;
            int step=pad?32:x360?36:40;
            int x=(pad?(ps?120:x360?192:186):x360?393:400)+(b=="LEFT"||b=="W"?-step:b=="RIGHT"||b=="E"?step:0);
            int y=(pad?(ps?166:222):x360?141:166)+(b=="UP"||b=="N"?-step:b=="DOWN"||b=="S"?step:0);
            put(b,x,y,pad?30:x360?34:38,pad?30:x360?34:38);
        }
        return new Viewbox{Child=c,Stretch=Stretch.Uniform,MaxHeight=340,Margin=new Thickness(0,4,0,0)};
    }
    void Studio(bool quick){
        StopPad();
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
        string selected="N";
        int live=-1;
        string[] marked=null;
        Action repaint=()=>{
            foreach(var q in glyphs)q.Value.Paint(marked==null?selected==q.Key:marked.Contains(q.Key),live>=0&&(live&(1<<Array.IndexOf(routeKeys,q.Key)))!=0);
        };
        Action showKeys=null,showList=null;
        Action<string> capture=null;
        Action<Route,bool> edit=null;
        var tabA=SmallButton("button",()=>showKeys());
        var tabB=SmallButton("shortcuts",()=>showList());
        tabs.Children.Add(tabA);tabs.Children.Add(tabB);
        Action<bool> reset=rules=>{
            save.IsEnabled=picker.IsEnabled=tabs.IsEnabled=true;capture=null;marked=null;content.Children.Clear();scroll.ScrollToTop();
            tabA.SetResourceReference(Button.BorderBrushProperty,rules?"Line":"Glow");
            tabB.SetResourceReference(Button.BorderBrushProperty,rules?"Glow":"Line");
            hint.Text=T("padHint");status.Text=KeyLabel(selected);preview.Text="";repaint();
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
                    if(n>rank&&r.input.All(k=>(mask&(1<<Array.IndexOf(routeKeys,k)))!=0)){rank=n;best=r;}
                }
                if(best!=null){signal.Text=PhaseName(best.phase)+"   ·   "+InputText(best)+"  →  "+OutputText(best);return;}
            }
            signal.Text=mask<0?T("noPad"):mask==0?T("padReady"):String.Join("  +  ",routeKeys.Where((k,i)=>(mask&(1<<i))!=0).Select(KeyLabel));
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
                    Assign(data,id,target,weapon);selected=target=="BOTH"?"CREATE":target;
                    UpdateView("changed");showKeys();
                };
                var label=Caption(NameOf(id),"Rim");label.ToolTip=Tip(actionIds[id]);line.Children.Add(label);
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
            data.routes=list.Count>0?list:null;UpdateView("changed");showList();
        };
        showList=()=>{
            reset(true);
            content.Children.Add(SmallButton("newMap",()=>edit(null,false),true));
            status.Text=T("shortcuts")+"    ·    "+ActiveRoutes(data);
            preview.Text=T("priority");
            if(data.routes==null){content.Children.Add(Caption(T("mapHelp"),"Rim"));return;}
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
                scope=ScopeKey(weapon),phase="drawn",on=true,keep=false,input=new[]{isCombo?"L3":selected},output=isCombo?comboOutput:new[]{"ATTACK_00"}}:
                json.Deserialize<Route>(json.Serialize(original));
            save.IsEnabled=picker.IsEnabled=tabs.IsEnabled=false;hint.Text=T("mapHelp");
            var title=new TextBox{Text=r.title,FontSize=17,MaxLength=36,Padding=new Thickness(8,5,8,5),Margin=new Thickness(3,7,3,5),
                Foreground=Brushes.White,CaretBrush=Brushes.White,ToolTip=Tip(T("rename"))};
            title.SetResourceReference(Control.BackgroundProperty,"Slot");title.SetResourceReference(Control.BorderBrushProperty,"Line");
            content.Children.Add(title);
            var context=new UniformGrid{Columns=2};
            var scope=Selection(Enumerable.Range(-1,15).Select(ScopeName).ToArray(),RouteScope(r)+1);
            var phase=Selection(phases.Select(PhaseName).ToArray(),Array.IndexOf(phases,r.phase));
            context.Children.Add(scope);context.Children.Add(phase);content.Children.Add(context);
            content.Children.Add(Caption(T("trigger")+"   ·   1–3","Gold"));
            var inputs=new UniformGrid{Columns=3};content.Children.Add(inputs);
            content.Children.Add(Caption(T("output")+"   ·   1–3","Gold"));
            var outputs=new StackPanel();content.Children.Add(outputs);
            var buttons=routeKeys.Where(k=>k!="TOUCH"||HasTouch(data.style)||UsesTouch(r)).ToArray();
            var choices=routeIds.Where(x=>x<RowCount).Select(i=>actionIds[i]).Concat(buttons.Select(k=>"@"+k)).ToArray();
            var inBoxes=new List<ComboBox>();var outBoxes=new List<ComboBox>();
            for(int j=0;j<3;j++){
                var input=Selection(new[]{"—"}.Concat(buttons.Select(k=>ChoiceName(k,true))).ToArray(),j<r.input.Length?Array.IndexOf(buttons,r.input[j])+1:0);
                input.Name="Trigger"+j;inBoxes.Add(input);inputs.Children.Add(input);
                var output=Selection(new[]{"—"}.Concat(choices.Select(x=>x.StartsWith("@")?T("button")+"   ·   "+KeyLabel(x.Substring(1)):NameOf(Array.IndexOf(actionIds,x)))).ToArray(),j<r.output.Length?Array.IndexOf(choices,r.output[j])+1:0);
                output.Name="Output"+j;outBoxes.Add(output);outputs.Children.Add(output);
            }
            var keep=new CheckBox{Content=T("keepSource"),IsChecked=r.keep,FontSize=16,Margin=new Thickness(3,6,3,6)};
            content.Children.Add(keep);
            var warn=Caption("","Alert",15);content.Children.Add(warn);
            var bar=new UniformGrid{Columns=original==null?2:3};
            var ok=SmallButton("applyMap",()=>{r.title=title.Text.Trim();commit(original,r);},true);
            ok.Name="ApplyMap";bar.Children.Add(ok);
            bar.Children.Add(SmallButton("cancel",()=>showList()));
            if(original!=null)bar.Children.Add(SmallButton("removeMap",()=>commit(original,null)));
            content.Children.Add(bar);
            Action refresh=()=>{
                r.input=inBoxes.Where(b=>b.SelectedIndex>0).Select(b=>buttons[b.SelectedIndex-1]).ToArray();
                r.output=outBoxes.Where(b=>b.SelectedIndex>0).Select(b=>choices[b.SelectedIndex-1]).ToArray();
                r.keep=keep.IsChecked==true;r.phase=phases[phase.SelectedIndex];r.scope=ScopeKey(scope.SelectedIndex-1);
                marked=r.input;repaint();status.Text=InputText(r)+"  →  "+OutputText(r);
                int w=RouteScope(r);
                preview.Text=Impact(r,w);
                var list=(data.routes??new List<Route>()).Where(x=>x!=original).Concat(new[]{r}).ToList();
                bool duplicate=list.Any(x=>x!=r&&x.on&&r.on&&Signature(x)==Signature(r));
                var bad=Missing(r,w).ToArray();
                bool wheel=r.input.Contains(Effective(data,14,w));
                ok.IsEnabled=!String.IsNullOrWhiteSpace(title.Text)&&ValidRoutes(list)&&(HasTouch(data.style)||!UsesTouch(r));
                warn.Text=!HasTouch(data.style)&&UsesTouch(r)?T("mapFailed")+"   ·   "+T("pad"):duplicate?T("duplicateMap"):!ok.IsEnabled?T("invalid"):wheel?T("wheelBlocked"):
                    bad.Length>0?T("mapFailed")+" "+String.Join("+",bad.Select(KeyLabel)):"";
            };
            foreach(var b in inBoxes.Concat(outBoxes).Concat(new[]{scope,phase}))b.SelectionChanged+=(o,e)=>refresh();
            keep.Click+=(o,e)=>refresh();title.TextChanged+=(o,e)=>refresh();
            capture=code=>{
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
        if(quick)edit(QuickRoute(),true);else showKeys();
        if(!sandbox){
            monitor=new PadMonitor(data.style);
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
        RenderTest(dir,"routes");
        if(Effective(data,0)!=a||Effective(data,1)!=b||QuickRoute()==null||ShortcutCaption()!=KeyLabel("L3"))throw new Exception("independent combo");
        var f=Path.Combine(dir,"shortcuts.json");Save(f,data);
        var copy=Read(f);if(ActiveRoutes(copy)!=1)throw new Exception("shortcut save");
        copy.routes.Add(copy.routes[0]);if(ValidRoutes(copy.routes))throw new Exception("duplicate shortcut");
        HidePanel();Diagnostics();RenderTest(dir,"diagnose");HidePanel();
        data.routes[0].input=new[]{"TOUCH"};
        if(!Adapt(data,2)||data.routes[0].on)throw new Exception("incompatible touch binding");
        data=NewButtons(2);UpdateView("tip",false);
        Studio(false);screen.UpdateLayout();
        var rebind=ControlsOf<ComboBox>(overlay).Single(t=>t.Name=="Rebind9");
        rebind.SelectedIndex=Array.IndexOf(VisibleChoices(9),"L2");
        if(Effective(data,9)!="L2")throw new Exception("diagram rebind");
        HidePanel();
        data=old;dirty=pending;weapon=prev;languages.SelectedIndex=lng;UpdateView("tip",false);
    }
}
