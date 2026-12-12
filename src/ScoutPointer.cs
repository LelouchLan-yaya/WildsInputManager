using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

public sealed partial class Manager {
    // Native window-local cursors keep the hot spot responsive even when the
    // visual tree is rebuilding. Trace the two silhouettes at the active DPI.
    sealed class HuntPointer : IDisposable {
        sealed class NativeCursor : Microsoft.Win32.SafeHandles.SafeHandleZeroOrMinusOneIsInvalid {
            [DllImport("user32.dll",SetLastError=true)]
            static extern IntPtr CreateIconFromResourceEx(byte[] data,uint length,bool icon,uint version,int w,int h,uint flags);
            [DllImport("user32.dll")]
            static extern bool DestroyCursor(IntPtr cursor);
            public NativeCursor(byte[] data,int size):base(true){
                SetHandle(CreateIconFromResourceEx(data,(uint)data.Length,false,0x30000,size,size,0));
                if(IsInvalid)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            }
            protected override bool ReleaseHandle(){return DestroyCursor(handle);}
        }
        public readonly Cursor cursor;
        public readonly BitmapSource bitmap;
        public readonly int hotX,hotY;
        public HuntPointer(bool hand,bool ice,int side){
            double scale=side/44.0;
            hotX=(int)Math.Round((hand?17:10)*scale);hotY=(int)Math.Round(4*scale);
            var drawing=new DrawingVisual();
            var gold=Grad(ice?"#FCFFFF":"#FFFFEF",ice?"#91D3FF":"#E9E861");
            gold.GradientStops.Add(new GradientStop(C(ice?"#BAEDFF":"#FEF5AF"),.55));
            if(ice)gold.GradientStops.Add(new GradientStop(C("#FFB3CC"),.98));
            var face=Geometry.Parse(hand?
                "M17,38 L15,34 Q12,31 9,24 Q6,20 8,19 Q10,17 15,23 L15,9 Q15,3 17,3 Q19.5,3 19.5,9 L20,19 L20.6,15 Q21,12 23,14 Q24,14 24,19 L25,16 Q26,13 28,16 L28.5,20 Q29,17 31,17 Q33,17 33,24 Q33,30 29,34 L29,38 Z":
                "M10,3 L32,27 L30,31 L19,27 L15,34 L23,37 L24,34 L20,32 L21,29 L29,32 L25,40 L10,35 Z M13,11 L13,28 L17,22 L25,25 Z");
            var border=new Pen(ColorOf("#FF130F0A"),2.3){LineJoin=PenLineJoin.Round};
            using(var dc=drawing.RenderOpen()){
                dc.PushTransform(new ScaleTransform(scale,scale));
                dc.PushTransform(new TranslateTransform(.3,1.2));
                dc.DrawGeometry(Brushes.Black,new Pen(ColorOf("#50000000"),4.3){LineJoin=PenLineJoin.Round},face);
                dc.Pop();
                dc.DrawGeometry(Brushes.Black,border,face);
                dc.DrawGeometry(gold,null,face);
                if(hand)dc.DrawGeometry(ColorOf("#FF1B1810"),null,Geometry.Parse("M16,32 L22,26 L27,31 L24,30 L22,29 L19.5,32 L31,32 L30,34 L17.5,34 Z"));
                dc.Pop();
            }
            var image=new RenderTargetBitmap(side,side,96,96,PixelFormats.Pbgra32);
            image.Render(drawing);image.Freeze();bitmap=image;
            // A single RT_CURSOR resource with straight alpha and a DWORD-aligned
            // AND mask. No registry settings, global cursor changes or temp files.
            var bgra=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
            int stride=side*4,maskStride=((side+31)/32)*4;
            var pixels=new byte[stride*side];bgra.CopyPixels(pixels,stride,0);
            using(var stream=new MemoryStream())
            using(var w=new BinaryWriter(stream)){
                w.Write((short)hotX);w.Write((short)hotY);
                w.Write(40);w.Write(side);w.Write(side*2);w.Write((short)1);w.Write((short)32);
                w.Write(0);w.Write(side*stride);w.Write(0);w.Write(0);w.Write(0);w.Write(0);
                var mask=new byte[maskStride*side];
                for(int j=0;j<side;j++){
                    int pos=(side-1-j)*stride;
                    w.Write(pixels,pos,stride);
                    for(int i=0;i<side;i++)if(pixels[pos+i*4+3]==0)mask[j*maskStride+(i>>3)]|=(byte)(128>>(i&7));
                }
                w.Write(mask);w.Flush();cursor=CursorInteropHelper.Create(new NativeCursor(stream.ToArray(),side));
            }
        }
        public void Dispose(){cursor.Dispose();}
    }
    readonly Dictionary<int,HuntPointer> pointers=new Dictionary<int,HuntPointer>();
    readonly ScoutMotes sparks=new ScoutMotes();
    HuntPointer PointerFor(bool hand){
        int size=Math.Max(32,Math.Min(176,(int)Math.Round(44*VisualTreeHelper.GetDpi(screen).DpiScaleX)));
        int k=size*4+(blue?2:0)+(hand?1:0);
        HuntPointer pointer;
        if(!pointers.TryGetValue(k,out pointer))pointers[k]=pointer=new HuntPointer(hand,blue,size);
        return pointer;
    }
    void UpdatePointer(){
        Cursor pointer=Cursors.Arrow,click=Cursors.Hand;
        if(animate){
            try{pointer=PointerFor(false).cursor;click=PointerFor(true).cursor;}
            catch(Exception ex){
                if(sandbox)throw;
                Trace.WriteLine("Cursor fallback "+ex.Message);
                pointer=Cursors.Arrow;click=Cursors.Hand;
            }
        }
        screen.Cursor=pointer;
        Resources["SelectPointer"]=click;
        if(IsLoaded)Mouse.UpdateCursor();
    }
    void InstallMotion(){
        screen.Children.Add(sparks);
        sparks.IsHitTestVisible=false;
        Loaded+=(s,e)=>UpdatePointer();
        DpiChanged+=(s,e)=>UpdatePointer();
        PreviewMouseMove+=(s,e)=>{if(animate)sparks.MoveTo(e.GetPosition(sparks));};
        MouseLeave+=(s,e)=>sparks.BreakTrail();
        AddHandler(Mouse.PreviewMouseDownEvent,new MouseButtonEventHandler(PressFeedback),true);
        AddHandler(Mouse.PreviewMouseUpEvent,new MouseButtonEventHandler((s,e)=>{
            if(e.ChangedButton==MouseButton.Left)ReleaseFeedback();
        }),true);
        LostMouseCapture+=(s,e)=>{if(Mouse.LeftButton==MouseButtonState.Released)ReleaseFeedback();};
        Deactivated+=(s,e)=>{ReleaseFeedback();sparks.Clear();light.Stop();};
        Closed+=(s,e)=>{
            ReleaseFeedback();sparks.Clear();light.Stop();
            foreach(var item in pointers.Values)item.Dispose();
            pointers.Clear();
        };
    }
    FrameworkElement pressedFace;
    void PressFeedback(object sender,MouseButtonEventArgs e){
        if(!animate||e.ChangedButton!=MouseButton.Left)return;
        var element=e.OriginalSource as Visual;
        while(element!=null&&element!=screen){
            if(element is Button||element is ComboBox||element is CheckBox){
                var control=(Control)element;
                if(!control.IsEnabled||!control.IsDescendantOf(screen))return;
                var box=control as CheckBox;
                var tile=box==null?control as FrameworkElement:box.Template.FindName("box",box) as FrameworkElement;
                if(tile==null||tile.ActualWidth<4||tile.ActualHeight<4)return;
                ReleaseFeedback();
                var rect=tile.TransformToAncestor(screen).TransformBounds(new Rect(tile.RenderSize));
                sparks.Spill(rect,e.GetPosition(sparks));
                if(box==null)light.Strike(control);
                if(control is Button&&VisualTreeHelper.GetChildrenCount(control)>0){
                    pressedFace=VisualTreeHelper.GetChild(control,0) as FrameworkElement;
                    if(pressedFace!=null)PressFace(pressedFace);
                }
                return;
            }
            element=VisualTreeHelper.GetParent(element) as Visual;
        }
    }
    // Animate the inner plate, leaving the hit target, layout and mouse capture alone.
    static void PressFace(FrameworkElement element){
        double sx=1-Math.Min(.048,5.0/Math.Max(1,element.ActualWidth));
        double sy=1-Math.Min(.075,2.8/Math.Max(1,element.ActualHeight));
        var scale=new ScaleTransform(sx,sy);
        element.RenderTransformOrigin=new Point(.5,.5);element.RenderTransform=scale;
        var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
        scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(1,sx,TimeSpan.FromMilliseconds(76)){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
        scale.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(1,sy,TimeSpan.FromMilliseconds(76)){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
    }
    static void Spring(ScaleTransform scale,DependencyProperty prop){
        double now=(double)scale.GetValue(prop),low=(double)scale.GetAnimationBaseValue(prop);
        scale.BeginAnimation(prop,null);scale.SetValue(prop,1.0);
        var anim=new DoubleAnimationUsingKeyFrames{FillBehavior=FillBehavior.Stop};
        anim.KeyFrames.Add(new LinearDoubleKeyFrame(now,KeyTime.FromTimeSpan(TimeSpan.Zero)));
        anim.KeyFrames.Add(new SplineDoubleKeyFrame(low,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(24)),new KeySpline(.2,.7,.4,1)));
        anim.KeyFrames.Add(new SplineDoubleKeyFrame(1+(1-low)*.18,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(139)),new KeySpline(.16,.66,.32,1)));
        anim.KeyFrames.Add(new SplineDoubleKeyFrame(1,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(224)),new KeySpline(.4,0,.54,1)));
        scale.BeginAnimation(prop,anim);
    }
    void ReleaseFeedback(){
        var face=pressedFace;pressedFace=null;
        if(face==null)return;
        var scale=face.RenderTransform as ScaleTransform;
        if(scale==null)return;
        Spring(scale,ScaleTransform.ScaleXProperty);Spring(scale,ScaleTransform.ScaleYProperty);
    }
    sealed class ScoutMotes:FrameworkElement{
        struct Mote{
            public Point p;
            public Vector drift;
            public double birth,duration,radius,phase;
            public int color;
            public bool burst;
        }
        readonly Random rng=new Random(175);
        readonly List<Mote> motes=new List<Mote>(160);
        readonly Stopwatch timer=Stopwatch.StartNew();
        readonly ImageSource[] sprites=new ImageSource[8];
        public bool blue;
        public double sample=-1;
        double Now{get{return sample>=0?sample:timer.Elapsed.TotalSeconds;}}
        Point last;
        double lastAt=-1,untilNext;
        bool listening;
        public ScoutMotes(){
            string[] colors={"#F6FF23","#FFD857","#70EAFF","#FFB7DB"};
            for(int i=0;i<colors.Length;i++){
                var c=C(colors[i]);
                var glow=new RadialGradientBrush(Color.FromArgb(180,c.R,c.G,c.B),Color.FromArgb(0,c.R,c.G,c.B));
                var core=new SolidColorBrush(c);
                for(int j=0;j<2;j++){
                    var visual=new DrawingVisual();
                    var at=new Point(24,24);
                    double size=24/(j==1?4.6:3.6);
                    using(var dc=visual.RenderOpen()){
                        dc.DrawEllipse(glow,null,at,24,24);dc.DrawEllipse(core,null,at,size,size);
                        if(j==1)dc.DrawEllipse(Brushes.White,null,at,size*.48,size*.48);
                    }
                    var sprite=new RenderTargetBitmap(48,48,96,96,PixelFormats.Pbgra32);
                    sprite.Render(visual);sprite.Freeze();sprites[2*i+j]=sprite;
                }
            }
        }
        void Wake(){
            if(listening)return;
            if(sample<0){CompositionTarget.Rendering+=Tick;listening=true;}
            InvalidateVisual();
        }
        void Tick(object sender,EventArgs e){
            if(!IsVisible){Clear();return;}
            Trim(Now);
            if(motes.Count==0)Clear();else InvalidateVisual();
        }
        void Trim(double now){
            for(int i=motes.Count-1;i>=0;i--)if(now-motes[i].birth>motes[i].duration)motes.RemoveAt(i);
        }
        public void BreakTrail(){lastAt=-1;untilNext=0;}
        public void Clear(){
            if(listening){CompositionTarget.Rendering-=Tick;listening=false;}
            motes.Clear();BreakTrail();InvalidateVisual();
        }
        double Unit(){return rng.NextDouble();}
        void Emit(Point p,Vector v,double birth,bool burst){
            if(motes.Count>=156)motes.RemoveAt(0);
            double r=Unit();
            motes.Add(new Mote{p=p,drift=v,birth=birth,burst=burst,
                duration=(burst?.32:.43)+Unit()*.32,radius=(burst?.72:.49)+r*r*(burst?1.22:1.08),
                phase=Unit()*6.283,color=(blue?2:0)+(Unit()<(blue?.27:.15)?1:0)});
        }
        public void MoveTo(Point p){
            double t=Now;
            Vector path=p-last;double len=path.Length;
            if(lastAt>=0&&t-lastAt<.15&&len<420&&len>.01){
                var tangent=path/len;
                // Spacing follows distance, not the polling rate of the mouse.
                for(;untilNext<=len;untilNext+=4+Unit()*12){
                    double u=untilNext/len,spread=(Unit()-.5)*2;
                    var normal=new Vector(-tangent.Y,tangent.X)*spread;
                    var drift=normal*(6+Unit()*17)+new Vector(0,-3-Unit()*19);
                    Emit(last+path*u+normal*(2+Unit()*6),drift,lastAt+(t-lastAt)*u,false);
                }
                untilNext-=len;
                if(motes.Count>0)Wake();
            }else if(len>.01)untilNext=1;
            last=p;lastAt=t;
        }
        public void Spill(Rect bounds,Point hit){
            double now=Now;
            int count=(int)Math.Min(38,10+bounds.Width*.085);
            for(int j=0;j<count;j++){
                bool side=j%6==0;
                double sign=j%2==0?-1:1;
                if(side)sign=j%12==0?-1:1;
                double along=j%3==0?Math.Min(1,Math.Max(0,(hit.X-bounds.X)/bounds.Width+Unit()*.28-.14)):Unit();
                var start=side?new Point(sign<0?bounds.Left:bounds.Right,bounds.Top+Unit()*bounds.Height):
                    new Point(bounds.Left+along*bounds.Width,sign<0?bounds.Top:bounds.Bottom);
                double speed=7+Unit()*24,scatter=Unit()*24-12;
                var dir=side?new Vector(speed*sign,scatter-5):new Vector(scatter,speed*sign-4);
                Emit(start,dir,now+Unit()*.065,true);
            }
            Wake();
        }
        protected override void OnRender(DrawingContext dc){
            double now=Now;
            if(sample>=0)Trim(now);
            foreach(var m in motes){
                double u=(now-m.birth)/m.duration;
                if(u<0||u>=1)continue;
                double brightness=Math.Min(1,u*(m.burst?17:6))*(1-u*u)*(.83+.17*Math.Sin(m.phase+u*11));
                double travel=m.burst?1-Math.Pow(1-u,3):u;
                Point pt=m.p+m.drift*travel+new Vector(Math.Sin(u*5+m.phase)*u*5,-u*u*7);
                double r=m.radius*(1-u*.5),aura=r*(m.burst?4.6:3.6);
                dc.PushOpacity(brightness);
                dc.DrawImage(sprites[m.color*2+(m.burst||r>1.1?1:0)],new Rect(pt.X-aura,pt.Y-aura,2*aura,2*aura));
                dc.Pop();
            }
        }
    }
}
