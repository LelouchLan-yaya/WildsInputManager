using System;
using System.Globalization;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WildsUI {
    // Draw both ornaments in a single coordinate space. The second is the
    // first rotated 180 degrees about the actual (DPI rounded) plate centre.
    public sealed class Inlay : FrameworkElement {
        public static readonly DependencyProperty InkProperty=DependencyProperty.Register(
            "Ink",typeof(Brush),typeof(Inlay),new FrameworkPropertyMetadata(null,FrameworkPropertyMetadataOptions.AffectsRender));
        public Brush Ink {get{return (Brush)GetValue(InkProperty);} set{SetValue(InkProperty,value);}}
        public bool Compact{get;set;}
        protected override void OnRender(DrawingContext dc){
            double w=ActualWidth,h=ActualHeight;
            if(w<22||h<20||Ink==null)return;
            double span=Math.Min(Compact?9.0:13.0,Math.Min(h*.34,w*.19));
            double x=3.25,tip=Math.Min(w*.42,Compact?23:35);
            var pen=new Pen(Ink,Compact?1.05:1.3){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            var pair=new StreamGeometry();
            using(var path=pair.Open()){
                path.BeginFigure(new Point(x,x+span),false,false);
                path.ArcTo(new Point(x+span,x),new Size(span,span),0,false,SweepDirection.Counterclockwise,true,false);
                if(tip>x+span)path.LineTo(new Point(tip,x),true,false);
                double small=span*.63;
                if(small>5.4){
                    path.BeginFigure(new Point(x,x+small),false,false);
                    path.ArcTo(new Point(x+small,x),new Size(small,small),0,false,SweepDirection.Counterclockwise,true,false);
                    // Follow the frame's curve instead of closing across its transparent corner.
                    if(!Compact){
                        path.LineTo(new Point(x+4.25,x),true,false);
                        path.ArcTo(new Point(x,x+4.25),new Size(4.25,4.25),0,false,SweepDirection.Counterclockwise,true,false);
                        path.LineTo(new Point(x,x+small),true,false);
                    }
                }
            }
            pair.Freeze();
            dc.PushClip(new RectangleGeometry(new Rect(1.5,1.5,w-3,h-3),6,6));
            dc.DrawGeometry(null,pen,pair);
            dc.PushTransform(new MatrixTransform(-1,0,0,-1,w,h));
            dc.DrawGeometry(null,pen,pair);
            dc.Pop();dc.Pop();
        }
    }

    // One text layer for captions, templated controls and key legends. No bitmap
    // effects on the glyph face: the shadow and the rim are painted underneath.
    public sealed class GameLabel : Control {
        // Cache the finished 3x filtered glyphs, never a stretched screenshot.
        // A DPI, theme, font, script or layout change produces a different key.
        struct LabelKey : IEquatable<LabelKey>{
            string text,language;
            FontFamily family;
            FontStyle style;
            FontWeight weight;
            FontStretch stretch;
            double size,dpi,width,height,opacity;
            Color color;
            int flags,lines;
            public LabelKey(GameLabel l,double w,double h,SolidColorBrush brush){
                text=l.Text;language=l.Language.IetfLanguageTag;family=l.FontFamily;
                style=l.FontStyle;weight=l.FontWeight;stretch=l.FontStretch;
                size=l.FontSize;dpi=VisualTreeHelper.GetDpi(l).PixelsPerDip;
                width=w;height=h;lines=l.MaxLines;
                flags=(int)l.TextWrapping|((int)l.TextTrimming<<3)|((int)l.TextAlignment<<6)|
                    ((int)l.FlowDirection<<10)|(l.FitWidth?2048:0);
                color=brush==null?default(Color):brush.Color;opacity=brush==null?0:brush.Opacity;
            }
            public bool Equals(LabelKey k){
                return text==k.text&&flags==k.flags&&size==k.size&&width==k.width&&height==k.height&&
                    dpi==k.dpi&&color==k.color&&opacity==k.opacity&&lines==k.lines&&weight==k.weight&&
                    style==k.style&&stretch==k.stretch&&family.Equals(k.family)&&language==k.language;
            }
            public override bool Equals(object o){return o is LabelKey&&Equals((LabelKey)o);}
            public override int GetHashCode(){
                unchecked{return (((text.GetHashCode()*397^width.GetHashCode())*397^height.GetHashCode())*397^flags)
                    ^color.GetHashCode()^size.GetHashCode()^dpi.GetHashCode();}
            }
        }
        sealed class Stamp{
            public LabelKey key;
            public BitmapSource image;
            public Rect bounds;
            public int bytes;
        }
        // UI-thread-local and byte limited, including at 200% scale.
        sealed class InkCache{
            const int limit=12*1024*1024;
            int bytes;
            readonly Dictionary<LabelKey,LinkedListNode<Stamp>> map=new Dictionary<LabelKey,LinkedListNode<Stamp>>();
            readonly LinkedList<Stamp> age=new LinkedList<Stamp>();
            public readonly Dictionary<LabelKey,Size> sizes=new Dictionary<LabelKey,Size>();
            public bool Draw(LabelKey key,DrawingContext dc){
                LinkedListNode<Stamp> hit;
                if(!map.TryGetValue(key,out hit))return false;
                age.Remove(hit);age.AddFirst(hit);
                dc.DrawImage(hit.Value.image,hit.Value.bounds);return true;
            }
            public void Remember(LabelKey key,BitmapSource image,Rect bounds){
                int count=image.PixelWidth*image.PixelHeight*4+256;
                if(count>limit||map.ContainsKey(key))return;
                while(bytes+count>limit||age.Count>=1024){
                    var old=age.Last.Value;bytes-=old.bytes;map.Remove(old.key);age.RemoveLast();
                }
                bytes+=count;map.Add(key,age.AddFirst(new Stamp{key=key,image=image,bounds=bounds,bytes=count}));
            }
        }
        [ThreadStatic] static InkCache ink;
        static InkCache Cache{get{return ink??(ink=new InkCache());}}
        const double Pad = 2;
        const FrameworkPropertyMetadataOptions LayoutFlags =
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender;
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            "Text", typeof(string), typeof(GameLabel), new FrameworkPropertyMetadata("", LayoutFlags));
        public static readonly DependencyProperty TextAlignmentProperty =
            TextBlock.TextAlignmentProperty.AddOwner(typeof(GameLabel), new FrameworkPropertyMetadata(TextAlignment.Left, LayoutFlags));
        public static readonly DependencyProperty TextWrappingProperty =
            TextBlock.TextWrappingProperty.AddOwner(typeof(GameLabel), new FrameworkPropertyMetadata(TextWrapping.NoWrap, LayoutFlags));
        public static readonly DependencyProperty TextTrimmingProperty =
            TextBlock.TextTrimmingProperty.AddOwner(typeof(GameLabel), new FrameworkPropertyMetadata(TextTrimming.CharacterEllipsis, LayoutFlags));
        public string Text { get { return (string)GetValue(TextProperty) ?? ""; } set { SetValue(TextProperty,value); } }
        public TextAlignment TextAlignment { get { return (TextAlignment)GetValue(TextAlignmentProperty); } set { SetValue(TextAlignmentProperty,value); } }
        public TextWrapping TextWrapping { get { return (TextWrapping)GetValue(TextWrappingProperty); } set { SetValue(TextWrappingProperty,value); } }
        public TextTrimming TextTrimming { get { return (TextTrimming)GetValue(TextTrimmingProperty); } set { SetValue(TextTrimmingProperty,value); } }

        public static readonly DependencyProperty ZoomSourceProperty=DependencyProperty.RegisterAttached(
            "ZoomSource",typeof(bool),typeof(GameLabel),new FrameworkPropertyMetadata(false,FrameworkPropertyMetadataOptions.Inherits|FrameworkPropertyMetadataOptions.AffectsRender));
        public bool FitWidth{ get; set; }
        public int MaxLines{ get; set; }
        public GameLabel(){
            VerticalAlignment=VerticalAlignment.Center;
            Focusable=false; IsTabStop=false;
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
            TextOptions.SetTextRenderingMode(this,TextRenderingMode.Grayscale);
            TextOptions.SetTextHintingMode(this,TextHintingMode.Fixed);
        }
        protected override void OnDpiChanged(DpiScale oldDpi,DpiScale newDpi){
            base.OnDpiChanged(oldDpi,newDpi);
            InvalidateMeasure(); InvalidateVisual();
        }
        FormattedText LayoutText(double width){
            CultureInfo culture;
            try { culture=Language.GetSpecificCulture(); }
            catch(InvalidOperationException){ culture=CultureInfo.CurrentCulture; }
            var ft=new FormattedText(Text,culture,FlowDirection,
                new Typeface(FontFamily,FontStyle,FontWeight,FontStretch),FontSize,Foreground,
                null,TextFormattingMode.Ideal,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            if(!double.IsInfinity(width)){
                double inner=Math.Max(1,width-Pad*2);
                // Shape the whole string before sizing it. A character count cannot
                // predict mixed-script widths or the effect of fallback fonts.
                if(FitWidth&&TextWrapping==TextWrapping.NoWrap&&FontSize>13){
                    double natural=ft.Width;
                    if(natural>inner-1)
                        ft.SetFontSize(Math.Max(13,Math.Floor(FontSize*(inner-1)/natural*2)/2));
                }
                ft.MaxTextWidth=inner;
            }
            if(TextWrapping==TextWrapping.NoWrap){
                ft.MaxLineCount=1;
                ft.Trimming=TextTrimming;
            }else if(MaxLines>0){
                ft.MaxLineCount=MaxLines;
                ft.Trimming=TextTrimming.CharacterEllipsis;
            }else ft.Trimming=TextTrimming.None;
            return ft;
        }
        bool IsShape { get { return Text.Length==1 && "△○□×".IndexOf(Text[0])>=0; } }
        protected override Size MeasureOverride(Size available){
            if(Text.Length==0)return new Size();
            if(IsShape)return new Size(FontSize+Pad*2,FontSize+4);
            var key=new LabelKey(this,available.Width,0,null);
            var sizes=Cache.sizes;
            Size measured;
            if(sizes.TryGetValue(key,out measured))return measured;
            var ft=LayoutText(available.Width);
            measured=new Size(Math.Min(available.Width,Math.Ceiling(ft.Width)+Pad*2+1),Math.Ceiling(ft.Height)+2);
            if(sizes.Count>=3072)sizes.Clear();
            sizes[key]=measured;return measured;
        }
        static Pen Stroke(Brush color,double width){
            var stroke=new Pen(color,width){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            if(stroke.CanFreeze)stroke.Freeze();
            return stroke;
        }
        // Keep the four shapes optically the same size. A font's multiplication
        // sign normally occupies only half the height of its square.
        Geometry Symbol(){
            Geometry shape;
            switch(Text){
                case "○":shape=new EllipseGeometry(new Point(0,0),7.4,7.4);break;
                case "△":shape=Geometry.Parse("M0,-7.5 L8.1,6.25 -8.1,6.25 Z");break;
                case "□":shape=new RectangleGeometry(new Rect(-6.5,-6.5,13,13));break;
                default:shape=Geometry.Parse("M-5.8,-5.8 L5.8,5.8 M-5.8,5.8 L5.8,-5.8");break;
            }
            var lines=shape.GetWidenedPathGeometry(Stroke(Brushes.Black,2.05),.05,ToleranceType.Absolute);
            double factor=Math.Min(FontSize,Math.Min(ActualWidth-4,ActualHeight-4))/18;
            lines.Transform=new MatrixTransform(factor,0,0,factor,ActualWidth*.5,ActualHeight*.5);
            return lines;
        }
        void Paint(DrawingContext dc,Geometry face,double rim){
            dc.PushTransform(new TranslateTransform(.6,1.05));
            dc.DrawGeometry(Shade,Stroke(Shade,rim*2+1.1),face);
            dc.Pop();
            dc.DrawGeometry(Brushes.Black,Stroke(Brushes.Black,rim*2),face);
            // A small optical compensation preserves thin stems after filtering.
            dc.DrawGeometry(Foreground,Stroke(Foreground,IsShape?.04:.18),face);
        }
        // Keep the number of temporary WPF render surfaces bounded when the
        // player switches weapons, locale or edition many times in a row.
        // Only the filtered final bitmap becomes part of the visual tree.
        [ThreadStatic] static RenderTargetBitmap[] scratch;
        [ThreadStatic] static byte[] samples;
        static RenderTargetBitmap Surface(int width,int height,double dpi){
            int slot=width<=512&&height<=160?0:width<=1280&&height<=260?1:2;
            if(scratch==null)scratch=new RenderTargetBitmap[3];
            var b=scratch[slot];
            if(b!=null&&b.PixelWidth>=width&&b.PixelHeight>=height&&Math.Abs(b.DpiX-dpi)<0.01){
                b.Clear();return b;
            }
            int w=slot==0?512:slot==1?1280:((width+255)/256)*256;
            int h=slot==0?160:slot==1?260:((height+63)/64)*64;
            b=new RenderTargetBitmap(w,h,dpi,dpi,PixelFormats.Pbgra32);
            scratch[slot]=b;return b;
        }
        // Derive the outline and offset shadow from a single supersampled
        // coverage mask. Distances use 255 units per sample and two sweeps.
        [ThreadStatic] static int[] distance;
        static int Coverage(int v){return v<0?0:v>255?255:v;}
        static void Outline(byte[] src,byte[] pixels,int w,int h,double dpi,double rim,Color ink){
            int width=w*3,height=h*3;
            int pitch=width+2,length=pitch*(height+2);
            if(distance==null||distance.Length<length)distance=new int[length];
            int[] d=distance;
            const int far=100000;
            for(int x=0;x<pitch;x++)d[x]=d[length-pitch+x]=far;
            for(int y=1,at=3;y<=height;y++){
                int p=pitch*y;
                d[p]=d[p+pitch-1]=far;
                for(int x=1;x<=width;x++,at+=4){
                    int a=src[at];p++;
                    if(a!=0){d[p]=255-a;continue;}
                    int side=Math.Min(d[p-1],d[p-pitch])+255;
                    int diag=Math.Min(d[p-pitch-1],d[p-pitch+1])+361;
                    d[p]=Math.Min(side,diag);
                }
            }
            for(int y=height;y>0;y--){
                int last=pitch*y;
                for(int p=last+width;p>last;p--){
                    if(d[p]<255)continue;
                    int side=Math.Min(d[p+1],d[p+pitch])+255;
                    int diag=Math.Min(d[p+pitch-1],d[p+pitch+1])+361;
                    d[p]=Math.Min(d[p],Math.Min(side,diag));
                }
            }
            int radius=(int)Math.Round(rim*765*dpi);
            int weight=(int)Math.Round(.09*765*dpi);
            int shadow=(int)Math.Round((rim+.55)*765*dpi);
            int dx=(int)Math.Round(.6*3*dpi),dy=(int)Math.Round(1.05*3*dpi);
            int shift=dy*pitch+dx;
            for(int y=0,dst=0;y<height;y+=3)for(int x=0;x<width;x+=3){
                int intensity=0,alpha=0;
                bool shaded=x>=dx&&y>=dy;
                int start=(y+1)*pitch+x+1;
                for(int j=0;j<3;j++,start+=pitch)for(int p=start;p<start+3;p++){
                    int v=255-d[p];
                    intensity+=Coverage(v+weight);
                    int a=Coverage(v+radius);
                    if(shaded&&a<255)a+=((255-a)*112*Coverage(shadow+255-d[p-shift])+32512)/65025;
                    alpha+=a;
                }
                pixels[dst++]=(byte)((intensity*ink.B+1147)/2295);
                pixels[dst++]=(byte)((intensity*ink.G+1147)/2295);
                pixels[dst++]=(byte)((intensity*ink.R+1147)/2295);
                pixels[dst++]=(byte)((alpha+4)/9);
            }
        }
        void Smooth(DrawingContext dc,Geometry face,double rim,LabelKey key,bool store){
            // Render a tight ink rectangle at three samples per axis. Average
            // premultiplied pixels once, then display exactly at physical size.
            Rect ink=face.Bounds;
            if(ink.IsEmpty)return;
            double dpi=VisualTreeHelper.GetDpi(this).DpiScaleX;
            int x=(int)Math.Floor(ink.Left*dpi-4*dpi),y=(int)Math.Floor(ink.Top*dpi-4*dpi);
            int w=(int)Math.Ceiling((ink.Right+4)*dpi)-x,h=(int)Math.Ceiling((ink.Bottom+5)*dpi)-y;
            if(w<1||h<1||w>2600||h>480||w*h>240000){Paint(dc,face,rim);return;}
            var solid=Foreground as SolidColorBrush;
            bool mask=store&&solid.Color.A==255&&solid.Opacity==1&&Text.Length>2&&dpi<=3;
            var drawing=new DrawingVisual();
            using(var g=drawing.RenderOpen()){
                g.PushTransform(new TranslateTransform(-x/dpi,-y/dpi));
                if(mask)g.DrawGeometry(Brushes.White,null,face);
                else Paint(g,face,rim);
                g.Pop();
            }
            const int n=3;
            var bitmap=Surface(w*n,h*n,96*dpi*n);
            bitmap.Render(drawing);
            int stride=w*4,row=stride*n;
            if(samples==null||samples.Length<row*h*n)samples=new byte[row*h*n];
            byte[] src=samples,pixels=new byte[stride*h];
            bitmap.CopyPixels(new Int32Rect(0,0,w*n,h*n),src,row,0);
            if(mask)Outline(src,pixels,w,h,dpi,rim,solid.Color);
            else for(int j=0;j<h;j++)for(int i=0;i<stride;i++){
                int at=j*row*n+(i/4)*4*n+i%4;
                int a=0;
                for(int r=0;r<n;r++,at+=row)a+=src[at]+src[at+4]+src[at+8];
                pixels[j*stride+i]=(byte)((a+4)/9);
            }
            var result=BitmapSource.Create(w,h,96*dpi,96*dpi,PixelFormats.Pbgra32,null,pixels,stride);
            result.Freeze();
            var dest=new Rect(x/dpi,y/dpi,w/dpi,h/dpi);
            if(store)Cache.Remember(key,result,dest);
            dc.DrawImage(result,dest);
        }
        static readonly Brush Shade=new SolidColorBrush(Color.FromArgb(112,0,0,0));
        protected override void OnRender(DrawingContext dc){
            if(ActualWidth<=4||ActualHeight<=4||Text.Length==0||Foreground==null)return;
            bool rtl=FlowDirection==FlowDirection.RightToLeft;
            if(rtl)dc.PushTransform(new ScaleTransform(-1,1,ActualWidth*.5,0));
            bool zoom=(bool)GetValue(ZoomSourceProperty);
            var brush=Foreground as SolidColorBrush;
            bool store=!zoom&&brush!=null&&!brush.HasAnimatedProperties;
            var key=store?new LabelKey(this,ActualWidth,ActualHeight,brush):default(LabelKey);
            if(store&&Cache.Draw(key,dc)){if(rtl)dc.Pop();return;}
            FormattedText ft=null;
            Point origin=new Point(Pad,0);
            Geometry face;
            if(IsShape)face=Symbol();
            else {
                ft=LayoutText(ActualWidth);
                ft.TextAlignment=TextAlignment;
                double dpi=VisualTreeHelper.GetDpi(this).DpiScaleY;
                // Snap the baseline rather than the top of the font's em box.
                origin.Y=Math.Round(((ActualHeight-ft.Height)*.5+ft.Baseline)*dpi)/dpi-ft.Baseline;
                face=ft.BuildGeometry(origin);
            }
            // Centre the visible ink, including asymmetric symbols and font side bearings.
            if(TextAlignment==TextAlignment.Center && (ft==null||ft.Height<=FontSize*1.85)){
                Rect ink=face.Bounds;
                if(!ink.IsEmpty){
                    var shift=face.Transform.Value;
                    shift.Translate((ActualWidth-ink.Width)*.5-ink.Left,(ActualHeight-ink.Height)*.5-ink.Top);
                    if(face.IsFrozen)face=face.Clone();
                    face.Transform=new MatrixTransform(shift);
                }
            }
            double rim=Math.Max(1.05,Math.Min(1.65,FontSize*.068));
            if(face.CanFreeze)face.Freeze();
            try{
                if(zoom)Paint(dc,face,rim);
                else Smooth(dc,face,rim,key,store);
            }
            catch(System.Runtime.InteropServices.COMException){
                scratch=null;
                Paint(dc,face,rim);
            }
            if(rtl)dc.Pop();
        }
    }
}
