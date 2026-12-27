using WildsUI;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
public sealed partial class Manager {
    readonly ComboBox libraryList=new ComboBox();
    readonly GameLabel location=Text("",16,"#FFF1D4");
    bool guideOpen;
    readonly GameLabel libraryStatus=Text("",16,"#E6F685");
    string selectedFile;
    string Option(string key,string fallback){
        try{string path=Path.Combine(home,key+".txt");if(File.Exists(path))return File.ReadAllText(path).Trim();}
        catch(Exception){}
        return fallback;
    }
    void Remember(string name,string value){
        try{Directory.CreateDirectory(home);File.WriteAllText(Path.Combine(home,name+".txt"),value);}
        catch(Exception){message.Text=T("failed")+" · "+name;}
    }
    void HidePanel(){
        learnExtra=null;
        StopPad();RestoreAssist();
        if(guideOpen)StopGuide();
        guideOpen=false;overlay.Children.Clear();overlay.Visibility=Visibility.Collapsed;shell.IsEnabled=true;light.Stop();
        potion.Focus();
        var resume=returnToStudio;returnToStudio=null;
        if(resume!=null)resume();else ResumeHome();
    }
    void PanelFor(StackPanel contents,bool guide,Button focus,bool centered=false){
        light.Stop();shell.IsEnabled=false;guideOpen=guide;
        overlay.Children.Clear();overlay.Visibility=Visibility.Visible;
        var frame=Frame(new ScrollViewer{Content=contents,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},true);
        bool center=guide||centered;
        frame.Width=center?624:558;frame.HorizontalAlignment=center?HorizontalAlignment.Center:HorizontalAlignment.Right;
        frame.VerticalAlignment=center?VerticalAlignment.Center:VerticalAlignment.Bottom;
        frame.Margin=new Thickness(36,26,36,center?26:45);
        overlay.Children.Add(frame);
        if(animate&&IsLoaded){
            var trans=new TranslateTransform();frame.RenderTransform=trans;
            frame.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(180)));
            trans.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(15,0,TimeSpan.FromMilliseconds(190)){EasingFunction=new QuadraticEase()});
        }
        focus.Focus();
    }
    static void Unparent(FrameworkElement e){var p=e.Parent as Panel;if(p!=null)p.Children.Remove(e);}
    StackPanel PanelBase(string label){
        var p=new StackPanel{Margin=new Thickness(34,20,34,26)};
        var top=new DockPanel();top.Children.Add(Sigil(blue,animate));
        var title=Text(T(label),24,"#FFFFFF");title.SetResourceReference(Control.ForegroundProperty,"Title");top.Children.Add(title);
        p.Children.Add(top);
        var line=Filigree();line.Margin=new Thickness(0,4,0,9);p.Children.Add(line);
        return p;
    }
    void RefreshFiles(string chosen=null){
        string[] entries=new string[0];
        try{
            if(Directory.Exists(folder))entries=Directory.EnumerateFiles(folder,"*.json")
                .Where(LibraryFile)
                .Select(x=>Path.GetFileName(x)).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase).ToArray();
        }catch(Exception ex){MessageBox.Show(this,ex.Message,T("failed"));}
        location.Text=folder;location.ToolTip=Tip(folder);
        libraryList.ItemsSource=entries.Length>0?entries:new[]{T("empty")};
        libraryList.IsEnabled=entries.Length>0;
        libraryList.SelectedIndex=Math.Max(0,Array.IndexOf(entries,chosen??selectedFile));
    }
    static bool Reserved(string p){return PathReserved(p);}
    void SetFolder(string value){
        libraryStatus.Text="";folder=Path.GetFullPath(value);Remember(LibraryKey,folder);
    }
    void PickFolder(){
        using(var dlg=new System.Windows.Forms.FolderBrowserDialog()){
            dlg.Description=T("folder");dlg.SelectedPath=Directory.Exists(folder)?folder:Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if(dlg.ShowDialog(new Handle(this))==System.Windows.Forms.DialogResult.OK){SetFolder(dlg.SelectedPath);RefreshFiles();}
        }
    }
    sealed class Handle:System.Windows.Forms.IWin32Window{
        public IntPtr HandleValue;
        public Handle(Window owner){HandleValue=new System.Windows.Interop.WindowInteropHelper(owner).Handle;}
        IntPtr System.Windows.Forms.IWin32Window.Handle{get{return HandleValue;}}
    }
    void SaveCopy(string path){
        if(Reserved(path)||!String.Equals(Path.GetExtension(path),".json",StringComparison.OrdinalIgnoreCase))throw new IOException(T("invalid"));
        Save(path,data);SetFolder(Path.GetDirectoryName(path));selectedFile=Path.GetFileName(path);RefreshFiles(selectedFile);libraryStatus.Text=T("exported")+"  ·  "+selectedFile;UpdateView("exported",false);
    }
    void SaveAs(){
        if(!ApproveChanges())return;
        Directory.CreateDirectory(folder);
        var d=new SaveFileDialog{Title=T("saveAs"),Filter=T("profiles")+"|*.json",FileName=EditionName+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".json",InitialDirectory=folder,OverwritePrompt=true,DefaultExt=".json"};
        if(d.ShowDialog(this)==true)SaveCopy(d.FileName);
    }
    bool AcceptLoad(){return MessageBox.Show(this,T("loadConfirm"),T("profiles"),MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)==MessageBoxResult.OK;}
    void LoadLayout(string path,Func<bool> confirm=null){
        var next=Read(path);
        if(!ConfigMatches(next))throw new IOException(T("otherEdition"));
        if(dirty && !(confirm??AcceptLoad)())return;
        if(!Adapt(next,data.style))return;
        selectedFile=Path.GetFileName(path);
        next.diveTrace=data.diveTrace;next.comboTrace=data.comboTrace;next.learnTurns=data.learnTurns;
        data=next;weapon=-1;HidePanel();UpdateView(()=>Path.GetFileName(path)+"   ·   "+T("changed"));
    }
    bool LibraryFile(string path){
        if(!String.Equals(Path.GetExtension(path),".json",StringComparison.OrdinalIgnoreCase)||Reserved(path))return false;
        try{return ConfigMatches(Read(path));}catch(Exception){return false;}
    }
    string RenameProfile(string old,string input){
        input=input.Trim();
        if(input.EndsWith(".json",StringComparison.OrdinalIgnoreCase))input=input.Substring(0,input.Length-5);
        if(String.IsNullOrWhiteSpace(input)||input.Length>120||input.IndexOfAny(Path.GetInvalidFileNameChars())>=0||
            input.EndsWith(".")||input.EndsWith(" ")||System.Text.RegularExpressions.Regex.IsMatch(input,@"^(CON|NUL|AUX|PRN|COM[1-9]|LPT[1-9])(\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase)||
            String.IsNullOrEmpty(old)||old!=Path.GetFileName(old))throw new IOException(T("badName"));
        string from=Path.Combine(folder,old),to=Path.Combine(folder,input+".json");
        if(!LibraryFile(from)||Reserved(to))throw new IOException(T("invalid"));
        if(!SamePath(from,to)&&File.Exists(to))throw new IOException(T("duplicateName"));
        if(!String.Equals(from,to,StringComparison.Ordinal))File.Move(from,to);
        selectedFile=Path.GetFileName(to);RefreshFiles(selectedFile);
        libraryStatus.Text=T("rename")+"  ·  "+selectedFile;
        return to;
    }
    void OpenLibrary(){
        Directory.CreateDirectory(folder);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Path.GetFullPath(folder)){UseShellExecute=true});
    }
    void EditName(){
        if(!libraryList.IsEnabled)return;
        var old=libraryList.SelectedItem as string;
        if(String.IsNullOrEmpty(old))return;
        var p=PanelBase("rename");
        p.Children.Add(Text(old,16,"#F6DEAB"));
        var field=new TextBox{Text=Path.GetFileNameWithoutExtension(old),MaxLength=125,FontSize=19,Foreground=Brushes.White,
            Background=(Brush)Resources["Slot"],BorderBrush=(Brush)Resources["Rim"],Padding=new Thickness(8,7,8,7),Margin=new Thickness(0,12,0,12)};
        p.Children.Add(field);
        var hint=Text(folder,15,"#E6D7AF");p.Children.Add(hint);
        var bar=new WrapPanel{Margin=new Thickness(0,15,0,0)};
        var done=Btn("rename",()=>{try{RenameProfile(old,field.Text);Library();}catch(Exception e){hint.Text=e.Message;hint.Foreground=Brushes.Orange;}},true,false);
        done.IsDefault=true;bar.Children.Add(done);bar.Children.Add(Btn("cancel",Library,false,false));p.Children.Add(bar);
        PanelFor(p,false,done,true);
        field.Focus();field.SelectAll();
    }
    void Library(){
        var p=PanelBase("profiles");
        var sub=Text(T("shelf"),17,"#F3ECD7");sub.Margin=new Thickness(0,0,0,18);p.Children.Add(sub);
        var dir=new DockPanel();
        Right(dir,Btn("folder",PickFolder,false,false));Unparent(location);
        location.Margin=new Thickness(0,0,12,0);location.TextTrimming=TextTrimming.CharacterEllipsis;location.TextWrapping=TextWrapping.NoWrap;
        dir.Children.Add(location);p.Children.Add(dir);
        var sel=new DockPanel{Margin=new Thickness(0,12,0,14)};
        var load=Btn("load",()=>LoadLayout(Path.Combine(folder,(string)libraryList.SelectedItem)),true,false);
        load.SetBinding(IsEnabledProperty,new System.Windows.Data.Binding("IsEnabled"){Source=libraryList});Right(sel,load);
        Unparent(libraryList);libraryList.Margin=new Thickness(0,0,12,0);libraryList.MaxDropDownHeight=250;sel.Children.Add(libraryList);p.Children.Add(sel);
        var bar=new WrapPanel();
        bar.Children.Add(Btn("saveAs",SaveAs,false,false));bar.Children.Add(Btn("import",Import,false,false));
        var rename=Btn("rename",EditName,false,false);
        rename.SetBinding(IsEnabledProperty,new System.Windows.Data.Binding("IsEnabled"){Source=libraryList});bar.Children.Add(rename);
        bar.Children.Add(Btn("openFolder",OpenLibrary,false,false));
        var close=Btn("close",HidePanel,false,false);bar.Children.Add(close);p.Children.Add(bar);Unparent(libraryStatus);libraryStatus.Text="";libraryStatus.Margin=new Thickness(0,7,0,0);p.Children.Add(libraryStatus);
        RefreshFiles();PanelFor(p,false,close);
    }
}
