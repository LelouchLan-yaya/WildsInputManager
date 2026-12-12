using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Diagnostics;

class TourBench{
    static BindingFlags priv=BindingFlags.NonPublic|BindingFlags.Instance;
    static object Read(Window w,string field){return w.GetType().GetField(field,priv).GetValue(w);}
    static void Set(Window w,string name,object value){w.GetType().GetField(name,priv).SetValue(w,value);}
    static void Call(Window w,string name,params object[] args){w.GetType().GetMethod(name,priv).Invoke(w,args);}
    [STAThread] public static int Main(string[] args){
        AppContext.SetSwitch("Switch.System.Windows.DoNotScaleForDpiChanges",false);
        var a=new Application();string dir=Path.GetFullPath(args[0]);Directory.CreateDirectory(dir);
        var w=(Window)new Manager(dir);
        var layers=(Grid)Read(w,"prism");
        w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=-15000;w.Top=-12000;
        w.ShowInTaskbar=false;w.ShowActivated=false;w.Focusable=false;w.Width=1160;w.Height=820;

        var sparks=Read(w,"sparks");
        var move=sparks.GetType().GetMethod("MoveTo");
        var shell=(Grid)Read(w,"shell");
        int count=0,layouts=0;
        var clock=new Stopwatch();var cpu=TimeSpan.Zero;
        var times=new System.Collections.Generic.List<double>();
        double last=0;
        var finish=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};
        w.Loaded+=(o,e)=>{
            Set(w,"animate",true);Set(w,"sandbox",false);Call(w,"Palette",false);Call(w,"Guide");Set(w,"sandbox",true);w.UpdateLayout();
            Console.WriteLine(w.Title+"  tier="+(RenderCapability.Tier>>16)+"  "+VisualTreeHelper.GetDpi(shell).DpiScaleX);
            shell.LayoutUpdated+=(x,y)=>layouts++;
            clock.Start();finish.Start();
            CompositionTarget.Rendering+=(x,y)=>{
                double t=clock.Elapsed.TotalMilliseconds;
                move.Invoke(sparks,new object[]{new Point(550+Math.Cos(t*.008)*330,370+Math.Sin(t*.008)*220)});
                if(t<800)return;
                if(last!=0)times.Add(t-last);
                else {cpu=Process.GetCurrentProcess().TotalProcessorTime;layouts=0;}
                last=t;count++;
            };
        };
        finish.Tick+=(o,e)=>{
            finish.Stop();times.Sort();
            Console.WriteLine("frames="+count+" mean ms="+times.DefaultIfEmpty().Average().ToString("F2")+" p95 ms="+times.DefaultIfEmpty().ElementAt((int)(times.Count*.95)).ToString("F2")+" layout updates="+layouts+" CPU ms="+(Process.GetCurrentProcess().TotalProcessorTime-cpu).TotalMilliseconds);
            Call(w,"HidePanel");w.Close();a.Shutdown();
        };
        a.Run(w);return 0;
    }
}
