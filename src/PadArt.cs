using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Collections.Generic;
using WildsUI;

public sealed partial class Manager {
    // The reference plates are 42 px tall. Keep their proportions, with native WPF
    // paths for the border, face and legend, including at fractional monitor DPI.
    static readonly Dictionary<int,DrawingImage> padArt=new Dictionary<int,DrawingImage>();
    static readonly Typeface keyface=new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);
    static Pen IconPen(Brush b,double w){
        return new Pen(b,w){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
    }
    static void LegendText(DrawingContext g,string label,Brush ink,double w,double h,double cx,double cy){
        var ft=new FormattedText(label,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,keyface,30,ink,1);
        var face=ft.BuildGeometry(new Point());
        Rect box=face.Bounds;
        double scale=Math.Min(w/box.Width,h/box.Height);
        var m=Matrix.Identity;
        m.Translate(-box.Left-box.Width/2,-box.Top-box.Height/2);m.Scale(scale,scale);m.Translate(cx,cy);
        face.Transform=new MatrixTransform(m);
        g.DrawGeometry(Brushes.Black,IconPen(Brushes.Black,2.15),face);
        g.DrawGeometry(ink,IconPen(ink,.46),face);
    }
    // Slots 0..3 east/south/north/west, 4..7 shoulders/triggers,
    // 8 secondary system key, 9 menu key, 10 directional pad.
    static DrawingImage PadSymbol(int s,int slot){
        int t=IconType(s),code=t*20+slot;
        DrawingImage icon;
        if(padArt.TryGetValue(code,out icon))return icon;
        var group=new DrawingGroup();
        using(var g=group.Open()){
            var black=ColorOf("#160F08");var ivory=ColorOf("#FFFCF4");
            var rim=Grad("#FCF7E9","#C7C0B3");
            var inside=Grad("#54482D","#241E11");
            inside.GradientStops.Add(new GradientStop(C("#211B10"),.25));
            inside.GradientStops.Add(new GradientStop(C("#493D21"),.95));
            g.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,42,42));
            Geometry shape;
            bool mirror=(slot==5||slot==7);
            if(mirror)g.PushTransform(new ScaleTransform(-1,1,21,21));
            if(slot==4||slot==5){
                shape=Geometry.Parse(t==1?"M3 10 Q18 5 38 8 L38 34 Q15 36 3 28 Z":
                    t==2?"M3 11 Q9 7 16 7 H38 V35 H17 Q9 35 3 31 Z":
                    "M3 10 Q21 6 39 9 V20 C39 41 3 41 3 20 Z");
            }else if(slot==6||slot==7){
                shape=Geometry.Parse(t==1?"M4 38 L6 20 L13 4 H37 V35 Z":
                    t==3?"M3 38 Q6 4 23 4 C34 4 38 11 38 24 V38 Z":
                    "M4 38 V22 C4 -2 38 -2 38 22 V38 Z");
            }else if(slot==8&&(t==3||t==4)){
                shape=Geometry.Parse("M3 10 Q21 6 39 10 L37 30 Q36 35 31 35 H11 Q6 35 5 30 Z");
            }else if(slot==9&&(t==3||t==4))shape=new RectangleGeometry(new Rect(9,4,24,34),12,12);
            else if(slot==10)shape=Geometry.Parse("M16 4 H26 Q29 4 29 8 V14 H35 Q39 14 39 18 V25 Q39 29 35 29 H29 V35 Q29 39 25 39 H17 Q13 39 13 35 V29 H7 Q3 29 3 25 V18 Q3 14 7 14 H13 V8 Q13 4 16 4 Z");
            else if((slot==8||slot==9)&&t!=1)shape=new RectangleGeometry(new Rect(3,8,36,27),14,14);
            else shape=new EllipseGeometry(new Point(21,21),17.5,17.5);
            g.DrawGeometry(black,IconPen(black,5),shape);
            g.DrawGeometry(inside,IconPen(rim,2.25),shape);
            if(mirror)g.Pop();
            if(slot<4&&HasTouch(s)){
                var ink=t==3?ivory:ColorOf(new[]{"#FF6886","#59B7FF","#45D2E9","#FF97BC"}[slot]);
                var sign=slot==0?(Geometry)new EllipseGeometry(new Point(21,21),11.3,11.3):
                    Geometry.Parse(slot==1?"M11 11 L31 31 M31 11 L11 31":slot==2?"M21 9 L33 30 H9 Z":"M11 11 H31 V31 H11 Z");
                g.DrawGeometry(null,IconPen(Brushes.Black,4.6),sign);
                g.DrawGeometry(null,IconPen(ink,2.7),sign);
            }else if(slot<4){
                Brush ink=t==5?ivory:ColorOf(new[]{"#FF766C","#98DB73","#FFE267","#65C6FF"}[slot]);
                LegendText(g,(t==5?"ABXY":"BAYX")[slot].ToString(),ink,21,22,21,21);
            }else if(slot<8){
                LegendText(g,(HasTouch(s)?new[]{"L1","R1","L2","R2"}:new[]{"LB","RB","LT","RT"})[slot-4],ivory,27,17,21,slot<6?20.5:22.5);
            }else if(slot==8){
                if(t==1)g.DrawGeometry(null,IconPen(ivory,2.2),Geometry.Parse("M13 25 H10 V11 H25 V14 M17 18 H31 V32 H17 Z"));
                else if(t==2)g.DrawGeometry(ivory,null,Geometry.Parse("M13 21 L28 12 V30 Z"));
                else if(t==5)g.DrawGeometry(null,IconPen(ivory,3.4),Geometry.Parse("M26 15 L16 21 L26 27"));
                else{
                    if(t==4)for(int y=14;y<=30;y+=4)for(int x=9;x<=33;x+=4)g.DrawEllipse(rim,null,new Point(x,y),.62,.62);
                    g.DrawGeometry(ivory,null,Geometry.Parse("M10 17 L21 20 L32 17 L21 28 Z"));
                }
            }else if(slot==9){
                if(t==2)g.DrawGeometry(ivory,null,Geometry.Parse("M29 21 L14 12 V30 Z"));
                else if(t==5)g.DrawGeometry(null,IconPen(ivory,3.4),Geometry.Parse("M16 15 L26 21 L16 27"));
                else if(t!=4)for(int y=15;y<=27;y+=6)g.DrawLine(IconPen(ivory,2.4),new Point(t==3?14:10,y),new Point(t==3?28:32,y));
            }else if(HasTouch(s)){
                g.DrawGeometry(null,IconPen(rim,1.6),Geometry.Parse("M13 14 L29 29 M29 14 L13 29"));
            }
        }
        group.Freeze();icon=new DrawingImage(group);icon.Freeze();padArt.Add(code,icon);return icon;
    }
}
