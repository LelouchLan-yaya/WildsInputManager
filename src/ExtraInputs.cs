using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

public sealed partial class Manager {
    static readonly string[] builtInExtras=new[]{"EDGE_L","EDGE_R"}.Concat(Enumerable.Range(13,12).Select(i=>"F"+i)).ToArray();
    static bool ExtraCode(string key){
        if(String.IsNullOrEmpty(key))return false;
        if(builtInExtras.Contains(key))return true;
        int n;
        return key.Length>=12&&key.Length<=13&&key[0]=='H'&&key[9]=='.'&&
            key.Skip(1).Take(8).All(c=>"0123456789ABCDEF".Contains(c))&&
            Int32.TryParse(key.Substring(10),out n)&&n>=13&&n<=128&&key.Substring(10)==n.ToString();
    }
    static string ExtraLabel(string key){
        if(key=="EDGE_L"||key=="EDGE_R")return "Edge "+(key=="EDGE_L"?"◀":"▶");
        if(key[0]!='H')return key;
        return "HID "+key.Substring(10)+" · "+key.Substring(5,4);
    }
    static bool RequiresNewInputs(Layout l){
        return HasBar(l)||l.tapDash||l.actions!=null&&l.actions.ContainsValue("NONE")||
            l.weapons!=null&&l.weapons.Values.Any(w=>w.ContainsValue("NONE"))||
            l.routes!=null&&l.routes.Any(r=>r.on&&(r.input.Any(ExtraCode)||r.output.Contains(actionIds[14])));
    }
    Action<string> learning;
    Action<string> learnExtra{
        get{return learning;}
        set{learning=value;SyncInputSink();}
    }
    // Raw Input is passive. Never register for keyboard or mouse, never
    // take exclusive ownership, change a hardware profile or inject keys.
    [StructLayout(LayoutKind.Sequential)]
    struct RawDevice {public ushort page,usage;public uint flags;public IntPtr window;}
    [DllImport("user32.dll")] static extern bool RegisterRawInputDevices([In] RawDevice[] devices,uint count,uint size);
    [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr h,uint cmd,[Out] byte[] data,ref uint size,uint header);
    [DllImport("user32.dll")] static extern uint GetRawInputDeviceInfoW(IntPtr h,uint cmd,[In,Out] byte[] data,ref uint size);
    [DllImport("hid.dll")] static extern int HidP_GetUsages(int type,ushort page,ushort link,[Out] ushort[] list,ref uint count,byte[] prep,byte[] report,uint size);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
    static int EdgeBits(byte[] report,int start,int size){
        if(start<0||size<1||size>report.Length-start)return -1;
        // Full USB (01) and enhanced Bluetooth (31) reports. A short
        // compatibility report cannot tell a paddle from a face button.
        int offset=report[start]==1&&size==64?10:report[start]==0x31&&size==78?11:-1;
        return offset<0?-1:(report[start+offset]>>6)&3;
    }
    sealed class HidPad {
        public bool edge;
        public string prefix;
        public byte[] prep,report;
        public readonly ushort[] usages=new ushort[128];
        public readonly HashSet<string> down=new HashSet<string>();
        public readonly HashSet<string> next=new HashSet<string>();
        public readonly Dictionary<int,string> codes=new Dictionary<int,string>();
        public static HidPad Inspect(IntPtr device){
            uint n=32;var info=new byte[n];info[0]=32;
            if(GetRawInputDeviceInfoW(device,0x2000000b,info,ref n)!=32||BitConverter.ToUInt32(info,4)!=2)return null;
            int vendor=BitConverter.ToUInt16(info,8),product=BitConverter.ToUInt16(info,12);
            if(vendor==0x054c&&product==0x0df2)return new HidPad{edge=true};
            n=0;
            if(GetRawInputDeviceInfoW(device,0x20000005,null,ref n)!=0||n==0||n>65536)return null;
            var data=new byte[n];
            if(GetRawInputDeviceInfoW(device,0x20000005,data,ref n)!=n)return null;
            return new HidPad{prep=data,prefix="H"+vendor.ToString("X4")+product.ToString("X4")+"."};
        }
        public bool Parse(byte[] bytes,int start,int length){
            next.Clear();
            if(edge){
                int bits=EdgeBits(bytes,start,length);
                if(bits<0)return false;
                if((bits&1)!=0)next.Add("EDGE_L");
                if((bits&2)!=0)next.Add("EDGE_R");
            }else{
                if(report==null||report.Length!=length)report=new byte[length];
                Buffer.BlockCopy(bytes,start,report,0,length);
                uint count=(uint)usages.Length;
                if(HidP_GetUsages(0,9,0,usages,ref count,prep,report,(uint)length)!=0x110000)return false;
                for(int i=0;i<count;i++){
                    int n=usages[i];if(n<13||n>128)continue;
                    if(!codes.ContainsKey(n))codes[n]=prefix+n;
                    next.Add(codes[n]);
                }
            }
            return !next.SetEquals(down);
        }
    }
    readonly Dictionary<IntPtr,HidPad> hidPads=new Dictionary<IntPtr,HidPad>();
    readonly HashSet<string> wanted=new HashSet<string>();
    readonly byte[] rawBytes=new byte[16384];
    DispatcherTimer heartbeat;
    string relayPath,relayRevision,relayEdition,relayed="";
    bool inputRegistered;
    IntPtr inputWindow;
    readonly HashSet<string> suppressedUntilUp=new HashSet<string>();
    readonly Dictionary<string,int> presses=new Dictionary<string,int>();
    bool relayFailed;
    void SyncInputSink(){
        bool needed=learning!=null||wanted.Count>0;
        if(inputWindow==IntPtr.Zero||needed==inputRegistered)return;
        var list=new ushort[]{4,5}.Select(u=>new RawDevice{page=1,usage=u,flags=needed?0x2100u:1u,
            window=needed?inputWindow:IntPtr.Zero}).ToArray();
        if(RegisterRawInputDevices(list,2,(uint)Marshal.SizeOf(typeof(RawDevice))))inputRegistered=needed;
        if(!needed)hidPads.Clear();
    }
    void StartExtras(){
        heartbeat=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(100)};
        heartbeat.Tick+=(o,e)=>PublishExtras(true);
        SourceInitialized+=(o,e)=>{
            inputWindow=new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(inputWindow).AddHook(RawMessage);
            ConfigureExtras();
        };
        Closed+=(o,e)=>StopExtras();
    }
    void StopExtras(){
        if(heartbeat==null)return;
        heartbeat.Stop();wanted.Clear();hidPads.Clear();presses.Clear();suppressedUntilUp.Clear();SyncInputSink();
        if(relayed!="")WriteExtras("");
        relayPath=null;relayed="";
    }
    void ConfigureExtras(){
        if(heartbeat==null)return;
        StopExtras();
        if(!data.enabled||data.routes==null||!IsGame(root,edition)||!File.Exists(file))return;
        foreach(var code in data.routes.Where(r=>r.on).SelectMany(r=>r.input).Where(k=>ExtraCode(k)&&k[0]!='F'))wanted.Add(code);
        if(wanted.Count==0)return;
        SyncInputSink();
        if(!inputRegistered){message.Text=T("failed")+" · "+T("paddles");return;}
        try{
            var values=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
            relayRevision=(string)values["revision"];relayEdition=EditionName;
            foreach(string key in wanted)presses[key]=0;
            relayPath=Path.ChangeExtension(file,"paddles.json");
            WriteExtras("");
        }catch(Exception){StopExtras();}
    }
    IntPtr RawMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l,ref bool handled){
        if(msg==0xfe){
            if(hidPads.Remove(l))PublishExtras(false);
        }else if(msg==0xff&&(learnExtra!=null||wanted.Count!=0)){
            try{
                uint size=(uint)rawBytes.Length;
                int header=8+2*IntPtr.Size;
                uint count=GetRawInputData(l,0x10000003,rawBytes,ref size,(uint)header);
                if(count<header+8||count>rawBytes.Length||BitConverter.ToInt32(rawBytes,0)!=2)return IntPtr.Zero;
                IntPtr device=new IntPtr(BitConverter.ToInt64(rawBytes,8));
                HidPad pad;
                if(!hidPads.TryGetValue(device,out pad))hidPads[device]=pad=HidPad.Inspect(device);
                if(pad==null)return IntPtr.Zero;
                int length=BitConverter.ToInt32(rawBytes,header),n=BitConverter.ToInt32(rawBytes,header+4);
                if(length<=0||n<=0||n>(count-header-8)/length)return IntPtr.Zero;
                for(int i=0;i<n;i++){
                    if(!pad.Parse(rawBytes,header+8+i*length,length))continue;
                    var found=learnExtra==null?null:pad.next.FirstOrDefault(b=>!pad.down.Contains(b));
                    pad.down.Clear();pad.down.UnionWith(pad.next);
                    if(found!=null&&IsActive&&learnExtra!=null){var callback=learnExtra;learnExtra=null;callback(found);}
                    PublishExtras(false);
                }
            }catch(Exception){hidPads.Clear();PublishExtras(false);}
        }
        return IntPtr.Zero;
    }
    bool GameFocused(){
        uint pid;
        GetWindowThreadProcessId(GetForegroundWindow(),out pid);
        if(pid==0)return false;
        try{using(var p=System.Diagnostics.Process.GetProcessById((int)pid))return SamePath(p.MainModule.FileName,Path.Combine(root,gameExe));}
        catch(Exception){return false;}
    }
    void PublishExtras(bool pulse){
        if(relayPath==null)return;
        var held=wanted.Where(x=>hidPads.Values.Any(d=>d!=null&&d.down.Contains(x))).ToArray();
        bool focused=held.Length>0&&GameFocused();
        string value=ActiveExtras(held,focused);
        if(value!=relayed||pulse&&value!=""){
            if(value!="")foreach(var key in held)if(value.Contains("|"+key+"|")&&!relayed.Contains("|"+key+"|"))presses[key]++;
            WriteExtras(value);
        }
        if(value!=""||relayed!="")heartbeat.Start();else heartbeat.Stop();
    }
    string ActiveExtras(string[] held,bool focused){
        // A key held while editing must go up before it may act in game.
        suppressedUntilUp.IntersectWith(held);
        if(!focused)suppressedUntilUp.UnionWith(held);
        var accepted=held.Where(k=>!suppressedUntilUp.Contains(k)).ToArray();
        return accepted.Length==0?"":"|"+String.Join("|",accepted)+"|";
    }
    void WriteExtras(string value){
        string tmp=relayPath+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            var packet=new{revision=relayRevision,edition=relayEdition,seq=Guid.NewGuid().ToString("N"),down=value,presses=presses};
            File.WriteAllText(tmp,json.Serialize(packet),new UTF8Encoding(false));
            if(File.Exists(relayPath))File.Replace(tmp,relayPath,null);else File.Move(tmp,relayPath);
            relayed=value;relayFailed=false;
        }catch(Exception){
            relayFailed=true;
            try{File.Delete(tmp);}catch(Exception){}
            if(message!=null)message.Text=T("failed")+" · "+T("paddles");
        }
    }

    Button dashSettings;
    void OpenDash(){
        var p=PanelBase("tapDash");
        var on=new CheckBox{Name="TapDash",Content=T("tapDash"),IsChecked=data.tapDash,FontSize=18,Margin=new Thickness(4,8,4,8)};
        p.Children.Add(on);
        p.Children.Add(Caption(T("dashHelp"),"Rim"));
        p.Children.Add(Filigree());
        p.Children.Add(Caption(T("trigger")+"   ·   "+ScopeName(weapon),"Gold"));
        var keys=VisibleChoices(7).Where(routeKeys.Contains).ToArray();
        var ids=new[]{7,8,9};
        var codes=ids.Select(i=>Effective(data,i,weapon)).ToArray();
        var same=SplitDash(data,weapon);
        var select=Selection(new[]{"—"}.Concat(keys.Select(KeyLabel)).ToArray(),0);
        select.Name="DashKey";p.Children.Add(select);
        var review=Caption("","Title");p.Children.Add(review);
        var label=Caption("","Glow");p.Children.Add(label);
        var delay=new Slider{Name="DashTime",Minimum=100,Maximum=400,SmallChange=10,LargeChange=50,
            TickFrequency=10,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Value=data.dashMs,Height=36,
            Template=(ControlTemplate)Resources["TurnSlider"],FlowDirection=FlowDirection.LeftToRight};
        p.Children.Add(delay);
        var bar=new UniformGrid{Columns=2,Margin=new Thickness(0,10,0,0)};
        var applyDash=SmallButton("applyMap",()=>{
            data.tapDash=on.IsChecked==true;data.dashMs=(int)delay.Value;
            if(data.tapDash&&select.SelectedIndex>0)foreach(int i in ids)Assign(data,i,keys[select.SelectedIndex-1],weapon);
            HidePanel();UpdateView("changed");
        },true);
        applyDash.Name="ApplyDash";bar.Children.Add(applyDash);
        var cancel=SmallButton("cancel",HidePanel);bar.Children.Add(cancel);p.Children.Add(bar);
        Action refresh=()=>{
            bool enabled=on.IsChecked==true;
            delay.IsEnabled=select.IsEnabled=enabled;
            string dest=enabled&&select.SelectedIndex>0?keys[select.SelectedIndex-1]:null;
            review.Text=String.Join("\n",ids.Select((i,j)=>NameOf(i)+"    "+KeyLabel(codes[j])+
                (dest==null||codes[j]==dest?"":"  →  "+KeyLabel(dest))));
            label.Text=T("dash")+"    "+(int)delay.Value+" ms";
            applyDash.IsEnabled=!enabled||dest!=null||same||codes[0]==codes[2]&&keys.Contains(codes[0]);
        };
        delay.ValueChanged+=(s,e)=>refresh();select.SelectionChanged+=(s,e)=>refresh();on.Click+=(s,e)=>refresh();
        refresh();PanelFor(p,false,cancel,true);
    }
    void TestExtras(string dir){
        var window=new HwndSourceParameters("WIM input test",1,1){WindowStyle=0};
        using(var sink=new HwndSource(window)){
            inputWindow=sink.Handle;learnExtra=code=>{};
            if(!inputRegistered)throw new Exception("raw input registration");
            learnExtra=null;
            if(inputRegistered)throw new Exception("raw input cleanup");
            inputWindow=IntPtr.Zero;
        }
        var left=new[]{"EDGE_L"};
        if(ActiveExtras(left,false)!=""||ActiveExtras(left,true)!=""||ActiveExtras(new string[0],true)!=""||
            ActiveExtras(left,true)!="|EDGE_L|"||ActiveExtras(left,false)!="")throw new Exception("paddle foreground");
        suppressedUntilUp.Clear();
        relayPath=Path.Combine(dir,"relay-test.json");relayRevision="ui-test";relayEdition="Wilds";presses["EDGE_L"]=1;
        WriteExtras("|EDGE_L|");WriteExtras("");
        var msg=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(relayPath));
        if(relayFailed||(string)msg["down"]!=""||(string)msg["revision"]!="ui-test"||
            !File.ReadAllText(relayPath).Contains("\"EDGE_L\":1"))throw new Exception("paddle release");
        relayPath=null;presses.Clear();
        var usb=new byte[64];usb[0]=1;usb[10]=0x4f;
        var bt=new byte[78];bt[0]=0x31;bt[11]=0x80;
        if(EdgeBits(usb,0,64)!=1||EdgeBits(bt,0,78)!=2||EdgeBits(usb,0,10)!=-1||EdgeBits(bt,2,78)!=-1)throw new Exception("Edge reports");
        usb[10]=0xff;bt[11]=0x3f;
        if(EdgeBits(usb,0,64)!=3||EdgeBits(bt,0,78)!=0)throw new Exception("Edge masks");
        if(!ExtraCode("H1234ABCD.13")||ExtraCode("H1234ABCD.129")||ExtraCode("F12")||ExtraCode("F25"))throw new Exception("extra codes");
        var old=data;int lang=languages.SelectedIndex,scope=weapon;bool unsaved=dirty;
        data=Preset("CREATE");weapon=-1;languages.SelectedIndex=1;UpdateView("tip",false);
        Assign(data,40,"NONE",-1);Assign(data,11,"NONE",1);
        if(Effective(data,11)=="NONE"||Effective(data,11,1)!="NONE"||Overlap("NONE","NONE")||Choices(23).Contains("NONE"))throw new Exception("unbind");
        OpenDash();screen.UpdateLayout();
        var on=ControlsOf<CheckBox>(overlay).Single(c=>c.Name=="TapDash");on.IsChecked=true;on.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        ControlsOf<ComboBox>(overlay).Single(c=>c.Name=="DashKey").SelectedIndex=Array.IndexOf(routeKeys,"E")+1;
        RenderTest(dir,"tap-dash");
        ControlsOf<Button>(overlay).Single(b=>b.Name=="ApplyDash").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!SplitDash(data,-1)||Effective(data,8)!="E")throw new Exception("split dash");
        Studio(false,new[]{"R2"},null,false,null,true);screen.UpdateLayout();
        ControlsOf<Button>(overlay).Single(b=>b.Name=="LearnExtra").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        learnExtra("H1234ABCD.17");
        RenderTest(dir,"paddles");
        ControlsOf<Button>(overlay).Single(b=>b.Name=="ApplyMap").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        string path=Path.Combine(dir,"new-inputs.json");Save(path,data);var saved=Read(path);
        var r=saved.routes.Single();
        if(r.phase!="both"||String.Join("+",r.input)!="R2+H1234ABCD.17"||r.output.Single()!=actionIds[14]||!saved.tapDash||Effective(saved,40)!="NONE")throw new Exception("input round trip");
        r.output=new[]{actionIds[14],actionIds[9]};if(ValidRoutes(saved.routes))throw new Exception("mixed wheel");
        data=old;weapon=scope;languages.SelectedIndex=lang;dirty=unsaved;UpdateView("tip",false);
    }
}
