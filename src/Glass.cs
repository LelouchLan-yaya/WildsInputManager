using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

public sealed partial class Manager {
    readonly Grid prism=new Grid{ClipToBounds=true,IsHitTestVisible=false,FlowDirection=FlowDirection.LeftToRight};
    static LinearGradientBrush Spectrum(double angle,params string[] colors){
        var b=new LinearGradientBrush{StartPoint=new Point(.5-.5*Math.Cos(angle),.5-.5*Math.Sin(angle)),EndPoint=new Point(.5+.5*Math.Cos(angle),.5+.5*Math.Sin(angle))};
        for(int i=0;i<colors.Length;i++)b.GradientStops.Add(new GradientStop(C(colors[i]),(double)i/(colors.Length-1)));
        return b;
    }
    static void Pool(DrawingContext dc,Point center,double w,double h,string tone){
        var c=C(tone);
        var b=new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B));
        dc.DrawEllipse(b,null,center,w,h);
    }
    static void Fold(DrawingContext dc,string shape,Brush material,Brush edge){
        var path=Geometry.Parse(shape);
        // The face and polished edge move as one sheet.
        dc.DrawGeometry(material,null,path);
        foreach(double w in new double[]{17,5,1.4}){
            dc.PushOpacity(w>6?.055:w>2?.19:.85);
            dc.DrawGeometry(null,new Pen(edge,w){LineJoin=PenLineJoin.Round},path);dc.Pop();
        }
    }
    readonly DrawingImage[] sheets=new DrawingImage[6];
    DrawingImage GlassSheet(int plane){
        int index=plane+(blue?3:0);
        if(sheets[index]!=null)return sheets[index];
        var scene=new DrawingGroup();
        using(var dc=scene.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,1500,1050));
            var glint=Spectrum(.2,"#00FFFFFF",blue?"#C2BCFDFF":"#C2FFF4B1","#12FFFFFF",blue?"#A496EDFF":"#96E4FFB2","#00FFFFFF");
            var dawn=Spectrum(1.22,blue?"#B86EADFF":"#B8DAB96A","#0614293C",blue?"#83492F7E":"#69355647",blue?"#882886CB":"#896DA74D");
            var shade=Spectrum(.87,blue?"#0F0E1025":"#250D1F18",blue?"#B9213063":"#B421422F",blue?"#0CBBFDFF":"#0CF8E181");
            if(plane==0){
                Pool(dc,new Point(470,190),485,358,blue?"#EE3582B7":"#ED537862");
                Pool(dc,new Point(1150,330),525,500,blue?"#C9644F9F":"#D09F6A38");
                Pool(dc,new Point(850,994),790,420,blue?"#DD197198":"#E748745B");
                Pool(dc,new Point(180,816),300,380,blue?"#BF925889":"#C4987E39");
                Fold(dc,"M-50 170 C390 630 590 15 910 61 C1130 90 1250 405 1550 320 L1550 1150 L-50 1150Z",shade,glint);
                Fold(dc,"M-50 712 C380 606 513 921 893 800 S1260 135 1550 140 L1550 1100 L-50 1100Z",dawn,glint);
            }else if(plane==1){
                Pool(dc,new Point(610,77),264,220,blue?"#BD62E5FF":"#B9ECD38A");
                Pool(dc,new Point(1320,122),384,217,blue?"#BCFA92A5":"#B1D5B46B");
                Fold(dc,"M-120 406 C260 -66 370 420 753 95 C940 -65 1210 271 1540 8 L1540 -180 L-120 -180Z",dawn,glint);
                Fold(dc,"M-80 443 C235 -32 458 404 751 95 C891 -53 1152 227 1540 8 L1540 -180 L-80 -180Z",shade,glint);
                var fold=Spectrum(.13,blue?"#1ADCA5ED":"#24508864",blue?"#5775DEFF":"#599CE798","#12FFFFFF",blue?"#62F88BB3":"#64F7C45A");
                Fold(dc,"M-50 922 C350 1308 703 559 1082 768 S1432 678 1560 626 L1560 1180 L-50 1180Z",fold,glint);
                Fold(dc,"M-50 924 C310 1326 775 481 1082 768 S1456 724 1560 626 L1560 1180 L-50 1180Z",shade,glint);
            }else{
                Pool(dc,new Point(430,500),520,600,blue?"#8F174A94":"#865B6A31");
                Pool(dc,new Point(825,905),470,310,blue?"#915AA1E0":"#8BD6AC54");
                Pool(dc,new Point(1230,460),315,330,blue?"#A43289B2":"#8B488164");
                var lens=Spectrum(1.8,"#00FFFFFF",blue?"#2172E2FF":"#21FBFF98","#00FFFFFF");
                Fold(dc,"M-40 670 C270 844 483 648 703 340 S960 53 1190 150 S1450 115 1570 50 L1570 -95 L-40 -95Z",lens,glint);
            }
        }
        scene.ClipGeometry=new RectangleGeometry(new Rect(0,0,1500,1050));scene.Freeze();
        var img=new DrawingImage(scene);img.Freeze();return sheets[index]=img;
    }
    static void DriftLayer(TranslateTransform x,DependencyProperty axis,double amplitude,double seconds){
        var a=new DoubleAnimation(-amplitude,amplitude,TimeSpan.FromSeconds(seconds)){
            EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut},AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever};
        Timeline.SetDesiredFrameRate(a,30);x.BeginAnimation(axis,a);
    }
    void RefreshGlass(){
        foreach(Image layer in prism.Children){
            var xf=(TranslateTransform)layer.RenderTransform;
            xf.BeginAnimation(TranslateTransform.XProperty,null);xf.BeginAnimation(TranslateTransform.YProperty,null);
        }
        prism.Children.Clear();
        for(int i=0;i<3;i++){
            var shift=new TranslateTransform();
            var layer=new Image{Source=GlassSheet(i),Stretch=Stretch.Fill,Margin=new Thickness(-90,-58,-90,-58),
                CacheMode=new BitmapCache(1),RenderTransform=shift,Opacity=i==2?.7:1};
            prism.Children.Add(layer);
            if(animate&&!sandbox){
                DriftLayer(shift,TranslateTransform.XProperty,i==1?-64:44+i*13,10.7+i*2.9);
                DriftLayer(shift,TranslateTransform.YProperty,i==0?-25:27,8.4+i*1.7);
            }
        }
    }
    void GlassPalette(){
        Resources["Ground"]=blue?Spectrum(1.3,"#0C223F","#1B436B","#1F1D42"):Spectrum(1.3,"#112C27","#41391D","#122E2D");
        Resources["Glass"]=blue?Spectrum(1.46,"#D70D172E","#B1162B45","#B1122040","#9C193B50"):
            Spectrum(1.46,"#D4162018","#B9202616","#B91F2316","#A939321B");
        Resources["Polished"]=Spectrum(.88,"#A9FFFFFF","#11EAF8FF",blue?"#8176CCFF":"#89E3C986","#1AFFFFFF","#66FFFAE3");
        Resources["Btn"]=blue?Spectrum(1.57,"#C7344C68","#B1192944","#CC12223B"):Spectrum(1.57,"#BD48422A","#B5252817","#CD181C11");
        Resources["Slot"]=blue?Spectrum(1.57,"#D00B1525","#8D12233D","#94314960"):Spectrum(1.57,"#C70F150F","#9B181911","#9B37331F");
        Resources["Line"]=ColorOf(blue?"#A887ACCA":"#9FAD9564");
        RefreshGlass();
    }
}
