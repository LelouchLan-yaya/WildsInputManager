using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.IO;
using Microsoft.Win32.SafeHandles;

// Steam Controller (2026). Read only the button and trigger fields of HID
// input reports already delivered by Windows. Never request a mode change.
// Report layout: SDL/src/joystick/hidapi/{SDL_hidapi_steam_triton.c,
// steam/controller_structs.h}. The receiver has several HID collections.
internal static class SteamPad {
    [StructLayout(LayoutKind.Sequential)]
    struct Entry {public IntPtr device;public uint type;}
    [DllImport("user32.dll")] static extern uint GetRawInputDeviceList([Out] Entry[] devices,ref uint count,uint size);
    [DllImport("user32.dll")] static extern uint GetRawInputDeviceInfoW(IntPtr device,uint command,[In,Out] byte[] data,ref uint size);
    internal sealed class Port {
        internal IntPtr handle;
        internal uint usage;
        internal int pid;
        int buttons=-1,last;
        internal void Receive(byte[] bytes,int offset,int size){
            int value=Sony(pid)?SonyButtons(pid,bytes,offset,size):Decode(bytes,offset,size);
            if(value<0)return;
            Volatile.Write(ref buttons,value);
            Volatile.Write(ref last,Environment.TickCount);
        }
        internal int Read(int now){
            int age=unchecked(now-Volatile.Read(ref last));
            // A Puck can remain present after the controller powers down.
            return age>600||age< -100?-1:Volatile.Read(ref buttons);
        }
        internal void Clear(){Volatile.Write(ref buttons,-1);}
        // No mode switch, writes or exclusive handle. A process outside Steam
        // may enumerate a collection yet receive no WM_INPUT messages.
        [DllImport("user32.dll",EntryPoint="GetRawInputDeviceInfoW",CharSet=CharSet.Unicode)]
        static extern uint GetName(IntPtr device,uint command,System.Text.StringBuilder data,ref uint size);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr attr,uint mode,uint flags,IntPtr template);
        [DllImport("kernel32.dll")]static extern bool CancelIoEx(SafeFileHandle handle,IntPtr request);
        readonly object gate=new object();
        bool stopped;
        SafeFileHandle file;
        internal void Start(){
            lock(gate){
                if(stopped||file!=null||handle==IntPtr.Zero)return;
                uint size=1024;
                var path=new System.Text.StringBuilder((int)size);
                if(GetName(handle,0x20000007,path,ref size)>=1024||path.Length==0)return;
                var h=CreateFileW(path.ToString(),0x80000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
                if(h.IsInvalid){h.Dispose();return;}
                file=h;
                ReadLoop(h);
            }
        }
        async void ReadLoop(SafeFileHandle h){
            try{
                var bytes=new byte[256];
                using(var stream=new FileStream(h,FileAccess.Read,bytes.Length,true)){
                    while(true){
                        System.Threading.Tasks.Task<int> pending;
                        lock(gate){
                            if(stopped)break;
                            pending=stream.ReadAsync(bytes,0,bytes.Length);
                        }
                        int count=await pending.ConfigureAwait(false);
                        if(count==0)break;
                        Receive(bytes,0,count);
                        // Yield even when Windows has an entire backlog available.
                        if(++packets%32==0)await System.Threading.Tasks.Task.Yield();
                    }
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(ObjectDisposedException){}
             catch(OperationCanceledException){}catch(ArgumentException){}catch(NotSupportedException){}
            finally{
                lock(gate){h.Dispose();file=null;Clear();}
            }
        }
        int packets;
        internal void Stop(){
            lock(gate){
                stopped=true;
                if(file!=null&&!file.IsClosed)try{CancelIoEx(file,IntPtr.Zero);}catch(ObjectDisposedException){}
            }
        }

    }
    internal static bool Matches(uint vendor,uint product){
        return vendor==0x28de&&product>=0x1302&&product<=0x1305;
    }
    internal static Port[] Discover(Port[] old){
        var list=new List<Port>();
        uint count=0,width=(uint)Marshal.SizeOf(typeof(Entry));
        if(GetRawInputDeviceList(null,ref count,width)!=0||count>4096)return old;
        Entry[] entries=new Entry[count+8];
        count=(uint)entries.Length;
        uint length=GetRawInputDeviceList(entries,ref count,width);
        if(length>entries.Length)return old;
        var info=new byte[32];info[0]=32;
        for(int i=0;i<length;i++){
            if(entries[i].type!=2)continue;
            IntPtr h=entries[i].device;
            uint size=32;
            if(GetRawInputDeviceInfoW(h,0x2000000b,info,ref size)!=32)continue;
            uint vendor=BitConverter.ToUInt32(info,8);
            int pid=BitConverter.ToInt32(info,12);
            bool sony=vendor==0x054c&&Sony(pid);
            if(!sony&&!Matches(vendor,(uint)pid))continue;
            uint usage=BitConverter.ToUInt32(info,20);
            uint page=usage&65535,code=usage>>16;
            if(code==0||!(page>=0xff00||page==1&&(code==4||code==5)))continue;
            if(sony&&(page!=1||code!=5))continue;
            var match=old.FirstOrDefault(p=>p.handle==h&&p.usage==usage&&p.pid==pid);
            list.Add(match??new Port{handle=h,usage=usage,pid=pid});
        }
        foreach(var port in old)if(!list.Contains(port))port.Stop();
        foreach(var port in list)port.Start();
        return list.Count==old.Length&&list.SequenceEqual(old)?old:list.ToArray();
    }
    // WIM order: N E W S RB LB RT LT LS RS up down left right View.
    static readonly int[] bits={3,1,2,0,9,19,23,27,15,5,13,10,12,11,6};
    internal static int Decode(byte[] b,int off,int size){
        if(b==null||off<0||size<46||off>b.Length-size)return -1;
        if(b[off]!=0x42&&b[off]!=0x45&&b[off]!=0x47)return -1;
        int flags=BitConverter.ToInt32(b,off+2),mask=0;
        for(int i=0;i<bits.Length;i++)if((flags&(1<<bits[i]))!=0)mask|=1<<i;
        if(BitConverter.ToInt16(b,off+6)>=6554)mask|=128;
        if(BitConverter.ToInt16(b,off+8)>=6554)mask|=64;
        return mask;
    }
    // Standard Sony gamepad reports. Short Bluetooth mode uses the
    // original DS4 button layout. No feature reports or writes.
    internal static bool Sony(int pid){return pid==0x0ce6||pid==0x0df2||pid==0x05c4||pid==0x09cc;}
    internal static int SonyButtons(int pid,byte[] b,int offset,int size){
        if(b==null||offset<0||size<10||size>b.Length-offset||!Sony(pid))return -1;
        int report=b[offset];
        bool ds5=pid==0x0ce6||pid==0x0df2;
        int pos;
        if(ds5&&report==0x31&&size>=78)pos=offset+9;
        else if(ds5&&report==1&&size==64)pos=offset+8;
        else if(!ds5&&report==0x11&&size>=78)pos=offset+7;
        else if(report==1&&(!ds5||size<64))pos=offset+5;
        else return -1;
        int face=b[pos],aux=b[pos+1],other=b[pos+2];
        int dpad=face&15;
        int mask=((face&128)>>7)|((face&64)>>5)|((face&16)>>2)|((face&32)>>2);
        if(dpad==7||dpad==0||dpad==1)mask|=1024;
        if(dpad>=3&&dpad<=5)mask|=2048;
        if(dpad>=5&&dpad<=7)mask|=4096;
        if(dpad>=1&&dpad<=3)mask|=8192;
        return mask|((aux&1)<<5)|((aux&2)<<3)|((aux&4)<<5)|((aux&8)<<3)|
            ((aux&192)<<2)|((aux&16)<<10)|((other&2)<<14);
    }
    internal static bool Check(){
        var usb=new byte[64];usb[0]=1;usb[8]=0x48;usb[9]=0x11;usb[10]=2;
        var bt=new byte[78];bt[0]=0x31;bt[9]=0x87;bt[10]=0x82;
        if(SonyButtons(0x0ce6,usb,0,64)!=(2|32|16384|32768)||
           SonyButtons(0x0df2,bt,0,78)!=(1|1024|4096|512|16))return false;
        var b=new byte[61];
        foreach(byte id in new byte[]{0x42,0x45,0x47}){
            b[3]=id;
            for(int i=0;i<bits.Length;i++){
                BitConverter.GetBytes(1<<bits[i]).CopyTo(b,5);
                if(Decode(b,3,46)!=(1<<i))return false;
            }
        }
        BitConverter.GetBytes(0x00664090).CopyTo(b,5);
        if(Decode(b,3,46)!=0||Decode(b,3,45)!=-1||Decode(b,16,46)!=-1)return false;
        b[10]=32;b[12]=48;
        var p=new Port();p.Receive(b,3,46);int now=Environment.TickCount;
        if(p.Read(now)!=192||p.Read(unchecked(now+700))!=-1)return false;
        b[3]=0x44;
        return Decode(b,3,46)==-1&&Matches(0x28de,0x1302)&&Matches(0x28de,0x1303)&&
            Matches(0x28de,0x1304)&&Matches(0x28de,0x1305)&&!Matches(0x28de,0x1142)&&!Matches(0x054c,0x1302);
    }
}
