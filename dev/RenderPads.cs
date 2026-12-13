// Offline artwork for the editor. No photos or game assets are read.
// Distances and normals are evaluated on a supersampled shell. Recesses,
// rings and inlays are separate layers in front of the molded body.
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
class RenderPads {
    const int S=2,W=520*S,H=410*S;
    static DrawingContext g;
    static bool ice,ps,white,ds,pro,old;
    static int style;
    static PadLayout layout;
    static string edge,metal,jade;
    static Color C(string c){return (Color)ColorConverter.ConvertFromString("#"+c);}
    static Brush B(string c){return new SolidColorBrush(C(c));}
    static GradientStopCollection Stops(string spec){
        var a=new GradientStopCollection();var parts=spec.Split(' ');
        for(int i=0;i<parts.Length;i++)a.Add(new GradientStop(C(parts[i]),i/(parts.Length-1.0)));
        return a;
    }
    static Brush L(string spec,double angle=90){return new LinearGradientBrush(Stops(spec),angle);}
    static Brush R(string spec,double x=.5,double y=.5){
        return new RadialGradientBrush(Stops(spec)){GradientOrigin=new Point(x,y)};
    }
    static Pen P(string c,double n){return c==null?null:new Pen(B(c),n){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round};}
    static void Shape(string path,Brush fill,string stroke=null,double n=1){g.DrawGeometry(fill,P(stroke,n),Geometry.Parse(path));}
    static void Line(string path,string stroke,double n=1){Shape(path,null,stroke,n);}
    static void Dot(double x,double y,double r,Brush fill,string stroke=null,double n=1){
        g.DrawEllipse(fill,P(stroke,n),new Point(x,y),r,r);
    }
    static void RectAt(double x,double y,double w,double h,double r,Brush fill,string stroke=null,double n=1){
        g.DrawRoundedRectangle(fill,P(stroke,n),new Rect(x-w*.5,y-h*.5,w,h),r,r);
    }
    static void Pool(double x,double y,double w,double h,string c){
        g.DrawEllipse(R(c+" 00"+c.Substring(c.Length-6)),null,new Point(x,y),w,h);
    }
    static void Pair(Action draw){
        draw();g.PushTransform(new ScaleTransform(-1,1,260,0));draw();g.Pop();
    }
    static RenderTargetBitmap Render(Action op){
        DrawingContext prev=g;
        var v=new DrawingVisual();
        using(g=v.RenderOpen()){g.PushTransform(new ScaleTransform(S,S));op();g.Pop();}
        g=prev;
        var bmp=new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);bmp.Render(v);return bmp;
    }
    static double Sq(double x){return x*x;}
    static double Bell(double x){return Math.Exp(-x*x);}
    static double Wave(double x){return Math.Max(0,Math.Min(1,x));}
    static byte Channel(double c,double a){return (byte)(Math.Max(0,Math.Min(255,c))*a+.49);}
    static float[] Blur(float[] p,int rad){
        var temp=new float[p.Length];var q=new float[p.Length];
        for(int row=0;row<H;row++){
            int first=row*W;double sum=0;
            for(int j=-rad;j<W;j++){
                if(j+rad<W)sum+=p[first+j+rad];if(j>rad)sum-=p[first+j-rad-1];
                if(j>=0)temp[first+j]=(float)(sum/(2*rad+1));
            }
        }
        for(int x=0;x<W;x++){
            double sum=0;
            for(int j=-rad;j<H;j++){
                if(j+rad<H)sum+=temp[(j+rad)*W+x];if(j>rad)sum-=temp[(j-rad-1)*W+x];
                if(j>=0)q[j*W+x]=(float)(sum/(2*rad+1));
            }
        }
        return q;
    }
    static BitmapSource Mold(Geometry outline){
        var buf=new byte[4*W*H];
        Render(()=>g.DrawGeometry(Brushes.White,null,outline)).CopyPixels(buf,W*4,0);
        var field=new float[W*H];
        for(int i=0;i<field.Length;i++)field[i]=buf[4*i+3]>100?999:0;
        // Two chamfer passes followed by a Gaussian approximation.
        for(int pass=0;pass<2;pass++){
            int d=pass==0?1:-1;
            for(int j=W+1;j<field.Length-W-1;j++){
                int i=d==1?j:field.Length-j-1;
                if(field[i]==0)continue;
                int k=i-d*W;
                field[i]=Math.Min(field[i],Math.Min(1+Math.Min(field[i-d],field[k]),1.41421f+Math.Min(field[k-1],field[k+1])));
            }
        }
        for(int i=0;i<field.Length;i++)field[i]=(float)(1-Math.Exp(-field[i]/(26.0*S)));
        var baseShape=Blur(Blur(Blur(field,9*S),9*S),9*S);
        var fine=Blur(Blur(field,S*2),S*2);
        Parallel.For(1,H-1,row=>{
            var random=new Random(row*101+12);
            for(int col=1;col<W-1;col++){
                int i=row*W+col;
                if(buf[4*i+3]==0)continue;
                double a=buf[4*i+3]/255.0,x=col/(double)S,y=row/(double)S;
                double z=baseShape[i],u=Math.Min(x,520-x);
                double dx=(baseShape[i-1]-baseShape[i+1])*S*25+(fine[i-1]-fine[i+1])*S*6;
                double dy=(baseShape[i-W]-baseShape[i+W])*S*25+(fine[i-W]-fine[i+W])*S*6;
                dx+=(x-260)/1800;dy+=(y-200)/900;
                double nz=1/Math.Sqrt(dx*dx+dy*dy+1),nx=dx*nz,ny=dy*nz;
                double sky=Wave(-nx*.35-ny*.63+.7*nz);
                double rim=(1-z)*(1-z);
                double baseL=white?(.57+.58*sky):(.33+.92*sky);
                double spec=Bell((nx+.27)*4)*Bell((ny+.42)*5)*61+
                    Bell((nx+.08)*3)*Bell((ny+.65)*16)*65+
                    Bell((nx-.60)*8)*Bell((ny+.13)*2.6)*49;
                double glass=Bell((nx+.52)*13)*Bell((ny-.18)*1.9)*40+Bell((nx-.41)*12)*Bell((ny-.18)*1.5)*16;
                double grip=Wave((y-174)/160);
                double v=(white?207:56)*baseL*(1-rim*.65)+spec+glass+rim*24;
                v+=4*Bell((y+x*.52-211)/40)+Math.Floor((random.NextDouble()-.5)*6);
                double tint=(ice?1:-1)*(white?1:.85),bloom=grip*Bell((u-62)/50)*.7+rim+.16;
                double red=v-tint*(white?14:8)-bloom*(ice?16:1);
                double green=v+(ice?3:0)+bloom*(ice?16:7);
                double blue=v+(ice?24:-9)+bloom*(ice?40:6);
                if(!white){blue+=8;red-=4;}
                buf[i*4]=Channel(blue,a);buf[i*4+1]=Channel(green,a);buf[i*4+2]=Channel(red,a);
            }
        });
        return BitmapSource.Create(W,H,96,96,PixelFormats.Pbgra32,null,buf,W*4);
    }
    static void Grips(){
        // Engraved stepped wings echo the corners and the split diamond of the UI.
        Pair(()=>{
            g.PushTransform(new TranslateTransform(ds?-11:0,0));
            g.PushTransform(new ScaleTransform(ps?.71:.95,ps?.84:.98,73,294));
            g.PushTransform(new RotateTransform(18,73,294));
            string dark=white?"88584735":"AC060C16";
            string gleam=white?(ice?"BB466888":"BB84653B"):"D5"+edge;
            string wing="M73 354 L59 334 59 315 40 296 40 264 54 278 54 289 47 282 47 294 66 313 66 330 73 340 80 330 80 313 99 294 99 282 92 289 92 278 106 264 106 296 87 315 87 334 Z M73 319 L53 298 53 294 73 310 93 294 93 298Z M59 286 L73 269 87 286 73 303 Z M65 286 L73 295 81 286 73 277 Z";
            g.PushTransform(new TranslateTransform(0,1.45));Line(wing,dark,1.25);g.Pop();
            Shape(wing,B(white?"2EFFFFFF":"26"+edge),gleam,1.25);
            Line("M73 265V237 M67 259 L67 248 M79 259 L79 248 M35 286 V309 L54 328 V341 L73 363 92 341 V328 L111 309 V286 M73 324V331 M55 269 L40 254 40 249 M91 269 L106 254 106 249",gleam,1.35);
            Shape("M68 286 L73 280 78 286 73 292Z M69 244 L73 236 77 244 73 250Z",B(gleam));
            Dot(73,286,2,B(jade));
            Pool(73,286,13,17,"82"+jade);
            g.Pop();g.Pop();g.Pop();
        });
    }
    static void Body(Geometry outline,BitmapSource surface){
        g.DrawImage(surface,new Rect(0,0,520,410));
        g.PushClip(outline);
        if(ds){
            Shape("M161 54 C166 119 186 146 160 177 C123 225 99 313 58 411 H462 C421 313 397 225 360 177 C334 146 354 119 359 54Z",L("393A42 10151D 1D2530 10161C 2D3032"),"99212428",4);
            Pair(()=>Line("M170 116 Q180 155 160 177 C123 225 99 313 58 411",edge,2.2));
            Pair(()=>Line("M161 184 C126 230 102 316 61 414",jade,1));
        }
        if(pro){
            Shape("M53 68 Q55 223 139 280 Q260 290 381 280 Q465 223 467 68Z",L("745C6674 27767D85 45213648"),"66111624",2);
            Pair(()=>{for(int y=205;y<395;y+=6)for(int x=9;x<134;x+=6){
                if(x<68+(y-205)*.53)Dot(x+y%4,y,1.1,B("50060E14"));
            }});
        }
        if(style==3)Pair(()=>{Dot(layout.crossX,layout.crossY,58,L("72657181 6C060608"),"80121319",2);Line("M4 302 Q50 371 135 334","B307090C",2);});
        if(old)Shape("M42 392 Q115 355 156 299 C191 251 329 251 364 299 Q405 355 478 392Z",B("93101820"),"DF06060E",2);
        Grips();
        Pool(230,100,250,97,"20FFFFFF");
        g.Pop();
        g.DrawGeometry(null,P("97202932",2),outline);
        g.DrawGeometry(null,new Pen(L("D4FFFFFF 44FFFFFF 04FFFFFF 99"+edge),1.3),outline);
    }
    static void Shoulder(){
        Pair(()=>{
            // Isolate the rear controls so the front stays in proportion.
            Line("M42 24H34 M185 24H219 L226 17H243 M226 24H244 M219 24 L226 31H243",metal,1.5);
            Shape("M26 24L30 20 34 24 30 28Z",B(edge));
            foreach(int x in new[]{PadLayout.Outer,PadLayout.Inner}){
                RectAt(x,25,60,34,10,L("111820 070D13 272B2B"),metal,1);
                RectAt(x,23,57,30,9,L("59656C 343C46 1B2028 191E24"),edge,1.1);
                RectAt(x,14,40,1,.5,B("75FFFFFF"));
            }
            if(!old)Shape("M79 93 Q79 71 92 68 Q125 60 141 64 L144 89Z",L("787E88 272931 0E1016"),"080C12",1);
        });
        Shape("M246 24L260 14 274 24 260 34Z M252 24 L260 30 268 24 260 18Z",B(edge));
        Dot(260,24,2,B(jade));Pool(260,24,12,12,"88"+jade);
    }
    static void Disc(int x,int y){
        Pool(x+2,y+5,65,62,"E1040509");
        Dot(x,y,45,L("130F16 030508 747779"),"7010171B",2);
        Dot(x,y,42,L("20242E 0A0C11 06080D 13181E"),edge,1.25);
        Dot(x,y,38,R("70757C 2C3036 080A0D",.5,.1));
        for(int n=0;n<12;n++){
            g.PushTransform(new RotateTransform(n*30,x,y));
            RectAt(x,y-40,1,3,.4,B(edge));g.Pop();
        }
        Dot(x,y-4,33,L("A2A9B3 14151A 30383F 101012"),"020305",1.8);
        Dot(x,y-5,30,R("414652 343942 282930 181B23",.35,.04),"A1293038");
        for(int n=0;n<56;n++){
            g.PushTransform(new RotateTransform(n*360.0/56,x,y-5));
            RectAt(x,y-32,1.6,3,1,B("8006090B"));g.Pop();
        }
        Dot(x,y-5,24,L("10141D 2F3540 424857"),"4DAABBC6");
        Dot(x,y-5,22,R("41444A 282B31 17191E",.55,.72));
        LineRing(x,y-5,20);
    }
    static void LineRing(double x,double y,double r){
        g.DrawEllipse(null,new Pen(L("33FFFFFF 15FFFFFF 7AFFFFFF"),.8),new Point(x,y),r,r);
    }
    static void Cap(int x,int y,int k){
        int r=layout.radius;
        Pool(x+1,y+4,r+11,r+11,"D5080711");
        Dot(x,y+1,r+2,L("080D12 202329 868785"));
        string spec=old?new[]{"FFFED6 F5B62F 8D4006 F3A628","FFE4C6 FF5736 A7170D F24627","CFF1FF 438EF6 132B9F 2C9BED","EEFFCE AAD738 40620A 9ED728"}[k]:"8893A0 3F4756 1C212C 101319 222931";
        Dot(x,y-1,r,L(spec,67),"0C1119",1.2);
        Dot(x,y-1,r-1,R("08FFFFFF 00FFFFFF 100C1C27 39C8D9EE",.22,.16));
        g.DrawEllipse(L("94FFFFFF 02FFFFFF"),null,new Point(x-1,y-10),r*.73,r*.37);
        LineRing(x,y-1,r-1.5);
    }
    static void Cross(int x,int y){
        g.PushTransform(new TranslateTransform(x,y));
        g.PushTransform(new ScaleTransform(layout.crossPitch/30.0,layout.crossPitch/30.0));
        if(!ps&&!pro){
            Dot(0,1,51,L("0B0D13 0B0F13 767885"));
            Dot(0,0,48,L("171B20 080B0F 414550"),"13161C",1);
            Dot(0,0,43,R("2A2B31 1B1F28 07080B"));
        }
        if(!ps)Shape("M-16 -45H16V-16H45V16H16V45H-16V16H-45V-16H-16Z",L("494E56 242932 111318"),"0E0E13",2.7);
        for(int i=0;i<4;i++){
            g.PushTransform(new RotateTransform(i*90));
            string d=ps?"M-16 -39Q-16 -46 -10 -46H10Q16 -46 16 -39V-24L0 -9 -16 -24Z":"M-14 -43 H14 V-15L0 -2 -14 -15Z";
            Shape(d,L("8A939F 454B54 2D323C 171B23"),"0C1018",2.1);
            Line("M-10 -41H10","70FFFFFF",1.3);
            g.Pop();
        }
        Dot(0,0,3,B(edge));
        g.Pop();g.Pop();
    }
    static void Crest(double x,double y,double scale){
        g.PushTransform(new TranslateTransform(x,y));g.PushTransform(new ScaleTransform(scale,scale));
        var d="M0 -19L6 -13 1 -7 0 -11 -4 -13Z M-5 -8 Q-11 -1 -3 5 Q3 10 0 16 Q1 10 -6 7 Q-15 0 -5 -8Z M5 -8 Q11 -1 3 5 Q-3 10 0 16 Q-1 10 6 7 Q15 0 5 -8Z M0 -6L3 0 0 5 -3 0 Z M-15 -5L-11 -2 -10 3 -14 1Z M15 -5L11 -2 10 3 14 1Z M0 14L3 17 0 20 -3 17Z";
        Shape(d,L(edge+" FFFDE3 "+jade));g.Pop();g.Pop();
    }
    static void Center(){
        if(ps){
            string pad=ds?"M164 75 Q260 59 356 75 L342 151 Q339 169 320 169 H200 Q181 169 178 151Z":"M182 77 H338V158Q338 171 324 171H196Q182 171 182 158Z";
            Shape(pad,B("0A0A0C"),"0D1016",9);Shape(pad,L(ice?"95ADC8 4B6F91 304F70 2A425E":"AC9873 6C6555 41483D 28312D",74),edge,2);
            g.PushClip(Geometry.Parse(pad));
            Pool(224,90,145,82,"41FFFFFF");
            for(int y=80;y<180;y+=5)for(int x=175;x<344;x+=6)Dot(x+y%2*3,y,.78,B("4FFFFFFF"));
            Pair(()=>{
                Line("M252 91H227L218 99H200L189 108 M253 96H232L225 103H211 M229 96L211 96 205 91H185 M208 150H227L234 157H249 M208 155H222L230 163H246","AD"+edge,1.4);
                Shape("M239 94L245 89 251 94 245 99Z",B(edge));
            });
            Crest(260,94,.58);
            Line("M158 78 Q246 69 354 78",jade,2.5);g.Pop();
            for(int i=0;i<3;i++)for(int j=0;j<6-i;j++)Dot(240+8*j+i*4,184+i*7,2.4,B("090C13"),"46627484",.8);
            Dot(260,222,17,L("75767F 1C1F23 090B11"),"111419",1.4);
            Crest(260,222,.69);
            RectAt(260,249,26,6,3,B("0E1014"),edge,.7);
                        Pair(()=>{
                int x=layout.shareX,y=layout.shareY;
                g.PushTransform(new RotateTransform(ds?-12:0,x,y));
                RectAt(x,y,14,25,7,L("646A73 1B1D22 141820"),"151B23",1);
                RectAt(x,y-1,11,21,5,L("84909D 363D48 1E2429"),edge,.7);g.Pop();
            });
            Line(ds?"M360 90H377 M360 93H377":"M345 84H359 M345 87H359",ds?"94475458":"AACADAE2",1.6);
        }else{
            int yy=layout.shareY;
            if(!old){
                Line("M233 108H214L203 101 166 101 M287 108H306L317 101 354 101","B5"+metal,1.8);
                if(pro){
                    RectAt(225,169,22,22,4,B("1B1D22"),edge,.8);Dot(225,169,6,B("474D58"));
                    Dot(295,169,12,L("5F656D 20242A 121820"));
                    Shape("M287 169 L295 162 303 169H301V175H289V169Z",B(edge));
                }else RectAt(260,172,28,14,6,L("444951 181A22"),"384048");
                Pair(()=>Line("M225 213L243 195H250L238 210 257 230 M230 224L247 241H257 M228 203L240 191H254",metal,1.8));
                Crest(260,207,.8);
            }else RectAt(260,141,165,26,13,B("0B0D11"));
            RectAt(layout.shareX,yy,old?47:51,24,11,L("606676 262E36 111215"),"17191E");
            RectAt(520-layout.shareX,yy,old?46:29,24,11,L("606676 262E36 111215"),"17191E");
            if(!old)Line(pro?"M312 123H326 M319 116V130":"M302 142H316 M302 146H316 M302 150H316","F1EBDD",1.6);
            int y=old?141:105;
            Dot(260,y,old?27:21,L("BCC5CC 404555 161D25"),"1A1D22",1.9);
            Dot(260,y,old?23:18,L("414655 151A23 0C0D11"),jade,1.7);
            Crest(260,y,old?1:.8);
        }
    }
    static void Bake(){
        layout=new PadLayout(style);ds=style==0;pro=style==2;ps=ds||style==3;old=style==4;white=ds||style==1;
        edge=ice?"A3DDFD":"F8DB8F";metal=ice?"617D9B":"967440";jade=ice?"8FFBFF":"DEFA6D";
        string shape=ds?
          "M260 65 Q360 65 436 86 C470 145 520 314 475 363 Q463 376 432 378 L416 378 Q379 267 347 267 H173 Q141 267 104 378 L88 378 Q57 376 45 363 C0 314 50 145 84 86 Q160 65 260 65Z":
          ps?"M260 75 H413 Q438 75 459 131 C478 177 518 332 467 366 C426 395 391 374 361 279 Q358 268 347 273 Q313 280 301 259 H219 Q207 280 173 273 Q162 268 159 279 C129 374 94 395 53 366 C2 332 42 177 61 131 Q82 75 107 75Z":
          pro?"M260 65 C343 65 422 64 455 106 C479 145 511 303 498 348 C487 398 447 408 414 369 L376 303 Q369 291 351 291 H169 Q151 291 144 303 L106 369 C73 408 33 398 22 348 C9 303 41 145 65 106 C98 64 177 65 260 65Z":
          old?"M260 92 C201 92 194 90 169 74 C140 55 90 58 72 103 C40 184 6 319 35 368 Q55 407 104 368 C151 333 165 288 216 286 Q260 283 304 286 C355 288 369 333 416 368 Q465 407 485 368 C514 319 480 184 448 103 C430 58 380 55 351 74 C326 90 319 92 260 92Z":
          "M260 66 C349 66 414 61 444 106 C471 149 522 302 485 360 Q468 387 442 389 C420 390 385 281 343 281 H177 C135 281 100 390 78 389 Q52 387 35 360 C-2 302 49 149 76 106 C106 61 171 66 260 66Z";
        var outline=Geometry.Parse(shape);var surface=Mold(outline);
        var pic=Render(()=>{
            Pool(260,367,250,40,"A0000000");Pair(()=>Pool(84,380,75,21,"A9000000"));
            Shoulder();Body(outline,surface);Center();
            Disc(layout.leftX,layout.leftY);
            Disc(layout.rightX,layout.rightY);
            Cross(layout.crossX,layout.crossY);
            int delta=layout.buttonPitch;
            for(int k=0;k<4;k++)Cap(layout.buttonsX+(k==1?delta:k==2?-delta:0),layout.buttonsY+(k==0?-delta:k==3?delta:0),k);
        });
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(pic));
        using(var file=File.Create("src/Pad"+(style+(ice?5:0))+".png"))encoder.Save(file);
    }
    [STAThread] static void Main(){
        for(int n=0;n<10;n++){style=n%5;ice=n>=5;Bake();}
    }
}
