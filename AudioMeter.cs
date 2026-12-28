using System;
using System.Runtime.InteropServices;

using System.Threading;
using System.Diagnostics;

// A WASAPI packet stays owned by Windows. The render thread only receives
// three decaying energy values. Audio data never goes to disk or the network.
sealed class AudioMeter:IDisposable {
 [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator{}
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IDevices {
  [PreserveSig]int Enumerate(int flow,uint mask,out IntPtr devices);
  [PreserveSig]int Default(int flow,int role,out IDevice device);
 }
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IDevice {
  [PreserveSig]int Activate(ref Guid id,uint context,IntPtr options,[MarshalAs(UnmanagedType.IUnknown)]out object result);
  [PreserveSig]int Container(uint mode,out IntPtr store);
  [PreserveSig]int Id([MarshalAs(UnmanagedType.LPWStr)]out string value);
 }
 [ComImport,Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IClient {
  [PreserveSig]int Initialize(int shared,uint flags,long duration,long periodicity,IntPtr format,IntPtr session);
  void BufferSize();void Latency();void Padding();void Supported();
  [PreserveSig]int Format(out IntPtr format);
  void Period();
  [PreserveSig]int Start();
  [PreserveSig]int Stop();
  void Reset();void EventHandle();
  [PreserveSig]int Service(ref Guid iid,[MarshalAs(UnmanagedType.IUnknown)]out object service);
 }
 [ComImport,Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IPackets {
  [PreserveSig]int Next(out IntPtr data,out uint count,out uint flags,IntPtr where,IntPtr when);
  [PreserveSig]int Release(uint count);
  [PreserveSig]int Waiting(out uint count);
 }
 [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IPeak {[PreserveSig]int GetPeakValue(out float value);}
 sealed class Channel {
  internal volatile bool Done,Open,Flat;
  internal volatile int Error;
  internal readonly BandFilter Filter=new BandFilter();
  internal int flow;
  internal Thread worker;
  internal void Loop(){
   while(!Done){
    try{Stream();}
    catch(COMException e){Error=e.ErrorCode;}
    catch(UnauthorizedAccessException){Error=unchecked((int)0x80070005);}
    catch(InvalidCastException){Error=unchecked((int)0x80004002);}
    catch(ArgumentException){Error=-1;}
    Open=false;
    for(int j=0;j<20&&!Done;j++)Thread.Sleep(40);
   }
  }
  static void Release(object obj){if(obj!=null)Marshal.ReleaseComObject(obj);}
  static void Require(int status){if(status<0)throw new COMException("Audio endpoint",status);}
  bool Current(IDevices all,string original){
   IDevice next=null;
   try{
    string id;
    return all.Default(flow,1,out next)>=0&&next!=null&&next.Id(out id)>=0&&id==original;
   }finally{Release(next);}
  }
  void Stream(){
   IDevices all=null;IDevice source=null;IClient client=null;IPackets packets=null;
   IntPtr format=IntPtr.Zero;bool started=false;
   try{
    all=(IDevices)new Enumerator();Require(all.Default(flow,1,out source));
    string original;Require(source.Id(out original));object obj;
    try{
     var iid=typeof(IClient).GUID;
     Require(source.Activate(ref iid,23,IntPtr.Zero,out obj));client=(IClient)obj;
     Require(client.Format(out format));
     int tag=(ushort)Marshal.ReadInt16(format),channels=Marshal.ReadInt16(format,2);
     int rate=Marshal.ReadInt32(format,4),block=Marshal.ReadInt16(format,12),bits=Marshal.ReadInt16(format,14);
     if(tag==65534&&Marshal.ReadInt16(format,16)>=22)tag=Marshal.ReadInt32(format,24);
     bool floats=tag==3&&bits==32;
     if(!floats&&(tag!=1||bits!=16&&bits!=24&&bits!=32)||rate<8000||rate>384000||
        channels<1||channels>64||block!=channels*bits/8)throw new COMException("Unsupported format");
     Require(client.Initialize(0,flow==0?0x20000u:0u,800000,0,format,IntPtr.Zero));
     iid=typeof(IPackets).GUID;Require(client.Service(ref iid,out obj));packets=(IPackets)obj;
     Require(client.Start());started=true;
     Filter.Reset(rate);Flat=false;Error=0;Open=true;
     long nextProbe=0;
     while(!Done){
      long now=Watch.ElapsedMilliseconds;
      if(now>=nextProbe){if(!Current(all,original))return;nextProbe=now+2000;}
      for(int k=0;k<16&&!Done;k++){
       uint n,f;IntPtr data;
       Require(packets.Waiting(out n));if(n==0)break;
       Require(packets.Next(out data,out n,out f,IntPtr.Zero,IntPtr.Zero));
       try{
        if(data!=IntPtr.Zero&&(f&2)==0&&n<=rate)
         Filter.Feed(data,(int)n,block,bits,floats,now);
       }finally{Require(packets.Release(n));}
      }
      Thread.Sleep(9);
     }
    }catch(COMException ex){
     if(started)throw;
     Error=ex.ErrorCode;
     // Some drivers provide endpoint peaks even when loopback is unavailable.
     Guid peakId=typeof(IPeak).GUID;Require(source.Activate(ref peakId,23,IntPtr.Zero,out obj));
     IPeak fallback=(IPeak)obj;
     try{
      Flat=true;Open=true;Filter.Reset(48000);
      for(int n=0;n<450&&!Done;n++){
       float value;Require(fallback.GetPeakValue(out value));
       if(value>0)Filter.Push(value,value,value,Watch.ElapsedMilliseconds);
       Thread.Sleep(18);
      }
     }finally{Release(fallback);}
    }
   }finally{
    Open=false;if(started)client.Stop();
    if(format!=IntPtr.Zero)Marshal.FreeCoTaskMem(format);
    Release(packets);Release(client);Release(source);Release(all);
   }
  }
 }
 static readonly Stopwatch Watch=Stopwatch.StartNew();
 Channel active;
 public bool Available{get{return active!=null&&active.Open;}}
 public bool PeakOnly{get{return active!=null&&active.Flat;}}
 internal int Error{get{return active==null?0:active.Error;}}
 public void Dispose(){
  var previous=active;active=null;
  if(previous!=null){previous.Done=true;previous.worker.Join(65);}
 }
 public Bands Sample(int input){
  if(input<1||input>2){Dispose();return new Bands();}
  if(active==null||active.flow!=input-1){
   Dispose();var c=new Channel{flow=input-1};
   c.worker=new Thread(c.Loop){Name="DeskAlive spectrum",IsBackground=true};
   c.worker.SetApartmentState(ApartmentState.MTA);active=c;c.worker.Start();
  }
  return active.Filter.Read(Watch.ElapsedMilliseconds);
 }
}
sealed class BandFilter {
 double a,b,lo,low,mid,top,reference=.008;
 Bands last;
 long stamp;
 readonly object gate=new object();
 public void Reset(int rate){
  a=1-Math.Exp(-2*Math.PI*220/rate);b=1-Math.Exp(-2*Math.PI*2400/rate);
  lo=low=mid=top=0;reference=.008;
  lock(gate){last=new Bands();stamp=0;}
 }
 internal unsafe void Feed(IntPtr data,int n,int block,int bits,bool floating,long now){
  if(n<=0)return;
  byte* p=(byte*)data;double l=0,m=0,h=0;
  for(int i=0;i<n;i++,p+=block){
   // Mix the first stereo pair down before splitting it into frequency bands.
   double v=Sample(p,bits,floating);
   if(block>=bits/4)v=.5*(v+Sample(p+bits/8,bits,floating));
   if(!(v>=-2&&v<=2))v=0;
   lo+=(v-lo)*a;low+=(lo-low)*a;mid+=(v-mid)*b;top+=(mid-top)*b;
   l+=low*low;m+=(top-low)*(top-low);h+=(v-mid)*(v-mid);
  }
  Push(Math.Sqrt(l/n),Math.Sqrt(m/n),1.55*Math.Sqrt(h/n),now);
 }
 static unsafe double Sample(byte* p,int bits,bool floating){
  if(floating)return *(float*)p;
  if(bits==16)return *(short*)p/32768.0;
  if(bits==24)return (p[0]<<8|p[1]<<16|p[2]<<24)/2147483648.0;
  return *(int*)p/2147483648.0;
 }
 float Normal(double energy,float previous,double decay){
  double raw=Math.Pow(Math.Min(1,Math.Max(0,energy-.00055)/(.007+reference*1.01)),.85);
  return (float)Math.Max(raw,previous*decay);
 }
 internal void Push(double l,double m,double h,long now){
  lock(gate){
   double dt=Math.Min(.25,Math.Max(.002,(now-stamp)*.001));
   reference=Math.Max(.008,Math.Max(reference*Math.Exp(-dt*1.25),Math.Max(l,Math.Max(m,h))));
   double decay=Math.Exp(-dt*11);
   last=new Bands(Normal(l,last.Low,decay),Normal(m,last.Mid,decay),Normal(h,last.High,decay));
   stamp=now;
  }
 }
 internal Bands Read(long now){
  lock(gate)return last.Scale((float)Math.Exp(-Math.Max(0,now-stamp-32)*.012));
 }
}
