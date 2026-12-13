using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;

class UiBench{
    [STAThread] public static int Main(string[] args){
        try{
            System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
            var dir=Path.GetFullPath(args[0]);
            if(Directory.Exists(dir))throw new IOException("Use a new output directory");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir,"language.txt"),"zh-hans");
            AppContext.SetSwitch("Switch.System.Windows.DoNotScaleForDpiChanges",false);
            var watch=Stopwatch.StartNew();
            var m=new Manager(dir);
            m.Benchmark(dir,watch);
            return 0;
        }catch(Exception ex){Console.WriteLine(ex.ToString());return 1;}
    }
}
public sealed partial class Manager {
    void BenchLayout(){
        screen.Measure(new Size(1160,820));screen.Arrange(new Rect(0,0,1160,820));screen.UpdateLayout();
    }
    void Timed(string label,int n,Action<int> act){
        var samples=new List<double>();int before=GC.CollectionCount(0);
        double first=0;
        for(int i=0;i<n;i++){
            var watch=Stopwatch.StartNew();
            act(i);BenchLayout();
            samples.Add(watch.Elapsed.TotalMilliseconds);
            if(i==0)first=samples[0];
        }
        samples.Sort();
        double median=(samples[(n-1)/2]+samples[n/2])*.5;
        Console.WriteLine("{0,-16} first {1,8:F2} median {2,8:F2} peak {3,8:F2} gen0 {4,4}",label,first,median,samples.Max(),GC.CollectionCount(0)-before);
    }
    public void Benchmark(string dir,Stopwatch watch){
        if(!sandbox)throw new Exception("test only");
        double ctor=watch.Elapsed.TotalMilliseconds;
        VisualTreeHelper.SetRootDpi(screen,new DpiScale(1,1));BenchLayout();FitRows();BenchLayout();
        Console.WriteLine("constructor {0:F1} first layout {1:F1} dpi 1.0",ctor,watch.Elapsed.TotalMilliseconds);
        Timed("tabs",12,i=>SelectPage(new[]{"combat","pet","axes","frequent"}[i%4]));
        Timed("edit",11,i=>entries[0].SelectedIndex=i%2==0?6:4);
        Timed("all",5,i=>{SelectPage("frequent");BenchLayout();SelectPage("all");});
        Timed("edit-all",11,i=>entries[0].SelectedIndex=i%2==0?4:6);
        SelectPage("frequent");BenchLayout();
        Timed("profile",12,i=>{weapon=i%3-1;UpdateView("tip",false);});
        weapon=-1;UpdateView("tip",false);BenchLayout();
        Timed("guide-open",5,i=>{if(guideOpen){HidePanel();BenchLayout();}Guide();});
        Timed("guide-next",19,i=>tourIndex.SelectedIndex=i+1);
        HidePanel();BenchLayout();
        Timed("pad-art",1,i=>Housing(data.style,blue));
        Timed("home-switch",5,i=>{SwitchHome(true,false);BenchLayout();SwitchHome(false,false);});
        SwitchHome(true,false);BenchLayout();ObservePad(0);
        Timed("home-light",100,i=>ObservePad(i%2==0?17:0));
        Timed("home-key",50,i=>ChooseMask(1<<(i%6)));
        SwitchHome(false,false);BenchLayout();
        Timed("pad-open",5,i=>{Studio(false);BenchLayout();HidePanel();});
        Studio(false);BenchLayout();
        DeliverPad(0);BenchLayout();
        Timed("pad-idle",120,i=>DeliverPad(0));
        Timed("pad-change",100,i=>DeliverPad(i%2==0?17:0));
        HidePanel();BenchLayout();
        Timed("weapons",5,i=>{WeaponPanel();BenchLayout();HidePanel();});
        Timed("turns",5,i=>{DirectionPage();BenchLayout();HidePanel();});
        Timed("turns-all",3,i=>{DirectionPage();BenchLayout();ControlsOf<Button>(overlay).Single(b=>b.Name=="AdvancedFilter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));BenchLayout();HidePanel();});
        Timed("language",6,i=>languages.SelectedIndex=i%2==0?3:1);
        Timed("game",6,i=>ChangeEdition(1-edition));
        Timed("resize",10,i=>{int w=i%2==0?990:1150;screen.Measure(new Size(w,751));screen.Arrange(new Rect(0,0,w,751));screen.UpdateLayout();});
        var check=Stopwatch.StartNew();int total=0;
        var issuesFound=new List<string>();
        for(int i=0;i<300;i++){issuesFound.Clear();DetectProblems(-1,issuesFound,false);total+=issuesFound.Count;}
        Console.WriteLine("conflicts x300 {0:F2} ms, count={1}",check.Elapsed.TotalMilliseconds,total);
        int passed=0;
        for(int game=0;game<2;game++){
            ChangeEdition(game);
            for(int style=0;style<5;style++){
                data=NewButtons(style);UpdateView("tip",false);SwitchHome(true,false);
                foreach(int w in new[]{1160,940}){
                    var size=new Size(w,w==940?705:820);
                    screen.Measure(size);screen.Arrange(new Rect(size));screen.UpdateLayout();
                    if(padSpots.Count<15)throw new Exception("Missing pad buttons");
                    foreach(var item in padSpots){
                        var glyph=item.Value;
                        var p=glyph.TranslatePoint(new Point(glyph.ActualWidth*.5,glyph.ActualHeight*.5),screen);
                        // The benchmark window is never shown. InputHitTest requires a live presentation source.
                        DependencyObject hit=null;
                        VisualTreeHelper.HitTest(screen,v=>{
                            var u=v as UIElement;
                            return u!=null&&(!u.IsHitTestVisible||u.Visibility!=Visibility.Visible)?
                                HitTestFilterBehavior.ContinueSkipSelfAndChildren:HitTestFilterBehavior.Continue;
                        },r=>{hit=r.VisualHit;return HitTestResultBehavior.Stop;},new PointHitTestParameters(p));
                        while(hit!=null&&hit!=glyph)hit=VisualTreeHelper.GetParent(hit);
                        if(hit==null)throw new Exception("Hit mismatch "+game+" "+style+" "+w+" "+item.Key+" "+p);
                        passed++;
                    }
                }
            }
        }
        Console.WriteLine("Pad center hits passed {0}",passed);
        GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
        Console.WriteLine("managed {0:F1} MiB, private {1:F1} MiB",GC.GetTotalMemory(false)/1048576.0,Process.GetCurrentProcess().PrivateMemorySize64/1048576.0);
    }
}
