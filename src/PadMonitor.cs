using System;
using System.Runtime.InteropServices;
using System.Threading;

// The driver read runs off the UI thread. No input hooks, rumble, global
// remaps or background polling when the editor is closed.
internal sealed class PadMonitor : IDisposable {
    [StructLayout(LayoutKind.Sequential)]
    struct State {public uint packet; public ushort keys; public byte lt,rt; public short lx,ly,rx,ry;}
    [StructLayout(LayoutKind.Sequential)]
    struct Joy {public uint size,flags,x,y,z,r,u,v,buttons,number,pov,reserved1,reserved2;}
    [DllImport("xinput1_4.dll")]static extern uint XInputGetState(uint slot,out State state);
    [DllImport("winmm.dll")]static extern uint joyGetPosEx(uint id,ref Joy joy);
    static readonly ushort[] xbox={32768,8192,16384,4096,512,256,0,0,64,128,1,2,4,8,32};
    static readonly int[] sony={3,2,0,1,5,4,7,6,10,11,-1,-1,-1,-1,8,13};
    static readonly int[] pro={3,1,2,0,5,4,7,6,10,11,-1,-1,-1,-1,8};
    static int Xbox(State state){
        int mask=0;
        for(int i=0;i<xbox.Length;i++)if((state.keys&xbox[i])!=0)mask|=1<<i;
        return mask|(state.rt>=40?64:0)|(state.lt>=40?128:0);
    }
    static int Hid(Joy state,bool nintendo){
        var map=nintendo?pro:sony;int mask=0;
        for(int i=0;i<map.Length;i++)if(map[i]>=0&&(state.buttons&(1u<<map[i]))!=0)mask|=1<<i;
        if(state.pov<36000){
            int sector=(int)((state.pov+2250)/4500)%8;
            if(sector==0||sector==1||sector==7)mask|=1024;
            if(sector>=3&&sector<=5)mask|=2048;
            if(sector>=5&&sector<=7)mask|=4096;
            if(sector>=1&&sector<=3)mask|=8192;
        }
        return mask;
    }
    readonly int style;
    readonly Timer timer;
    int busy;
    volatile bool stopped;
    internal volatile int mask=-1;
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Caps {
        public ushort vendor,product;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string name;
        [MarshalAs(UnmanagedType.ByValArray,SizeConst=19)] public uint[] metrics;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string reg;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string oem;
    }
    [DllImport("winmm.dll")] static extern uint joyGetDevCapsW(UIntPtr id,out Caps caps,uint size);
    internal const string Steam="Steam Controller";
    internal volatile SteamPad.Port[] ports=new SteamPad.Port[0];
    internal volatile string[] available=new string[0];
    internal volatile string current="";
    internal volatile string preference="";
    internal volatile bool waiting;
    readonly bool[] xslots=new bool[4];
    readonly int[] layouts=new int[16];
    readonly bool[] hasZ=new bool[16];
    readonly string[] labels=new string[22];
    readonly int[] sample=new int[22],last=new int[22];
    int selected=-1,lastProbe;
    bool scanned;
    internal PadMonitor(int s,string preferred){
        style=s;preference=preferred;
        for(int i=0;i<22;i++){
            labels[i]=i==21?"PlayStation HID":i==4?Steam:i<4?"XInput "+(i+1):"WinMM "+(i-4);
            last[i]=-1;
        }
        timer=new Timer(Poll,null,Timeout.Infinite,Timeout.Infinite);timer.Change(0,Timeout.Infinite);
    }
    int Family(Caps info){
        if(info.vendor==0x054c)return 1;
        if(info.vendor==0x057e)return 2;
        string name=(info.name??"").ToLowerInvariant();
        if(info.vendor==0x045e||name.Contains("xbox")||name.Contains("xinput"))return 3;
        if(info.vendor==0x28de)return 0; // Raw HID or Steam Input, never guessed as a PS controller.
        if(name.Contains("dualsense")||name.Contains("dualshock")||name.Contains("wireless controller"))return 1;
        if(name.Contains("pro controller"))return 2;
        return style==2?2:style==1||style==4?3:1;
    }
    static int Legacy(Joy j,int family){
        if(family!=3)return Hid(j,family==2);
        // XInput over WinMM exposes the two analog triggers on one axis.
        int mask=Hid(new Joy{buttons=j.buttons&63,pov=j.pov},true)&~15;
        return mask|((int)j.buttons&6)|(((int)j.buttons&1)<<3)|(((int)j.buttons&8)>>3)|
            ((int)j.buttons&768)|((j.buttons&64)!=0?16384:0)|(j.z<26214?64:j.z>39321?128:0);
    }
    internal static int Choose(int current,int[] values,int[] old){
        // A single report supplies the whole chord. Never OR two devices.
        if(current>=0&&values[current]>0)return current;
        for(int i=0;i<values.Length;i++)if(values[i]>0&&values[i]!=old[i])return i;
        if(current>=0&&values[current]>=0)return current;
        for(int i=0;i<values.Length;i++)if(values[i]>=0)return i;
        return -1;
    }
    void Poll(object unused){
        if(stopped||Interlocked.Exchange(ref busy,1)!=0)return;
        try{
            int now=Environment.TickCount;
            bool scan=!scanned||unchecked((uint)(now-lastProbe))>=1800;
            if(scan){
                ports=SteamPad.Discover(ports);
                if(stopped){foreach(var p in ports)p.Stop();return;}
                scanned=true;lastProbe=now;
            }
            for(int i=0;i<4;i++){
                State x=new State();
                xslots[i]=(scan||xslots[i])&&XInputGetState((uint)i,out x)==0;
                sample[i]=xslots[i]?Xbox(x):-1;
            }
            sample[4]=sample[21]=-1;
            bool hasSteam=false;
            foreach(var port in ports){
                int at=SteamPad.Sony(port.pid)?21:4;
                if(at==4)hasSteam=true;
                int buttons=port.Read(now);
                if(buttons>=0&&sample[at]<=0)sample[at]=buttons;
            }
            waiting=hasSteam&&sample[4]<0;
            for(int i=0;i<16;i++){
                if(scan){
                    Caps cap;
                    layouts[i]=joyGetDevCapsW((UIntPtr)(uint)i,out cap,(uint)Marshal.SizeOf(typeof(Caps)))==0?Family(cap):0;
                    hasZ[i]=layouts[i]!=0&&cap.metrics!=null&&(cap.metrics[15]&1)!=0;
                }
                sample[5+i]=-1;
                if(layouts[i]==0)continue;
                Joy j=new Joy{size=52,flags=255,z=32767,pov=65535};
                if(joyGetPosEx((uint)i,ref j)!=0){layouts[i]=0;continue;}
                if(!hasZ[i])j.z=32767;
                sample[5+i]=Legacy(j,layouts[i]);
            }
            if(scan){
                var names=new System.Collections.Generic.List<string>();
                for(int i=0;i<sample.Length;i++)if(i==4||sample[i]>=0)names.Add(labels[i]);
                available=names.ToArray();
            }
            string want=preference;
            selected=want==""?Choose(selected,sample,last):Array.IndexOf(labels,want);
            Array.Copy(sample,last,last.Length);
            current=selected<0?"":labels[selected];
            mask=selected<0?-1:sample[selected];
        }catch(Exception){mask=-1;current="";}
        finally{
            Interlocked.Exchange(ref busy,0);
            if(!stopped)try{timer.Change(mask<0&&ports.Length==0?480:16,Timeout.Infinite);}catch(ObjectDisposedException){}
        }
    }
    public void Dispose(){stopped=true;timer.Dispose();foreach(var p in ports)p.Stop();}
    internal static bool Check(){
        return Marshal.SizeOf(typeof(Caps))==728&&SteamPad.Check()&&Choose(-1,new[]{0,1},new[]{0,0})==1&&
            Choose(0,new[]{1,2},new[]{1,0})==0&&Choose(1,new[]{2,-1},new[]{0,2})==0&&
            Legacy(new Joy{buttons=1|16|64,pov=65535,z=32767},3)==(8|32|16384)&&
            Xbox(new State{keys=32768|64,rt=127})==((1<<8)|65)&&
            Hid(new Joy{buttons=8|8192,pov=9000},false)==(1|8192|32768);
    }
}
