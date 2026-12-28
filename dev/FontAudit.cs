using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Globalization;
using WildsUI;
class FontAudit{
  [STAThread] public static int Main(string[] args){
    try{var dir=Path.GetFullPath(args[0]);if(Directory.Exists(dir))throw new IOException("Use a new directory");Directory.CreateDirectory(dir);new Manager(dir).Audit(dir,args.Skip(1).ToArray());return 0;}
    catch(Exception ex){Console.WriteLine(ex.ToString());return 1;}
  }
}
public sealed partial class Manager{
  MethodInfo layout=typeof(GameLabel).GetMethod("LayoutText",BindingFlags.Instance|BindingFlags.NonPublic);
  HashSet<string> flags=new HashSet<string>();
  int nGlyphs,nMissing,nLabels,nPages;
  HashSet<string> fontList=new HashSet<string>();
  void InspectDrawing(Drawing draw){
    var group=draw as DrawingGroup;
    if(group!=null){foreach(var d in group.Children)InspectDrawing(d);return;}
    var gd=draw as GlyphRunDrawing;
    if(gd==null)return;
    var g=gd.GlyphRun;
    fontList.Add(Path.GetFileName(g.GlyphTypeface.FontUri.LocalPath));
    nGlyphs+=g.GlyphIndices.Count;
    if(g.GlyphIndices.Contains(0)){nMissing+=g.GlyphIndices.Count(i=>i==0);flags.Add(locale+" missing "+new string(g.Characters.ToArray()));}
  }
  void InspectFonts(){
    fontList.Clear();nGlyphs=0;nMissing=0;
    foreach(var weight in new[]{FontWeights.Normal,FontWeights.SemiBold}){
      var dv=new DrawingVisual();
      using(var dc=dv.RenderOpen()){
        var face=new Typeface(Typeface(locale),FontStyles.Normal,weight,FontStretches.Normal);
        foreach(var line in words[locale].Values.Concat(new[]{"≥ 30°   +   /  SHARE  L1  ⇧  ↑ ↓ ← →  ◆ ◇  …"})){
          var ft=new FormattedText(line,Language.GetSpecificCulture(),FlowDirection,face,17,Brushes.White,null,TextFormattingMode.Ideal,1);
          dc.DrawText(ft,new Point());
        }
      }
      InspectDrawing(VisualTreeHelper.GetDrawing(dv));
    }
  }
  void CheckView(string name,int width=940,int height=590){
    nPages++;
    // Audit even offscreen text, independent of viewport virtualization.
    foreach(var list in ControlsOf<ItemsControl>(screen).Where(x=>x.Name=="Catalog").ToArray())
      VirtualizingPanel.SetIsVirtualizing(list,false);
    for(int j=0;j<2;j++){
      screen.Measure(new Size(width,height));screen.Arrange(new Rect(0,0,width,height));screen.UpdateLayout();
      if(j==0)FitRows();
    }
    var rootView=overlay.Visibility==Visibility.Visible?(DependencyObject)overlay:shell;
    foreach(var label in ControlsOf<GameLabel>(rootView)){
      if(string.IsNullOrEmpty(label.Text)||label==location||label==message||label.Text.Length==1&&"△○□×".Contains(label.Text))continue;
      bool show=true;
      for(DependencyObject p=label;p!=null;p=VisualTreeHelper.GetParent(p)){
        if(p is UIElement&&((UIElement)p).Visibility!=Visibility.Visible){show=false;break;}
      }
      if(!show)continue;
      nLabels++;
      var ft=(FormattedText)layout.Invoke(label,new object[]{label.ActualWidth});
      if(label.TextWrapping==TextWrapping.NoWrap){ft.Trimming=TextTrimming.None;ft.MaxTextWidth=10000;}
      var detail=locale+" "+name+" "+label.Text.Replace("\n"," ").Substring(0,Math.Min(label.Text.Length,63));
      if(label.TextWrapping==TextWrapping.NoWrap&&ft.Width>label.ActualWidth-3.7)flags.Add(detail+" width "+ft.Width.ToString("0.0")+" / "+(label.ActualWidth-4).ToString("0.0"));
      if(ft.Height>label.ActualHeight+1)flags.Add(detail+" height "+ft.Height.ToString("0.0")+" / "+label.ActualHeight);
      for(DependencyObject p=label;p!=null&&p!=rootView;p=VisualTreeHelper.GetParent(p)){
        var el=p as FrameworkElement;
        if(el==null)continue;
        if((el is Button||el is ComboBox||el is KeyCap)&&label.ActualHeight>el.ActualHeight+1)flags.Add(detail+" exceeds button height "+label.ActualHeight+" / "+el.ActualHeight);
        if(VisualTreeHelper.GetClip(el)!=null&&!(el is ScrollViewer)&&!(el is ScrollContentPresenter)){
          var clip=VisualTreeHelper.GetClip(el).Bounds;
          var r=label.TransformToAncestor(el).TransformBounds(new Rect(label.RenderSize));
          if(r.Left<clip.Left-2||r.Right>clip.Right+2)flags.Add(detail+" horizontal clip "+el.GetType().Name+" "+r+" / "+clip);
          if(r.Top<clip.Top-2||r.Bottom>clip.Bottom+2)flags.Add(detail+" vertical clip "+el.GetType().Name+" "+r+" / "+clip);
        }
      }
    }
  }
  public void Audit(string dir,string[] only){
    if(!sandbox)throw new Exception("test only");
    screen.SetValue(GameLabel.ZoomSourceProperty,true);animate=false;
    ChangeEdition(0);
    string fake=targets[0];
    Directory.CreateDirectory(fake);File.WriteAllText(Path.Combine(fake,gameExe),"stand-in");
    File.WriteAllText(FrameworkPath(fake),"other");
    ReloadTarget();Choose("CREATE");UpdateView("tip",false);
    foreach(string c in codes.Skip(1)){
      if(only.Length>0&&!only.Contains(c))continue;
      nLabels=0;nPages=0;
      languages.SelectedIndex=Array.IndexOf(codes,c);
      if(words[c].Count!=words["en"].Count||words["en"].Keys.Any(k=>!words[c].ContainsKey(k)||String.IsNullOrWhiteSpace(words[c][k])))throw new Exception("incomplete localization "+c);
      if(!T("asc0").StartsWith(T("pet")+" · ")||!T("asc1").StartsWith(T("boost")+" · ")||T("tab_pet")!=T("pet"))throw new Exception("inconsistent category terms "+c);
      InspectFonts();
      CheckView("main",1160,820);CheckView("small");
      SwitchHome(true,false);CheckView("front",1160,820);CheckView("front-small");
      var previousLayout=data;bool previousDirty=dirty;
      data=Preset(null);UpdateView("tip",false);
      var offer=RebindOne(3,"L1");CheckView("peer-offer");
      offer.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));CheckView("peer-confirm");HidePanel();
      data=previousLayout;dirty=previousDirty;UpdateView("tip",false);
      OpenAssistance();CheckView("assistance");
      bool previousTrace=data.comboTrace,previousDive=data.diveTrace;
      data.comboTrace=data.diveTrace=true;SyncChord();CheckView("combo-trace");
      data.comboTrace=previousTrace;data.diveTrace=previousDive;SyncChord();HidePanel();
      OpenDash();CheckView("tap-dash");HidePanel();
      Studio(false,null,null,true);CheckView("shortcut-list");HidePanel();
      Studio(false,new[]{"R2","EDGE_L"},null,false,null,true);CheckView("paddles");HidePanel();
      InputSource();CheckView("source");HidePanel();
      OpenBar();CheckView("itemBar");HidePanel();
      OpenWheel();CheckView("wheel");
      ControlsOf<ComboBox>(overlay).Single(b=>b.Name=="WheelKey").SelectedIndex=0;
      CheckView("wheel-changes");
      foreach(int mode in Enumerable.Range(0,WheelModes.Length)){ControlsOf<ComboBox>(overlay).Single(b=>b.Name=="WheelMode").SelectedIndex=mode;CheckView("wheel-"+mode);}
      HidePanel();
      ChooseMask(48);CheckView("front-pair");SwitchHome(false,false);
      DevicePanel();CheckView("devices");HidePanel();
      Library();CheckView("profiles");HidePanel();
      WeaponPanel();CheckView("weapons");HidePanel();
      GamePanel();CheckView("games");HidePanel();
      Directory.CreateDirectory(Path.GetDirectoryName(ScriptPath(fake,scripts[0])));
      foreach(var script in scripts)File.WriteAllText(ScriptPath(fake,script),"old");
      RefreshInstallation();CheckView("scripts-differ");GamePanel();CheckView("update");HidePanel();
      File.Delete(FrameworkPath(fake));RefreshInstallation();CheckView("no-framework");
      GamePanel();CheckView("bundle");HidePanel();
      foreach(var script in scripts)File.Delete(ScriptPath(fake,script));
      File.WriteAllText(FrameworkPath(fake),"other");RefreshInstallation();
      DirectionPage();CheckView("turn");
      ControlsOf<Button>(overlay).Single(b=>b.Name=="AdvancedFilter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));CheckView("all");HidePanel();
      Guide();for(int j=0;j<tourIndex.Items.Count;j++){tourIndex.SelectedIndex=j;CheckView("tour-"+j);}HidePanel();
      foreach(var group in sections){SelectPage(group);CheckView("category-"+group);}
      SelectPage("frequent");
      Studio(true);CheckView("shortcut");HidePanel();Studio(false);CheckView("controller");HidePanel();Diagnostics();CheckView("diagnostics");HidePanel();
      Choose("CREATE");UpdateView("tip",false);
      ChangeEdition(1);CheckView("asc");SelectPage("boost");CheckView("boost");
      var keepBoost=data;data=NewButtons(0);Assign(data,82,"R1",-1);UpdateView("tip",false);CheckView("boost-legacy");
      data=keepBoost;UpdateView("tip",false);
      SelectPage("combat");CheckView("ascDrawn");SelectPage("pet");CheckView("ascPet");
      SelectPage("frequent");data.comboBuffer=true;data.comboMs=100;UpdateView("tip",false);CheckView("buffer");
      Guide();foreach(int j in new[]{0,6,7,8,12,15}){tourIndex.SelectedIndex=j;CheckView("ascTour-"+j);}
      HidePanel();data.comboBuffer=false;UpdateView("tip",false);DirectionPage();CheckView("ascTurn");
      ControlsOf<Button>(overlay).Single(b=>b.Name=="TurnReview").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));CheckView("combatReview");HidePanel();
      ChangeEdition(0);Choose("CREATE");UpdateView("tip",false);
      Console.WriteLine(c+" "+nPages+" views "+nLabels+" labels "+nGlyphs+" glyphs "+nMissing+" missing "+String.Join(" ",fontList));
      File.WriteAllLines(Path.Combine(dir,"warnings.txt"),flags.OrderBy(x=>x));
    }
    Console.WriteLine("Warnings "+flags.Count);
  }
}
