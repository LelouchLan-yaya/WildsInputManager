using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

public sealed partial class Manager {
    // Only the centre of the in-game tile is texture. Its original baked-in frame
    // must never be scaled to fit a long binding. Each layer is a complete plate.
    sealed class KeyCap:Decorator {
        static readonly Brush grain=Grain();
        static Brush Grain(){
            var texture=new ImageBrush(Artwork("ItemSlot.png")){
                ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,Viewbox=new Rect(.16,.16,.68,.68),
                ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,29,29),
                Stretch=Stretch.Fill,TileMode=TileMode.FlipXY
            };
            texture.Freeze();return texture;
        }
        static readonly Brush relief=Relief();
        static Brush Relief(){
            var brush=Grad("#D8060504","#65151008");
            brush.GradientStops.Add(new GradientStop(C("#2F120F09"),.22));
            brush.GradientStops.Add(new GradientStop(C("#0F130E09"),.76));
            brush.Freeze();return brush;
        }
        static readonly Brush edge=Edge();
        static Brush Edge(){
            var b=Grad("#4EFFFFFF","#48FAEBC8");
            b.GradientStops.Add(new GradientStop(C("#32050000"),.15));
            b.GradientStops.Add(new GradientStop(C("#65110C07"),.82));
            b.Freeze();return b;
        }
        static readonly Brush well=ColorOf("#100E09");
        public KeyCap(FrameworkElement child,double width){
            Height=31;Width=width;ClipToBounds=true;UseLayoutRounding=true;SnapsToDevicePixels=true;
            Child=child;child.VerticalAlignment=VerticalAlignment.Center;
            System.Windows.Media.RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
        }
        protected override Size MeasureOverride(Size available){
            Child.Measure(new Size(Math.Max(0,Width-8),Height-2));
            return new Size(Width,Height);
        }
        protected override Size ArrangeOverride(Size final){
            Child.Arrange(new Rect(4,1,Math.Max(0,final.Width-8),Math.Max(0,final.Height-2)));
            return final;
        }
        protected override void OnRender(DrawingContext g){
            if(ActualWidth<10||ActualHeight<10)return;
            double dpi=VisualTreeHelper.GetDpi(this).DpiScaleX;
            double line=Math.Max(1,Math.Round(dpi*1.35))/dpi;
            double inset=line+Math.Max(1,Math.Round(dpi))/dpi;
            var outer=new Rect(0,0,ActualWidth,ActualHeight);
            double r=Math.Round(4*dpi)/dpi;
            g.DrawRoundedRectangle((Brush)FindResource("Rim"),null,outer,r,r);
            g.DrawRoundedRectangle(edge,null,outer,r,r);
            var inner=Rect.Inflate(outer,-line,-line);
            g.DrawRoundedRectangle(well,null,inner,r-line,r-line);
            var face=Rect.Inflate(outer,-inset,-inset);
            g.DrawRoundedRectangle(grain,null,face,r-inset,r-inset);
            g.DrawRoundedRectangle(relief,null,face,r-inset,r-inset);
        }
    }
}
