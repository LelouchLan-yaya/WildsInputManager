using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Media.Effects;
using Microsoft.Win32;

public sealed partial class Manager {
    readonly Image logo=new Image();
    readonly CheckBox motion=new CheckBox(),never=new CheckBox();
    readonly Grid screen=new Grid(),shell=new Grid(),overlay=new Grid();
    readonly FlyLights light=new FlyLights();
    bool blue,animate;
    string home,folder;
    static Color C(string h){return (Color)ColorConverter.ConvertFromString(h);}
    static LinearGradientBrush Grad(string a,string b,double angle=90){return new LinearGradientBrush(C(a),C(b),angle);}
    readonly BitmapImage[] logos=new BitmapImage[2];
    readonly string[] logoPaths=new string[2];
    readonly DateTime[] logoTimes=new DateTime[2];
    BitmapImage SteamArt(string id,string name){
        try{
            string steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
            if(steam==null)return null;
            string cache=Path.Combine(steam,"appcache","librarycache");
            string dir=Path.Combine(cache,id);
            string path=Directory.Exists(dir)?Directory.EnumerateFiles(dir,name,SearchOption.AllDirectories).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault():null;
            if(path==null)path=Path.Combine(cache,id+"_"+name);
            int index=blue?1:0;
            DateTime time=File.GetLastWriteTimeUtc(path);
            if(logos[index]!=null&&path==logoPaths[index]&&time==logoTimes[index])return logos[index];
            using(var stream=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){
                var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=stream;b.EndInit();b.Freeze();
                logoPaths[index]=path;logoTimes[index]=time;return logos[index]=b;
            }
        }catch(Exception){return null;}
    }
    void Palette(bool beta){
        blue=beta;
        string id=beta?"3065170":"2246340";
        logo.Source=SteamArt(id,"logo.png");
        logo.Visibility=logo.Source==null?Visibility.Collapsed:Visibility.Visible;
        GlassPalette();
        Resources["Solid"]=Grad(beta?"#101D34":"#19170F",beta?"#253853":"#3E361F");
        Resources["Hot"]=Grad(beta?"#BF3D6499":"#CB746521",beta?"#96375F86":"#90576F21",0);
        Resources["Confirm"]=Grad(beta?"#DE1A2944":"#ED262309",beta?"#EF39679B":"#EF746124");
        Resources["Title"]=ColorOf(beta?"#BDDFFF":"#A8D6F6");
        Resources["Rim"]=ColorOf(beta?"#B6CFE9":"#D0BE89");
        Resources["Gold"]=ColorOf(beta?"#FFB9B7":"#F5D581");
        Resources["InkLine"]=ColorOf(beta?"#BB8BAFDB":"#C4BC9E56");
        Resources["Glow"]=ColorOf(beta?"#90F5FF":"#EEFF68");
        Resources["Row"]=Grad(beta?"#57366684":"#495C561A",beta?"#250E273D":"#2F25200B",0);
        light.blue=sparks.blue=beta;UpdatePointer();
        RefreshCrest();
    }
    readonly Grid crest=new Grid{Width=40,Height=44};
    void RefreshCrest(){
        crest.Children.Clear();
        var icon=Sigil(blue,animate&&!guideOpen);icon.Width=32;icon.Height=43;icon.Margin=new Thickness(0);
        crest.Children.Add(icon);if(potion!=null)potion.Tag=crest;
    }
    void Backdrop(){
        screen.SetResourceReference(Panel.BackgroundProperty,"Ground");
        screen.Children.Add(prism);
        screen.Children.Add(shell);screen.Children.Add(overlay);screen.Children.Add(light);
        overlay.Visibility=Visibility.Collapsed;overlay.Background=ColorOf("#9705050A");
        light.IsHitTestVisible=false;
        InstallMotion();
    }
    static System.Windows.Shapes.Path Shape(string geo,string fill,string edge=null,double stroke=1){
        var p=new System.Windows.Shapes.Path{Data=Geometry.Parse(geo),StrokeThickness=stroke,SnapsToDevicePixels=false};
        if(fill!=null){if(fill.StartsWith("#"))p.Fill=ColorOf(fill);else p.SetResourceReference(System.Windows.Shapes.Shape.FillProperty,fill);}
        if(edge!=null){if(edge.StartsWith("#"))p.Stroke=ColorOf(edge);else p.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,edge);}
        return p;
    }
    static Canvas Corner(bool flip){
        var g=new Canvas{Width=208,Height=100,IsHitTestVisible=false,HorizontalAlignment=flip?HorizontalAlignment.Right:HorizontalAlignment.Left,
            VerticalAlignment=flip?VerticalAlignment.Bottom:VerticalAlignment.Top,RenderTransformOrigin=new Point(.5,.5)};
        if(flip){
            g.RenderTransformOrigin=new Point(1,1);
            g.RenderTransform=new MatrixTransform(-.8,0,0,-.8,-166.4,-80);
        }
        g.Children.Add(Shape("M0 80 V22 A22 22 0 0 0 22 0 H195 M4 60 V26 A28 28 0 0 0 26 4 H98 L102 1 M8 42 V29 L13 27 17 35 V27 M29 8 H84 L88 4 M33 12 H66 L70 8 M75 12 L79 8 M91 5 L95 1 M110 4 H141 L145 0 M149 4 L153 0 M196 0 l3 -3 3 3 -3 3Z M0 80 l3 3 -3 3 -3 -3Z",null,"InkLine",1.4));
        g.Children.Add(Shape("M0 0 H18 Q15 15 0 18 Z M3 3 V13 Q11 11 13 3Z M19 22 L24 16 35 22 26 21 28 30Z M18 24 L23 37 15 28Z M26 14 L43 14 31 18Z","InkLine"));
        if(!flip)g.Children.Add(Shape("M7 3 L11 7 7 11 3 7Z","Glow"));
        if(!flip){
            var ray=Shape("M2 100 V74 L6 69 V47 M8 66 V51 M36 13 L44 8 H62 M47 13 H97 L101 9 H138 M94 13 L106 5 H129 M101 13 L106 9 M108 13 L113 9 M134 9 H168 L172 5 H191 M11 98 V81 L8 78 V72 M14 65 V54",null,"InkLine",1.4);
            ray.Opacity=.66;g.Children.Add(ray);
        }
        return g;
    }
    Grid Frame(UIElement child,bool solid=false){
        var g=new Grid{Margin=new Thickness(7)};
        var ground=new Border{CornerRadius=new CornerRadius(16),BorderThickness=new Thickness(1),
            Effect=new DropShadowEffect{BlurRadius=18,Opacity=solid?.48:.27,ShadowDepth=3,Direction=270}};
        ground.SetResourceReference(Border.BackgroundProperty,solid?"Solid":"Glass");
        ground.SetResourceReference(Border.BorderBrushProperty,"Polished");g.Children.Add(ground);
        var sheen=new Border{CornerRadius=new CornerRadius(15),Margin=new Thickness(1),IsHitTestVisible=false,
            Background=Spectrum(1.35,"#10FFFFFF","#00FFFFFF","#00FFFFFF","#08FFFFFF")};
        g.Children.Add(sheen);
        g.Children.Add(Corner(false));g.Children.Add(Corner(true));g.Children.Add(child);
        return g;
    }
    static BitmapImage Artwork(string name){
        using(var input=typeof(Manager).Assembly.GetManifestResourceStream(name)){
            var bmp=new BitmapImage();
            bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.StreamSource=input;bmp.EndInit();bmp.Freeze();return bmp;
        }
    }
    static Viewbox Sigil(bool beta,bool move){
        var c=new Canvas{Width=56,Height=78};
        var p=Shape("M27 0 L38 10 35 18 39 15 42 20 32 24 29 32 25 23 16 19 20 16 13 12 25 14 31 17Z M21 27 Q12 36 25 48 Q36 58 26 68 Q30 57 20 51 Q4 39 21 27Z M35 27 Q44 36 31 48 Q20 58 30 68 Q26 57 36 51 Q52 39 35 27Z M28 31 Q35 37 28 44 Q21 37 28 31Z M0 30 Q12 29 16 44 L8 40Z M56 30 Q44 29 40 44 L48 40Z M4 43 L17 46 22 54 11 51Z M52 43 L39 46 34 54 45 51Z M13 55 L21 57 23 62Z M43 55 L35 57 33 62Z M28 67 L32 72 28 78 24 72Z",null);
        var grad=Grad(beta?"#92CEFF":"#FFF89A",beta?"#FFA7A1":"#9DE767");
        grad.GradientStops.Add(new GradientStop(C(beta?"#EBCEFF":"#FFFAD8"),.5));
        p.Fill=grad;
        var halo=new System.Windows.Shapes.Path{Data=p.Data,Fill=grad,Effect=new DropShadowEffect{BlurRadius=11,ShadowDepth=0,Color=C(beta?"#87ACFF":"#C9F853")}};
        c.Children.Add(halo);
        if(move)for(int i=0;i<2;i++)grad.GradientStops[i].BeginAnimation(GradientStop.ColorProperty,new ColorAnimation(grad.GradientStops[1-i].Color,TimeSpan.FromSeconds(2.1)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever});
        c.Children.Add(p);
        if(move){
            var pulse=new DoubleAnimation(.78,1,TimeSpan.FromSeconds(1.35)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever};
            halo.BeginAnimation(OpacityProperty,pulse);
            for(int i=0;i<9;i++){
                var spark=new System.Windows.Shapes.Ellipse{Width=2.6,Height=2.6,Fill=Brushes.White,Effect=new DropShadowEffect{Color=C(beta?"#9CD5FF":"#B6FE62"),BlurRadius=6,ShadowDepth=0}};
                Canvas.SetLeft(spark,i%2==0?1+i:56-i);c.Children.Add(spark);
                var t=TimeSpan.FromSeconds(1.7+i*.13);
                var rise=new DoubleAnimation(70,6,t){BeginTime=TimeSpan.FromSeconds(i*.28),RepeatBehavior=RepeatBehavior.Forever};
                var shift=new TranslateTransform();spark.RenderTransform=shift;
                shift.BeginAnimation(TranslateTransform.YProperty,rise);
                spark.Opacity=0;spark.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromSeconds(t.TotalSeconds/2)){AutoReverse=true,BeginTime=rise.BeginTime,RepeatBehavior=RepeatBehavior.Forever});
            }
        }
        return new Viewbox{Child=c,Width=46,Height=64,Margin=new Thickness(4,0,14,0)};
    }
    void Shine(FrameworkElement b){
        b.MouseEnter+=(s,e)=>{if(animate&&b.IsEnabled&&Window.GetWindow(b)==this)light.Track(b,false);};
        b.MouseLeave+=(s,e)=>light.Fade(b);
    }
    sealed class FlyLights:FrameworkElement{
        public bool blue;
        readonly DispatcherTimer clock=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(16)};
        readonly System.Diagnostics.Stopwatch watch=new System.Diagnostics.Stopwatch();
        FrameworkElement target; bool pulse,pressed; double fade=-1;
        Border plate;
        sealed class Halo {
            public readonly Color tint;
            public readonly RadialGradientBrush aura;
            public readonly Pen soft,edge;
            public Halo(string hex){
                var c=tint=C(hex);
                aura=new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B));
                soft=new Pen(new SolidColorBrush(Color.FromArgb(46,c.R,c.G,c.B)),5);
                edge=new Pen(new SolidColorBrush(c),1.1);
                aura.Freeze();soft.Freeze();edge.Freeze();
            }
        }
        static readonly Halo gold=new Halo("#E6FF3B"),ice=new Halo("#8CEAFF");
        void UpdateEtching(double time){
            if(plate==null||plate.ActualWidth<4||plate.ActualHeight<4)return;
            double w=plate.ActualWidth,h=plate.ActualHeight;
            var drawing=new DrawingGroup();
            using(var context=drawing.Open()){
                context.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,w,h));
                Etching(context,w,h,(blue?ice:gold).tint,time,pressed||pulse);
            }
            var brush=new DrawingBrush(drawing);brush.Freeze();
            plate.Background=brush;
            plate.Opacity=fade>=0?Math.Max(0,1-(time-fade)/.24):pulse?Math.Min(1,Math.Max(0,(1.24-time)*4)):1;
        }
        void SelectPlate(FrameworkElement b){
            if(plate!=null)plate.Background=null;
            var control=b as Control;
            plate=control==null||control.Template==null||VisualTreeHelper.GetChildrenCount(control)==0?null:control.Template.FindName("etch",control) as Border;
        }
        public FlyLights(){clock.Tick+=(s,e)=>{double t=watch.Elapsed.TotalSeconds;if((fade>=0&&t>fade+.24)||(pulse&&t>1.24)||target==null||!target.IsVisible)Stop();else{if(t<1.4||fade>=0)UpdateEtching(t);InvalidateVisual();}};}
        public void Track(FrameworkElement b,bool saved){SelectPlate(b);target=b;pulse=saved;pressed=false;fade=-1;sampleTime=-1;watch.Restart();clock.Start();InvalidateVisual();}
        public void Strike(FrameworkElement b){
            Track(b,false);pressed=true;UpdateEtching(.035);
        }
        public void Fade(FrameworkElement b){if(b==target&&!pulse)fade=watch.Elapsed.TotalSeconds;}
        public void Stop(){SelectPlate(null);clock.Stop();watch.Stop();target=null;InvalidateVisual();}
        public void Sample(FrameworkElement b){SelectPlate(b);target=b;pulse=false;pressed=false;fade=-1;watch.Reset();sampleTime=-1;UpdateEtching(.22);InvalidateVisual();}
        static Point Edge(double s,double w,double h){
            const double inset=.7;
            double r=Math.Min(7,Math.Min(w,h)*.5-inset),p=r+inset;
            double x=w-2*p,y=h-2*p,arc=Math.PI*r*.5;
            double half=x+y+2*arc,f=(s+5)%1*2*half;
            bool flip=f>=half;
            if(flip)f-=half;
            Point q;
            if(f<x)q=new Point(p+f,inset);
            else if(f<x+arc){
                double a=(f-x)/r;
                q=new Point(w-p+r*Math.Sin(a),p-r*Math.Cos(a));
            }else if(f<x+arc+y)q=new Point(w-inset,p+f-x-arc);
            else{
                double a=(f-x-arc-y)/r;
                q=new Point(w-p+r*Math.Cos(a),h-p+r*Math.Sin(a));
            }
            return flip?new Point(w-q.X,h-q.Y):q;
        }
        static void Etching(DrawingContext d,double w,double h,Color clr,double t,bool strike){
            d.PushClip(new RectangleGeometry(new Rect(1,1,w-2,h-2),6,6));
            double fadeIn=Math.Min(1,t*10);
            double flash=strike?Math.Min(1,t*32)*Math.Exp(-Math.Max(0,t-.08)*6):0;
            double reveal=fadeIn*(.32+.68*Math.Exp(-Math.Max(0,t-.18)*4));
            var amber=clr.R>200;
            var molten=new RadialGradientBrush(C(amber?"#FFBB20":"#67BFFF"),C(amber?"#0094670B":"#002E69C6"));
            molten.RadiusX=.86;molten.RadiusY=.57;
            d.PushOpacity(.32*fadeIn+.29*flash);d.DrawRectangle(molten,null,new Rect(0,0,w,h));d.Pop();
            var ink=new SolidColorBrush(clr);
            d.PushOpacity(.11*reveal);d.DrawRectangle(ink,null,new Rect(0,0,w,h));d.Pop();
            d.PushOpacity(.31*reveal+.64*flash);
            var pen=new Pen(ink,.85);
            for(int n=-1;n<=w/110+1;n++){
                double x=n*114+12+Math.Min(1,t*3)*4+flash*4;
                for(int j=0;j<7;j++){
                    double r=9+j*4.1+3*flash;
                    d.DrawEllipse(null,pen,new Point(x,h*.94),r,r);
                    d.DrawEllipse(null,pen,new Point(x+49,-6),r,r);
                }
                for(int j=0;j<5;j++){
                    double xx=x+30+j*4;
                    d.DrawLine(pen,new Point(xx,h+2),new Point(xx+15,h-11));
                    d.DrawLine(pen,new Point(xx+15,h-11),new Point(xx+27,h-11));
                    d.DrawLine(pen,new Point(xx+27,h-11),new Point(xx+51,-3));
                }
                d.DrawLine(pen,new Point(x,0),new Point(x+18,0));
                d.DrawLine(pen,new Point(x+18,0),new Point(x+33,15));
            }
            d.Pop();d.Pop();
        }
        double sampleTime=-1;
        public void SampleAt(FrameworkElement b,double t,bool down=false){Sample(b);pressed=down;sampleTime=t;UpdateEtching(t);}
        protected override void OnRender(DrawingContext d){
            if(target==null||target.ActualWidth<4||Parent==null||!target.IsDescendantOf(Parent))return;
            double w=target.ActualWidth,h=target.ActualHeight,t=watch.IsRunning?watch.Elapsed.TotalSeconds:sampleTime>=0?sampleTime:.22;
            var face=target;
            if(target is Button && VisualTreeHelper.GetChildrenCount(target)>0)
                face=VisualTreeHelper.GetChild(target,0) as FrameworkElement??target;
            var bounds=face.TransformToAncestor(this.Parent as Visual).TransformBounds(new Rect(face.RenderSize));
            w=bounds.Width;h=bounds.Height;if(w<4||h<4)return;
            var origin=bounds.TopLeft;
            d.PushTransform(new TranslateTransform(origin.X,origin.Y));
            d.PushOpacity(Math.Max(0,Math.Min(1,fade>=0?1-(t-fade)/.24:pulse?(1.24-t)*4:pressed?1:t*8)));
            var halo=blue?ice:gold;var aura=halo.aura;
            d.DrawRoundedRectangle(null,halo.soft,new Rect(1,1,w-2,h-2),6,6);
            d.DrawRoundedRectangle(null,halo.edge,new Rect(.7,.7,w-1.4,h-1.4),7,7);
            for(int i=0;i<11;i++){
                var point=Edge(t*.17+i*.61803+.013*Math.Sin(i*7+t*2),w,h);
                double r=2.3+1.35*Math.Sin(i+t*5);
                d.DrawEllipse(aura,null,point,r*1.6,r*1.6);d.DrawEllipse(Brushes.White,null,point,r*.33,r*.33);
            }
            for(int i=0;i<28;i++){
                double part=(i*.618+t*.58)%1;
                var q=new Point(w*((i*.31+.06*Math.Sin(i+t*3)+1)%1),h*(.65+.27*Math.Sin(i*3.1))-18*part+4*Math.Sin(t*4+i));
                if(q.Y>h*.23&&q.Y<h*.77&&q.X>10&&q.X<w-10)continue;
                double r=Math.Sin(part*Math.PI)*(.6+1.05*Math.Exp(-t*2));
                d.DrawEllipse(aura,null,q,3*r,3*r);d.DrawEllipse(Brushes.White,null,q,r*.59,r*.59);
            }
            if(pulse){
                for(int k=0;k<2;k++){
                    var path=new StreamGeometry();
                    using(var ctx=path.Open()){
                        ctx.BeginFigure(new Point(0,h+4),false,false);
                        for(int j=1;j<=80;j++){
                            double u=j/80.0;
                            ctx.LineTo(new Point(w*u,h+4+Math.Sin(u*19+t*9+k*3)*4*Math.Sin(u*Math.PI)),true,false);
                        }
                    }
                    d.DrawGeometry(null,new Pen(blue?Brushes.LightSkyBlue:Brushes.LawnGreen,2.8),path);
                    d.DrawGeometry(null,new Pen(Brushes.White,1),path);
                }
            }
            d.Pop();d.Pop();
        }
    }
}
