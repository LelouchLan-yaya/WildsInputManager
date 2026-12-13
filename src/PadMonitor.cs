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
    internal PadMonitor(int s){style=s;timer=new Timer(Poll,null,0,Timeout.Infinite);}
    uint slot;
    bool hid;
    int Read(uint id,bool useHid){
        if(useHid){
            Joy j=new Joy{size=52,flags=255};
            return joyGetPosEx(id,ref j)==0?Hid(j,style==2):-1;
        }
        State x;
        return XInputGetState(id,out x)==0?Xbox(x):-1;
    }
    void Poll(object unused){
        if(stopped||Interlocked.Exchange(ref busy,1)!=0)return;
        try{
            int next=mask>=0?Read(slot,hid):-1;
            if(next<0){
                for(int pass=0;pass<2&&next<0;pass++){
                    bool raw=pass==1;
                    if(raw&&(style==1||style==4))break;
                    for(uint n=0;n<(raw?16:4);n++){
                        next=Read(n,raw);
                        if(next>=0){hid=raw;slot=n;break;}
                    }
                }
            }
            mask=next;
        }catch(Exception){mask=-1;}
        finally{
            Interlocked.Exchange(ref busy,0);
            if(!stopped)try{timer.Change(mask<0?1100:16,Timeout.Infinite);}catch(ObjectDisposedException){}
        }
    }
    public void Dispose(){stopped=true;timer.Dispose();}
    internal static bool Check(){
        return Xbox(new State{keys=32768|64,rt=127})==((1<<8)|65)&&
            Hid(new Joy{buttons=8|8192,pov=9000},false)==(1|8192|32768);
    }
}
